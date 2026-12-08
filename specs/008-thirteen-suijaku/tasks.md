---
description: "13衰弱（008）の実装タスク"
---

# Tasks: 新モード「13衰弱」

**Input**: `specs/008-thirteen-suijaku/`（spec.md・plan.md・research.md・data-model.md・contracts/・quickstart.md）

**Tests**: Constitution II（Test-First）により、ロジックのタスクは先に失敗するテストを書く。

## Phase 1: Setup

- [x] T001 13衰弱用のテスト補助（固定配置：K・A/Q・7/6・9/5 の位置が分かる52枚の並び）を Assets/Tests/EditMode/TestLayouts.cs に追加する

## Phase 2: Foundational（全ストーリーの前提）

- [x] T002 [P] `Card.Value(id)`（A=1〜K=13）と `Card.SumsToThirteen(a, b)` のテストを Assets/Tests/EditMode/ThirteenRulesTests.cs に書き（Red）、Assets/Scripts/Core/Card.cs に実装する
- [x] T003 `PairRule { SameRank, SumThirteen }` と `TurnPhase.ShowingReturn` を Assets/Scripts/Core/Enums.cs に追加する（既存の switch が壊れないことを全テストで確認）
- [x] T004 終了判定を「取得済み 52 枚」に変える（R2）。既存のクラシックのテスト（MemoryRulesTests）が全部合格のままであることを確認する（Assets/Scripts/Core/MemoryRules.cs）
- [x] T005 [P] 1枚だけの取得（K）も `Matched` イベントになるテストを Assets/Tests/EditMode/BoardEventDetectorTests.cs に書き、Assets/Scripts/Core/BoardEvents.cs を「1枚以上」に直す

## Phase 3: User Story 1 - 13衰弱で対戦する（P1）🎯 MVP

**Goal**: 13衰弱のルールで 2〜4人（人間／CPU）が終了まで遊べる。

**Independent Test**: 固定配置で T2〜T8 の各結果（K 単独・合計13・合計13以外・同じ数字・2枚目 K・終了と勝者）を EditMode で確認し、全員 CPU が固定シードで終了まで進む。

### Tests

- [x] T006 [P] [US1] 取り判定のテストを Assets/Tests/EditMode/ThirteenRulesTests.cs に書く：1枚目 K で取得 +100・手番続行（FR-T07）、Q+A／7+6 で2枚取得 +100・続行（FR-T09）、9+5 と 7+7 でミス -10・ShowingMismatch → 解決で次の人（FR-T10）、2枚目 K で K だけ取得 +100・ShowingReturn → 解決で1枚目だけ裏・同じ人・減点なし（FR-T08）、得点は 0 未満にならない
- [x] T007 [P] [US1] 終了と勝者のテストを Assets/Tests/EditMode/ThirteenRulesTests.cs に書く：全52枚取得で Cleared、最高点が勝者・同点は複数（FR-T12）。`SameRank` のときは K が単独で取れない（クラシック不変）
- [x] T008 [P] [US1] CPU のテストを Assets/Tests/EditMode/ThirteenCpuTests.cs に書く：1枚目は覚えている K → 覚えている13の組の片方 → 覚えていないカード（FR-T14）、2枚目は1枚目と13になる覚えているカード → 覚えていないカード（FR-T15）、裏のカードを覗かない
- [x] T009 [P] [US1] 全員 CPU（2〜4人、強さ3種、複数シード）で `GameSession` が終了まで進むことと、速さを変えても結果が同じことのテストを Assets/Tests/EditMode/ThirteenCpuTests.cs に書く（SC-003・SC-004）

### Implementation

- [x] T010 [US1] `MemoryRules` に `PairRule`（コンストラクタ引数、既定 SameRank）を加え、K 単独取り・合計13の判定・2枚目 K の ShowingReturn と `ResolveReturn` を実装する（Assets/Scripts/Core/MemoryRules.cs）。T006・T007 を Green に
- [x] T011 [US1] `GameSession` に `PairRule` 引数を加えて `MemoryRules` へ渡し、ShowingReturn を MismatchDelay 後に `ResolveReturn` する（Assets/Scripts/Core/GameSession.cs）
- [x] T012 [US1] `CpuStrategy` に SumThirteen の選び方を実装する（Assets/Scripts/Core/CpuStrategy.cs）。T008・T009 を Green に
- [x] T013 [US1] `GameMode.Thirteen` と `AppFlow.ThirteenSetup`（2〜4人）を加え、`Setup` をモードで返す。テストを Assets/Tests/EditMode/AppFlowTests.cs に先に書く（Assets/Scripts/Core/AppFlow.cs）
- [x] T014 [US1] `MemoryGame` で Thirteen のとき `GameSession(..., PairRule.SumThirteen)` を開始し、設定を `MemoryMatch.ThirteenSetup` に保存・読み込みする。公開状態 `mode`・`phase` が contracts/thirteen-state.md どおりになることを確認する（Assets/Scripts/Unity/MemoryGame.cs）

