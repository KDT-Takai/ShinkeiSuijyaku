# Implementation Plan: 神経衰弱 対戦ゲーム（人間・CPU 2〜4人）

**Branch**: `main` | **Date**: 2026-11-24 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/001-memory-match-versus/spec.md`

## Summary

（v3：トランプ52枚・13×4、同じ数字でペア、ミス上限なし。カードは ID 0〜51 で表し、`Card` でスートと数字に分ける。v2：資料準拠に改訂。4列×3行・6ペア、プレイヤーごとのスコア +100／-10、ミス合計5回でゲームオーバー、クリア表示。状態を公開するコンポーネントは `MemoryGame`、Core のルールクラスは `MemoryRules` に改名した）

4×3・6ペアの神経衰弱を、2〜4人（各席は人間か CPU）の対戦ゲームとして Unity で作る。ルール・手番・CPU の思考・時間進行・カーソルは、Unity に依存しない純粋な C#（`MemoryMatch.Core`）に置き、EditMode テストで TDD する。Unity 層（`MemoryMatch.Unity`）は、Input System によるキー入力をコマンドに変換すること、`Time.deltaTime` を Core に渡すこと、表示、unity-cli 用の状態公開だけを担当する。

## Technical Context

**Language/Version**: C# 9（Unity 6000.2.11f1）

**Primary Dependencies**: Unity Test Framework 1.6.0、Input System 1.14.2（どちらも Editor 同梱）、unity-cli v0.19.1 Bridge

**Storage**: N/A

**Testing**: Unity Test Framework EditMode（NUnit）。unity-cli の `run_tests` で実行する

**Target Platform**: Unity Editor（Windows）の Play モード。実行ファイルのビルドは範囲外

**Project Type**: ゲーム（Unity 単一プロジェクト。リポジトリ直下）

**Performance Goals**: 60fps（16枚の盤面なので負荷は問題にならない）

**Constraints**: 外部アセットなし、裏向きカードの絵柄を公開しない、決定的なシード再現

**Scale/Scope**: シーン1つ、Core 約8クラス（ルールは MemoryRules）、Unity 層約4クラス

## Constitution Check

| 原則 | 判定 | 根拠 |
|---|---|---|
| I. SPEC First | 合格 | 設計要素はすべて FR-001〜022 に対応する。spec にないルールは追加していない（時間の数値は spec の Assumptions に記載済み） |
| II. Test-First | 合格 | Core はすべて EditMode でテストできる。tasks ではテスト作成→Red 確認→実装の順に並べる |
| III. ロジックと表示の分離 | 合格 | `MemoryMatch.Core` は `noEngineReferences: true`。Unity 層はルール判定を持たない |
| IV. 検証可能性 | 合格 | `DeterministicRandom` でシードを再現し、状態は `contracts/game-state.md` で公開する |
| V. 正直さ | 合格 | `visibleSymbols` には裏向きのカードを含めない。CPU も `VisibleSymbol` と記憶しか使わない |
| VI. シンプルさ | 合格 | パッケージは Test Framework・Input System・Bridge だけ（Constitution 1.1.0 で許可） |

Phase 1 の設計後に再確認した結果も、すべて合格。

## Project Structure

### Documentation (this feature)

```text
specs/001-memory-match-versus/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/game-state.md
├── checklists/requirements.md
├── tasks.md            # /speckit-tasks
└── verification.md     # AI プレイ検証の記録
```

### Source Code (repository root)

```text
Assets/
├── Scripts/
│   ├── Core/                       # MemoryMatch.Core.asmdef（noEngineReferences）
│   │   ├── Enums.cs                # CardState, PlayerKind, TurnPhase, InputCommand, FlipResult
│   │   ├── DeterministicRandom.cs
│   │   ├── Board.cs
│   │   ├── MemoryRules.cs
│   │   ├── Cursor.cs
│   │   ├── CpuMemory.cs
│   │   ├── CpuStrategy.cs
│   │   └── GameSession.cs
│   ├── Unity/                      # MemoryMatch.Unity.asmdef（Core, Unity.InputSystem を参照）
│   │   ├── MemoryGame.cs           # 入力→コマンド、Tick、状態公開、表示更新（Game に付ける）
│   │   ├── CardView.cs
│   │   └── SymbolPalette.cs
│   └── Editor/                     # MemoryMatch.Editor.asmdef（Editor のみ）
│       └── MemoryMatchSceneBuilder.cs
├── Tests/
│   └── EditMode/                   # MemoryMatch.Core.Tests.asmdef
│       ├── BoardTests.cs
│       ├── MemoryRulesTests.cs
│       ├── CursorTests.cs
│       ├── CpuStrategyTests.cs
│       └── GameSessionTests.cs
└── Scenes/MemoryMatch.unity
```

**Structure Decision**: リポジトリ直下を Unity プロジェクトにして、ロジック・表示・Editor ツール・テストをアセンブリ定義で分ける。Core を Unity から分離していることは、コンパイル時に `noEngineReferences` で強制される。

## Complexity Tracking

違反はない。
