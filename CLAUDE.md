# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## プロジェクト

Morshoot は、文字の姿をした敵を、その文字のモールス符号を打って倒す縦スクロールシューティング。Unity 6000.7.1f1(URP 2D、Input System)で、対象は PC と WebGL。

タイトル、4つのモード、ステージ選択、全10ステージ、チュートリアル、解禁とスコアの記録まで実装した。いまはユーザーが遊んで確かめる段階。起動すると `Assets/Scenes/Menu.unity`(タイトル、難易度選択、ステージ選択)が開き、選んだステージを `Assets/Scenes/Game.unity` で遊ぶ。コードを追加したら、このファイルの構成も更新する。

## 引き継ぎメモ

@MEMORY.md

[MEMORY.md](MEMORY.md) に、現在地、次にやること、ユーザーの意向、新しい PC での準備がある。作業を始める前に必ず読む。上の行で自動で読み込まれるが、内容が見えなければファイルを開く。

- 現在地や次にやることが変わったら、同じコミットで更新する。
- PC をまたいで残したいことは、PC ごとの自動メモリではなく MEMORY.md に書く。
- 終わったことは消し、短く保つ。リポジトリに入るため、個人情報や鍵は書かない。

## 作業ループ

コードや設定を変えるときは、必ず `work-loop` スキルの手順で進める。

- **1作業=1コミット**。
- 新しい機能には、テストを並行して書く(`test` スキル)。
- 実装が終わったら `python3 tools/check.py`(コンパイル、Linter、全テスト)を通してからコミットする。**ゲームの動きのコード、既存のテスト、検査の基準を変えたときは、`reviewer` エージェントの合格も得る**。数値の調整、新しいテストの追加、文書だけなら要らない。分け方は `work-loop` スキルにある。
- **テストを甘くしない、飛ばさない**。削除、無効化、期待値の書き換え、Linter の抑制で通すことを禁じる。必要なら、先にユーザーの許可を得る。
- 応答の終わりに Stop フックが検査する。不合格なら、終わらずに原因の修正へ戻る。
- 「未検証」は合格ではない。解消できなければ、そのままユーザーに伝える。
- **同じ場所で5回詰まったら、修正をやめてユーザーに報告する**。同じ場所とは、同じテスト、同じファイルの同じルール違反、または reviewer の連続不合格を指す。

検査の基準(`tools/`、`.claude/hooks/`、`.claude/agents/`、`.claude/settings.json`、`.claude/approved-test-changes.txt`、`.githooks/`、`.editorconfig`、`Directory.Build.*`)を変えるときは、ユーザーの確認を得る。

コミット時の検査は、クローンごとに一度 `git config core.hooksPath .githooks` を実行すると有効になる。Claude からのコミットだけを検査し、ユーザー自身のコミットは止めない。

## 仕様書: `docs/core/`

仕様の基準はここにある。実装前に [README](docs/core/README.md) と該当する章を読む。

- **[決定]**: 合意済み。ユーザーに相談せずに変えない。
- **[仮]**: 提案や初期値。遊んで調整する。
- **[未決]**: 決まっていない。実装に必要ならユーザーに確認する。
- 仕様を変えたら、実装と同時に仕様書も更新する。同じ内容は1か所にだけ書き、ほかからはリンクする。
- 仕様で迷ったら「上達の達成感」、つまり練習が報われるかで判断する。

## コマンド

開いている Unity エディタを Unity CLI で操作する。プロジェクトのフォルダで実行する。

```bash
unity status                                    # エディタに接続できるか確認(ready なら可)
unity command script recompile --wait           # コンパイル。失敗するとエラーを返す
unity command console get --level error         # コンソールのエラー

python3 tools/check.py                          # すべての検査。コミットの判断に使う
unity command test run --mode editor --filter MorseCodeTests   # 一部だけ実行

unity command editor.playmode start             # 再生。止めるときは stop
unity command capture game_view --output-path Temp/shot.png        # 画面を撮影

unity command build run --target WebGL --output-path Builds/WebGL --confirm true --wait
```

