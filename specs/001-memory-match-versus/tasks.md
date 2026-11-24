# Tasks: 神経衰弱 対戦ゲーム（人間・CPU 2〜4人）

**Input**: `specs/001-memory-match-versus/` の spec.md、plan.md、data-model.md、contracts/game-state.md、research.md

**Tests**: TDD が必須（Constitution II）。各テストタスクは、実装の前に書いて Red を確認する。

**対応の鎖**: 各タスクの末尾に `FR → M（受け入れシナリオ）→ UT（テストクラス）` を記載する。

## Phase 1: Setup

- [x] T001 `.gitignore`（Unity 標準：Library/ Temp/ Logs/ UserSettings/ obj/ *.csproj *.sln）をリポジトリ直下に作成する
- [x] T002 `Packages/manifest.json` に `com.unity.test-framework` 1.6.0 と `com.unity.inputsystem` 1.14.2 を追加し、`ProjectSettings/ProjectSettings.asset` の `activeInputHandler` を 2（Both）にする（research R1, R6）
- [x] T003 [P] アセンブリ定義を作成する：`Assets/Scripts/Core/MemoryMatch.Core.asmdef`（noEngineReferences: true）、`Assets/Scripts/Unity/MemoryMatch.Unity.asmdef`（Core と Unity.InputSystem を参照）、`Assets/Scripts/Editor/MemoryMatch.Editor.asmdef`（Editor のみ）、`Assets/Tests/EditMode/MemoryMatch.Core.Tests.asmdef`（Editor のみ、Core と nunit、UNITY_INCLUDE_TESTS）
- [x] T004 unity-cli を接続し（`system ping` で versionCheck を確認）、Bridge をインストールする。コンパイルエラー0を確認する（2026-11-24 完了：unity-cli 0.19.1、versionCheck match）

## Phase 2: Foundational

- [x] T005 [P] `Assets/Tests/EditMode/BoardTests.cs` に失敗テストを書く：同じシードなら同じ数列になる（DeterministicRandom）／シャッフル結果は16枚で、絵柄0〜7がちょうど2回ずつ現れる／同じシードなら同じ配置になる（FR-001, FR-002, FR-003 → M1, M11 → UT BoardTests）
- [x] T006 `Assets/Scripts/Core/Enums.cs`、`DeterministicRandom.cs`（xorshift32。シード0は既定の非0値にする）、`Board.cs`（Fisher–Yates。Columns=4, Rows=4, CardCount=16, PairCount=8）を実装し、T005 を Green にする

## Phase 3: User Story 1 - ペアをそろえてカードを獲得する (P1) 🎯 MVP

**Goal**: 1枚目→2枚目→判定→獲得／裏戻しの流れが成立する
**Independent Test**: MemoryGame と Cursor の EditMode テスト、Play での M1〜M4

- [x] T007 [P] [US1] `Assets/Tests/EditMode/MemoryGameTests.cs` に失敗テストを書く：初期状態（全 FaceDown、Scores 全0、CurrentPlayer 0、AwaitingFirst）／1枚目で FaceUp→AwaitingSecond／同じ絵柄なら Taken・Scores+1・同じプレイヤーで AwaitingFirst／違う絵柄なら ShowingMismatch で、その間の TryFlip は Rejected／ResolveMismatch で両方 FaceDown・次のプレイヤー／VisibleSymbol は FaceDown のとき -1 を返す／人数が2〜4以外なら ArgumentException／外れを20回続けても GameOver にならない（FR-006, FR-008〜FR-012, FR-016, FR-022 → M1〜M4 → UT MemoryGameTests）
- [x] T008 [P] [US1] `Assets/Tests/EditMode/CursorTests.cs` に失敗テストを書く：初期値は0／右・下に移動できる／端では動かない（FR-005 → M2 → UT CursorTests）
- [x] T009 [US1] `Assets/Scripts/Core/MemoryGame.cs` を data-model.md のとおり実装し（TryFlip、ResolveMismatch、VisibleSymbol、Reset、CardRevealed）、T007 を Green にする
- [x] T010 [US1] `Assets/Scripts/Core/Cursor.cs` を実装し、T008 を Green にする
- [x] T011 [P] [US1] `Assets/Tests/EditMode/GameSessionTests.cs` に人間の入力に関する失敗テストを書く：Flip でカーソル位置のカードがめくれる／確認待ち中は Flip・矢印が無効／Tick の合計が 1.0 秒以上になったら ResolveMismatch される（1.0 秒未満では解除されない）（FR-006, FR-010, FR-014 → M2, M4 → UT GameSessionTests）
- [x] T012 [US1] `Assets/Scripts/Core/GameSession.cs` を実装し（HandleInput、Tick の確認待ち部分、MismatchDelay=1.0f）、T011 を Green にする
- [x] T013 [US1] `Assets/Scripts/Unity/SymbolPalette.cs`（8色＋英字 A〜H）、`CardView.cs`（SpriteRenderer＋TextMesh。裏・表・取得済みの見た目）、`GameController.cs`（Input System のキーをコマンドに変換、Tick(Time.deltaTime)、contracts/game-state.md の公開フィールドを毎フレーム更新、HUD 表示）を実装する（FR-004, FR-021, FR-022）
- [x] T014 [US1] `Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs`（メニュー `MemoryMatch/Build Scene`）を実装し、unity-cli で実行して `Assets/Scenes/MemoryMatch.unity` を作る。Hierarchy を再取得して Game、Card_00〜Card_15、Cursor、Hud があることを確認し、Build Settings にシーンを登録する（unity-cli の execute_menu_item で構築し、get_hierarchy で確認済み）

