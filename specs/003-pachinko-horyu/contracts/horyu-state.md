# Contract: 保留・カスタムの公開状態と入力（003）

001 `contracts/game-state.md`、002 `contracts/sakibare-state.md` に追加・変更する。取得方法は同じ（GameObject `Game`、コンポーネント `MemoryGame`）。

## 状態

| フィールド | 型 | 意味 |
|---|---|---|
| `customMode` | string | `Off` / `Normal` / `SakibareMode` / `SakiyomiChance` / `Merihari` |
| `showExpectation` | bool | 期待度表示が ON か |
| `horyuActive` | bool | 保留の段の演出中か（先バレの段の間は false） |
| `horyuColor` | string | 演出中の現在の色（`White` / `Purple` / `Red` / `Gold` / `Gekiatsu`）。演出中でなければ空文字 |
| `lastHoryu` | string | 直近に**終わった**保留。例：`Gold 12 P1`（最終色・位置・プレイヤー）。まだなければ空文字 |
| `horyuCount` | int | 保留の発生回数（累計。保留の段の開始時に増える。R で消さない） |
| `sakibareRate` | int | （002 から変更）現在のカスタムの先バレ当たり時の率 |
| `settingsSelection` | int | （002 から変更）0〜5。5 は期待度表示の行 |

- 当たり外れの予定は公開しない。演出中も `visibleCardsText` の2枚目は `-`。
- 最終色は、画面でその色に達するまで公開しない（FR-H10）。演出中に読めるのは現在の色 `horyuColor` だけで、`lastHoryu` は保留の段が終わったときに更新する。
- `lastEffect` には、保留の段の開始時に `Horyu <位置> P<n>`、終了時に `HoryuEnd <最終色> <位置> P<n>` を記録する。
- 002 の `sakibareActive` は先バレの段の間だけ true。

## 効果音の差し込み口（Inspector）

| フィールド | 型 | 意味 |
|---|---|---|
| `horyuAppearSound` | AudioClip | 保留の出現時。空なら無音 |
| `horyuRiseSound` | AudioClip | 色が1段上がるたび。空なら無音 |

## 入力

002 と同じ。設定画面の上下は6行（カスタム5行＋期待度表示）を移動し、Space・クリックでカスタムを確定または期待度表示を切り替える。
