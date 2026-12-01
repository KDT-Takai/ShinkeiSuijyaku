# Implementation Plan: タイトル画面・対戦設定・ゲーム中メニュー

**Branch**: `main`（ブランチ運用はユーザー管理） | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

## Summary

起動時のタイトル、対戦設定（人数・席・強さ・観戦の速さ）、あそびかた、Esc の一時停止メニュー、結果カードの選択肢を加える。画面の流れと設定は Core の `AppFlow`／`MatchSetup` に置いて EditMode でテストし、Unity 層は汎用の `MenuView` で描き、`Time.timeScale` で観戦の速さと一時停止を実現する（research R1〜R6）。

## Technical Context

**Language/Version**: C# 9（Unity 6000.2.11f1） / **Dependencies**: 追加なし / **Storage**: `PlayerPrefs`（`MemoryMatch.MatchSetup`） / **Testing**: EditMode（unity-cli が無い間は作業用コピーのバッチモード） / **Platform**: Unity Editor（Windows） / **Constraints**: 外部アセットなし、v8 の読みやすさ、ユーザーが開いている Editor を操作しない

## Constitution Check

| 原則 | 判定 | 根拠 |
|---|---|---|
| I. SPEC First | 合格 | FR-T01〜T14 に対応。001 の Assumptions 変更は spec の「既存仕様への影響」に記載 |
| II. Test-First | 合格（手段に注記） | AppFlow・MatchSetup・速さの不変性は EditMode でテスト。unity-cli 不在時はバッチモード |
| III. 分離 | 合格 | 画面の流れ・設定・入力の振り分けは Core。Unity 層は描画・保存・timeScale |
| IV. 検証可能性 | 合格 | contracts/app-state.md で公開。シード固定は Inspector に残す |
| V. 正直さ | 合格 | 検証はキー入力のみで行う |
| VI. シンプルさ | 合格 | シーン1つのまま、汎用 MenuView を使い回す |

Phase 1 の設計後も合格。

## Project Structure

```text
Assets/Scripts/Core/
  AppFlow.cs         # 追加：AppScreen、AppInput、AppAction、画面の流れとメニュー
  MatchSetup.cs      # 追加：対戦設定、AllCpu・EffectiveSpeed、保存形式
  GameSession.cs     # 変更：UseSettings（共有の SettingsMenu）
Assets/Scripts/Unity/
  MenuView.cs        # 追加：全画面の覆い＋行のメニュー（タイトル・設定・あそびかた・一時停止）
  MemoryGame.cs      # 変更：AppFlow の入力振り分け、対戦の作り直し、timeScale、保存、観戦表示、公開状態
  ResultCardView.cs  # 変更：もう一度／タイトルへ
Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs  # 変更：MenuView を配置
Assets/Tests/EditMode/
  MatchSetupTests.cs、AppFlowTests.cs、SpeedInvarianceTests.cs  # 追加
```

## Complexity Tracking

| 逸脱 | 理由 | 代替を採らない理由 |
|---|---|---|
| unity-cli 以外の検証経路 | 002・003 と同じ | 002・003 と同じ |
