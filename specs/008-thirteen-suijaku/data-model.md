# Data Model: 13衰弱

## ER 図

```mermaid
erDiagram
    APP_FLOW ||--|| MATCH_SETUP : "classic"
    APP_FLOW ||--|| MATCH_SETUP : "poker"
    APP_FLOW ||--|| MATCH_SETUP : "thirteen"
    APP_FLOW ||--o| GAME_SESSION : "starts"
    GAME_SESSION ||--|| MEMORY_RULES : "owns"
    GAME_SESSION ||--|| CPU_MEMORY : "owns"
    MEMORY_RULES ||--|{ PLAYER : "seats 2-4"
    MEMORY_RULES ||--|{ CARD_SLOT : "52"
    CPU_MEMORY }o--o{ CARD_SLOT : "remembers"

    APP_FLOW {
        GameMode Mode "Classic | Poker | Thirteen"
        int TitleSelection "0-3"
        GameMode RulesMode
    }
    MATCH_SETUP {
        int PlayerCount "2-4 (thirteen)"
        PlayerKind[] Seats "Human | Cpu"
        CpuLevel CpuLevel
        int Speed "1 | 2 | 4"
    }
    MEMORY_RULES {
        PairRule Rule "SameRank | SumThirteen"
        TurnPhase Phase
        int CurrentPlayer
        int FirstIndex
        int SecondIndex
        int TakenCards "0-52"
    }
    PLAYER {
        PlayerKind Kind
        int Score ">= 0"
        int Taken "取った回数"
        int Misses
    }
    CARD_SLOT {
        int Index "0-51"
        int CardId "0-51 (hidden while face down)"
        CardState State "FaceDown | FaceUp | Matched"
    }
    CPU_MEMORY {
        int Capacity "Weak 4 | Normal 6 | Strong all"
    }
```

## エンティティ

- **PairRule**（新規）：`SameRank`（クラシック）／`SumThirteen`（13衰弱）。`MemoryRules` の生成時に決まり、対戦中は変わらない。
- **カードの値**：`Card.Value(id)` = 数字（A=1、J=11、Q=12、K=13）。`SumsToThirteen(a, b)` = 値の合計が13。
- **MemoryRules**：`TakenCards`（取得済みの枚数）を持ち、52 で終了（R2）。`Pairs`（`ITable.Taken`）は各プレイヤーの「取った回数」で、13衰弱では K 単独も 1 回と数える。

## 状態遷移（13衰弱の手番）

```mermaid
stateDiagram-v2
    [*] --> AwaitingFirst
    AwaitingFirst --> AwaitingFirst: 1枚目が K（取得 +100）
    AwaitingFirst --> AwaitingSecond: 1枚目が K 以外
    AwaitingSecond --> AwaitingFirst: 合計13（2枚取得 +100）
    AwaitingSecond --> ShowingReturn: 2枚目が K（K 取得 +100）
    AwaitingSecond --> ShowingMismatch: 合計13以外（-10、0 未満にしない）
    ShowingReturn --> AwaitingFirst: 1.0秒後、1枚目を裏に戻す（同じ人）
    ShowingMismatch --> AwaitingFirst: 1.0秒後、2枚とも裏に戻し次の人へ
    AwaitingFirst --> Cleared: 取得済み 52 枚
    ShowingReturn --> Cleared: 取得済み 52 枚（戻す前に判定しない。K が最後なら1枚目は存在しない）
    Cleared --> [*]
```

補足：K を取った直後に取得済みが 52 になるのは、そのとき盤面に K しか残っていない場合だけで、2枚目 K の場面（1枚目が K 以外で盤面に残る）では起こらない。

## 検証ルール

- めくれるのは `AwaitingFirst`／`AwaitingSecond` のときの裏向きの位置だけ（既存）。
- 得点は 0 未満にならない（クラシックと同じ）。
- `SameRank` の挙動はクラシックの既存テストのまま変わらない（SC-005）。
