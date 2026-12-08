---
description: "ポーカー衰弱（006）のタスク一覧"
---

# Tasks: 新モード「ポーカー衰弱」

**Input**: specs/006-poker-suijaku/ の spec.md・plan.md・research.md・data-model.md・contracts/poker-state.md・quickstart.md

**Tests**: 憲章 II（Test-First）により必須。各ストーリーでテストを先に書き、失敗を確認してから実装する。テストの実行は Unity CLI のバッチモード（research R9）。

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup（共通の土台）

- [x] T001 `InputCommand.Call` を Assets/Scripts/Core/Enums.cs に追加し、`GameSession.HandleInput` で Call を Flip と同じに扱う（クラシックは Enter でもめくれる、research R6）— Assets/Scripts/Core/GameSession.cs
- [x] T002 共通の読み取りインターフェース `ITable`（Players、States、Scores、CurrentPlayer、IsFinished、Winners、VisibleCard、CardRevealed）を Assets/Scripts/Core/ITable.cs に作り、`MemoryRules` に実装させる（挙動は変えない、research R1）— Assets/Scripts/Core/MemoryRules.cs
- [x] T003 `CpuMemory.Attach` の引数を `ITable` に一般化する — Assets/Scripts/Core/CpuMemory.cs

## Phase 2: Foundational（全ストーリーの前提）

- [x] T004 [P] 役判定のテストを書く：各役（ペア100／スリーカード300／ツーペア250／フォーカード1200／ストレート500／フラッシュ600／フルハウス800／ストレートフラッシュ3000）、枚数違い（4枚でペア＋2枚は None、1枚・6枚は None）、A-2-3-4-5 と 10-J-Q-K-A は可、K-A-2-3-4 は不可、ストレートフラッシュは3000のみ、`CanMakeAnyHand`（同じ数字2枚以上／同じスート5枚以上／5連続のいずれか）— Assets/Tests/EditMode/PokerHandsTests.cs
- [x] T005 `PokerHand` 列挙、`PokerHands.Evaluate(IReadOnlyList<int> cards)`、`Points`、`DisplayName`（ペア／スリーカード／ツーペア／フォーカード／ストレート／フラッシュ／フルハウス／ストレートフラッシュ／役なし）、`CanMakeAnyHand` を実装する（research R2・R3）— Assets/Scripts/Core/PokerHands.cs

**Checkpoint**: 役判定のテストがすべて通る（SC-001）

## Phase 3: User Story 1 - ひとりでポーカー衰弱を遊ぶ (P1) 🎯 MVP

**Goal**: 人数1人でめくる・勝負・バースト・終了・自己ベストが遊べる

**Independent Test**: 固定配置で P1〜P9 を公開状態で確認する

- [x] T006 [US1] ルールのテストを書く：1枚では勝負できない、表・取得済みはめくれない、ペアで勝負→2枚 Matched・+100・同じ手番、もう1枚でスリーカード→+300、役なしで勝負→ShowingBust・バースト残り-1・ResolveBust で裏に戻る、5枚で役なし→自動バースト、5枚で役あり→自動成立、6枚目はめくれない、バースト残り0で Finished、残りで役が作れないと Finished、盤面が空で Finished、Reset で初期化 — Assets/Tests/EditMode/PokerRulesTests.cs
- [x] T007 [US1] `PokerRules` を実装する：フェーズ（`PokerPhase.Flipping / ShowingBust / Finished`）、`TryFlip`、`Call`、`ResolveBust`、`TurnCards`、`CurrentHand`、`Hands`（取った役の数）、`BurstsLeft`（1人のとき10、対戦では -1）、`Winners`、`Reset`、`ITable` 実装 — Assets/Scripts/Core/PokerRules.cs
- [x] T008 [US1] セッションのテストを書く：Space（Flip）でカーソル位置をめくる、Enter（Call）で勝負、クリックでめくる、バースト後 1.0 秒で裏に戻る、Restart で新しい配置と RestartCount+1 — Assets/Tests/EditMode/PokerSessionTests.cs
- [x] T009 [US1] `PokerSession` を実装する（Cursor、CpuMemory、Tick、HandleInput、HandleClick、Call、Restart、シード再現、research R5）— Assets/Scripts/Core/PokerSession.cs
- [x] T010 [US1] 自己ベストの判定 `PokerBest.Update(best, score)`（上回ったときだけ更新、同点は更新しない）とテスト — Assets/Scripts/Core/PokerHands.cs、Assets/Tests/EditMode/PokerHandsTests.cs
- [x] T011 [US1] 盤面のイベント：成立を2〜5枚で出せるようにし、バーストをミスと同じ見せ方にする（`BoardSnapshot.From(ITable, ...)`）。既存のテストが通ることを確認 — Assets/Scripts/Core/BoardEvents.cs、Assets/Tests/EditMode/BoardEventDetectorTests.cs
- [x] T012 [US1] `PokerBarView`（役名、「勝負」「もう1枚」ボタン、勝負の押せない表示、Hit 判定）を作る — Assets/Scripts/Unity/PokerBarView.cs
- [x] T013 [US1] `MemoryGame` にポーカー衰弱のセッションを組み込む：モードに応じた生成、Enter=勝負・Space=もう1枚・ボタンクリック、席のバースト残り表示、結果カード（得点・自己ベスト・役の数・更新表示）、`MemoryMatch.PokerBest` の保存、公開状態（contracts/poker-state.md）— Assets/Scripts/Unity/MemoryGame.cs、SeatView.cs、ResultCardView.cs
- [x] T014 [US1] シーンに PokerBarView を配置する — Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs

