# Data Model: ポーカー衰弱（006）

```mermaid
erDiagram
    APP_FLOW ||--|| GAME_MODE : "選ぶ"
    APP_FLOW ||--|{ MATCH_SETUP : "モードごとに1つ"
    POKER_SESSION ||--|| POKER_RULES : "時間とCPUを進める"
    POKER_SESSION ||--|| CURSOR : "持つ"
    POKER_SESSION ||--|| CPU_MEMORY : "持つ"
    POKER_RULES ||--|{ PLAYER : "1〜4人"
    POKER_RULES ||--|{ CARD_SLOT : "52か所"
    POKER_RULES ||--o{ TURN_CARD : "手番でめくった0〜5枚"
    TURN_CARD }o--|| CARD_SLOT : "場所を指す"
    POKER_RULES ||--o| SOLO_RECORD : "1人のときだけ"
    CPU_MEMORY }o--o{ CARD_SLOT : "覚えた場所と札"

    GAME_MODE { string value "Classic / Poker" }
    MATCH_SETUP {
        int playerCount "Classic 2-4 / Poker 1-4"
        string seats "Human / Cpu"
        string cpuLevel "Weak / Normal / Strong"
        int spectateSpeed "1 / 2 / 4"
    }
    POKER_RULES {
        string phase "Flipping / ShowingBust / Finished"
        int currentPlayer
        string currentHand "役の種類"
    }
    CARD_SLOT {
        int index "0-51"
        int cardId "0-51（表または取得済みのときだけ見える）"
        string state "FaceDown / FaceUp / Matched"
    }
    PLAYER {
        string kind "Human / Cpu"
        int score
        int hands "取った役の数"
    }
    TURN_CARD { int order "めくった順 0-4" }
    SOLO_RECORD {
        int burstsLeft "10から減る"
        int best "保存される自己ベスト"
    }
    CPU_MEMORY { int capacity "強さで決まる" }
```

## エンティティ

### PokerHand（役）

| 値 | 枚数 | 点 |
|---|---|---|
| None（役なし） | — | 0 |
| OnePair | 2 | 100 |
| ThreeOfAKind | 3 | 300 |
| TwoPair | 4 | 250 |
| FourOfAKind | 4 | 1200 |
| Straight | 5 | 500 |
| Flush | 5 | 600 |
| FullHouse | 5 | 800 |
| StraightFlush | 5 | 3000 |

- 判定はめくった枚数とちょうど同じ枚数の役だけ。1枚、6枚以上は常に None。
- 表示名：ペア／スリーカード／ツーペア／フォーカード／ストレート／フラッシュ／フルハウス／ストレートフラッシュ／役なし。

### PokerRules（ルール）

- **状態**：カード52か所の状態、配置（非公開）、プレイヤー（1〜4）、得点、取った役の数、手番、手番でめくったカード（順序つき、0〜5枚）、フェーズ、ひとりモードのバースト残り（対戦では使わない）、勝者。
- **規則**
  - `TryFlip(i)`：フェーズが Flipping、めくった枚数が5未満、場所 i が裏のときだけ表にする。5枚目で役があれば自動で勝負、役がなければバースト。
  - `Call()`：めくった枚数が2以上のときだけ受け付ける。役があれば成立、なければバースト。
  - 成立：めくったカードを Matched にし、得点と役の数を加え、めくったカードを空にする。終了判定（FR-P14）。
  - バースト：フェーズを ShowingBust にする。ひとりモードはバースト残りを1減らす。
  - `ResolveBust()`：めくったカードを裏に戻し、空にする。対戦なら次のプレイヤー、ひとりならそのまま。バースト残り0、または役が作れなければ終了。
- **フェーズ遷移**

```mermaid
stateDiagram-v2
    [*] --> Flipping
    Flipping --> Flipping : めくる（1〜4枚目）／勝負で成立
    Flipping --> ShowingBust : 役なしで勝負／5枚目で役なし
    Flipping --> Finished : 成立後に盤面が空 or 役が作れない
    ShowingBust --> Flipping : 約1秒後に裏へ戻す
    ShowingBust --> Finished : 戻した後にバースト残り0 or 役が作れない
    Finished --> Flipping : やり直す／もう一度
```

### PokerSession（時間と入力）

- カーソル、CPU の記憶、CPU の手番の間隔（0.6秒）、バーストの表示時間（1.0秒）、やり直しの回数。
- 入力：上下左右、めくる（Space・クリック）、勝負（Enter・ボタン）、やり直し。人間の手番で Flipping のときだけ盤面の入力を受け付ける。

### MatchSetup（変更）

- モードごとに人数の下限を持つ（クラシック 2、ポーカー衰弱 1）。1人のときは P1 が人間に固定され、設定画面の行は「人数／開始／もどる」だけになる。

### SoloRecord（ひとりモード）

- バースト残り（10 から）、自己ベスト（保存）、今回の得点が自己ベストを更新したか（同点は更新しない）。
