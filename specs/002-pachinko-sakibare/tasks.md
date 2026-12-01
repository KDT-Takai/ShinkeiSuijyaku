# Tasks: パチンコ風の先バレ演出と設定画面

**Input**: `specs/002-pachinko-sakibare/` の spec.md、plan.md、research.md、data-model.md、contracts/sakibare-state.md、quickstart.md

**Tests**: TDD が必須（Constitution II）。各テストタスクは実装の前に書き、Red（失敗）を確認してから実装する。テストの実行は unity-cli、使えない環境では作業用コピーでのバッチモード（research R9）とし、どちらで得た結果かを記録する。

**対応の鎖**: 各タスクの末尾に `FR → S（受け入れシナリオ）→ UT（テストクラス）` を記載する。

**シーン**: 表示部品を追加したタスクの後は、シーンを Build Scene で作り直す。ユーザーが Editor を開いている間は、作業用コピーで生成した `Assets/Scenes/MemoryMatch.unity` を戻す（作り直さないと Play で `UnassignedReferenceException` になる）。

## Phase 1: Setup

- [X] T001 `specs/002-pachinko-sakibare/verification.md` を作成し、検証環境（Unity 6000.2.11f1、unity-cli の有無、代替手順を使う場合は作業用コピーのパスとバッチモードの手順）と、結果を記録する表（シナリオ・操作・期待・実際・根拠・判定＝確認済み／未成立／未確認）を用意する（research R9）

## Phase 2: Foundational（US1・US2 の両方が使う発生率の定義）

- [X] T002 `Assets/Tests/EditMode/SakibareTests.cs` に発生率の失敗テストを書く：選択肢は `0, 10, 25, 50, 100` の順／既定は `25`／`Normalize` は選択肢の値をそのまま返し、選択肢にない値（`-1`、`30`、`101` など）は `25` を返す／外れ時の発生率は選択肢 ÷ 5（`0, 2, 5, 10, 20`）。Red を確認する（FR-S04, FR-S10, FR-S12 → S6, S8, S10 → UT SakibareTests）
- [X] T003 `Assets/Scripts/Core/Enums.cs` に `SakibareKind { None, Puchun, Pokyun }` と `InputCommand.ToggleSettings` を追加し、`Assets/Scripts/Core/Sakibare.cs` に `SakibareRates`（`Options`、`Default`、`Normalize`、`MissRate`）を実装して T002 を Green にする

**Checkpoint**: 全テスト Green（既存 161 件＋追加分）

## Phase 3: User Story 1 - 2枚目をめくる前に先バレが来る (P1) 🎯 MVP

**Goal**: 2枚目の選択で抽選し、発生したらプチュン／ポキュンを出し、カードは裏のまま。演出が終わってから表になり通常どおり判定される。

**Independent Test**: 発生率 100%・固定シードで、当たりの2枚目を選ぶと `sakibareActive=true`・2枚目は `-` のまま演出が出て、0.6／0.8 秒後に表になって成立する。発生率は Inspector からの初期値（既定 25%）だけで成り立ち、設定画面（US2）は不要。

### Tests（先に書いて Red を確認する）

