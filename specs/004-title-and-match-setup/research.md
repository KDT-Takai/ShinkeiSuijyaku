# Research: タイトル画面・対戦設定・ゲーム中メニュー

## R1. 画面の流れをどこで持つか

- **Decision**: Core に `AppFlow`（画面：Title／Setup／HowTo／Playing／Paused、各メニューの選択位置、対戦設定）を置き、入力（上下左右・決定・戻る・R・Tab）を受けて「何をするか」（対戦開始、やり直し、タイトルへ、設定を開く、ゲームへ渡す）を返す。Unity 層はその結果に従って `GameSession` を作り直し、画面を描く。
- **Rationale**: 画面の流れと「メニューの画面では盤面の入力を通さない」（FR-T03、FR-T09）を EditMode でテストできる（Constitution III）。
- **Alternatives considered**: Unity のシーンを画面ごとに分ける（シーン生成・検証の仕組みが倍になるので却下）。MonoBehaviour にステートマシンを書く（テストできないので却下）。

## R2. 対戦設定のデータと保存

- **Decision**: Core の `MatchSetup`（人数、4席分の種別、CPU の強さ、観戦の速さ）。`AllCpu`（使う席がすべて CPU）と `EffectiveSpeed`（AllCpu のときだけ選んだ速さ、それ以外は 1）を持つ。保存は文字列（例 `3|H,C,C,C|1|2`）に変換して `PlayerPrefs`（キー `MemoryMatch.MatchSetup`）に入れ、読めない文字列は初期値に戻す。
- **Rationale**: 変換と検証を Core でテストでき、保存は Unity 層の1行で済む。

## R3. 観戦の速さと一時停止

- **Decision**: 対戦中は `Time.timeScale` を `EffectiveSpeed`、一時停止中は 0 にする。`GameSession.Tick` は `Time.deltaTime`（倍率込み）を受け取るので、CPU・確認待ち・演出・カードの動きがすべて同じ倍率で進み、一時停止で止まる。メニュー・設定画面のアニメーションは `unscaledDeltaTime` を使う。
- **Rationale**: ルールは時間の刻み方に依存しない（CPU の手は乱数と記憶だけで決まる）ため、倍率を変えても結果は同じ（SC-003）。EditMode で、同じシードで刻み 0.1 秒と 0.4 秒の対戦の結果が一致することを確かめる。
- **Alternatives considered**: `GameSession` に倍率を渡す（カードのアニメーションが速くならないので却下）。

## R4. 設定（カスタム・期待度表示）の持ち主

- **Decision**: `SettingsMenu` をアプリ全体で1つ持ち、`GameSession` には新しい対戦を作るたびに同じものを渡す（`UseSettings`）。タイトルの「設定」でも同じ右側の設定画面を開く。
- **Rationale**: 対戦がない状態（タイトル）でも設定を開けるようにするため。002・003 の操作と保存はそのまま使える。

## R5. 画面の描き方

- **Decision**: 既存と同じワールド空間の TextMesh とスプライト。全画面の覆い（フェルト色）の上に、メニューの行（文字・選択中の強調・左右の値）を並べる汎用の `MenuView` を作り、タイトル・対戦設定・あそびかた・一時停止で使う。結果カードは既存の `ResultCardView` に「もう一度」「タイトルへ」の行を足す。描画順は、盤面・席 < 覆い（120）< 設定画面（140）< 結果カード（200）。
- **Rationale**: 001 v8 の書体・大きさ・縦横比の対応（CameraFit）をそのまま使える。

## R6. CPU の強さ

- **Decision**: 対戦設定の強さを `GameSession` に渡す。`MemoryGame` の Inspector の `cpuLevel` は使わない（削除）。シード固定は検証用として残す。
- **Rationale**: 001 への影響（spec）のとおり。
