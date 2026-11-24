# Verification: 神経衰弱 対戦ゲーム（spec v4：エフェクトと UI ／ v3：トランプ52枚）

**記録日**: 2026-11-24
**環境**: Unity 6000.2.11f1、unity-cli 0.19.1（Bridge 0.19.1、versionCheck: match）
**判定の区分**: 確認済み／未成立／未確認
**根拠**: `evidence/v4/`（演出・UI と回帰確認）、`evidence/v3/`（52枚のルール）。v2（12枚版）の記録は `evidence/v2/`

## 0. v4：エフェクトと UI（A1〜A8）

### テスト（unity-cli）

`run_tests`（EditMode、namespace `MemoryMatch.Core.Tests`）、2026-11-24T09:03:16Z（最後のコード変更の後）：**90件すべて合格**（BoardEventDetectorTests 10、RankingTests 4 が追加）。v4 の新しいテストは14件すべて Red を確認してから実装した。一覧は `evidence/v4/editmode-tests-v4.txt`。**確認済み**

### シーン

`get_hierarchy`：`Main Camera`、`Game`、`Card_00`〜`Card_51`、`Cursor`、`PlayerPanels`、`Info`、`Help`、`Banner`、`ResultPanel`、`Effects`。**確認済み**

### 受け入れシナリオ

方法：Play モードでキーを送り、公開状態（`lastEffect`、`bannerText`、`resultPanelVisible` など）を取得し、Game View を撮影した。短い演出を撮るときだけ `Time.timeScale` を下げた（表示の速さだけで、状態は書き換えていない）。

| シナリオ | 期待 | 実際 | 根拠 | 判定 |
|---|---|---|---|---|
| A1 めくりアニメ | 横に縮んで裏返る | めくっている最中のカード（2、3）が横に縮んだ状態で写っている。`lastEffect='Flip 0'` | A1-A2-flip-and-match.png, A1-A3-flip-and-miss.png | 確認済み |
| A2 成立エフェクト | 光る・拡大・「+100」、その後は薄く残る | カード0がプレイヤー1の色（青）で光って拡大し、「+100」が表示された。`lastEffect='Match 0,2 P1 +100'`。成立後のカードは灰色で残る | A1-A2-flip-and-match.png, v4-effects.log | 確認済み |
| A3 ミスの演出 | 赤く光って揺れる・「-10」 | カード1が赤く光り、「ミス -10」と「はずれ…」が表示された。`lastEffect='Miss 1,3 P1 -10'` | A1-A3-flip-and-miss.png | 確認済み |
| A4 クリア演出 | 暗転、順位・スコア・ペア、勝者の強調、紙吹雪、R で消える | 「P1（人間）の勝ち！」、1位・2位の行、紙吹雪、「R でもう一度」が表示された。`resultPanelVisible=True`。R の後は `False`、`lastEffect='Restart'` | A4-result-confetti.png, v4-effects.log | 確認済み |
| A5 プレイヤーパネル | 色付き、手番の人を強調、▶ | P1（青）と P2（赤）のパネル。手番の人のパネルが明るくなり ▶ が付く | A5-A8-panels-help.png, A6-cpu-turn-banner.png | 確認済み |
| A6 手番バナー・考え中 | 交代時に約1秒のバナー。CPU は「考え中」 | 「P2（CPU）の番」が表示され（`bannerText`）、P2 のパネルに「考え中」と出た | A6-cpu-turn-banner.png | 確認済み |
| A7 カードとカーソル | 裏面の模様、大きな数字とスート、角の表示、カーソルの点滅 | 裏面は内枠と ◆ の模様。表面は中央に大きく、左上に小さく表示。カーソルは点滅（画像では明るさが撮影ごとに違う） | 各画像 | 確認済み（点滅は画像間の明るさの差で判断） |
| A8 日本語表示 | パネル、バナー、結果、操作説明が日本語 | 「残り 26 ペア」「P1（人間）の勝ち！」「矢印キー：移動　Space：めくる　R：やり直し」など | 各画像 | 確認済み |

### 回帰確認（M1〜M11、SC-003）

