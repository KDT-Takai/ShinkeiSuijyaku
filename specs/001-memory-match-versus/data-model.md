# Data Model: 神経衰弱 対戦ゲーム（v3：トランプ52枚）

ルールはすべて `MemoryMatch.Core`（Unity 非依存）に置く。

## 列挙

- `CardState`: `FaceDown` | `FaceUp` | `Matched`
- `PlayerKind`: `Human` | `Cpu`
- `TurnPhase`: `AwaitingFirst` | `AwaitingSecond` | `ShowingMismatch` | `Cleared`（v3 で GameOver を削除）
- `InputCommand`: `Up` | `Down` | `Left` | `Right` | `Flip` | `Restart`
- `FlipResult`: `Rejected` | `First` | `Match` | `Mismatch`

## Card（トランプ1枚）

- カード ID：0〜51。`Suit = id / 13`（0=♠, 1=♥, 2=♦, 3=♣）、`Rank = id % 13 + 1`（1=A … 11=J, 12=Q, 13=K）
- `Card.Id(suit, rank)`、`Card.Suit(id)`、`Card.Rank(id)`、`Card.Code(id)`（例：`SA`、`H10`、`DK`、`C7`）
- ペア判定：`Card.Rank(a) == Card.Rank(b)`（スートは問わない）

## Board

- 定数：`Columns = 13`、`Rows = 4`、`CardCount = 52`、`PairCount = 26`
- `Board.Shuffle(DeterministicRandom)` → `int[52]`：カード ID 0〜51 を1枚ずつ並べ替えたもの

## MemoryRules（ルール。旧名 MemoryGame）

| フィールド | 型 | 説明 |
|---|---|---|
| `Players` | `IReadOnlyList<PlayerKind>` | 2〜4人。範囲外なら `ArgumentException` |
| `States` | `IReadOnlyList<CardState>` | 52枚の状態 |
| `CurrentPlayer` | `int` | 0始まり |
| `Scores` / `Pairs` / `Misses` | `IReadOnlyList<int>` | プレイヤーごとのスコア・成立数・ミス数 |
| `MatchedPairs` / `TotalMisses` | `int` | 全体の成立数・ミスの合計 |
| `Phase` | `TurnPhase` | |
| `FirstIndex` / `SecondIndex` | `int` | このターンにめくったカード（なしは -1） |
| `Winners` | `IReadOnlyList<int>` | 終了時の最高スコアのプレイヤー（0始まり）。2人以上なら引き分け |
| `IsFinished` | `bool` | Phase が Cleared |

定数：`MatchPoints = 100`、`MissPenalty = 10`（v3 で MissLimit を削除）

- `TryFlip(index)`：AwaitingFirst か AwaitingSecond で、対象が FaceDown のときだけ有効
  - Match → 2枚を Matched にし、`Pairs[p]++`、`Scores[p] += 100`。全ペアが成立したら **Cleared**、そうでなければ AwaitingFirst（同じプレイヤー）
  - Mismatch（数字が違う）→ `Misses[p]++`、`Scores[p] = max(0, Scores[p] - 10)`、ShowingMismatch
- `ResolveMismatch()`：ShowingMismatch のときだけ、2枚を FaceDown に戻し、手番を次のプレイヤーへ移す
- `VisibleCard(index)`：FaceUp／Matched ならカード ID、FaceDown なら -1
- `Reset(layout)`、イベント `CardRevealed(index, cardId)`

状態遷移：

```
AwaitingFirst --flip--> AwaitingSecond
AwaitingSecond --Match & 残りあり--> AwaitingFirst（同じプレイヤー）
AwaitingSecond --Match & 残りなし--> Cleared
AwaitingSecond --Mismatch--> ShowingMismatch --1秒--> AwaitingFirst（次のプレイヤー）
任意 --Restart--> AwaitingFirst（プレイヤー1、全カウンタ0）
```

## CpuMemory / CpuStrategy / Cursor / GameSession

CpuMemory は位置→カード ID を記憶し、CpuStrategy は同じ数字の組を探す。Cursor は 13×4 の範囲で移動する。GameSession の `MismatchDelay = 1.0f`、`CpuStepInterval = 0.6f`。

## v4：演出用のイベント（Core、Unity 非依存）

表示側が「何が起きたか」を知るために、フレームごとのスナップショットを比べてイベントを取り出す。ルールは変えない。

- `BoardSnapshot`：`States[]`、`Phase`、`CurrentPlayer`、`Scores[]`、`FirstIndex`、`SecondIndex`、`RestartCount`
- `BoardEventDetector.Diff(prev, next)` → `List<BoardEvent>`（順序はこの並び）
  - `Restarted`：RestartCount が増えた（このときは他のイベントを出さない）
  - `Flipped(index)`：FaceDown → FaceUp
  - `Matched(a, b, player, delta)`：2枚が FaceUp/FaceDown → Matched。player は直前の手番、delta はスコアの差
  - `Missed(a, b, player, delta)`：Phase が ShowingMismatch に変わった。delta はスコアの差（0 か -10）
  - `FlippedBack(index)`：FaceUp → FaceDown
  - `TurnChanged(player)`：CurrentPlayer が変わった
  - `Cleared`：Phase が Cleared に変わった
- `Ranking.Places(scores)` → 各プレイヤーの順位（1始まり。同点は同順位、次は飛ばす：100,100,50 → 1,1,3）と、順位順の並び
