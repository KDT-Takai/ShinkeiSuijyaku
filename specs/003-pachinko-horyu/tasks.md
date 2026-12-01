# Tasks: パチンコ風の保留・保留変化とカスタム設定

**Input**: `specs/003-pachinko-horyu/` の spec.md、plan.md、research.md、data-model.md、contracts/horyu-state.md、quickstart.md

**Tests**: TDD が必須（Constitution II）。テストを先に書いて Red を確認してから実装する。実行経路（unity-cli／作業用コピーのバッチモード）を記録する（002 と同じ扱い）。

**対応の鎖**: 各タスクの末尾に `FR → H（受け入れシナリオ）→ UT（テストクラス）` を記載する。

**シーン**: 表示部品を追加したら Build Scene で作り直す。ユーザーが Editor を開いている間は作業用コピーで生成して戻す。

## Phase 1: Setup

- [X] T001 `specs/003-pachinko-horyu/verification.md` を作成する（環境、代替手順、テスト結果表、シナリオ表 H1〜H13、問題と対処の表。002 の verification.md と同じ形式）

## Phase 2: Foundational（カスタムと演出プロファイル。US1・US2 の両方が使う）

- [X] T002 [P] `Assets/Tests/EditMode/EffectProfileTests.cs` に失敗テストを書く：`CustomModes.All` は `Off, Normal, SakibareMode, SakiyomiChance, Merihari` の順／既定は `Normal`／各カスタムのプロファイルが data-model.md の表どおり（Off 0/0/0、Normal 25/40/8 標準、SakibareMode 50/40/8 標準、SakiyomiChance 25/30/3 標準、Merihari 10/30/5 メリハリ）／色の表は 標準・当たり `50,200,300,300,150`、標準・外れ `450,350,150,48,2`、メリハリ・当たり `50,100,250,400,200`、メリハリ・外れ `600,300,80,20,0` で、どれも合計 1000／各表で「当たり ÷ 外れ」の比が色の順に増える／期待度表示の値は 白 5・紫 20・赤 50・金 80・激アツ 98／`CustomModes.Normalize` は範囲外の番号を `Normal` にする（FR-H04, FR-H05, FR-H15 → H4, H8 → UT EffectProfileTests）
- [X] T003 `Assets/Scripts/Core/Enums.cs` に `HoryuColor { White, Purple, Red, Gold, Gekiatsu }` と `CustomMode { Off, Normal, SakibareMode, SakiyomiChance, Merihari }` を追加し、`Assets/Scripts/Core/EffectProfile.cs` に `EffectProfile`（`SakibareRate`、`HoryuHitRate`、`HoryuMissRate`、`HitColors`、`MissColors`）と `CustomModes`（`All`、`Default`、`Normalize`、`Profile(mode)`、`Expectation(color)`）を実装して T002 を Green にする

## Phase 3: User Story 1 - 2枚目を選ぶと保留が出て、色が変わる (P1) 🎯 MVP

**Goal**: 保留の抽選と、白から最終色まで1段ずつ上がる演出。先バレの後に続き、終わってから表になる。

**Independent Test**: ノーマルで全員 CPU の対戦を回し、保留が出た2枚目が裏のまま `horyuColor` が White から上がり、終了後に表になって判定される。割合は EditMode で確認する。

### Tests

