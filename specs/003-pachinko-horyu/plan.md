# Implementation Plan: パチンコ風の保留・保留変化とカスタム設定

**Branch**: `main`（ブランチ運用はユーザー管理） | **Date**: 2026-12-01 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `specs/003-pachinko-horyu/spec.md`

## Summary

2枚目を選んだとき、先バレ（002）の後に保留を抽選し、出たら盤面の上に白い保留アイコンを出して、0.45 秒ごとに 紫 → 赤 → 金 → 激アツ と最終色まで上げてから2枚目を表にする。最終色は当たり／外れに応じた確率表で選ぶ。発生率と確率表は「カスタム」（OFF・ノーマル・先バレモード・先読みチャンス・メリハリ）ごとの演出プロファイルで決まり、002 の％選択を置き換える。設定で期待度の数字表示を ON にできる。

抽選・プロファイル・演出中の2枚目の進行・設定メニューは Core に置いて EditMode で TDD し、Unity 層は保留アイコンと期待度の描画、設定画面の6行、保存、効果音、状態公開を担当する（research R1〜R9）。

## Technical Context

**Language/Version**: C# 9（Unity 6000.2.11f1）

**Primary Dependencies**: Unity Test Framework、Input System（既存）。追加なし

**Storage**: `PlayerPrefs`（`MemoryMatch.Custom`、`MemoryMatch.ShowExpectation`）

**Testing**: Unity Test Framework EditMode。unity-cli が無い間は作業用コピーのバッチモード（002 research R9）

**Target Platform**: Unity Editor（Windows）の Play モード

**Project Type**: ゲーム（Unity 単一プロジェクト）

**Performance Goals**: 60fps を維持（保留アイコンはスプライト数枚と文字1つ）

**Constraints**: 外部アセットなし、特定機種の名称・キャラクター・絵柄・音を使わない、裏のカードの中身と最終色を前もって公開しない、配置・CPU・先バレの乱数列を変えない、ユーザーが開いている Editor を操作しない

**Scale/Scope**: Core 2ファイル追加・4ファイル変更、Unity 層 1ファイル追加・5ファイル変更、テスト 3ファイル追加・3ファイル変更

## Constitution Check

| 原則 | 判定 | 根拠 |
|---|---|---|
| I. SPEC First | 合格 | 設計要素は FR-H01〜H19 に対応する。002 の％選択の置き換えは 003 spec の「001・002 への影響」と 002 の Change log に記録済み |
| II. Test-First | 合格（手段に注記） | 抽選・確率表・色の進行・演出の時間・設定メニューはすべて Core で EditMode テストできる。テスト作成 → Red → 実装の順。unity-cli 本体が無い間はバッチモードで件数・合否を照合（Complexity Tracking） |
| III. ロジックと表示の分離 | 合格 | 確率・進行・メニューは Core。Unity 層は描画・保存・音・クリックの当たり判定だけ |
| IV. 検証可能性 | 合格 | 保留専用の乱数列をシードから派生（R3）。状態は contracts/horyu-state.md で公開 |
| V. 正直さ | 合格 | 当たり外れの予定は公開しない。最終色は画面で達するまで公開しない（`lastHoryu` は終了時に更新）。テスト用の結果固定は EditMode だけで使う |
| VI. シンプルさ | 合格 | パッケージ・アセット追加なし。保留は1つだけ（積み上げは範囲外） |

Phase 1 の設計後に再確認した結果も、すべて合格（公開項目から最終色の先出しを除いた。001 の既存テストはプロファイル省略時 OFF のため変更不要）。

## Project Structure

### Documentation (this feature)

```text
specs/003-pachinko-horyu/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/horyu-state.md
├── checklists/requirements.md
├── tasks.md            # /speckit-tasks
└── verification.md     # 実装後の検証記録
```

### Source Code (repository root)

```text
Assets/
├── Scripts/
│   ├── Core/
│   │   ├── Enums.cs                # 変更：HoryuColor、CustomMode を追加
│   │   ├── EffectProfile.cs        # 追加：EffectProfile（先バレ率・保留率・色の表）、CustomModes（カスタム→プロファイル、名前、期待度表示値）
│   │   ├── Horyu.cs                # 追加：保留の抽選 Draw、演出時間 Duration、経過時間からの現在の色 ColorAt
│   │   ├── Sakibare.cs             # 変更：SakibareRates の％選択肢を削除（外れ率 ÷5 と Draw は残す）
│   │   ├── SettingsMenu.cs         # 変更：6行（カスタム5＋期待度表示）、Mode・ShowExpectation
│   │   └── GameSession.cs          # 変更：プロファイルで動作、保留専用乱数、PendingReveal（先バレ段 → 保留段）、記録
│   ├── Unity/
│   │   ├── HoryuView.cs            # 追加：保留アイコン（チップ・光・膨らみ・激アツの脈動）と期待度の数字
│   │   ├── CardArt.cs              # 変更：保留チップと光のスプライト
│   │   ├── SettingsPanelView.cs    # 変更：見出し「カスタム」、5行＋期待度表示の行
│   │   ├── MemoryGame.cs           # 変更：保存キー、保留の描画と効果音、info の隠し、公開状態
│   │   └── （SakibareView・CardView は変更なし）
│   └── Editor/
│       └── MemoryMatchSceneBuilder.cs  # 変更：HoryuView を追加して配線
├── Tests/EditMode/
│   ├── EffectProfileTests.cs       # 追加：各カスタムの値、表の合計、比の単調性
│   ├── HoryuTests.cs               # 追加：抽選の割合（各カスタム）、激アツ外れ0（メリハリ）、色の順序、時間、現在の色
│   ├── GameSessionHoryuTests.cs    # 追加：保留の進行・先バレとの順序・入力・CPU・R・記録・OFF で何も出ない
│   ├── SettingsMenuTests.cs        # 書き換え：6行のメニュー
│   ├── GameSessionSakibareTests.cs # 書き換え：％ → プロファイル
│   └── SakibareTests.cs            # 書き換え：％の選択肢のテストを削除
└── Scenes/MemoryMatch.unity        # 再生成
```

**Structure Decision**: 001・002 の構成のまま。演出の段（先バレ → 保留）は `GameSession` の1つの「演出中の2枚目」に統合する（research R4）。

## Complexity Tracking

| 逸脱 | 必要な理由 | より単純な代替を採らない理由 |
|---|---|---|
| テストと Play 検証を unity-cli 以外で行う場合がある | 002 と同じ（unity-cli 本体が無い、ユーザーが Editor を開いたまま） | 002 と同じ。結果は参考として記録し、unity-cli での再実行は未確認として残す |
