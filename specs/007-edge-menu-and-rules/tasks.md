# Tasks: 右端のメニューとルール表示

## Phase 1: User Story 1 - 右端のメニュー (P1)

- [x] T001 [US1] テスト：`Side(1)` でやり直し、`Side(2)` でタイトル、結果表示中・一時停止中は何もしない — Assets/Tests/EditMode/AppFlowTests.cs
- [x] T002 [US1] `AppFlow.Side` を実装 — Assets/Scripts/Core/AppFlow.cs
- [x] T003 [US1] `SideMenuView`（右端の帯で開く、スライド、項目の光り、`ItemAt`・`Covers`）を作る — Assets/Scripts/Unity/SideMenuView.cs
- [x] T004 [US1] `MenuButtonView` を削除し、MemoryGame とシーン生成を `SideMenuView` に切り替える — Assets/Scripts/Unity/MemoryGame.cs、Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs

## Phase 2: User Story 2 - ルール表示 (P2)

- [x] T005 [US2] テスト：`Side(0)` でルール→戻るでプレイ中、一時停止の「ルール」→戻るで一時停止、一時停止メニュー4項目、ルール画面はゲームへ入力を渡さない — Assets/Tests/EditMode/AppFlowTests.cs
- [x] T006 [US2] `AppScreen.Rules`、戻り先、一時停止4項目を実装 — Assets/Scripts/Core/AppFlow.cs
- [x] T007 [US2] MenuView にルール画面（モード別の文面、ポーカーの役一覧）と一時停止4項目 — Assets/Scripts/Unity/MenuView.cs
- [x] T008 [US2] MemoryGame：ルール画面で時間を止める、`sideMenuOpen` を公開 — Assets/Scripts/Unity/MemoryGame.cs

## Phase 3: Polish

- [x] T009 全 EditMode テスト、シーン再生成、README 更新
