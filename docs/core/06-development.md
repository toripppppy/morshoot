# 6. 開発環境

## 構成
| 項目 | 内容 |
|---|---|
| Unity | 6000.7.1f1(URP 2D、Input System) |
| Unity CLI | 常に最新版を使う(`unity self-update`) |
| Pipeline パッケージ | `com.unity.pipeline`。CLI からエディタを操作するために使う |

## シーン [決定]
| シーン | 役割 |
|---|---|
| `Assets/Scenes/Menu.unity` | タイトル、難易度選択、ステージ選択。起動すると最初に開く |
| `Assets/Scenes/Game.unity` | ゲーム、結果、チュートリアル。直接開くと、NORMAL の STAGE 1 が始まる |

再挑戦とステージの移動は、シーンを読み直して最初の状態に戻す。敵、弾、得点などを1つずつ戻す処理を持たず、戻し忘れを防ぐため。同じ場面の中の切り替え(タイトルから選択まで、ゲームと結果)は、1つのシーンの中で行う。選んだモードとステージ、文字の慣れ、通しプレイの得点は、シーンの間で渡す。次のステージへ進むときは、[場面が続いて見える](05-presentation.md#プレイ中の表示-仮)よう、自機の位置も渡す。Menu はモードを伝えるだけにし、お手本の出し方などの違いは Game が受け持つ。

## セーブ [仮]
[解禁とスコア表](04-stage-and-progression.md#解禁と記録)を `PlayerPrefs` に保存する。PC とブラウザの両方で同じように使えるため。
- 1つの JSON にまとめ、形式の番号を付ける。後で形式を変えても、古い記録を見分けられるようにする。いまは2で、1は[得点の一部を外して](04-stage-and-progression.md#解禁と記録)読み込む。
- 解禁と順位の決まりは `Morshoot.Core` に、読み書きは `Morshoot.Game` に置く。
- テストでは保存先を差し替え、遊んだ記録に触れない。

## Unity CLI の使い方 [決定]
開いているエディタを CLI から操作し、実装のたびに次の順で確かめる。
1. スクリプトをコンパイルし、エラーがないことを見る。
2. テストを実行する。
3. ゲームを再生し、画面を撮影して見た目を確かめる。

コマンドの一覧は `unity command`、検索は `unity command --query <語>` で見られる。

### 注意点
- Pipeline パッケージは、公式ブログ(2026年7月)で実験的とされている。仕様が変わる可能性がある。
- 任意の C# を実行できるため、手元の開発だけで使う。公開版には含めない。
- ブラウザ版をビルドすると、Unity が描画などの設定ファイルを書き換え、エディタの対象も WebGL に変わる。書き換えはコミットせずに戻し、対象も元に戻す。
- ブラウザ版のページは `Assets/WebGLTemplates/Morshoot/index.html`。16:9 の画面を、窓や埋め込みの枠いっぱいに収める。圧縮したファイルはブラウザの側で展開するため(Decompression Fallback)、置き場所のサーバーの設定は要らない。ファイルを直接開いても動かない。
- 配布用のビルドには、`Assets/Settings/Build Profiles/` のプロファイル(ブラウザ版は `Web - Desktop - Release`、Mac 版は `macOS`)を使う。CLI では、対象を切り替えてから `--profile-name "Web - Desktop - Release"` を付ける。プロファイルには Player Settings の上書きを付けない。バージョンなどを Project Settings の1か所で決めるため。
- ブラウザで動くゲームへの直接接続は、対応の記載を確認できていない。ブラウザ版は実際に遊んで確かめる。

## 品質チェック [決定]
1作業ごとに、`tools/check.py` に合格してからコミットする。ゲームの動きのコード、既存のテスト、検査の基準を変えたときは、reviewer エージェントの合格も要る。数値の調整、新しいテストの追加、文書だけの変更は、次のレビューでまとめて見る。手順は [CLAUDE.md](../../CLAUDE.md) の「作業ループ」にまとめる。

| 段階 | 合格の条件 |
|---|---|
| 甘くする変更の検出 | テストの削除や無効化、Linter の抑制がない |
| コンパイル | エラー0 |
| Linter | 警告も含めて0(Microsoft.Unity.Analyzers と `dotnet format`) |
| テスト | EditMode と PlayMode が全件成功。スキップ0 |

打ち心地、見た目、音の遅れはテストで判定できないため、実際に遊んで確かめる。

## 専用コマンド
開発のために、次の3つのコマンドを持つ。**[決定]** コマンド名と引数は **[仮]**。

### 符号の自動演奏: `morse play`
再生中のゲームに、文字列の符号を正確な長短で打ち込む。長さのばらつきや誤打を混ぜて、慣れていない人の打ち方も試せる。

```bash
unity command morse play --text TITAN
unity command morse play --text "SOS TITAN" --unit 0.1 --jitter 0.3 --mistakes 0.1 --seed 1
```

| 引数 | 意味 | 省いたとき |
|---|---|---|
| `text` | 打つ文字。空白は単語の区切り | 必須 |
| `unit` | 短点の長さ(秒)。長点と間隔は、国際モールス符号の比率で決まる | 長短の境界の半分 |
| `jitter` | 押す長さと間隔のばらつき。0.2 なら ±20% | 0 |
| `mistakes` | 1打ごとに長短を打ち間違える確率 | 0 |
| `seed` | 乱数の種。同じ値なら同じ打ち方になる | 0 |

- 打ち終わると、発射された弾の長短と、命中、撃破、誤りの数を報告する。自機は動かさないため、弾はその真上の敵にだけ当たる。文字に合う敵を出すことはしない。
- 演奏中は、実際の符号ボタンは効かない(移動はできる)。ほかのアプリに切り替えても、長短は変わらない。
- 演奏が終わるまで、ほかの CLI コマンドは待たされる。
- `asPlayed` が false なら、打った長短と発射された長短が食い違っている。`errorLockout` が0より大きいと、誤りの直後の1打が出ないことがある。`unit` が境界の1/3以下だと長点が、境界以上だと短点が、逆に判定される。
- 長さはエディタ内で制御する。CLI からキーを1つずつ送ると、通信のぶん時間がずれるため。
- 1分を超える演奏には、CLI の `--timeout` を付ける。

### プレイ中の数値調整: `tune`
[長短の境界](02-morse-combat.md#長短の判定)、弾速などを、再生中に変える。対象は `Assets/Settings/GameTuning.asset` の数値すべて。

```bash
unity command tune get                                      # 一覧。未保存の値には saved も出る
unity command tune set --name dashThreshold --value 0.12    # すぐ効く。ファイルには書かない
unity command tune save --name dashThreshold                # 気に入った値だけを保存する
unity command tune reset                                    # 保存されている値に戻す
```

- 変えた値は、再生を止めても `save` か `reset` をするまで残る。未保存のまま検査をすると、結果が保存済みの内容と食い違うため、先にどちらかをする。
- 体力の最大値(`maxLife`)だけは、次の挑戦から効く。
- 保存した値は、仕様書にも反映する。

開発用のコマンドはエディタ専用のアセンブリに置き、ゲーム本体は Pipeline に依存させない。**[仮]**

### ステージの試遊: `stage open`
再生中に、解禁していないステージやモードを始める。弾幕を試すときに使う。

```bash
unity command stage open --stage 3                  # OVERLOAD の STAGE 3 を最初から
unity command stage open --stage 3 --boss true      # ボスから。再挑戦と次のステージでも道中を飛ばす
unity command stage open --stage 3 --mode Operator  # ほかのモード
```

- 再生を止めるまで、すべてのステージを選べる。その間の記録は別の場所に残し、止めると消す。本物の記録には触れない。

### フォントの作り直し: `font build`
`Assets/Fonts/DotGothic16-Regular.ttf` から、画面で使う文字だけを入れた TMP のフォント(`DotGothic16-Regular SDF.asset`)を作り直す。全部の漢字を入れると37MBになり、ブラウザ版の読み込みが重くなるため。

```bash
unity command font build
```

- 入れる文字は、英数字、記号、かなのすべてと、[翻訳の表](#画面の言葉-決定)に出る文字。訳に新しい漢字を使ったら、作り直す。フォントにない文字があると、書き込まずにエラーになる。
- 場面から指しているフォントと材質の番号は、作り直しても変わらない。

## 画面の言葉 [決定]
画面の言葉は、コードや場面に直接書かず、`Assets/Localization/Resources/` の表 `UI` に置く。英語のまま出すゲーム用語も入れる。Unity 6.7 に組み込みのローカリゼーション(`Unity.Localization`)を使い、`com.unity.localization` は入れない。

- コードからは `Words.Get("stage.name", 番号)` のように、言葉の名前で引く。`{0}` のある言葉は、表で Smart にする。
- 場面に置いた文字は、`LocalizeStringEvent` で表につなぐ。
- 表は `Resources` の直下に置き、`UI_en` のような名前でその場で読む(`ResourceFolderProvider`)。標準の JSON は後から読み込むため、ブラウザ版で最初の画面が空白になるおそれがある。設定から直接参照する方式(`ReferencedAssetProvider`)は、全テストを通すと参照が空になることがあったため、使わない。
- 言語を足すときは、Project Settings の Localization で言語を足し、表 `UI` のその言語の列をすべて埋めて、`font build` を実行する。
- 選んだ言語は、`ChosenLanguage` が `PlayerPrefs` の `Language` に残す。標準の `PlayerPrefLocaleSelector` は、エディタで再生を止めると選んだ言語を消してしまうため、使わない。テストの間は、`SeparateLanguage` が保存先を分け、英語に固定する。
- 選んだ音量は、`VolumeStore` が `PlayerPrefs` の `Volume Effects` と `Volume Music` に残す。テストの間は、`SeparateVolume` が保存先を分ける。
- 選んだ打ち方と符号のキーは、`KeyBindings` が `PlayerPrefs` の `Keying Mode`、`Keying Single`、`Keying Dot`、`Keying Dash` に残す。テストの間は、`SeparateKeys` が保存先を分ける。
- 訳の抜け、差し込みの数の違い、フォントにない文字は、`WordsTests` が見つける。枠からのはみ出しと折り返しは、`LanguageTests` が見つける。

## ブランチ運用 [決定]
`main <- release/demo.1.1`

- まとまった機能ごとに `main` からブランチを切る。いまは、ver.demo.1.1 のリリース(ブラウザ版の対応を含む)を `release/demo.1.1` で進める。
- [作る範囲](01-overview.md#作る範囲-決定)がすべてできたら、ユーザーが遊んで確かめ、PR で `main` に取り込む。
- Git LFS は使わない。大きな画像や音源を追加する段階で検討する。**[仮]**

## 参考
- [Meet the Unity CLI](https://unity.com/blog/meet-the-unity-cli)
- [Unity Pipeline package and Unity CLI walkthrough](https://unity.com/resources/unity-pipeline-cli-technical-walkthrough)
