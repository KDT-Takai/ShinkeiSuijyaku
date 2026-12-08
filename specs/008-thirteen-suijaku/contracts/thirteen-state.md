# Contract: 13衰弱の公開状態（unity-cli の get_component_values）

既存の公開フィールド（001・004・006 の contracts）はそのまま。13衰弱で値が増える・意味が加わるものだけを示す。

| フィールド | 型 | 13衰弱での値 |
|------------|----|--------------|
| `mode` | string | `Classic` / `Poker` / `Thirteen` |
| `phase` | string | 既存の値に加えて `ShowingReturn`（2枚目が K で、1枚目を見せている間） |
| `pairsText` | string | 各席の取った回数（K 単独も 1 回） |
| `matchedPairs` | int | 13衰弱では取得済みの枚数ではなく「取った回数」の合計 |
| `lastEffect` | string | K 単独の取得は `Match <index> P<n> +100`（位置が1つ） |

裏向きのカードの絵柄は公開しない（既存と同じ）。
