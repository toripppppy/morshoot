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
1作業ごとに、`tools/check.py` と reviewer エージェントの両方に合格してからコミットする。手順は [CLAUDE.md](../../CLAUDE.md) の「作業ループ」にまとめる。

| 段階 | 合格の条件 |
|---|---|
| 甘くする変更の検出 | テストの削除や無効化、Linter の抑制がない |
| コンパイル | エラー0 |
| Linter | 警告も含めて0(Microsoft.Unity.Analyzers と `dotnet format`) |
| テスト | EditMode と PlayMode が全件成功。スキップ0 |

打ち心地、見た目、音の遅れはテストで判定できないため、実際に遊んで確かめる。

## 専用コマンド
試作と一緒に、次の2つを作る。**[決定]** コマンド名と引数は **[仮]**。`tune` は実装済みで、`morse play` はこれから作る。

### 符号の自動演奏: `morse play --text TITAN`
- 文字列を渡すと、正確な長短で符号入力を再現する。
- 長さはエディタ内で制御する。CLI からキーを1つずつ送ると、通信のぶん時間がずれるため。
- 長さのばらつきや誤打を混ぜられるようにし、慣れていない人の打ち方も試す。

### プレイ中の数値調整: `tune`
[長短の境界](02-morse-combat.md#長短の判定)、弾速などを、再生中に変える。対象は `Assets/Settings/GameTuning.asset` の数値すべて。

```bash
unity command tune get                                      # 一覧。未保存の値には saved も出る
unity command tune set --name dashThreshold --value 0.12    # すぐ効く。ファイルには書かない
unity command tune save --name dashThreshold                # 気に入った値だけを保存する
unity command tune reset                                    # 保存されている値に戻す
```

- 変えた値は、再生を止めても `save` か `reset` をするまで残る。未保存のまま検査をすると、結果が保存済みの内容と食い違うため、先にどちらかをする。
- 保存した値は、仕様書にも反映する。

どちらもエディタ専用のアセンブリに置き、ゲーム本体は Pipeline に依存させない。**[仮]**

## ブランチ運用 [決定]
`main <- feature/prototype`

- 試作の作業は `feature/prototype` で行う。
- [合否基準](01-overview.md#試作の合否基準-仮)を満たしたら、PR で `main` に取り込む。
- Git LFS は使わない。大きな画像や音源を追加する段階で検討する。**[仮]**

## 参考
- [Meet the Unity CLI](https://unity.com/blog/meet-the-unity-cli)
- [Unity Pipeline package and Unity CLI walkthrough](https://unity.com/resources/unity-pipeline-cli-technical-walkthrough)
