# Implementation Plan: 右端のメニューとルール表示

**Branch**: `main` | **Date**: 2026-12-08 | **Spec**: [spec.md](spec.md)

## Summary

画面の流れ（ルール画面、戻り先、右端メニューの項目の実行、一時停止メニューの4項目）は Core の `AppFlow` に加えて EditMode でテストする。右端メニューの出し入れ（マウス位置・スライド）は Unity 層の新しい `SideMenuView` に置き、右下の `MenuButtonView` を置き換える。ルールの文面は `MenuView` に置き、モードで切り替える。

## Technical Context

C# 9（Unity 6000.2.11f1）／追加の依存なし／保存なし／EditMode テストを Unity CLI のバッチモードで実行。

## Constitution Check

| 原則 | 判定 | 根拠 |
|---|---|---|
| I. SPEC First | 合格 | FR-E01〜E09 |
| II. Test-First | 合格 | AppFlow の追加分を先にテスト |
| III. 分離 | 合格 | 画面遷移は Core、出し入れの見た目は Unity |
| IV. 検証可能性 | 合格 | `screen=Rules`、`sideMenuOpen` を公開 |
| VI. シンプルさ | 合格 | ビューを1つ置き換えるだけ。シーン1つのまま |

## 設計

- `AppScreen.Rules` を追加。`AppFlow.Side(int item)`：プレイ中（結果なし）だけ受け付け、0=ルール（戻り先はプレイ中）、1=やり直し（`AppAction.Restart`）、2=タイトルへ（`AppAction.QuitMatch`）。
- 一時停止メニューは 0=つづける、1=ルール（戻り先は一時停止）、2=やり直す、3=タイトルへ。
- ルール画面では決定・戻る・勝負（Enter）・クリックで戻り先へ。
- `SideMenuView`：カメラの右端に付く。ポインタが右端の帯に入るか、開いている間にパネルの上にあれば開く。開閉は時間で補間（`Time.unscaledDeltaTime`）。`ItemAt`・`Covers` で当たり判定。
- `MemoryGame`：時間の倍率はルール画面でも 0。クリックは右端メニューを盤面より先に判定。

## Project Structure

```text
Assets/Scripts/Core/AppFlow.cs                 # 変更
Assets/Scripts/Unity/SideMenuView.cs           # 追加
Assets/Scripts/Unity/MenuButtonView.cs         # 削除
Assets/Scripts/Unity/MenuView.cs               # 変更：ルール画面、一時停止4項目
Assets/Scripts/Unity/MemoryGame.cs             # 変更
Assets/Scripts/Editor/MemoryMatchSceneBuilder.cs  # 変更
Assets/Tests/EditMode/AppFlowTests.cs          # 変更
```