v3 と同じ検証スクリプトを v4 の実装で実行した（`evidence/v4/v4-regression.log`）。すべて期待どおりで、さらに結果が v3 と完全に一致した（人間同士は 1540対930、4人全員 CPU は 860/450/760/370、CPU の手順も同じ）。同じシードで1手もずれないことから、演出がルールとタイミングに影響していないと判断した（FR-032）。**確認済み**

### v4 で見つかって直した問題

| 問題 | 対処 |
|---|---|
| パネルの小さい文字がぼやける | 文字を2倍のサイズで描いてから半分に縮小し、小さい文字のサイズも大きくした |
| 操作説明の ↑↓ がフォントで描けない | 「矢印キー：移動」に変更 |
| ゲーム開始時の手番バナーが表示されない（BannerView の初期化で非表示に戻る） | 開始時のバナーを Start で表示するように変更 |

## 1. EditMode テスト（unity-cli・v3 時点）

| 項目 | 内容 |
|---|---|
| 実行 | `unity-cli raw run_tests --json '{"testMode":"EditMode","namespace":"MemoryMatch.Core.Tests"}'` → `get_test_status` |
| 実行日時 | 2026-11-24T08:40:14Z（最後のコード変更の後） |
| 結果 | **76件すべて合格**（失敗0・スキップ0）。一覧は `evidence/v3/editmode-tests-v3.txt` |
| 内訳 | BoardTests 18、CursorTests 5、MemoryRulesTests 30、CpuStrategyTests 7、GameSessionTests 16 |
| TDD の記録 | v3：テストを先に書き換え、unity-cli で **76件中65件の失敗（Red）を確認** → 実装 → 76件合格（Green）。v2 も同じ手順（64件中50件の Red → 64件合格） |
| 判定 | **確認済み** |

## 2. シーン（unity-cli）

`execute_menu_item MemoryMatch/Build Scene` の後、`get_hierarchy`（maxObjects 500）で確認した。ルートは `Main Camera`, `Game`, `Card_00`〜`Card_51`（52枚）, `Cursor`, `Hud`, `Help`。`Game` の `MemoryGame.cards` は52枚を参照している。**確認済み**

## 3. 受け入れシナリオ（AI プレイ）

方法：Play モードで `input_keyboard` を送り、`get_component_values`（Game / MemoryGame）で状態を取得し、`capture_screenshot` で画面を撮った。シードは 12345 に固定（Edit モードで Inspector の設定値として変更）。裏向きのカードは読んでいない。配置は、実際に表になったカードから覚えた（Constitution V）。