## Phase 4: User Story 2 - 2〜4人で対戦する（CPU 戦を含む） (P1)

**Goal**: 手番の巡回、CPU の自動プレイ、勝敗判定
**Independent Test**: CpuStrategy と GameSession の EditMode テスト、Play での M5〜M8

- [x] T015 [P] [US2] `Assets/Tests/EditMode/MemoryGameTests.cs` に失敗テストを追加する：3人のとき手番が 0→1→2→0 と巡回する／最後のペアで GameOver になり、Winners は最多のプレイヤー／同数なら Winners が複数になる／GameOver 後の TryFlip は Rejected（FR-011, FR-013, FR-018, FR-019 → M5, M8 → UT MemoryGameTests）
- [x] T016 [P] [US2] `Assets/Tests/EditMode/CpuStrategyTests.cs` に失敗テストを書く：記憶上の既知ペアを優先する／1枚目の相方を記憶していればそれを選ぶ／それ以外は未見のカードを選ぶ（記憶済み・Taken・FaceUp のカードは選ばない）／記憶は FaceDown の絵柄を読まない（CardRevealed で観察したものだけを使う）（FR-016, FR-017 → M7 → UT CpuStrategyTests）
- [x] T017 [US2] `Assets/Scripts/Core/MemoryGame.cs` を修正して T015 を Green にする（必要な場合のみ）
- [x] T018 [US2] `Assets/Scripts/Core/CpuMemory.cs` と `CpuStrategy.cs` を実装し、T016 を Green にする
- [x] T019 [P] [US2] `Assets/Tests/EditMode/GameSessionTests.cs` に失敗テストを追加する：CPU の手番では 0.6 秒ごとに1枚めくる／CPU の手番中、人間の Flip・矢印は無効／全員 CPU なら Tick だけで GameOver まで進む／GameOver 後は矢印・Flip が無効（FR-014, FR-015, FR-019 → M6, M8, SC-003 → UT GameSessionTests）
- [x] T020 [US2] `Assets/Scripts/Core/GameSession.cs` に CPU 進行を実装し（CpuStepInterval=0.6f。CardRevealed で記憶し、Taken になったら Forget）、T019 を Green にする
- [x] T021 [US2] `Assets/Scripts/Unity/GameController.cs` の HUD に、手番プレイヤー（人間／CPU）、各プレイヤーの獲得ペア数、勝敗（引き分けを含む）を表示する。人数が範囲外のときは configError を表示する（FR-021, Edge Case）

## Phase 5: User Story 3 - 不正な操作を防ぎ、いつでもやり直せる (P2)

**Goal**: 二重防止、R での再開、シード再現
**Independent Test**: EditMode テスト、Play での M9〜M11

- [x] T022 [P] [US3] `Assets/Tests/EditMode/MemoryGameTests.cs` に失敗テストを追加する：同じカードを2枚目に選ぶと Rejected／Taken のカードは Rejected／範囲外の位置は Rejected（FR-007 → M9 → UT MemoryGameTests）
- [x] T023 [P] [US3] `Assets/Tests/EditMode/GameSessionTests.cs` に失敗テストを追加する：Restart は確認待ち中・CPU 手番中・GameOver 後でも初期状態に戻し（全 FaceDown、Scores 0、プレイヤー1、カーソル0、記憶なし）、配置は乱数列の次の配置になる／同じシード・同じ Restart 回数なら配置が一致する（FR-003, FR-020 → M10, M11 → UT GameSessionTests）
- [x] T024 [US3] `Assets/Scripts/Core/MemoryGame.cs` と `GameSession.cs` を修正して T022・T023 を Green にする（必要な場合のみ）

## Phase 6: Polish & 検証

