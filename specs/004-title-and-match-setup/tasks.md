# Tasks: タイトル画面・対戦設定・ゲーム中メニュー

**Tests**: TDD 必須。テスト → Red → 実装 → Green。実行経路を記録する。

## Phase 1: Setup

- [ ] T001 `specs/004-title-and-match-setup/verification.md` を作成する（002 と同じ形式、シナリオ T1〜T11）

## Phase 2: Foundational

- [ ] T002 [P] `Assets/Tests/EditMode/MatchSetupTests.cs` に失敗テストを書く：初期値（2人、H,C,C,C、普通、1倍）／人数は 2〜4 で端で止まる／`AllCpu` は使う席だけで判定／`EffectiveSpeed` は AllCpu のときだけ速さ、それ以外は 1／保存形式の往復と、壊れた文字列は初期値（FR-T04〜T06 → T2, T4 → UT MatchSetupTests）
- [ ] T003 `Assets/Scripts/Core/MatchSetup.cs` を実装して T002 を Green にする

## Phase 3: User Story 1 - タイトルから設定して始める（CPU 対 CPU を含む） (P1) 🎯 MVP

- [ ] T004 [P] [US1] `Assets/Tests/EditMode/AppFlowTests.cs` に失敗テストを書く：起動時 Title／Title の上下と決定（はじめる → Setup、設定 → OpenSettings、あそびかた → HowTo）／Setup の行が設定に応じて変わる（全員 CPU のときだけ速さの行）／左右で値が変わる／開始 → Playing と StartMatch／戻る・Esc → Title／HowTo から戻る／メニューの画面では R・盤面の入力が PassToGame にならない（FR-T01〜T07, FR-T12 → T1〜T6 → UT AppFlowTests）
- [ ] T005 [P] [US1] `Assets/Tests/EditMode/SpeedInvarianceTests.cs` に失敗テストを書く：同じシード・全員 CPU で、刻み 0.1 秒と 0.4 秒の対戦の勝者・得点・ミスが一致する（FR-T05 → SC-003）
- [ ] T006 [US1] `Assets/Scripts/Core/AppFlow.cs` を data-model.md のとおり実装し、`GameSession` に `UseSettings(SettingsMenu)` を追加して T004・T005 を Green にする
- [ ] T007 [US1] `Assets/Scripts/Unity/MenuView.cs`（全画面のフェルトの覆い、ゲーム名・副題・4つのマーク、行・選択中の強調・左右の値の矢印、行の当たり判定）を作る（FR-T01, FR-T13）
- [ ] T008 [US1] `Assets/Scripts/Unity/MemoryGame.cs` を AppFlow で動かす：キー（上下左右・Enter・Space・Esc・R・Tab）とクリックを AppFlow に通し、結果に応じて対戦を作り直す／`Time.timeScale` を EffectiveSpeed（一時停止で 0）／`MemoryMatch.MatchSetup` の保存／観戦中の表示／公開状態（contracts/app-state.md）／Inspector の `cpuLevel` を削除（FR-T02〜T08, FR-T14）
- [ ] T009 [US1] `Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs` に MenuView を追加し、シーンを作り直す（作業用コピーで生成して戻す）
- [ ] T010 [US1] T1〜T6 を Play 検証する（キー入力のみ、撮影、状態ログ）

## Phase 4: User Story 2 - 一時停止メニューと結果のあと (P2)

- [ ] T011 [P] [US2] `Assets/Tests/EditMode/AppFlowTests.cs` に失敗テストを追加：Playing で Esc → Paused、Paused の決定（つづける／やり直す＝Restart／タイトルへ＝QuitMatch）、Esc で戻る、Paused では盤面・R・Tab を渡さない、結果カード表示中の選択（もう一度＝Restart、タイトルへ＝QuitMatch、R＝Restart）（FR-T09〜T11 → T7〜T11）
- [ ] T012 [US2] AppFlow に一時停止と結果の選択を実装して T011 を Green にする
- [ ] T013 [US2] `Assets/Scripts/Unity/ResultCardView.cs` に「もう一度」「タイトルへ」の行（選択中の強調、当たり判定）を追加し、MemoryGame で一時停止メニュー（MenuView）を表示する
- [ ] T014 [US2] T7〜T11、SC-004 を Play 検証する

## Phase 5: Polish

- [ ] T015 全 EditMode テストの件数・合否を記録する
- [ ] T016 タイトル・設定・一時停止を 16:9・16:10・4:3 で撮影し、切れ・重なりがないことを確認する（SC-005）
- [ ] T017 [P] README の遊び方を、タイトル・対戦設定・観戦・Esc メニューに合わせて更新し、001 spec の Change log に v10（Assumptions の変更）を追記する

## Dependencies

Setup → Foundational → US1 → US2 → Polish。T011・T012 は T006 と同じファイルのため T006 の後。T009 はシーンの作り直しのため Unity 層のタスクの後。
