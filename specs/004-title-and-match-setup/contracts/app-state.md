# Contract: 画面と対戦設定の公開状態（004）

GameObject `Game`、コンポーネント `MemoryGame` に追加する。

| フィールド | 型 | 意味 |
|---|---|---|
| `screen` | string | `Title` / `Setup` / `HowTo` / `Playing` / `Paused` |
| `menuSelection` | int | 今の画面のメニューの選択位置（結果カードの表示中は結果の選択） |
| `setupText` | string | 対戦設定。例：`3|C,C,C|Weak|x4`（人数、使う席、強さ、観戦の速さ） |
| `spectating` | bool | 全員 CPU の対戦中か |
| `speed` | int | 対戦の時間の倍率（1／2／4。一時停止中も倍率の値を返す） |

入力：上下左右（`upArrow` など）、決定（`enter` または `space`）、戻る（`escape`）、`r`、`tab`、クリック。