- [X] T004 [P] [US1] `Assets/Tests/EditMode/SakibareTests.cs` に抽選の失敗テストを追加する：発生率 0 では当たり・外れとも常に `None` で、乱数を消費しない／発生率 100 の当たりでは常に `Puchun` か `Pokyun`／固定シードで 1000 回抽選し、当たりの発生割合が設定値の ±5 ポイント以内（25%・50%）、外れの発生割合が設定値 ÷ 5 の ±5 ポイント以内（100% → 20%）／発生したときの種類はおよそ半々（1000 回で各 40〜60%）／同じシードなら同じ結果の列になる／演出時間は `Puchun` 0.6 秒、`Pokyun` 0.8 秒、`None` 0（FR-S02, FR-S04, FR-S07 → S1, S2, S3, S6, SC-003 → UT SakibareTests）
- [X] T005 [P] [US1] `Assets/Tests/EditMode/MemoryRulesTests.cs` に失敗テストを追加する：`CanFlip(index)` は `TryFlip` が受け付ける位置でだけ true（1枚目と同じ位置・成立済み・表向き・範囲外・確認待ち中・クリア後は false）／`WouldMatch(index)` は2枚目待ちで同じ数字なら true、違えば false、2枚目待ち以外では false／どちらも状態を変えず、`CardRevealed` を発火しない（FR-S01, FR-S03, FR-S08 → S1〜S4 → UT MemoryRulesTests）
- [X] T006 [P] [US1] `Assets/Tests/EditMode/GameSessionSakibareTests.cs`（既存の GameSessionTests.cs とは別ファイルにした）に先バレの失敗テストを追加する（`TestLayouts.Adjacent()` と発生率 100% を使う）：1枚目の選択では抽選しない（`SakibareCount` が増えない）／当たりの2枚目を選ぶと保留になり、そのカードは `FaceDown`・`VisibleCard` は -1・`Phase` は `AwaitingSecond` のまま／保留中は矢印・Flip・クリックで何も変わらない／CPU の手番では保留中に次のカードをめくらない／`Tick` の合計が演出時間未満では保留のまま、以上になると2枚目が表になり成立して得点が +100 される／外れの2枚目で保留になった場合も演出後に通常どおりミスになる（テスト専用の口で次の抽選結果を `Pokyun` に固定して確かめる）／保留中の `Restart` で保留が消え初期状態に戻る／`LastSakibare` に種類・カード位置・プレイヤーが入り、`SakibareCount` は `Restart` で消えない／発生率を指定しない（0%）`GameSession` では既存の 001 のテストがすべてそのまま Green である／同じシードで発生率 0% と 100% の `GameSession` を比べると、`Restart` 後の配置が一致する（先バレ専用の乱数列が配置に影響しない）（FR-S01〜S07, 001 FR-021 → S1〜S6, SC-002, SC-005 → UT GameSessionTests）

### Implementation

- [X] T007 [US1] `Assets/Scripts/Core/Sakibare.cs` に抽選 `Draw(bool wouldMatch, int ratePercent, DeterministicRandom rng)` と `Duration(SakibareKind)` を実装し、T004 を Green にする（research R4：`rng.Next(100) < p`、発生したら `rng.Next(2)` で種類）
- [X] T008 [US1] `Assets/Scripts/Core/MemoryRules.cs` に `CanFlip(index)` と `WouldMatch(index)` を追加し（`TryFlip` の受付条件を共通化してよいが、ルールの結果は変えない）、T005 を Green にする
- [X] T009 [US1] `Assets/Scripts/Core/GameSession.cs` に先バレを実装し、T006 を Green にする：シードから派生した専用乱数（`seed ^ 0x5AC1BA7E`、research R1）、`SakibareRate`（コンストラクタの省略可能な引数。**省略時は 0**＝先バレなしにして、既存の 001 のテストと挙動を変えない。ゲームの既定 25% は Unity 層が渡す）、テスト専用に次の抽選結果を固定できる口（`internal`、`InternalsVisibleTo` 済み）、2枚目の選択（人間の Flip・クリック、CPU の手）を共通の経路にして抽選→`None` なら即 `TryFlip`、それ以外は保留（`PendingSakibare`：カード位置・プレイヤー・種類・経過時間）、保留中は `AcceptsHumanInput` を false・CPU を止める、`Tick` で演出時間を数えて `TryFlip`、`Restart` で保留を捨てる、`LastSakibare` と `SakibareCount` を記録する（data-model.md の状態遷移どおり）
- [X] T010 [P] [US1] `Assets/Scripts/Unity/CardArt.cs` に赤いにじんだ縁取りのスプライト `Glow`（カードより一回り大きく、白で生成して色で染める）を追加し、`Assets/Scripts/Unity/CardView.cs` に `glow`（SpriteRenderer、カードの下・影の上の描画順）と、0.8 秒の明滅を表示する `ShowPokyun(float t)`／`HidePokyun()` を追加する（FR-S02 → S2）
- [X] T011 [P] [US1] `Assets/Scripts/Unity/SakibareView.cs` を作成する：画面全体を覆う黒い板（`CardArt.Pixel` を拡大、結果カードより下・盤面と席より上の描画順）を、プチュン開始で瞬時に不透明にし、0.6 秒の終わり 0.1 秒で透明に戻す。シーン構築用の `Create()` を持つ（FR-S02 → S1）
- [X] T012 [US1] `Assets/Scripts/Unity/MemoryGame.cs` を更新する：`GameSession` の保留状態を毎フレーム見て、プチュンは `SakibareView`、ポキュンは対象 `CardView` の縁を表示する／演出の開始時に `lastEffect` へ `Sakibare <種類> <位置> P<n>` を記録する／効果音の欄 `public AudioClip puchunSound, pokyunSound` と `AudioSource` を持ち、演出の開始時に割り当てがあれば `PlayOneShot` する（空なら何もしない）／公開フィールド `sakibareActive`、`lastSakibare`（例 `Puchun 12 P1`、なければ空文字）、`sakibareCount` を contracts/sakibare-state.md のとおり毎フレーム更新する。当たり／外れの予定は公開しない（FR-S02, FR-S08, FR-S14, FR-S15 → S1, S2, S11）
- [X] T013 [US1] `Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs` に `SakibareView`、各カードの `glow`、`Game` の `AudioSource`（playOnAwake=false）、カメラの `AudioListener` を追加し、`MemoryGame` に参照を配線する。シーンを作り直し（作業用コピーで生成して `Assets/Scenes/MemoryMatch.unity` を戻す）、`Game` の `playerKinds` が既定（Human, Cpu）のままであることを確認する
- [X] T014 [US1] S1〜S6・S11 を固定シード・発生率 100%／0% で Play 検証する（演出中の撮影、`sakibareActive`・`visibleCardsText`・`lastSakibare`・`sakibareCount` の照合）。撮影を `specs/002-pachinko-sakibare/evidence/` に保存し、`verification.md` に記録する