**Checkpoint**: ひとりモードが最後まで遊べる

## Phase 4: User Story 2 - ポーカー衰弱で対戦する (P2)

**Goal**: 2〜4人（人間／CPU）で対戦できる

**Independent Test**: 人間1・CPU1 でバーストによる手番移動、CPU の自動進行、勝者表示を確認

- [x] T015 [US2] 対戦のルールのテストを書く：バーストで次のプレイヤー、成立で同じプレイヤー、バースト回数無制限、終了時の勝者（同点は複数）— Assets/Tests/EditMode/PokerRulesTests.cs
- [x] T016 [US2] CPU のテストを書く：覚えた2枚の同じ数字→めくって勝負、覚えたカードで作れる最高点の役（例：フォーカードがあればそれ）、1枚目が覚えた2枚と同じ数字→スリーカードを作る、分からなければ覚えていないカードをめくる、役がないまま勝負しない、取られたカードは忘れる — Assets/Tests/EditMode/PokerCpuStrategyTests.cs
- [x] T017 [US2] `PokerCpuStrategy.Next`（めくる位置 or 勝負）を実装する（research R4）— Assets/Scripts/Core/PokerCpuStrategy.cs
- [x] T018 [US2] `PokerSession` で CPU の手番を 0.6 秒ごとに1手進める。全員 CPU が入力なしに終了まで進むテスト（複数シード、SC-003）と、速さの倍率で結果が変わらないテスト（SC-004）— Assets/Scripts/Core/PokerSession.cs、Assets/Tests/EditMode/PokerSessionTests.cs
- [x] T019 [US2] 対戦の結果カード（順位・得点・役の数）と手番表示を MemoryGame で確認・調整する — Assets/Scripts/Unity/MemoryGame.cs

## Phase 5: User Story 3 - タイトルからモードを選ぶ (P3)

**Goal**: タイトル3項目、人数1人の設定、キー・マウス両対応

**Independent Test**: AppFlow のテストと、Play でタイトルからの両モード起動

- [x] T020 [US3] テストを書く：タイトル3項目（クラシック／ポーカー衰弱／あそびかた）、選んだモードが `Mode` に入る、ポーカー衰弱の人数 1〜4・クラシック 2〜4、1人のとき設定の行は人数／開始／もどる、Enter（Call）はメニューで決定 — Assets/Tests/EditMode/AppFlowTests.cs、MatchSetupTests.cs
- [x] T021 [US3] `GameMode`、モードごとの `MatchSetup`、`AppInput.Call`、タイトル3項目を実装する — Assets/Scripts/Core/AppFlow.cs、MatchSetup.cs
- [x] T022 [US3] MenuView：タイトル3項目、1人のときの行、あそびかたにポーカー衰弱の役と点数を追加 — Assets/Scripts/Unity/MenuView.cs
- [x] T023 [US3] MemoryGame：モードごとの設定保存（`MemoryMatch.PokerSetup`）、Enter を Call として送る — Assets/Scripts/Unity/MemoryGame.cs

## Phase 6: Polish

- [x] T024 全 EditMode テストを実行して全件合格を確認（SC-001・SC-003・SC-004・SC-006）
- [x] T025 シーンを再生成し、エディタで開き直す
- [x] T026 README を更新し、verification.md に確認結果を記録する — README.md、specs/006-poker-suijaku/verification.md

## Dependencies & Execution Order

- Phase 1 → Phase 2 → US1 → US2 → US3 → Polish。
- US2 は US1 の `PokerRules`・`PokerSession` に依存する。US3 の Core（T020・T021）は US1 と独立しているが、Unity 層（T022・T023）は T013 の後。
- 実装上は T013 と T023 が同じファイルなので続けて行ってよい。

## Parallel Example

- Phase 2：T004（テスト）は T001〜T003 と並行可。
- US2：T015 と T016 は別ファイルなので並行可。
- US3：T020 は US1 と並行可。

## Implementation Strategy

1. MVP：Phase 1〜3（ひとりモード）で遊べる状態にする。
2. US2 で CPU 対戦、US3 でタイトルの入口と設定を仕上げる。
3. 各チェックポイントでテストを実行し、コミットする。
