---
name: test
description: Morshoot のテストの書き方と実行方法。テストを追加・変更するとき、テストが失敗したとき、テストを実行するときに使う。
---

# テスト

## 実行
```bash
python3 tools/check.py           # すべての検査。コミットの判断にはこれを使う
python3 tools/check.py --all     # ボスとの対戦も省かない。PR の前に使う
python3 tools/check.py --force   # 合格済みの内容でも、もう一度実行する

# 作業中に1件だけ試す
unity command script recompile --wait
unity command test run --mode editor --filter MorseCodeTests
```

PlayMode を `--wait` 付きで実行すると、失敗したときに結果が表示されない(CLI 1.4.0)。その場合は `unity command test status --detail failures` で見る。

## どこに書くか
| 種類 | 場所 | 対象 |
|---|---|---|
| EditMode | `Assets/Tests/EditMode/` | 判定のロジック。大半をここで確かめる |
| PlayMode | `Assets/Tests/PlayMode/` | 入力から撃破までの通し、シーンの起動、当たり判定 |
| 対戦 | `Assets/Tests/Duel/` | ボスとの自動の対戦。関係する変更のときだけ走る |

判定のロジックは `Morshoot.Core`(Unity に依存しないアセンブリ)に置く。時刻は引数で渡し、実際の時間を待たずに試せるようにする。

検査の時間のほとんどは PlayMode が占め、1件あたり EditMode の数十倍かかる。検査が重くならないよう、次を守る。
- 場合分けや境界の値は、ロジックを `Core` に切り出して EditMode で確かめる。PlayMode は、入力から結果までがつながっているかに絞る。
- 1件が1秒を超えそうなら、書く前に、軽く確かめる方法がないか考える。`check.py` は、合格したときに遅いテストを出す。
- 軽くするために、確かめる内容を減らさない。
- `PlayMode` に `[SetUpFixture]` を足したら、`Assets/Tests/Duel/DuelSetUp.cs` にも足す。準備はアセンブリごとに働くため。

## 書き方
- 期待値は仕様書から決める。実装を動かして出た値を写さない。
- テスト名は、確かめる振る舞いを日本語で書く。
- [仮] の数値は設定から読む。「0.2秒」ではなく「境界の直前、ちょうど、直後」を試す。
- 新しいテストは、実装をわざと壊して失敗することを一度確かめる。
- 不具合を直すときは、先にそれを再現するテストを書く。

## 失敗したとき
実装を直す。テストを通すために、次のことをしない。
- テストの削除、無効化、`TestCase` の削減
- 期待値を実装に合わせる、許容誤差を広げる、検証を減らす
- `#pragma warning disable` などによる Linter の抑制

仕様の変更や、テスト自体の誤りで直す必要があるときは、理由を示してAskUserQuestion でユーザーの許可を得る。改名、削除、`TestCase` の削減を許可されたら、`.claude/approved-test-changes.txt` に「名前空間.クラス名.メソッド名  # 理由」を1行で書く。名前は `tools/test-baseline.json` のとおりにする。許可はその作業かぎりで、コミット後は効かない。

## テストで判定できないこと
打ち心地、見た目の良さ、音の遅れは、ユーザーに遊んで確かめてもらう。テストに通っただけで「良い」と報告しない。