- [x] T025 全 EditMode テストを unity-cli で実行し、テスト名・件数・合否を記録する。Refactor 後に再実行する。unity-cli 以外の経路（batchmode）で得た結果は参考扱いとし、unity-cli で再実行するまで「未確認」と記録する（Constitution II, V）
- [x] T026 Play モードで M1〜M11 を AI プレイ（固定シード、キー入力、状態取得、スクリーンショット）で実証し、`specs/001-memory-match-versus/verification.md` に操作・期待・実際・根拠・判定を記録する
- [ ] T027 Stop・入力解除・シーン保存を行い、`README.md` に遊び方と開発手順を書いて、コミットして push する

## Phase 7: SPEC v2（資料準拠：12枚・6ペア、+100／-10、ミス合計5回、クリア）

**背景**: ユーザーの指示「パワポどおり12枚（6ペア）、パワポの内容を遵守」により、Interview → spec.md v2 に改訂した（spec.md の Change log を参照）。T025〜T027 は v2 の実装後に実施する。

- [x] T028 Core のルールクラスを `MemoryGame` → `MemoryRules`、テストを `MemoryGameTests` → `MemoryRulesTests` に改名する（振る舞いは変えない。全テストが Green のままであることを確認する）
- [x] T029 [P] `Assets/Tests/EditMode/BoardTests.cs` を v2 に改める（失敗テスト）：4×3・12枚・6ペア、絵柄0〜5が各2回（FR-001 → M1）
- [x] T030 [P] `Assets/Tests/EditMode/MemoryRulesTests.cs` を v2 に改める（失敗テスト）：成立でスコア+100・成立数+1・続行／ミスでミス+1・スコア-10・下限0／プレイヤーごとに集計／ミス合計5回で GameOver（2枚は表のまま、以後 Rejected）／全ペアで Cleared／勝者はスコア最多・同点は引き分け（FR-009, FR-010, FR-012, FR-013, FR-018, FR-019 → M3, M5, M10）
- [x] T031 [P] `Assets/Tests/EditMode/CursorTests.cs`、`CpuStrategyTests.cs`、`GameSessionTests.cs` を 4×3 盤面・`CardState.Matched`・終了フェーズ2種に合わせて改め、Restart でスコア・ミスも0に戻ることを追加する（FR-005, FR-016, FR-017, FR-021 → M2, M6, M9）
- [x] T032 unity-cli で Red を確認したうえで、`Board.cs`、`Enums.cs`、`MemoryRules.cs`、`GameSession.cs`、`CpuStrategy.cs` を実装して Green にする
- [x] T033 Unity 層：`GameController` → `MemoryGame` に改名し、contracts/game-state.md v2 の公開フィールド（scoresText／pairsText／missesText／totalMisses／isCleared／isGameOver／winnersText）と HUD（CLEAR／GAME OVER、勝敗、各プレイヤーの成立・ミス・スコア）を実装する。`MemoryMatchSceneBuilder` を4×3・12枚に改める（FR-022, FR-023）
- [x] T034 unity-cli でシーンを再構築し、Hierarchy に Card_00〜Card_11 があることを確認する

## Phase 8: SPEC v3（トランプ52枚）

**背景**: ユーザーの指示「カードの枚数をトランプの数に」により、Interview Q10〜Q13 を経て spec.md を v3 に改訂した。

- [x] T035 [P] `Assets/Tests/EditMode/BoardTests.cs` を v3 に改める（失敗テスト）：13×4・52枚・26ペア、Shuffle は 0〜51 を1枚ずつ含む、`Card.Suit`／`Card.Rank`／`Card.Code`（FR-001, FR-004 → M1）
- [x] T036 [P] `MemoryRulesTests.cs` を v3 に改める（失敗テスト）：同じ数字ならスートが違っても成立／違う数字はミス／ミスは何回でも終了しない／26ペアでクリア／同点は引き分け／`VisibleCard` は裏なら -1（FR-008, FR-018, FR-019 → M3, M5, M10）
- [x] T037 [P] `CursorTests.cs`、`CpuStrategyTests.cs`、`GameSessionTests.cs`、`TestLayouts.cs` を 13×4・カード ID・GameOver なしに合わせて改める
- [x] T038 unity-cli（`namespace: MemoryMatch` で絞る）で Red を確認したうえで、`Card.cs`（新規）、`Board.cs`、`Enums.cs`、`MemoryRules.cs`、`CpuMemory.cs`、`CpuStrategy.cs` を実装して Green にする
- [x] T039 Unity 層：`CardView`（スートと数字、♥♦ は赤）、`MemoryGame`（visibleCardsText、GameOver 表示の削除）、`MemoryMatchSceneBuilder`（13×4・52枚、カメラ）を改める（FR-004, FR-022, FR-023）
- [x] T040 unity-cli でシーンを再構築し、Hierarchy に Card_00〜Card_51 があることを確認する。Game View で表示を確認する
- [x] T041 AI プレイで M1〜M11 を実証し、verification.md を v3 に更新する

