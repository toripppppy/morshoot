# 6. 開発環境

## 構成
| 項目 | 内容 |
|---|---|
| Unity | 6000.7.1f1(URP 2D、Input System) |
| Unity CLI | 常に最新版を使う(`unity self-update`) |
| Pipeline パッケージ | `com.unity.pipeline`。CLI からエディタを操作するために使う |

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
試作と一緒に、次の2つを作る。**[決定]** コマンド名と引数は **[仮]**。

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

どちらもエディタ専用のアセンブリに置き、ゲーム本体は Pipeline に依存させない。**[仮]**

## ブランチ運用 [決定]
`main <- feature/prototype`

- 試作の作業は `feature/prototype` で行う。
- [合否基準](01-overview.md#試作の合否基準-決定)を満たしたら、PR で `main` に取り込む。
- Git LFS は使わない。大きな画像や音源を追加する段階で検討する。**[仮]**

## 参考
- [Meet the Unity CLI](https://unity.com/blog/meet-the-unity-cli)
- [Unity Pipeline package and Unity CLI walkthrough](https://unity.com/resources/unity-pipeline-cli-technical-walkthrough)
