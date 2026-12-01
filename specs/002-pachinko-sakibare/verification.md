# Verification: パチンコ風の先バレ演出と設定画面

**環境**: Unity 6000.2.11f1（Windows）。unity-cli 本体はこの端末に無い（Bridge `com.akiojin.unity-cli-bridge` 0.19.1 はプロジェクトに入っている）。

**手順**（research R9、spec Clarifications の決定）:

- ユーザーが Editor を開いているため、本物のプロジェクトでは Unity を動かさない。作業用コピー（スクラッチ領域の `shot/proj`）にリポジトリを同期してから実行する。
- テスト：`Unity.exe -batchmode -projectPath <copy> -runTests -testPlatform EditMode -testResults <out>/tests.xml`。結果 XML の total／passed／failed と失敗テスト名を照合する。
- Play 検証：作業用コピーでビルドした実行ファイルを `-batchmode` で動かし（ウィンドウを出さない）、カメラを画面外に描画して撮影し、公開状態をログに書き出して照合する。入力は Input System の仮想キーボード・マウスにイベントを送って行い（`Tab`・`↓`・`Space`・`←`・`→`・`R`・左クリック）、ゲームの状態を直接書き換えない（Constitution V）。
- 上記はすべて unity-cli 以外の経路で得た**参考結果**である。判定「確認済み（参考経路）」は、unity-cli での再実行が済むまで unity-cli による確認としては「未確認」である（Constitution II・V、001 T025 と同じ扱い）。

## 1. EditMode テスト

| 時点 | 経路 | total | passed | failed | 備考 |
|---|---|---|---|---|---|
| 変更前（001 v6） | batchmode | 161 | 161 | 0 | 既存テスト |
| Foundational＋US1 の Red（スタブなし） | batchmode | — | — | — | コンパイルエラー（新しい API が未定義）。Red の確認として記録 |
| Foundational＋US1 の Red（シグネチャだけのスタブ） | batchmode | 192 | 168 | 24 | 失敗はすべて追加分（SakibareTests 11、GameSessionSakibareTests 11、MemoryRulesTests 2） |
| Foundational＋US1 の Green | batchmode | 192 | 192 | 0 | |
| US2 の Red（スタブ） | batchmode | 205 | 192 | 13 | 失敗はすべて追加分（SettingsMenuTests 8、GameSessionSakibareTests 5） |
| US2 の Green・Unity 層の実装後 | batchmode | 205 | 205 | 0 | `evidence/tests-us2c.xml` |

既存の 001 のテスト（`GameSessionTests`・`MemoryRulesTests` など 161 件）は、`GameSession` の発生率の既定を 0 にしたため、変更せずにすべて Green（SC-005 の Core 側の根拠）。

## 2. 受け入れシナリオ