- [X] T004 [P] [US1] `Assets/Tests/EditMode/HoryuTests.cs` に失敗テストを書く：率が 0 なら常に「なし」で乱数を消費しない／固定シードで 5000 回抽選し、Normal・SakiyomiChance・Merihari の当たり時・外れ時の発生割合がそれぞれ表の値の ±5 ポイント以内、発生したときの各最終色の割合が表（千分率）の ±5 ポイント以内／Merihari の外れでは激アツが一度も出ない／当たりの基準率 10%・30%・60% それぞれで大量に抽選し、色ごとの当たり割合が 白 < 紫 < 赤 < 金 < 激アツ／同じシードなら同じ結果の列／演出時間は 白 0.8、紫 0.95、赤 1.4、金 1.85、激アツ 2.3 秒／`ColorAt(final, t)` は t=0 で白、0.45 ごとに1段上がり最終色で止まる（FR-H02〜H05, FR-H09 → H2, H4, SC-003, SC-004, SC-007 → UT HoryuTests）
- [X] T005 [P] [US1] `Assets/Tests/EditMode/GameSessionHoryuTests.cs` に失敗テストを書く（`TestLayouts.Adjacent()`、テスト用プロファイル、`ForceNextHoryu`／`ForceNextSakibare` を使う）：プロファイル省略時は OFF で保留が出ない／1枚目では抽選しない／保留が出ると2枚目は `FaceDown`・`VisibleCard` -1・`Phase` は `AwaitingSecond`、`IsHoryuActive`／`HoryuColor` は経過時間で White → 最終色へ上がる／最終色が出るまで `LastHoryuColor` は更新されない／演出時間の後に表になって判定される（当たりなら +100、外れならミス）／先バレと保留が重なると、先バレの時間の間は `IsSakibareActive`、その後 `IsHoryuActive`、合計時間の後に表になる／演出中は矢印・Flip・クリックで何も変わらず、CPU も次をめくらない／R で演出が消え、後から表にならない／`HoryuCount` は R で消えない／OFF で全員 CPU の1ゲームを回して `SakibareCount`・`HoryuCount` が0／保留の抽選が配置（R 後）と先バレの結果を変えない（FR-H01〜H03, FR-H06〜H09 → H1〜H3, H5〜H7, SC-002, SC-005, SC-006 → UT GameSessionHoryuTests）
- [X] T006 [US1] 既存の `Assets/Tests/EditMode/GameSessionSakibareTests.cs` と `Assets/Tests/EditMode/SakibareTests.cs` を、％の API からプロファイルの API に書き換える（`sakibareRate: 100` → 先バレ 100%・保留 0% のテスト用プロファイル、など）。％の選択肢（`SakibareRates.Options`・`Default`・`Normalize`）のテストは削除し、外れ率 ÷5 と抽選のテストは残す。書き換え後に Red を確認する（002 Change log MODIFIED）

### Implementation

- [X] T007 [US1] `Assets/Scripts/Core/Horyu.cs` に `Horyu.Draw(bool wouldMatch, EffectProfile profile, DeterministicRandom rng)`（なしは null。率 0 なら乱数を消費しない。`rng.Next(100)` で発生、`rng.Next(1000)` の累積で最終色）、`Duration(HoryuColor)`、`ColorAt(HoryuColor final, float t)` と定数（段の間隔 0.45、最終色の表示 0.5、白の表示 0.8）を実装し、T004 を Green にする
- [X] T008 [US1] `Assets/Scripts/Core/Sakibare.cs` から `SakibareRates` の％選択肢（`Options`・`Default`・`Normalize`・`IndexOf`）を削除し、`MissRate` と `Draw` を残す
- [X] T009 [US1] `Assets/Scripts/Core/GameSession.cs` をプロファイルで動くように変更する：コンストラクタの第4引数を `EffectProfile profile = null`（null は Off）にし、`Profile` プロパティ、`SakibareRate => Profile.SakibareRate` を持つ／保留専用の乱数（`seed ^ 0x40C1D7A3`、research R3）／2枚目で先バレ → 保留の順に抽選し、どちらかあれば `PendingReveal`（先バレの段 → 保留の段）にする／`IsSakibareActive`（先バレの段）、`IsHoryuActive`・`HoryuColor`（保留の段）、`PendingIndex`、`PendingElapsed`、`HoryuElapsed`／保留の段の開始で `HoryuCount++`、終了で `LastHoryuColor`・`LastHoryuCard`・`LastHoryuPlayer` を更新／`ForceNextHoryu(HoryuColor?)`（internal、テスト専用）／R で破棄。T005・T006 を Green にする（data-model.md の状態遷移どおり）
- [X] T010 [P] [US1] `Assets/Scripts/Unity/CardArt.cs` に保留のチップ（生成りの縁と金の細線の円、中央は白で生成して色で染める）と柔らかい光のスプライトを追加し、`Assets/Scripts/Unity/HoryuView.cs` を作成する：`Show(HoryuColor current, float sinceRise, bool showExpectation)`（色が上がった直後 0.15 秒は 1.35 倍に膨らんで光る、金は光を強める、激アツは赤と金の間を脈打つ）、`Hide()`、期待度の数字（`CustomModes.Expectation`）、シーン構築用の `Create()`。見た目は卓の雰囲気に合わせたオリジナルとする（FR-H11〜H13 → H1, H2, H11）
- [X] T011 [US1] `Assets/Scripts/Unity/MemoryGame.cs` を更新する：保留の段の間は `HoryuView` を表示し「残り N 組」を隠す／色が上がった瞬間を検出して膨らみと `horyuRiseSound` を、保留の出現で `horyuAppearSound` を鳴らす（空なら無音）／`lastEffect` に `Horyu <位置> P<n>`・`HoryuEnd <最終色> <位置> P<n>` を記録／公開フィールド `horyuActive`・`horyuColor`・`lastHoryu`・`horyuCount` を contracts/horyu-state.md のとおり更新（最終色を前もって公開しない）／`GameSession` の作成をプロファイル（この時点ではノーマル固定）に変える（FR-H11, FR-H14, FR-H19 → H1〜H3）
- [X] T012 [US1] `Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs` に `HoryuView` を追加して `MemoryGame` に配線し、シーンを作り直す（作業用コピーで生成して戻す。`playerKinds` が既定のままであることを確認）
- [X] T013 [US1] H1〜H3・H5〜H7 を Play 検証する（全員 CPU・ノーマル／先バレモード相当のビルド、保留の各色の撮影、状態ログ）。`evidence/` に保存し `verification.md` に記録する

