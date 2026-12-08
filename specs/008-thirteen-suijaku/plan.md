# Implementation Plan: 新モード「13衰弱」（足し算の神経衰弱）

**Branch**: `main`（ブランチ運用はユーザー管理） | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

**Input**: `specs/008-thirteen-suijaku/spec.md`

## Summary

クラシックの神経衰弱に「取れる組」の判定だけが違う 13衰弱 を加える。ルール本体はクラシックのルールクラスに「組の判定（同じ数字／足して13）」の切り替えを持たせて共有し、K の単独取りと「2枚目が K のとき1枚目だけ裏に戻す」表示待ちを足す。セッション・CPU の記憶・席・結果カード・設定画面はクラシックのものをそのまま使う。画面側はモードを3つにし、タイトルを4枚のパネル、ルール画面のタブを3つにする（research.md R1〜R6）。

## Technical Context

**Language/Version**: C#（Unity 6000.2.11f1）
**Primary Dependencies**: Unity Test Framework、Input System（既存のみ。追加なし）
**Storage**: PlayerPrefs（13衰弱の対戦の設定を1キー追加）
**Testing**: EditMode（`MemoryMatch.Core.Tests`）。unity-cli で実行
**Target Platform**: Windows（Unity エディタ／スタンドアロン）
**Project Type**: 単一の Unity プロジェクト（Core＝純粋ロジック、Unity＝表示）
**Performance Goals**: 既存と同じ（1手ごとの判定は O(52)）
**Constraints**: Core は Unity 非依存。裏向きのカードを覗かない。画面下に操作ガイド文を出さない
**Scale/Scope**: 新モード1つ。Core 4ファイル前後の変更、Unity 6ファイル前後の変更

## Constitution Check

| 原則 | 判定 | 根拠 |
|------|------|------|
| I. SPEC First | 合格 | spec.md の FR-T01〜FR-T20 の範囲だけを計画。ひとりモード等は範囲外のまま |
| II. Test-First | 合格 | 取り判定・K・2枚目 K・終了・CPU・AppFlow を先に EditMode テストで書く（tasks で Red→Green） |
| III. ロジックと表示の分離 | 合格 | 判定・手番・得点・CPU は Core の `MemoryRules`／`CpuStrategy`。Unity は表示とモード選択の配線のみ |
| IV. 検証可能性 | 合格 | 配置はシード再現（既存）。モードは公開状態 `mode` に `Thirteen` として出す（contracts/thirteen-state.md） |
| V. 正直さ | 合格 | CPU は `CpuMemory` と表のカードだけを使う（既存の仕組み） |
| VI. シンプルさ | 合格 | 新しいルールクラスを作らず判定の切り替えで共有。外部アセット・パッケージ追加なし |

設計後の再確認：Phase 1 の設計（data-model.md・contracts）も上表のまま合格。

## Project Structure

### Documentation (this feature)

```text
specs/008-thirteen-suijaku/
├── spec.md
├── plan.md              # 本ファイル
├── research.md          # R1〜R6 の決定
├── data-model.md        # ER 図と状態遷移
├── quickstart.md        # 検証手順
├── contracts/
│   └── thirteen-state.md  # 公開状態の追加分
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks で作成
```

### Source Code

```text
Assets/Scripts/Core/
├── Enums.cs            # PairRule { SameRank, SumThirteen }、TurnPhase.ShowingReturn を追加
├── Card.cs             # Value(id)（A=1〜K=13）、SumsToThirteen(a, b)
├── MemoryRules.cs      # PairRule による判定、K 単独取り、ShowingReturn、終了＝全カード取得
├── GameSession.cs      # PairRule を受け取り MemoryRules へ渡す。ShowingReturn の待ち時間
├── CpuStrategy.cs      # SumThirteen のときの1枚目・2枚目の選び方（FR-T14・FR-T15）
├── BoardEvents.cs      # 1枚だけの取得（K）も Matched として出す
└── AppFlow.cs          # GameMode.Thirteen、ThirteenSetup、タイトル4項目、ルールのタブ3つ

Assets/Scripts/Unity/
├── MemoryGame.cs       # Thirteen の開始（GameSession + SumThirteen）、設定の保存キー
├── TitleView.cs        # 4枚のパネル（大きさをそろえて縮める）
├── RulesView.cs        # 13衰弱のタブと例（Q+A、7+6、K、9+5）
└── MenuView.cs         # 見出し「13衰弱」「ルール　13衰弱」

Assets/Tests/EditMode/
├── ThirteenRulesTests.cs   # 新規：取り判定・K・2枚目 K・ミス・終了・得点
├── ThirteenCpuTests.cs     # 新規：CPU の優先順、全員 CPU で終了まで進む
├── AppFlowTests.cs         # タイトル4項目・13衰弱の設定・ルールのタブ3つ
└── BoardEventDetectorTests.cs  # K 1枚の Matched
```

**Structure Decision**: 既存の Core／Unity の2層構成に沿う。13衰弱専用のセッションやルールクラスは作らず、クラシックの `MemoryRules`・`GameSession`・`CpuStrategy` を判定の切り替えで共有する（R1）。

## Complexity Tracking

違反なし（記入不要）。