| シナリオ | 操作 | 期待 | 実際 | 根拠 | 判定 |
|---|---|---|---|---|---|
| S1 プチュン | 4人 CPU、既定 25%、固定シード 7 | 2枚目は裏のまま画面が暗転し、0.6 秒後に表になって判定 | `Puchun 32 P2` 開始時・0.25 秒後とも `heldCode=-`・`FaceDown`、画面は全面黒。終了後 `H9` が表になり `Miss 27,32 P2 -10`（ガセ） | `evidence/us1-puchun.png`、`us1-puchun-after.png`、`us1-state.log` | 確認済み（参考経路） |
| S2 ポキュン | 同上／人間対 CPU・100% | 2枚目は裏のまま縁が赤く光り、0.8 秒後に表になって判定 | `Pokyun 44 P4`：演出中 `heldCode=-`、終了後 `CJ` が表になり `Match 26,44 P4 +100`。赤い縁を撮影（光を強めた後の画像は `us2-pokyun.png`） | `evidence/us1-state.log`、`us1-pokyun-before-tuning.png`、`us2-pokyun.png` | 確認済み（参考経路） |
| S3 発生しない | 0% | 演出なしで即判定 | EditMode `AtZero_NothingIsEverHeld`（全員 CPU で1ゲーム、`SakibareCount=0`）、`DefaultRate_IsZero_…` | tests.xml | 確認済み（EditMode） |
| S4 1枚目では起きない | 100% で1枚目 | 抽選しない | `FirstCard_IsNeverDrawn` | tests.xml | 確認済み（EditMode） |
| S5 演出中は操作できない | 演出中に矢印・Space・クリック、R | 盤面は変化しない。R は効く | `WhileHeld_KeysAndClicksChangeNothing`、`Cpu_DoesNotFlipWhileHeld`、`Restart_DropsTheHeldCard` | tests.xml | 確認済み（EditMode）。Play での打鍵は未実施 |
| S6 当たりとの関係 | 100% | 当たりは必ず、外れは約20% | 1000 回の抽選で当たり 25/50%・外れ 20/10% が ±5 ポイント以内、`AllCpuGame_FinishesWithSakibare`。Play では外れ（ガセ）のプチュンと当たりのポキュンの両方を観察 | tests.xml、`us1-state.log` | 確認済み（EditMode＋参考経路） |
| S7 開く・閉じる | Tab、つまみのクリック | 開閉する | `after-tab` で `settingsOpen=True`、`after-tab-close` で False、つまみのクリックで True → False | `evidence/us2-state.log`、`us2-settings-open.png`、`us2-settings-closed.png` | 確認済み（参考経路） |
| S8 発生率を選ぶ | ↓ → Space、100% の行をクリック | 選択が動き、確定で発生率が変わる | 既定 25%（選択 2）→ ↓ で選択 3（発生率は 25% のまま）→ Space で 50%。クリックで 100% | `us2-state.log`、`us2-settings-100.png` | 確認済み（参考経路） |
| S9 設定中は盤面を操作しない | 開いたまま ↓・←・→・Space | `cursorIndex` が変わらない | 全手順を通して `cursorIndex=0`、`faceUp=0` | `us2-state.log` | 確認済み（参考経路） |
| S10 引き継ぎ | R、再起動 | 発生率が保たれる | R 後も 50%・設定画面は開いたまま。100% にして終了 → 再起動で `sakibareRate=100` | `us2-state.log`、`us2-state-relaunch.log` | 確認済み（参考経路）。保存先は実行ファイル用の PlayerPrefs で、Editor の Play 用とは別 |
| S11 効果音の差し込み口 | 効果音未設定で先バレ | 例外なく無音で進む | 上の S1・S2 の実行で例外なし（`player.log`） | `player.log` | 確認済み（参考経路）。音を割り当てた場合の再生は未確認（音のファイルが無いため） |

### 成功基準

| SC | 結果 |
|---|---|
| SC-001 | S1〜S11 は上表のとおり。unity-cli での再実行は未実施（未確認） |
| SC-002 | `AtZero_NothingIsEverHeld`（全員 CPU の1ゲームで2枚目は50回以上、発生0回） |
| SC-003 | `Draw_FiresAtTheExpectedRate`（1000 回の抽選） |
| SC-004 | 演出中の `visibleCardsText` は対象カードが `-`、`cardStatesText` は `FaceDown`（us1-state.log）。当たり外れの予定は公開フィールドに無い |
| SC-005 | 既存 161 件のテストが変更なしで Green。Play での M1〜M11 の再実証は未実施（未確認） |
| SC-006 | クリックなら「つまみ → 選択肢 → つまみ」の3操作で変更できる。キーだけの場合、隣の選択肢に変えるには Tab・↓・Space・Tab の4操作になる。5秒以内かどうかは人の操作で測っていない（未確認） |

## 3. 検証中に見つかった問題と対処

| 問題 | 原因 | 対処 |
|---|---|---|
| ポキュンの赤い縁が細くて目立たない | にじみの幅が狭い（30px） | 幅を 56px にし、明滅の振れ幅を小さくして常に明るくした |
| 設定画面が開いたとき右に切れ、閉じたときにつまみが見えない | 画面の右端を起動時の縦横比（テスト環境では約2:1）で一度だけ求めていた | 毎フレーム、現在のカメラの縦横比から右端を求める。閉じたときはつまみ全体が画面内に残る位置にした |
| 設定画面の「↑」が文字化けする | フォントにその記号が無い | 「上下キー」と表記した |
| 再検証で前回の保存値が残っていた | 実行ファイル用の PlayerPrefs に前の検証の値が残っていた | 検証で作った `MemoryMatch.SakibareRate` の値だけを削除してから再実行し、検証後にも削除した |
