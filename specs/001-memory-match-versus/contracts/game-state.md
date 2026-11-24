# Contract: unity-cli から見えるゲーム状態と入力（v3：トランプ52枚）

## 状態（GameObject `Game`、コンポーネント `MemoryGame`）

取得：`unity-cli --output json raw get_component_values --json '{"gameObjectName":"Game","componentType":"MemoryGame"}'`

unity-cli は配列を10要素で切り捨てるため、52枚分のカード情報はカンマ区切りの文字列で公開する。

| フィールド | 型 | 意味 |
|---|---|---|
| `playerKinds` | PlayerKind[] | 席の構成（設定値。既定は Human, Cpu） |
| `useFixedSeed` / `seed` | bool / int | シード設定（設定値） |
| `seedInUse` | int | 実際に使っているシード |
| `configError` | string | 人数が範囲外のときのエラー文。正常なら空文字 |
| `phase` | string | `AwaitingFirst` / `AwaitingSecond` / `ShowingMismatch` / `Cleared` |
| `currentPlayer` | int | 手番プレイヤー（1始まり） |
| `currentPlayerIsCpu` | bool | |
| `cardStatesText` | string | 52枚分の `FaceDown` / `FaceUp` / `Matched`（カンマ区切り） |
| `visibleCardsText` | string | 52枚分のカードコード（スート `S`/`H`/`D`/`C` と数字 `A`,`2`〜`10`,`J`,`Q`,`K`。例：`SA`、`H10`）。裏向きは `-`（カンマ区切り） |
| `scoresText` / `pairsText` / `missesText` | string | プレイヤーごとのスコア・成立数・ミス数（カンマ区切り） |
| `matchedPairs` | int | 成立したペアの合計（0〜26） |
| `totalMisses` | int | ミスの合計 |
| `isCleared` | bool | クリアした |
| `winnersText` | string | 勝者（1始まり、カンマ区切り）。2人以上なら引き分け。プレイ中は空文字 |
| `cursorIndex` | int | カーソル位置（0〜51） |
| `restartCount` | int | R を押した回数 |
| `lastEffect` | string | 直近の演出（v4）。例：`Flip 12`、`Match 3,40 P1 +100`、`Miss 5,7 P2 -10`、`FlipBack 5`、`Turn P2`、`Clear`、`Restart` |
| `effectCount` | int | これまでに出した演出の数（v4） |
| `turnLabel` | string | 手番の表示の文言（v5）。例：`P1 あなたの番`、`P2 考え中`。終了後は空文字 |
| `pileText` | string | 取り札の山に積まれた組数（表示上、プレイヤーごと、カンマ区切り）（v5） |
| `cardsInMotion` | int | 移動中・めくり中のカードの枚数（v5） |
| `resultPanelVisible` | bool | 結果カードを表示しているか（v4） |

公開している状態は Core の状態を毎フレーム写したもので、書き換えてはならない（Constitution V）。

## 入力

`unity-cli --output json raw input_keyboard --json '{"key":"<key>","action":"press","holdSeconds":0.05}'`

キーは `upArrow` / `downArrow` / `leftArrow` / `rightArrow` / `space` / `r`。ゲーム側は、コード内で生成した InputAction（`<Keyboard>/...` へのバインド）で受け取る。

## シーン

`Assets/Scenes/MemoryMatch.unity`：`Main Camera`、`Game`（MemoryGame）、`Card_00`〜`Card_51`（13列×4行、行優先）、`Table`、`Cursor`、`Seats`（`Seat_P1`〜`Seat_P4`）、`TurnLine`、`Info`、`ResultCard`、`Help`（v5）
