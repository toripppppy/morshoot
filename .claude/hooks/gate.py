#!/usr/bin/env python3
"""作業ループを守らせるフック。

.claude/settings.json から呼ばれるもの:
  stop          応答の終わりに検査し、不合格なら修正に戻す
  pre-bash      コミットの検査を外す操作を止め、基準の変更はユーザーに確認する。PR の前に、全部のテストの合格を求める
  review-start  reviewer が見始めた内容を記録する
  review-stop   reviewer の判定を記録する
  prompt        ユーザーの返信で、詰まった回数を0に戻す

.githooks/pre-commit から呼ばれるもの:
  git-commit    検査に合格し、必要なら reviewer にも合格した内容だけをコミットさせる

reviewer が実行するもの:
  unreviewed    レビューなしでコミットされた変更を表示する
"""
import hashlib
import json
import re
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools"))

COMMIT = re.compile(r"\bgit\b[^;&|\n]*\bcommit\b")
PULL_REQUEST = re.compile(r"\bgh\b[^;&|\n]*\bpr\s+(create|new)\b")
# メッセージに改行や記号があっても見落とさないよう、--no-verify はコマンド全体から探す
BYPASS = re.compile(r"\bcommit\b.*\s--no-verify\b|core\.hooksPath"
                    r"|\bcommit\b[^;&|\n]*\s-[a-mo-zA-Z]*n[a-zA-Z]*(\s|$)", re.S)
VERDICT = re.compile(r"^\W*判定\W+(不合格|条件付き合格|合格)\W*$", re.M)  # コロンは全角でも半角でもよい
# 遊びながら調整する数値。check.py に合格すれば、レビューなしでコミットできる
NO_REVIEW = {"Assets/Settings/GameTuning.asset", "tools/test-baseline.json",
             *(f"Assets/Settings/Stage{number}.txt" for number in range(1, 11))}
# クラスの中身の区切りと、1つのテストの全体。字下げは Linter がそろえている
MEMBER_BREAK = re.compile(r"\n\n(?= {8}\S)")
NEW_TEST = re.compile(r"(?: {8}///.*\n)*(?: {8}\[(?:Test|UnityTest|TestCase\(.*\))\]\n)+"
                      r" {8}public (?:void|IEnumerator) .*\n {8}\{\n(?:(?: {12}.*)?\n)* {8}\}")


def emit(payload):
    print(json.dumps(payload, ensure_ascii=False))


def block(reason):
    emit({"decision": "block", "reason": reason})


def report_stuck(state, output):
    state["reported"] = True
    check.save_state(state)
    places = "\n".join(f"- {p}" for p in check.stuck_places(state))
    block(f"{output}\n\n同じ場所で{check.STUCK_LIMIT}回詰まった:\n{places}\n\n"
          "これ以上修正しない。ユーザーに、詰まっている場所、試したこと、原因の見立て、選べる対応を報告して終える。")


def stop(event):
    if event.get("permission_mode") == "plan":
        return
    if any(t.get("type") == "subagent" for t in event.get("background_tasks") or []):
        return  # reviewer などの結果待ち。終わったあとの Stop で検査する
    state = check.load_state()
    if state.get("reported"):
        return  # 詰まったことを報告済み。ユーザーの返信を待つ
    if check.stuck_places(state):
        report_stuck(state, "")
        return
    now = check.fingerprint()
    if state.get("passed") == now or not check.changed_files():
        return
    result = subprocess.run([sys.executable, str(ROOT / "tools/check.py")], capture_output=True, text=True)
    output = (result.stdout + result.stderr).strip()[-6000:]
    if result.returncode == 0:
        return
    state = check.load_state()
    if result.returncode == 3 and state.get("unverified") == now:
        emit({"systemMessage": f"品質チェックは未検証のままです。\n{output}"})
        return
    # 直さずに終わろうとした場合も1回と数える。そうしないと、5回に届かず差し戻しが続く。
    if state.get("stopped") == now:
        for entry in state.get("stuck", {}).values():
            if entry["last"] == now:
                entry["count"] += 1
    state["stopped"] = now
    if result.returncode == 3:
        state["unverified"] = now
    if check.stuck_places(state):
        report_stuck(state, output)
        return
    check.save_state(state)
    if result.returncode == 3:
        block(f"{output}\n\n自分で解消できる原因なら直して検査し直す。できなければ、未検証であることと理由をユーザーに伝えて終える。")
    else:
        block("品質チェックに不合格。原因を直す。テストや Linter の基準は緩めない。"
              f"ユーザーの許可が必要なら、AskUserQuestion で聞く。\n\n{output}")


