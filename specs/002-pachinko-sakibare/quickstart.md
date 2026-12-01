# Quickstart: 先バレ演出と設定画面の検証

状態のフィールドと入力は [contracts/sakibare-state.md](contracts/sakibare-state.md)、遷移は [data-model.md](data-model.md) を参照。

## 前提

- Unity 6000.2.11f1。実装後に、メニュー **MemoryMatch → Build Scene** でシーンを作り直してあること（新しい表示部品がシーンに入っていないと Play で例外になる）。
- unity-cli が使えない環境では、research.md R9 の代替手順（作業用コピーでバッチモード）を使う。ユーザーが開いている Editor は操作しない。

## 1. EditMode テスト

- unity-cli：`unity-cli raw run_tests --json '{"testMode":"EditMode","namespace":"MemoryMatch.Core.Tests"}'`
- 代替：作業用コピーで `Unity.exe -batchmode -projectPath <copy> -runTests -testPlatform EditMode -testResults <out>/tests.xml`
- 期待：全件合格。追加分（`SakibareTests`、`SettingsMenuTests`、`GameSession` の先バレ関連）が含まれ、件数が 0 やスキップでないこと。

## 2. Play での確認（固定シード）

| # | 準備 | 操作 | 期待 |
|---|---|---|---|
| S1/S2 | 発生率 100%、配置が既知の固定シード | 当たりになる2枚目を選ぶ | `sakibareActive=true`、2枚目は `visibleCardsText` で `-` のまま。画面は暗転（Puchun）または2枚目のふちが赤く光る（Pokyun）。0.6/0.8 秒後に表になり成立 |
| S3/SC-002 | 発生率 0% | 2枚目を50回選ぶ（全員 CPU の対戦でも可） | `sakibareCount` が増えない |
| S4 | 任意 | 1枚目を選ぶ | `sakibareCount` が増えない |
| S5 | 演出中 | 矢印・Space・クリック | `cursorIndex`・カードの状態が変わらない。R では `restartCount` が増え、`sakibareActive=false` |
| S6/SC-003 | 発生率 100%、全員 CPU | 対戦を回す | 当たりの2枚目では毎回発生、外れでは約20%で発生（EditMode テストで200回以上の抽選を照合） |
| S7〜S9 | 任意 | Tab → 下矢印 → Space → Tab | `settingsOpen` が true→false、`sakibareRate` が選んだ値。開いている間 `cursorIndex` は変わらない |
| S10 | 発生率 50% | R、ゲームを再起動 | `sakibareRate=50` のまま |
| S11 | `puchunSound` 未設定 | 先バレを出す | 例外なく演出が進む |
| SC-005 | 発生率 0% | 001 の M1〜M11 | 001 の verification.md と同じ結果 |

## 3. 画面の撮影

演出中（暗転・赤い縁）と設定画面を撮影し、`specs/002-pachinko-sakibare/evidence/` に保存して verification.md から参照する。