## Phase 9: SPEC v4（エフェクトと UI）

**背景**: ユーザーの指示「エフェクトや UI などを見やすく」により、Interview Q14・Q15 を経て spec.md を v4 に改訂した（US4、A1〜A8、FR-024〜FR-033）。

- [x] T042 [P] `Assets/Tests/EditMode/BoardEventDetectorTests.cs` に失敗テストを書く：Flipped／Matched（+100、プレイヤー）／Missed（-10、スコア0なら0）／FlippedBack／TurnChanged／Cleared／Restarted（他のイベントを出さない）（FR-024〜FR-027, FR-029 → A1〜A4, A6）
- [x] T043 [P] `Assets/Tests/EditMode/RankingTests.cs` に失敗テストを書く：順位は降順、同点は同順位で次を飛ばす（FR-027 → A4）
- [x] T044 `Assets/Scripts/Core/BoardEvents.cs`、`Ranking.cs` を実装して Green にする（unity-cli で Red→Green）
- [x] T045 Unity 層の表示：`UiFont.cs`（OS フォント）、`Tween.cs`（補間の補助）、`CardView.cs`（裏面の模様・角の表示・めくりアニメ・成立の光・ミスの揺れ）、`EffectLayer.cs`（「+100」「-10」のポップアップ、紙吹雪）、`PlayerPanelView.cs`、`BannerView.cs`、`ResultPanelView.cs`、`CursorView.cs`（点滅）（FR-024〜FR-031）
- [x] T046 `MemoryGame.cs` で、イベントを各 View に渡し、`lastEffect`／`effectCount`／`bannerText`／`resultPanelVisible` を公開する。`MemoryMatchSceneBuilder` を新しい UI 構成に改める（FR-032, FR-033）
- [x] T047 unity-cli でシーンを再構築して Hierarchy を確認し、A1〜A8 をスクリーンショットと状態で実証する。M1〜M11 の回帰確認も行い、verification.md を v4 に更新する

## Phase 10: SPEC v5（カードテーブル風の UI と本物のカードらしい動き）

**背景**: ユーザーの指示「UI をもっとおしゃれに」「演出はもう少し AI 感をなくして」により、Interview Q16・Q17 を経て spec.md を v5 に改訂した（A1〜A8、FR-024〜FR-031 を置き換え）。

- [ ] T048 [P] `Assets/Tests/EditMode/ArtMathTests.cs` に失敗テストを書く：角丸長方形の覆い率（内側1、外側0、縁は約0.5、角の外は0）、得点の数え上げ（始点・終点・途中の値、整数で単調）（FR-028, FR-030）
- [ ] T049 `Assets/Scripts/Core/ArtMath.cs` を実装して Green にする（unity-cli）
- [ ] T050 Unity 層：`CardArt`（表・裏・影・枠・フェルトのテクスチャを実行時に生成）、`TextStyle`（役割ごとの OS フォント）、`CardView`（持ち上げてめくる、取り札の山へ滑らせる、空き枠）、`SeatView`（席・数え上げ・取り札の山）、`TurnLine`、`ResultCardView`、`CursorView`、`TableView` を作る。`BannerView`、`EffectLayer`、`PlayerPanelView`、`ResultPanelView` は削除する（FR-024〜FR-031）
- [ ] T051 `MemoryGame` の配線と公開状態（`turnLabel`、`pileText`、`cardsInMotion`）、`MemoryMatchSceneBuilder` を v5 に改める（FR-033）
- [ ] T052 unity-cli でシーンを再構築し、A1〜A8 を撮影と状態で実証する。M1〜M11 の回帰確認を行い、verification.md を v5 に更新する

## Dependencies

```
Setup(T001–T004) → Foundational(T005–T006) → US1(T007–T014) → US2(T015–T021) → US3(T022–T024) → Polish(T025–T027)
```

- US2 と US3 は US1 の MemoryGame・GameSession に依存する。US3 のテスト（T022, T023）は US2 と並行して書ける。
- 並行の例（US1）：T007・T008・T011 は別ファイルなので同時に書ける。
- 並行の例（US2）：T015・T016・T019 は同時に書ける。

## Implementation Strategy

1. MVP = Setup＋Foundational＋US1：人間1人でめくってペアを取れるようにする
2. US2 で対戦と CPU を加える（必須要件を満たす）
3. US3 で堅牢性と再現性を加える
4. 最後に AI プレイで全受け入れシナリオを実証する