- コマンドを探すときは `unity command --query <語>`、グループ内の引数を見るときは `unity command <グループ>`。
- エディタが背面にあると更新が止まることがある。操作の前に `unity command editor set_auto_tick --enabled true` を実行し、終わったら `false` に戻す。
- 動作確認で再生するときは、先に消音する。`unity command script eval --code 'UnityEditor.EditorUtility.audioMasterMute = true;'` を実行し、終わったら `false` に戻す。PlayMode テストの間は自動で消音される。
- シーン、プレハブ、アセットの YAML は直接編集せず、エディタ経由で変更する。
- 起動時にコンパイルエラーがあると Safe Mode になり、CLI がつながらない。`unity status` でエラーを確認し、コードを直す。

## コードの構成

| 場所 | 役割 |
|---|---|
| `Assets/Scripts/Core/`(`Morshoot.Core`) | 判定のロジック。Unity に依存しない |
| `Assets/Scripts/Game/`(`Morshoot.Game`) | 入力、表示、動き。判定は Core に任せる |
| `Assets/Scripts/Editor/`(`Morshoot.Editor`) | 開発用コマンド。Unity CLI から `unity command tune`、`unity command morse play`、`unity command stage open` として使う |
| `Assets/Fonts/` | 画面の文字のフォント。`unity command font build` で作り直す |
| `Assets/Sprites/Buddy/` | 相棒のバディの絵。1コマ1枚。動きは `Buddy.cs` |
| `Assets/Sounds/` | 効果音と音楽。どの音を使うかは `Resources/Sound Player.prefab` で決め、`SoundPlayer.cs` が鳴らす |
| `Assets/WebGLTemplates/Morshoot/` | ブラウザ版のページ |
| `Assets/Localization/` | 画面の言葉の表と、言語の設定。コードからは `Words.Get` で引く |
| `Assets/Settings/GameTuning.asset` | 遊びながら調整する数値 |
| `Assets/Settings/Stage1.txt`〜`Stage10.txt` | ステージの出現表、倍率、ボスの段階と攻撃 |
| `Assets/Settings/Overload1.txt`〜 | OVERLOAD で重ねる弾幕。もとの出現表との違いだけを書く |
| `Assets/Settings/StageList.asset` | 遊べるステージの一覧。出現表を STAGE 1 から順に並べる |
| `Assets/Tests/EditMode/`、`Assets/Tests/PlayMode/` | テスト |
| `Assets/Tests/Duel/` | ボスと自動で戦う重いテスト。アセンブリを分けてあり、`Assets/Tests/PlayMode/` とは別に走らせられる |
| `tools/check.py` | 品質チェック。Claude、reviewer、フックが共通で使う |
| `tools/test-baseline.json` | 実行されたテストの一覧。`check.py` が合格時に更新する。手で編集せず、コミットに含める |
| `.claude/hooks/gate.py` | Stop、コミット、レビューのフック。コミットの検査は `.githooks/pre-commit` から呼ばれる |

スクリプトは `Morshoot.*` という名前の asmdef の下に置く。それ以外の場所は Linter の対象にならず、検査で不合格になる。

## 設計の方針

複数の仕様にまたがる前提で、コードの構成を決めるときに守る。

- **符号を持つ標的**: 文字レベルの敵、単語の文字、障壁、撃てる弾は、同じ「符号を持つ標的」として扱う。標的選びと正誤判定の処理は1つにする。
- **ボス**: 部位、攻撃、段階の組み合わせで表す。部位は親の動きに追従する。将来の「文字のゴーレム」のために変化の余地を残すが、いまは作り込まない。
- **正誤の確定は発射時**: 最後の1打を撃った時点で、敵を標的から外す。ただし、敵と敵弾に当たらなくなるのと、勝ちが決まるのは、最後の弾が着いた時点(`Enemy.IsFallen`)。
- **打鍵の長さ**: フレーム数ではなく、入力の発生時刻で測る。
- **調整する数値**: 1つの設定アセットに集める。
- **開発用コマンド**: `tune` と `morse` はエディタ専用アセンブリに置く。ゲーム本体は `com.unity.pipeline` に依存させない。

## ブランチ

`main <- release/demo.1.1`。ver.demo.1.1 のリリースは `release/demo.1.1` で進め、PR で `main` に取り込む。
