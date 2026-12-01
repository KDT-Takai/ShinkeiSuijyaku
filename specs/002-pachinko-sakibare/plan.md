# Implementation Plan: パチンコ風の先バレ演出と設定画面

**Branch**: `main`（ブランチ運用はユーザー管理） | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/002-pachinko-sakibare/spec.md`

## Summary

2枚目を選んだときに、表にする前に先バレを抽選する（当たり：設定％、外れ：設定％の1/5）。発生したらプチュン（画面の暗転 0.6 秒）かポキュン（2枚目の赤い縁 0.8 秒）を出し、終わってから表にして通常どおり判定する。画面右に設定画面を置き、発生率を 0/10/25/50/100% から選んで端末に保存する。効果音は Inspector に後から入れられる欄だけを用意する。

抽選・保留中の2枚目・設定画面の状態と入力の振り分けは Core（`MemoryMatch.Core`）に置いて EditMode で TDD し、Unity 層は演出の描画、設定画面の描画とクリックの当たり判定、発生率の保存、効果音の再生、状態公開だけを担当する（research R2〜R8）。

## Technical Context

**Language/Version**: C# 9（Unity 6000.2.11f1）

**Primary Dependencies**: Unity Test Framework、Input System（どちらも既存）。追加なし

**Storage**: `PlayerPrefs`（発生率1つ。キー `MemoryMatch.SakibareRate`）

**Testing**: Unity Test Framework EditMode（NUnit）。unity-cli が使えない環境では作業用コピーでバッチモード実行（research R9）

**Target Platform**: Unity Editor（Windows）の Play モード

**Project Type**: ゲーム（Unity 単一プロジェクト、リポジトリ直下）

**Performance Goals**: 60fps を維持（演出はスプライト数枚の色・透明度の変更だけ）

**Constraints**: 外部アセットなし（スプライトはコード生成）、裏のカードの中身を公開しない、既存の乱数列を変えない、ユーザーが開いている Editor を操作しない

**Scale/Scope**: Core に約2ファイル追加・3ファイル変更、Unity 層に約2ファイル追加・4ファイル変更、テスト約3ファイル

## Constitution Check

| 原則 | 判定 | 根拠 |
|---|---|---|
| I. SPEC First | 合格 | 設計要素はすべて FR-S01〜S15 に対応する。001 との衝突（FR-008・FR-024・FR-032）は spec の「001 への影響」で承認済み。001 の v6（文字・カードの拡大と中央の絵柄）は事後に spec へ記録済み |
| II. Test-First | 合格（手段に注記） | 抽選・確率・保留・入力の振り分け・設定メニューはすべて Core にあり EditMode でテストできる。tasks ではテスト作成→Red 確認→実装の順に並べる。unity-cli 本体が無い間は、バッチモードの Test Runner で件数・合否を照合する（Complexity Tracking） |
| III. ロジックと表示の分離 | 合格 | 抽選・当たり判定の問い合わせ・保留・設定メニューは Core。Unity 層は描画・保存・音・当たり判定（画面座標→つまみ／選択肢）だけ |
| IV. 検証可能性 | 合格 | 先バレ専用の乱数列をシードから派生させて再現できる（R1）。状態は contracts/sakibare-state.md で公開する |
| V. 正直さ | 合格 | 当たり／外れの予定は公開しない。演出中も2枚目は `-`（裏）のまま。抽選のためにルールが裏の中身を見るのは Core 内に閉じる |
| VI. シンプルさ | 合格 | パッケージ・アセットの追加なし。効果音は差し込み口だけで、音のファイルはユーザーが後で用意する |

Phase 1 の設計後に再確認した結果も、すべて合格（data-model・contracts で裏の情報を公開する項目が無いこと、`MemoryRules.Phase` を変えないことを確認した）。

## Project Structure

### Documentation (this feature)

```text
specs/002-pachinko-sakibare/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/sakibare-state.md
├── checklists/requirements.md
├── tasks.md            # /speckit-tasks
└── verification.md     # 実装後の検証記録
```

### Source Code (repository root)

```text
Assets/
├── Scripts/
│   ├── Core/
│   │   ├── Enums.cs                # 変更：SakibareKind、InputCommand.ToggleSettings を追加
│   │   ├── Sakibare.cs             # 追加：SakibareRates（選択肢・既定・Normalize・外れ率）、抽選 Draw、演出時間
│   │   ├── SettingsMenu.cs         # 追加：開閉・選択・確定
│   │   ├── MemoryRules.cs          # 変更：CanFlip(index)、WouldMatch(index) の問い合わせを追加（ルールは不変）
│   │   └── GameSession.cs          # 変更：先バレ専用乱数、保留中の2枚目、Tick での演出時間、入力の振り分け、記録
│   ├── Unity/
│   │   ├── MemoryGame.cs           # 変更：Tab・クリックの振り分け、PlayerPrefs、効果音欄、状態公開、演出の起動
│   │   ├── SakibareView.cs         # 追加：プチュンの暗転板
│   │   ├── SettingsPanelView.cs    # 追加：右端のつまみと設定画面、選択肢の当たり判定
│   │   ├── CardView.cs             # 変更：ポキュンの赤い縁（glow）
│   │   └── CardArt.cs              # 変更：Glow スプライトの生成
│   └── Editor/
│       └── MemoryMatchSceneBuilder.cs  # 変更：SakibareView・SettingsPanelView・AudioSource・AudioListener をシーンに追加
├── Tests/EditMode/
│   ├── SakibareTests.cs            # 追加：選択肢・Normalize・外れ率・確率（200回以上）・種類・再現性
│   ├── SettingsMenuTests.cs        # 追加：開閉・端で止まる・確定・開いたときの初期選択
│   └── GameSessionTests.cs         # 変更：保留中は裏のまま・入力無視・CPU 停止・時間後にめくる・R で破棄・0% で 001 と一致
└── Scenes/MemoryMatch.unity        # 再生成（Build Scene）
```

**Structure Decision**: 001 の構成（Core／Unity／Editor／Tests のアセンブリ分割）をそのまま使い、ファイルを追加する。表示部品を追加するため、シーンは Build Scene で作り直す。ユーザーが Editor を開いている間は、作業用コピーで生成したシーンを戻す（research R9）。

## Complexity Tracking

| 逸脱 | 必要な理由 | より単純な代替を採らない理由 |
|---|---|---|
| テストと Play 検証を unity-cli 以外（バッチモードの Test Runner と画面外撮影）で行う場合がある | 現在の端末に unity-cli 本体が無く、ユーザーは Editor を開いたまま作業している | unity-cli のインストールはユーザーの環境を変えるため、ユーザーの判断に委ねる。根拠（件数・合否・状態・画像）は同じ形で verification.md に残す |