| シナリオ | 操作 | 期待 | 実際（取得した状態） | 根拠 | 判定 |
|---|---|---|---|---|---|
| M1 初期状態 | Play 直後に取得 | 52枚すべて裏向き、全員0、P1の手番、カーソル0、クリアなし | `AwaitingFirst P1 score=[0,0] pairs=[0,0] miss=[0,0] cursor=0 cleared=False`、52枚とも `..`。13×4 で表示 | v3-phase-a.log, M1-initial.png | 確認済み |
| M2 めくる | space → right+space → 確認待ち中にすぐ right+space | 1枚ずつ表になり、3枚目は表にならない | 0=H7 → 1=DJ（ShowingMismatch）。3枚目を試した後も表は `['0:H7','1:DJ']`、cursor=1 のまま | v3-phase-a.log | 確認済み |
| M3 判定（ミス） | 違う数字の2枚 | その場でミス+1、スコア-10（下限0）、約1秒後に裏へ戻り手番交代 | H7・DJ で即 `miss=[1,0] score=[0,0]` → FaceDown、P2の手番 | v3-phase-a.log | 確認済み |
| M3 判定（成立） | 同じ数字・違うスートの2枚 | 成立して表のまま、+100、成立+1、同じプレイヤーが続行 | `flip 2=C7 & 0=H7 -> MATCH` → P2 `score=[0,100] pairs=[0,1]`、P2が続行 | v3-phase-a.log | 確認済み |
| M4 二重防止 | 同じカードで再び space／成立済みカードで space | 何も変わらない | 同じカード0：AwaitingSecond のまま、表は1枚。成立済みカード2：状態に変化なし | v3-phase-a.log | 確認済み |
| M5 終了 | 人間の操作で全ペアをそろえる | クリア表示、以後の入力は無効。ミス回数では終わらない | ミスは合計14回でもプレイが続き、26ペア目で `Cleared matched=26`。HUD に「CLEAR! WINNER: P1」。left+space 後も状態は変わらない | v3-phase-a.log, M5-clear.png | 確認済み |
| M6 R で再開 | クリア後に r／CPU 手番中に r | 初期状態に戻る | クリア後：全0、P1、cursor=0、restarts=1。CPU 手番中（4人 CPU）：同じく全0、restarts=1 | v3-phase-a.log, v3-phase-bdef.log | 確認済み |
| M7 手番の交代 | 3人（人間・人間・CPU）で順に外す | P1→P2→P3→P1 | `M7 turn order: P1 -> P2 -> P3 -> P1` | v3-phase-bdef.log, M7-three-players.png | 確認済み |
| M8 CPU の手番 | 人間が外した後に待ち、CPU 手番中に right+space を送る | CPU が自動でめくり、人間の入力は無効 | CPU が 20=S8・47=D10 を自動でめくって外し、P1 の手番に戻った。送った right+space ではカーソルが 11 のまま、カード12も開いていない | v3-phase-bdef.log | 確認済み |
| M9 CPU の記憶 | P1 が別々のターンで 8=DA と 14=CA を見せる | CPU が同じ数字の2枚を最初に取る | CPU の手番で、最初に 8=DA をめくって成立（`pairs=[0,1]`、+100） | v3-phase-bdef.log, M9-cpu-memory.png | 確認済み |
| M10 勝敗 | クリア時の表示 | スコア最多が勝者。同点は引き分け | 1540対930 → `winners=[1]`「WINNER: P1」。4人 CPU 戦：860/450/760/370 → `winners=[1]`。同点の引き分けは EditMode テスト `TiedTopScores_AreADraw` で確認（Play での同点は未発生） | v3-phase-a.log, v3-phase-bdef.log | 確認済み |
| M11 シード再現 | 同じシードで2回 Play | 配置が一致 | 2回目の Play でめくった8枚（0,1,13,14,26,27,39,40）がすべて1回目と一致 | v3-phase-bdef.log | 確認済み |
| SC-003 全員 CPU | 4人とも CPU、入力なし | 終了まで進む | 72秒でクリア、ミス合計18、`winners=[1]` | v3-phase-bdef.log, SC003-four-cpus.png | 確認済み |

## 4. 検証中に見つかった問題と対処

| 問題 | 原因 | 対処 |
|---|---|---|
| `input_keyboard` の入力がゲームに届かない | Bridge は仮想キーボードに `InputState.Change` で書き込むため、`Keyboard.current...wasPressedThisFrame` では検出できない | 入力の受け取りを、コード内で生成した InputAction に変更（research R1） |
| `get_component_values` で配列が10要素で切れる | unity-cli の仕様 | カンマ区切りの文字列フィールドを追加（contracts） |
| 検証の途中で状態が進まなくなった | Editor が背面に回ると、`Application.runInBackground=false` のため Play のフレームが止まる（`Time.frameCount` が1のまま） | 検証用の Play セッション中だけ、`eval_csharp` で runInBackground と Input System のフォーカス設定を変更。プロジェクト設定とゲームコードは変えていない |
| 実物のキーボードでゲームを操作できない（ユーザーの報告） | `run_tests` を名前空間で絞らなかったため、Bridge の `InputSystemHandlerTests` も走った。その SetUp が全デバイスを削除し、実物の Keyboard と Mouse を戻さなかった | テスト実行を `"namespace":"MemoryMatch.Core.Tests"` に限定（README・quickstart も同様）。Editor を再起動して復旧。v3 の検証後も Keyboard・Mouse が残っていることを確認済み |
| `run_tests` が失敗する | シーンに未保存の変更があった | シーンを保存。テスト実行スクリプトは run_tests の失敗をエラーとして扱う |
| `get_hierarchy` が途中で切れる | 取得件数の既定の上限 | `maxObjects: 500` を指定 |

## 5. 後片付け

Play を停止し、シーン設定を既定（Human, Cpu、固定シードなし）に戻して保存した。
