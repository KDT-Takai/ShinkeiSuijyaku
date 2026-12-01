# Quickstart: 保留・カスタムの検証

状態と入力は [contracts/horyu-state.md](contracts/horyu-state.md)、遷移と確率表は [data-model.md](data-model.md) を参照。

## 前提

- 実装後に **MemoryMatch → Build Scene** でシーンを作り直してあること（ユーザーが Editor を開いている間は、作業用コピーで生成して戻す）。
- unity-cli が無い環境では 002 research R9 の代替手順（作業用コピー、バッチモード、ウィンドウを出さない）を使い、参考結果として記録する。
- 検証で作った `PlayerPrefs` の値（`MemoryMatch.Custom`・`MemoryMatch.ShowExpectation`）は、検証の前後に削除する。

## 1. EditMode テスト

- 期待：全件合格。追加分（`EffectProfileTests`・`HoryuTests`・`GameSessionHoryuTests`）と、カスタムに合わせて書き換えた `SettingsMenuTests`・`GameSessionSakibareTests`・`SakibareTests` が含まれ、001 の既存テストは変更なしで合格すること。

## 2. Play での確認

| # | 準備 | 操作 | 期待 |
|---|---|---|---|
| H1〜H3 | ノーマル、全員 CPU | 対戦を回す | 保留が出ると `horyuActive=true`、2枚目は `-` のまま、`horyuColor` が White から1段ずつ上がる。終わると `lastHoryu` が更新され、2枚目が表になり判定 |
| H5 | 先バレモード | 対戦を回す | 先バレと保留が重なった2枚目で、`sakibareActive` → `horyuActive` の順に true になる |
| H6 | 演出中 | 矢印・Space・クリック、R | 盤面は変わらない。R で `restartCount` が増え演出が消える |
| H8 | 任意 | Tab → ↓ → Space → Tab | `customMode` が変わる。`cursorIndex` は変わらない |
| H9・H13 | メリハリ、期待度表示 ON | R、再起動 | 両方とも保たれている |
| H11・H12 | 期待度表示 ON／OFF | 保留を出す | ON なら保留の横に数字（色に応じて 5/20/50/80/98%）、OFF なら出ない |
| SC-002・SC-006 | OFF | 全員 CPU で1ゲーム | `sakibareCount`・`horyuCount` が増えない |

## 3. 撮影

保留の各色（白・紫・赤・金・激アツ）、期待度表示 ON、設定画面（6行）を撮影し、`specs/003-pachinko-horyu/evidence/` に保存する。激アツは出現率が低いので、テスト用の固定（`ForceNextHoryu`）は EditMode でのみ使い、Play の撮影では出たものを撮る（出なければ「未撮影」と記録する）。