def pre_bash(event):
    command = event.get("tool_input", {}).get("command", "")

    def decide(decision, reason):
        emit({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": decision,
                                     "permissionDecisionReason": reason}})

    if BYPASS.search(command):
        decide("ask", "コミット時の検査を外す、または設定を変える操作です。")
        return
    if PULL_REQUEST.search(command) and not check.passed_everything(check.load_state(), check.fingerprint()):
        decide("deny", "いまの内容は、ボスとの対戦も含めた全部のテストに合格していない。python3 tools/check.py --all を通してから PR を作る。")
        return
    if not COMMIT.search(command):
        return
    if check.run(["git", "config", "core.hooksPath"]).stdout.strip() != ".githooks":
        decide("deny", "コミット時の検査が有効になっていない。ユーザーに `git config core.hooksPath .githooks` の実行を頼む。")
        return
    files = check.changed_files()
    guarded = sorted(f for f in files if f.startswith(check.GUARDED) and f != check.BASELINE)
    if guarded:
        decide("ask", "検査の基準やフックの変更が含まれます。確認してください: " + ", ".join(guarded))


def head():
    return check.git("rev-parse", "HEAD").strip()


def changed_contents():
    """HEAD から変わったファイルと、その内容を表す値。消えたファイルは空文字"""
    return {name: hashlib.sha256((ROOT / name).read_bytes()).hexdigest() if (ROOT / name).is_file() else ""
            for name in check.changed_files() - {check.BASELINE}}


def only_adds_tests(name):
    """新しいテストを丸ごと足しただけなら true。既存のテストが1文字でも変わるか、ほかのものを足したら false"""
    path = ROOT / name
    if not name.startswith("Assets/Tests/") or not name.endswith((".cs", ".cs.meta")) or not path.is_file():
        return False
    before, after = check.at_head(name), path.read_text(encoding="utf-8")
    if not before:
        return True  # 新しいファイル
    # 行を消していなくても、コメントや #if で囲めば既存の確認を無効にできる。そのため、テストの単位で比べる
    before, after = MEMBER_BREAK.split(before), MEMBER_BREAK.split(after)
    kept = 0
    for member in after:
        if kept < len(before) and member == before[kept]:
            kept += 1
        elif not NEW_TEST.fullmatch(member) or "/*" in member or re.search(r"^\s*#", member, re.M):
            return False
    return kept == len(before)


def can_skip_review(staged):
    """数値の調整と、テストの追加だけなら true。ここに挙げないものは、すべてレビューが要る。"""
    return all(name in NO_REVIEW or only_adds_tests(name) for name in staged)


def meets_condition(state):
    """条件付き合格のあと、許された範囲だけを直していれば true"""
    accepted = state.get("conditional")
    if not accepted or accepted["head"] != head():
        return False
    before, after = accepted["files"], changed_contents()
    fixed = [name for name in before.keys() | after.keys() if before.get(name) != after.get(name)]
    return all(only_adds_tests(name) for name in fixed)


def postpone_review(state):
    """レビューなしのコミットを、次の reviewer が見られるように、始まりの位置を覚える。"""
    state.setdefault("unreviewed_from", head())
    check.save_state(state)


def unreviewed():
    """レビューを受けていないコミットを表示する。"""
    base = check.load_state().get("unreviewed_from")
    commits = check.git("log", "--oneline", f"{base}..HEAD").strip() if base else ""
    print(f"{commits}\n差分: git diff {base} HEAD" if commits else "なし")
    return 0


