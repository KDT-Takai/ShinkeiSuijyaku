# Data Model: タイトル画面・対戦設定・ゲーム中メニュー

## AppScreen（列挙）

`Title`、`Setup`、`HowTo`、`Playing`、`Paused`

## MatchSetup（対戦設定）

| 項目 | 型 | 規則 |
|---|---|---|
| `PlayerCount` | 2〜4 | 範囲外にはならない（左右で 2↔4 の範囲を動く、端で止まる） |
| `Seats` | PlayerKind × 4 | 使うのは先頭 `PlayerCount` 席 |
| `CpuLevel` | 弱い／普通／強い | |
| `SpectateSpeed` | 1／2／4 | |
| `AllCpu` | bool | 使う席がすべて CPU |
| `EffectiveSpeed` | 1／2／4 | `AllCpu` なら `SpectateSpeed`、それ以外は 1 |

- 初期値：2人、Human・Cpu・Cpu・Cpu、普通、1倍。
- 保存形式：`<人数>|<H/C ×4 カンマ区切り>|<強さ 0〜2>|<速さ>`。読めない値は初期値。

## AppFlow（画面の流れ）

| 項目 | 規則 |
|---|---|
| `Screen` | AppScreen。起動時 Title |
| `TitleSelection` | 0〜2（はじめる／設定／あそびかた） |
| `SetupRows` | 現在の設定から決まる行：人数、P1〜Pn、強さ、（AllCpu なら）観戦の速さ、開始、戻る |
| `SetupSelection` | 行の位置。行が減ったら範囲内に収める |
| `PauseSelection` | 0〜2（つづける／やり直す／タイトルへ） |
| `ResultSelection` | 0〜1（もう一度／タイトルへ） |

### 入力と結果（AppInput → AppAction）

| 画面 | 入力 | 結果 |
|---|---|---|
| Title | 上下 | 選択移動 |
| Title | 決定 | はじめる → Setup、設定 → `OpenSettings`、あそびかた → HowTo |
| Setup | 上下 | 行の移動 |
| Setup | 左右 | 人数・席・強さ・速さの値を変える |
| Setup | 決定 | 値の行：右と同じ。開始 → Playing と `StartMatch`、戻る → Title |
| Setup | 戻る（Esc） | Title |
| HowTo | 決定・戻る | Title |
| Playing | 戻る（Esc） | Paused（結果カードの表示中は除く） |
| Playing | その他 | `PassToGame`（結果カードの表示中は、上下左右で選択、決定でもう一度／タイトルへ、R はもう一度） |
| Paused | 上下 | 選択移動 |
| Paused | 決定 | つづける → Playing、やり直す → Playing と `Restart`、タイトルへ → Title と `QuitMatch` |
| Paused | 戻る | Playing |
| Title／Setup／HowTo／Paused | R・Tab・盤面のクリック | ゲームに渡さない（タイトルの Tab は `OpenSettings`） |
