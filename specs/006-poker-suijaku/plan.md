# Implementation Plan: 新モード「ポーカー衰弱」

**Branch**: `main`（ブランチ運用はユーザー管理） | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

## Summary

タイトルにモード選択（クラシック／ポーカー衰弱）を加え、ポーカー衰弱のルール・役判定・CPU・ひとりモードを Core に新設する。クラシックの `MemoryRules`／`GameSession` は変えず、表示側が両方を同じように扱えるよう共通の読み取りインターフェース `ITable` を挟む（research R1）。Unity 層は既存のカード・席・山・結果カードを使い回し、役名と「勝負」「もう1枚」ボタンの行（`PokerBarView`）を足す。

## Technical Context

**Language/Version**: C# 9（Unity 6000.2.11f1）

**Primary Dependencies**: 追加なし（Input System、Unity Test Framework は既存）

**Storage**: `PlayerPrefs`（`MemoryMatch.PokerSetup`、`MemoryMatch.PokerBest`）

**Testing**: EditMode（`MemoryMatch.Core.Tests`）。unity-cli の Bridge が無い間は Unity CLI のバッチモード（research R9）

**Target Platform**: Unity Editor（Windows）／スタンドアロン

**Project Type**: 2D カードゲーム（シーン1つ）

**Performance Goals**: CPU の1手の計算が1フレームで終わる（覚えたカード最大52枚でも組み立て探索で済む、research R4）

**Constraints**: 外部アセットなし。画面下に操作ガイド文を出さない。クラシックの挙動を変えない

**Scale/Scope**: 盤面52枚、プレイヤー1〜4人

## Constitution Check

| 原則 | 判定 | 根拠 |
|---|---|---|
| I. SPEC First | 合格 | FR-P01〜P29 に対応。spec に無いルール（例：CPU の賭け）は入れない。既存仕様への影響は spec に記載 |
| II. Test-First | 合格（手段に注記） | 役判定・ルール・CPU・セッション・画面の流れを先に EditMode テストで書く。実行は Unity CLI のバッチモード |
| III. 分離 | 合格 | 役判定・手番・得点・終了・CPU はすべて Core（`noEngineReferences`）。Unity 層は描画・入力・時間・保存 |
| IV. 検証可能性 | 合格 | シード固定で配置を再現。contracts/poker-state.md で状態を公開。裏の絵柄は公開しない |
| V. 正直さ | 合格 | テストは公開 API と既知の固定配置だけを使う（`CardAt` はテスト専用の internal） |
| VI. シンプルさ | 合格 | シーン1つのまま。既存のビュー（カード・席・結果・メニュー）を再利用し、新しいビューは1つ |

Phase 1 の設計後も合格。

## Project Structure

### Documentation (this feature)

```text
specs/006-poker-suijaku/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/poker-state.md
├── checklists/requirements.md
└── tasks.md            # /speckit-tasks で作成
```

### Source Code

```text
Assets/Scripts/Core/
  ITable.cs             # 追加：表示・CPU の記憶が読む共通インターフェース（MemoryRules・PokerRules が実装）
  PokerHands.cs         # 追加：PokerHand、Evaluate、点数・表示名、CanMakeAnyHand
  PokerRules.cs         # 追加：めくる・勝負・バースト・終了・ひとりモードのバースト残り
  PokerCpuStrategy.cs   # 追加：確実な最良の役／ペア狙い（research R4）
  PokerSession.cs       # 追加：カーソル・入力・時間・CPU 手番・やり直し
  MemoryRules.cs        # 変更：ITable を実装（挙動は変えない）
  CpuMemory.cs          # 変更：Attach を ITable に一般化
  BoardEvents.cs        # 変更：ITable から snapshot、成立の位置を2枚以上に、バーストをミスと同じ扱いに
  MatchSetup.cs         # 変更：人数の下限（1 または 2）、1人のとき P1 人間固定
  AppFlow.cs            # 変更：GameMode、タイトル3項目、モードごとの設定、AppInput.Call
  Enums.cs              # 変更：InputCommand.Call
Assets/Scripts/Unity/
  PokerBarView.cs       # 追加：役名と「勝負」「もう1枚」ボタン
  MemoryGame.cs         # 変更：モードに応じてセッションを作る、入力の振り分け、席・結果の表示、保存、公開状態
  MenuView.cs           # 変更：タイトル3項目、設定画面の人数1人、あそびかたにポーカー衰弱の説明
  SeatView.cs           # 変更：ミス欄の代わりに任意の文字（バースト残りなど）を出せる
  ResultCardView.cs     # 変更：「組」の代わりに任意の単位（役）と見出しの補足（自己ベスト）
Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs  # 変更：PokerBarView を配置
Assets/Tests/EditMode/
  PokerHandsTests.cs、PokerRulesTests.cs、PokerCpuStrategyTests.cs、PokerSessionTests.cs  # 追加
  AppFlowTests.cs、MatchSetupTests.cs、BoardEventDetectorTests.cs  # 変更
```

**Structure Decision**: 既存の Core／Unity／Editor／Tests の4区分に従う。

## Complexity Tracking

| 逸脱 | 理由 | 代替を採らない理由 |
|---|---|---|
| unity-cli 以外の検証経路 | このプロジェクトに Bridge が入っていない（002〜005 と同じ） | Bridge 導入は本機能の範囲外 |
| 共通インターフェース `ITable` の追加 | 2つのルールを同じ表示で扱うため | モード別に表示を複製するとコードが倍になる |