def git_commit():
    """コミットされる直前の内容を確かめる。1を返すと、git がコミットを中止する。"""
    staged = check.git_names("diff", "--cached", "--name-only", "HEAD")
    state = check.load_state()
    if not staged:
        postpone_review(state)
        return 0  # 文書だけのコミット
    now = check.fingerprint()
    problems = []
    # 検査したのは作業フォルダの内容なので、コミットする内容と一致している必要がある
    left = check.unstaged_files()
    missing = sorted(f for f in left if f in staged or not f.startswith(("ProjectSettings/", "Packages/")))
    if missing:
        problems.append("検査した内容の一部が、コミットに入っていない。git add するか、別の作業に分ける: " + ", ".join(missing))
    if state.get("passed") != now:
        problems.append("いまの内容は品質チェックに合格していない。python3 tools/check.py を通す。")
    elif state.get("reviewed") != now:
        if can_skip_review(staged) or meets_condition(state):
            postpone_review(state)
        else:
            problems.append("いまの内容は reviewer に合格していない。reviewer エージェントに検査を頼む。")
    for problem in problems:
        print(f"コミットを中止: {problem}", file=sys.stderr)
    others = sorted(left - set(missing))
    if others and not problems:
        print("注意: コミットに含めない設定の変更があります: " + ", ".join(others), file=sys.stderr)
    return 1 if problems else 0


def review_start(event):
    state = check.load_state()
    state.setdefault("reviewing", {})[event.get("agent_id", "")] = {
        "content": check.fingerprint(), "head": head(), "files": changed_contents()}
    check.save_state(state)


def review_text(event):
    """最後の報告。SubagentHandback で渡された場合は、記録から取り出す。"""
    text = event.get("last_assistant_message") or ""
    if VERDICT.search(text):
        return text
    try:
        lines = Path(event["agent_transcript_path"]).expanduser().read_text().splitlines()
    except (KeyError, OSError):
        return text
    for line in reversed(lines):
        try:
            content = json.loads(line).get("message", {}).get("content")
        except (json.JSONDecodeError, AttributeError):
            continue
        for part in content if isinstance(content, list) else []:
            if part.get("type") == "tool_use" and part.get("name") == "SubagentHandback":
                return str(part.get("input", {}).get("message", ""))
    return text


def review_stop(event):
    verdicts = VERDICT.findall(review_text(event))
    if not verdicts:
        if not event.get("stop_hook_active"):
            block("最後の行に「判定: 合格」「判定: 条件付き合格」「判定: 不合格」のどれかだけを書いて、報告し直す。")
        return
    state = check.load_state()
    seen = state.get("reviewing", {}).pop(event.get("agent_id", ""), None)
    state.pop("reviewed", None)
    state.pop("conditional", None)
    if verdicts[-1] != "不合格":
        # 見始めてから内容が変わっていれば、合格にしない
        if seen and seen["content"] == check.fingerprint() == state.get("passed") and seen["head"] == head():
            if verdicts[-1] == "合格":
                state["reviewed"] = seen["content"]
            else:
                state["conditional"] = {"head": seen["head"], "files": seen["files"]}
            state.pop("unreviewed_from", None)
            state.get("stuck", {}).pop("reviewer", None)
    else:
        check.record_failures(state, f"{event.get('agent_id')} {time.time()}", {"reviewer"})
    check.save_state(state)


def prompt(event):
    if re.match(r"\s*(<task-notification|<agent-message|\[SYSTEM NOTIFICATION)", event.get("prompt", "")):
        return  # 自動の通知。ユーザーの返信ではない
    state = check.load_state()
    for key in ("stuck", "reported", "unverified", "stopped"):
        state.pop(key, None)
    check.save_state(state)


def main(name):
    global check
    commands = {"git-commit": git_commit, "unreviewed": unreviewed}
    event = {} if name in commands else json.load(sys.stdin)
    try:
        import check
        if name in commands:
            return commands[name]()
        {"stop": stop, "pre-bash": pre_bash, "review-start": review_start,
         "review-stop": review_stop, "prompt": prompt}[name](event)
        return 0
    except Exception as error:
        # 検査の仕組みが壊れたときに、黙って素通りさせない
        reason = f"検査の仕組みでエラーが起きた: {type(error).__name__}: {error}"
        if name == "stop" and not event.get("stop_hook_active"):
            block(reason + "\n直すか、直せなければユーザーに伝えて終える。")
            return 0
        if name == "stop":
            emit({"systemMessage": reason})
            return 0
        print(reason, file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1]))