**Checkpoint**: 保留が出て色が変わる（カスタムはノーマル固定）。全テスト Green。

## Phase 4: User Story 2 - カスタムで演出の傾向を選ぶ (P2)

**Goal**: 設定画面で OFF・ノーマル・先バレモード・先読みチャンス・メリハリを選び、保存する。

**Independent Test**: Tab → ↓ → Space → Tab で `customMode` が変わり、`cursorIndex` は変わらない。R・再起動後も残る。

- [X] T014 [P] [US2] `Assets/Tests/EditMode/SettingsMenuTests.cs` を6行のメニューに書き換える（失敗テスト）：初期は閉じていて `Mode` はコンストラクタの値（範囲外は Normal）、`ShowExpectation` はコンストラクタの値／開くと `Selection` は現在のカスタムの行／上下は 0〜5 で端で止まる／0〜4 で Space（`Confirm`）すると `Mode` が確定、移動だけでは変わらない／5 で Confirm すると `ShowExpectation` が反転／`SelectAt(i)` は選択と確定を同時に行い範囲外は無視／閉じている間は何もしない（FR-H15, FR-H16, FR-H18 → H8, H11, H12 → UT SettingsMenuTests）
- [X] T015 [P] [US2] `Assets/Tests/EditMode/GameSessionHoryuTests.cs` にカスタム切り替えの失敗テストを追加する：設定でカスタムを確定すると `Profile` がそのカスタムのプロファイルになる／OFF を確定すると以後の2枚目で何も出ない／R で `Mode`・`ShowExpectation` が変わらない／演出中に変えても進行中の演出は最後まで続き、次の2枚目から新しいプロファイル（FR-H08, FR-H15, FR-H17 → H8, H9 → UT GameSessionHoryuTests）
- [X] T016 [US2] `Assets/Scripts/Core/SettingsMenu.cs` を data-model.md のとおり書き換え（`Mode`、`ShowExpectation`、`Selection` 0〜5）、`Assets/Scripts/Core/GameSession.cs` で確定時に `Profile = CustomModes.Profile(Settings.Mode)` とする（コンストラクタで明示したプロファイルは、設定で確定するまで使う）。T014・T015 を Green にする
- [X] T017 [US2] `Assets/Scripts/Unity/SettingsPanelView.cs` を変更する：見出し「カスタム」、行 `OFF`・`ノーマル`・`先バレモード`・`先読みチャンス`・`メリハリ`、区切りの金の細線、`期待度表示　OFF／ON` の行、確定中の印・選択中の強調、パネルの高さを6行に合わせる、`OptionAt` は 0〜5 を返す（FR-H15, FR-H16, FR-H18 → H8, H11）
- [X] T018 [US2] `Assets/Scripts/Unity/MemoryGame.cs` を更新する：`PlayerPrefs` の `MemoryMatch.Custom`（範囲外は Normal）と `MemoryMatch.ShowExpectation` を読み込んで `GameSession`／`SettingsMenu` に渡し、変わったら保存する（002 のキーは読まない）／公開フィールド `customMode`・`showExpectation`・`settingsSelection`（0〜5）・`sakibareRate`（プロファイルの値）を更新する（FR-H17, FR-H19 → H9, H13）
- [X] T019 [US2] シーンを作り直し、H8〜H10・H13 を Play 検証する（キーとクリックで切り替え、設定画面の撮影、R と再起動での保持）。検証で作った `PlayerPrefs` の値は前後に削除する。`verification.md` に記録する