**Checkpoint**: US1 単独で先バレが動く（発生率は Inspector の既定 25%）。全テスト Green。

## Phase 4: User Story 2 - 右の設定画面で先バレの発生率を選ぶ (P2)

**Goal**: 画面右端のつまみ／Tab で設定画面を開閉し、発生率を選んで保存する。開いている間は盤面を操作しない。

**Independent Test**: Tab → 下矢印 → Space → Tab で `sakibareRate` が変わり、その間 `cursorIndex` が変わらない。R・再起動後も値が残る。

### Tests（先に書いて Red を確認する）

- [X] T015 [P] [US2] `Assets/Tests/EditMode/SettingsMenuTests.cs` に失敗テストを書く：初期状態は閉じていて `RatePercent` はコンストラクタの値（選択肢にない値は `25` に直す）／`Toggle` で開くと `Selection` は現在の発生率の位置／`Move(+1/-1)` で移動し、0 と 4 の端で止まる／`Confirm` で `RatePercent` が `Selection` の値になる／`SelectAt(i)` で選択と確定を同時に行い、範囲外の i は無視する／閉じている間の `Move`・`Confirm` は何もしない（FR-S09〜S11 → S7, S8 → UT SettingsMenuTests）
- [X] T016 [P] [US2] `Assets/Tests/EditMode/GameSessionSakibareTests.cs` に入力の振り分けの失敗テストを追加する：`ToggleSettings` で開閉する／開いている間、上下はメニューの選択だけを動かし `Cursor.Index` は変わらない、Flip は発生率の確定でカードはめくれない、左右は何もしない、`HandleClick` は無視される／開いている間も `Restart` は効き、メニューは開いたまま発生率は保たれる／`Restart` で発生率は変わらない／先バレの保留中に発生率を変えても進行中の演出はそのまま終わり、次の2枚目から新しい発生率で抽選される（FR-S06, FR-S10〜S12, 001 FR-021 → S5, S8〜S10 → UT GameSessionTests）

### Implementation