**Checkpoint**: タイトル以外の経路（テストや仮の開始）で 13衰弱 の対戦が終了まで遊べる。

## Phase 4: User Story 2 - タイトルとルール画面（P2）

**Goal**: タイトルの4枚目のパネルから 13衰弱 を選べ、ルール画面で遊び方が分かる。

**Independent Test**: タイトルで4項目をキーとクリックで選べ、13衰弱の設定画面に進む。ルール画面のタブが3つで、13衰弱のタブに4つのカード例が出る。

### Tests

- [x] T015 [P] [US2] タイトル4項目（0 クラシック・1 ポーカー衰弱・2 13衰弱・3 ルール）、←→ の移動、13衰弱 決定で Setup・Mode=Thirteen、ルール（タイトルから）の ←→ で3モードを端で止まって移動、プレイ中は今のモードのルール、のテストを Assets/Tests/EditMode/AppFlowTests.cs に書く

### Implementation

- [x] T016 [US2] `AppFlow` のタイトル4項目とルールのタブ移動を実装する（Assets/Scripts/Core/AppFlow.cs）。T015 を Green に
- [x] T017 [P] [US2] タイトルを4枚のパネル（4.3×4.6、間隔 4.75、13衰弱は Q と A の絵・「足して13を取る」）にする（Assets/Scripts/Unity/TitleView.cs）
- [x] T018 [P] [US2] ルール画面のタブを3つにし、13衰弱の説明文と例（Q+A +100、7+6 +100、K +100、9+5 ミス -10）、値の数え方を出す（Assets/Scripts/Unity/RulesView.cs）
- [x] T019 [US2] 見出し「13衰弱」「ルール　13衰弱」とタブのクリック判定を配線する（Assets/Scripts/Unity/MenuView.cs、Assets/Scripts/Unity/MemoryGame.cs）

**Checkpoint**: タイトルから 13衰弱 を選んで遊べ、ルール画面で説明が見られる。

## Phase 5: Polish & Cross-Cutting

- [x] T020 シーンを `MemoryMatchSceneBuilder.Build` で作り直し、全 EditMode テストを実行して合格を確認する（件数と合否を照合）
- [x] T021 Play モードで quickstart.md の手順を確認し（タイトル4枚・設定・全員 CPU で終了・ルールのタブ）、結果を specs/008-thirteen-suijaku/verification.md に記録する
- [x] T022 [P] README.md にモード「13衰弱」とルールを追記する

## Dependencies

- Phase 1 → Phase 2 → US1（Phase 3）→ US2（Phase 4）→ Polish。
- T010 は T002〜T004 に依存。T011 は T010、T012 は T010、T014 は T011・T013 に依存。
- T016 は T013 に依存。T017・T018 は互いに独立。T019 は T016〜T018 に依存。

## Parallel Example

- US1：T006・T007・T008・T009（テストの記述）を並行で書ける。
- US2：T017（TitleView）と T018（RulesView）は別ファイルで並行できる。

## Implementation Strategy

- MVP は US1（13衰弱のルール・CPU・開始の配線）。テストで判定と CPU の終了を固めてから、US2 で入口と説明を整える。
- 各タスクの後に全テストを実行し、クラシック・ポーカーの既存テストが合格のままであることを確認する（SC-005）。

## 対応表（FR → シナリオ → テスト → タスク）

| FR | シナリオ | テスト／確認 | タスク |
|----|----------|--------------|--------|
| FR-T05・FR-T06 | T1 | ThirteenRulesTests（値） | T002 |
| FR-T07 | T2 | ThirteenRulesTests | T006・T010 |
| FR-T08 | T6 | ThirteenRulesTests | T006・T010・T011 |
| FR-T09 | T3 | ThirteenRulesTests | T006・T010 |
| FR-T10・FR-T11 | T4・T5 | ThirteenRulesTests | T006・T010・T011 |
| FR-T12 | T8 | ThirteenRulesTests | T004・T007・T010 |
| FR-T13〜FR-T15 | T7・T9 | ThirteenCpuTests | T008・T009・T012 |
| FR-T02〜FR-T04 | T12 | AppFlowTests | T013・T014 |
| FR-T01 | T10・T11 | AppFlowTests・Play 確認 | T015〜T017・T021 |
| FR-T16・FR-T17 | T13・T14 | AppFlowTests・Play 確認 | T015・T016・T018・T019・T021 |
| FR-T18・FR-T19 | T15 | Play 確認 | T017・T018・T021 |
| FR-T20 | — | 公開状態の確認 | T014・T021 |