## Phase 5: User Story 3 - 保留の期待度を数字で見る (P3)

- [X] T020 [US3] `Assets/Scripts/Unity/HoryuView.cs` と `MemoryGame.cs` で、`ShowExpectation` が ON のとき保留の右に現在の色の期待度（例 `80%`）を出し、色に合わせて変える。OFF では出さない（FR-H16 → H11, H12）
- [ ] T021 [US3] 期待度表示 ON で保留を撮影し、H11〜H13 を `verification.md` に記録する

## Phase 6: Polish & 検証

- [X] T022 全 EditMode テストを実行し、件数と合否を `verification.md` に記録する（Refactor 後に再実行）。unity-cli 以外の経路の結果は参考として明記する
- [X] T023 カスタム OFF で 001 の流れが変わらないことを確認する（001 の既存テストが変更なしで Green、全員 CPU の1ゲームで先バレ・保留0回）（SC-002, SC-006）
- [X] T024 [P] `README.md` の先バレの節を、保留（色と期待度）、カスタム（5種類の傾向）、期待度表示、効果音の割り当て（`Horyu Appear Sound`・`Horyu Rise Sound`）に合わせて書き換える
- [X] T025 [P] `specs/002-pachinko-sakibare/contracts/sakibare-state.md` に、`sakibareRate` と `settingsSelection` の意味が 003 で変わったことを注記する

## Dependencies

```text
Setup(T001) → Foundational(T002–T003) → US1(T004–T013) → US2(T014–T019) → US3(T020–T021) → Polish(T022–T025)
```

- T006 は T009 と同じ API 変更に依存するため、T009 の前に書き換えて Red を確認する。
- T015・T016 は T009（`GameSession` の変更）の後。
- **analyze の指摘（ordering）**：T009 で `SakibareRate` をプロファイル由来にすると、002 の％のままの `SettingsMenu` と食い違い、002 の設定テストが T016 まで壊れる。このため Core の `SettingsMenu` の書き換え（T014・T016 の Core 部分）は T009 と同じ区切りで行い、Red → Green をまとめて確認する。Unity 層（T017・T018）は US2 の順のまま。
- T012・T019 はシーンを作り直すため、その前の Unity 層のタスクが終わっていること。

## Parallel Execution Examples

- **US1**：T004（HoryuTests）と T005（GameSessionHoryuTests）は同時に書ける。T010（CardArt／HoryuView）は T007〜T009 と並行して進められる。
- **US2**：T014（SettingsMenuTests）と T015 は同時に書ける。
- **Polish**：T024 と T025 は同時に進められる。

## Implementation Strategy

1. **MVP = Setup＋Foundational＋US1**：ノーマル固定で保留と保留変化が動く。
2. **US2** でカスタムの選択と保存を加え、002 の％選択を置き換える。
3. **US3** で期待度の数字表示を加える。
4. 各 Checkpoint で全テストを実行し、件数と合否を照合する。
