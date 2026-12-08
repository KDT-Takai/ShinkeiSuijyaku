# Contract: ポーカー衰弱の公開状態（006）

GameObject `Game`、コンポーネント `MemoryGame` に追加する。既存のフィールド（001・004）はクラシックでもポーカー衰弱でも同じ意味で使う（`cardStatesText`、`visibleCardsText`、`scoresText`、`currentPlayer`、`isCleared`、`winnersText`、`screen` など）。

| フィールド | 型 | 意味 |
|---|---|---|
| `mode` | string | `Classic` / `Poker` |
| `turnCardsText` | string | 手番でめくっているカードの位置（めくった順、カンマ区切り。無ければ空） |
| `handName` | string | 今めくっているカードの役（`OnePair` など。2枚未満は空、役なしは `None`） |
| `pokerPhase` | string | `Flipping` / `ShowingBust` / `Finished`（クラシックでは空） |
| `burstsLeft` | int | ひとりモードのバースト残り（対戦・クラシックでは -1） |
| `bestScore` | int | ポーカー衰弱ひとりモードの自己ベスト |
| `newBest` | bool | 直前に終わったひとりモードで自己ベストを更新したか |
| `handsText` | string | 各プレイヤーの取った役の数（カンマ区切り） |

裏向きのカードの絵柄は公開しない（`visibleCardsText` は裏を `-` で表す）。

## 入力

- 上下左右：`upArrow` など。めくる／もう1枚：`space`、またはカードのクリック。勝負：`enter`（`numpadEnter`）、または「勝負」ボタンのクリック。「もう1枚」ボタンのクリックは `space` と同じ。
- メニュー画面では `enter` と `space` はどちらも決定。

## 保存（PlayerPrefs）

| キー | 内容 |
|---|---|
| `MemoryMatch.PokerSetup` | ポーカー衰弱の対戦の設定（`MemoryMatch.MatchSetup` と同じ形式） |
| `MemoryMatch.PokerBest` | ひとりモードの自己ベスト（int） |