- [X] T017 [US2] `Assets/Scripts/Core/SettingsMenu.cs` を実装し（`IsOpen`、`Selection` 0〜4、`RatePercent` は `SakibareRates.Options` のどれか。data-model.md の規則どおり）、T015 を Green にする
- [X] T018 [US2] `Assets/Scripts/Core/GameSession.cs` に `Settings`（`SettingsMenu`）を持たせ、`HandleInput` で開閉状態に応じて振り分け、抽選に `Settings.RatePercent` を使うように変更して T016 を Green にする。T009 の `SakibareRate` は `Settings` に一本化する
- [X] T019 [P] [US2] `Assets/Scripts/Unity/SettingsPanelView.cs` を作成する：画面右端に常に見える縦書きの「設定」つまみ、右から滑り出る設定画面（深緑の板に金の細線、見出し「先バレ発生率」、選択肢 `OFF`・`10%`・`25%`・`50%`・`100%`、確定中の値に金の印、選択中の行を強調、操作説明「↑↓ 選ぶ　Space 決定　Tab 閉じる」）。ワールド座標の当たり判定 `HitTab(Vector2)` と `OptionAt(Vector2)`（なければ -1）を持ち、シーン構築用の `Create()` を持つ（FR-S09, FR-S10, FR-S13 → S7, S8）
- [X] T020 [US2] `Assets/Scripts/Unity/MemoryGame.cs` を更新する：`<Keyboard>/tab` を `ToggleSettings` に割り当てる／クリックはつまみ → 開閉、設定画面が開いていれば選択肢 → `SelectAt`、それ以外（盤面）は閉じているときだけ従来どおり／`Awake` で `PlayerPrefs` のキー `MemoryMatch.SakibareRate` を読み `SakibareRates.Normalize` してから `GameSession` に渡し、発生率が変わったら保存する／公開フィールド `sakibareRate`、`settingsOpen`、`settingsSelection` を毎フレーム更新する／操作説明の文言に「Tab　設定」を加える（FR-S09〜S12, FR-S14 → S7〜S10）
- [X] T021 [US2] `Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs` に `SettingsPanelView` を追加して `MemoryGame` に配線し、シーンを作り直す（T013 と同じ手順）
- [X] T022 [US2] S7〜S10 を Play 検証する（Tab・矢印・Space・クリックでの操作、設定画面の撮影、`settingsOpen`・`settingsSelection`・`sakibareRate`・`cursorIndex` の照合、R と再起動後の値）。`verification.md` に記録する

**Checkpoint**: US1＋US2 が動く。全テスト Green。

## Phase 5: Polish & 検証

- [X] T023 全 EditMode テストを実行し、テスト名・件数・合否を `verification.md` に記録する。Refactor 後に再実行する。unity-cli 以外の経路で得た結果はその旨を明記し、unity-cli で再実行するまで「未確認」の項目を区別する（Constitution II, V）
- [X] T024 発生率 0% で 001 の M1〜M11 を回帰確認し（SC-005）、001 の `verification.md` と同じ結果であることを記録する。あわせて 001 の spec.md の Change log に「v7：002 で FR-008・FR-024・FR-032 を改訂（先バレ）」を追記する
- [X] T025 [P] `README.md` の遊び方に、先バレ（プチュン／ポキュン）、設定画面（Tab・右端のつまみ、発生率の選択肢）、効果音の割り当て方（`Game` の `MemoryGame` にある `Puchun Sound`／`Pokyun Sound` に AudioClip を入れる）を追記する
- [X] T026 [P] SC-006（設定画面を開いて発生率を変えて閉じるまで5秒以内・3操作以内）を確認して `verification.md` に記録する

## Dependencies

```text
Setup(T001) → Foundational(T002–T003) → US1(T004–T014) → US2(T015–T022) → Polish(T023–T026)
```

- US1 は Foundational の `SakibareRates` と `SakibareKind` に依存する。
- US2 の Core（T015・T017）は US1 と独立に書ける。T016・T018 は T009（`GameSession` の先バレ）の後に行う（同じファイルを変更するため）。
- T013・T021 はシーンを作り直すため、その前の Unity 層のタスクが終わっていること。
- Polish は US1・US2 の完了後。

## Parallel Execution Examples

- **US1**：T004（SakibareTests）・T005（MemoryRulesTests）・T006（GameSessionTests）は別ファイルなので同時に書ける。実装では T010（CardArt／CardView）と T011（SakibareView）を、T007〜T009 と並行して進められる。
- **US2**：T015（SettingsMenuTests）と T019（SettingsPanelView）は同時に進められる。T016 は T009 の完了後。
- **Polish**：T025（README）と T026（SC-006）は同時に進められる。

## Implementation Strategy

1. **MVP = Setup＋Foundational＋US1**：先バレの抽選と演出だけを先に完成させる。発生率は既定の 25%（Inspector／コード上の初期値）で遊べる。
2. **US2** で設定画面と保存を加える。
3. **Polish** で全テスト・回帰（発生率 0% で 001 と一致）・README を仕上げる。
4. 各 Checkpoint で全テストを実行し、件数と合否を照合してから次へ進む。
