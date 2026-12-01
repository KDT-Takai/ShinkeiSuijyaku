# Research: パチンコ風の先バレ演出と設定画面

## R1. 抽選に使う乱数

- **Decision**: 先バレ専用の `DeterministicRandom` を、シードから派生させて（`seed ^ 0x5AC1BA7E`）別に持つ。配置・CPU が使う既存の乱数列には触れない。
- **Rationale**: 既存の乱数列を共有すると、先バレの抽選回数によって R 後の配置や CPU の選択が変わり、001 の再現性（FR-003、Assumptions「R は乱数列の次の配置」）と SC-005（0% で 001 と完全一致）を崩す。専用の列なら、同じシード・同じ操作で先バレも再現できる（FR-S07）。
- **Alternatives considered**: 既存の乱数列を共有する（上記の理由で却下）。`System.Random` を使う（実行環境で列が変わりうる。001 が xorshift を自作した理由と同じで却下）。

## R2. 当たり／外れの判定を、表にする前にどこで行うか

- **Decision**: Core の `MemoryRules` に「このカードを今めくったら成立するか」を返す問い合わせ（`WouldMatch(index)`）と、「今めくれるか」（`CanFlip(index)`）を追加し、`GameSession` が抽選に使う。結果は外部に公開しない。
- **Rationale**: 裏のカードの中身を知っているのはルール側だけで、Unity 層が裏を覗くことは Constitution V で禁止されている。抽選を Core に閉じ込め、公開するのは「演出が出た」という事実（＝画面に出ている演出そのもの）だけにする（FR-S08）。
- **Alternatives considered**: Unity 層で `VisibleCard` を使う（裏は見えないので不可）。2枚目をめくってから演出を出す（「カードはまだめくれていない」に反するので却下）。

## R3. 演出中の待ちをどこで表すか

- **Decision**: ルールの `TurnPhase` は変えず、`GameSession` に「保留中の2枚目」（位置・種類・経過時間）を持たせる。`Tick` で演出時間（プチュン 0.6 秒、ポキュン 0.8 秒）を数え、終わったら `TryFlip` する。保留中は人間の入力を受け付けず、CPU も進めない。R で保留を捨てる。
- **Rationale**: ルール（めくる・判定・得点）を一切変えずに、時間進行だけを足せる。001 の確認待ち（`ShowingMismatch`）と同じく、時間は Core の `Tick` で扱えるため EditMode で決定的にテストできる。
- **Alternatives considered**: `TurnPhase` に `Sakibare` を追加する（`MemoryRules` の状態遷移とテストに広く影響するので却下）。Unity 層のコルーチンで待つ（テストできず、R との競合が起きやすいので却下）。

## R4. 発生確率の計算

- **Decision**: 当たりの2枚目は `rate`%、外れは `rate / 5`%（選択肢 0/10/25/50/100 → 外れ 0/2/5/10/20%、すべて整数）。`rng.Next(100) < p` で発生を決め、発生したら `rng.Next(2)` で種類（プチュン／ポキュン）を決める。率が 0 のときは乱数を消費しない。
- **Rationale**: spec FR-S04・SC-003 そのまま。整数で割り切れるので丸めの曖昧さがない。
- **Alternatives considered**: 浮動小数の確率（不要な誤差が入るので却下）。

## R5. 設定画面の状態と入力の振り分け

- **Decision**: 設定画面の開閉・選択位置・確定した発生率を Core の `SettingsMenu` に置き、`GameSession.HandleInput` が「開いているときは矢印・Space をメニューへ、閉じているときは盤面へ」と振り分ける。`InputCommand` に `ToggleSettings`（Tab）を追加し、クリックは「つまみ」「選択肢」の当たり判定を Unity 層で行ってから Core のメソッドを呼ぶ。
- **Rationale**: S9（設定中は盤面を操作しない）を EditMode テストで保証できる。Unity 層は入力の変換と表示だけを持つ（Constitution III）。
- **Alternatives considered**: Unity 層だけで設定画面を持つ（入力の振り分けがテストできないので却下）。uGUI の Canvas を使う（既存の画面はすべてワールド空間の TextMesh とスプライトで描いており、見た目と当たり判定の方式が二重になるので却下）。

## R6. 発生率の保存

- **Decision**: Unity 層で `PlayerPrefs`（キー `MemoryMatch.SakibareRate`）に保存・読み込みする。読み込んだ値は Core の `SakibareRates.Normalize` で選択肢に丸め、選択肢にない値は既定の 25% にする。
- **Rationale**: FR-S12（再起動後も保持）。端末内の保存で足りる（Assumptions）。保存処理はエンジン依存なので Unity 層に置き、値の検証は Core でテストする。
- **Alternatives considered**: ファイルに JSON 保存（このデータ量には過剰なので却下）。

## R7. 演出の描き方

- **Decision**:
  - プチュン：カメラ全体を覆う黒い板（既存の `CardArt.Pixel` を拡大）を、結果カードより下・盤面と席より上の描画順で、瞬時に不透明にして 0.6 秒の終わり 0.1 秒で戻す。
  - ポキュン：カードごとに赤いにじんだ縁取り（`CardArt` に生成スプライト `Glow` を追加）を持たせ、0.8 秒の間、明滅させる。
  - 画像アセットは追加せず、コードで生成する（001 FR-030、Constitution VI）。
- **Rationale**: 既存のスプライト生成の仕組み（`MakeOutline`・`MakeShadow`）を流用できる。
- **Alternatives considered**: パーティクルやポストエフェクト（パッケージ・アセットの追加が必要になるので却下）。

## R8. 効果音の差し込み口

- **Decision**: `MemoryGame` に `AudioClip puchunSound` / `AudioClip pokyunSound` の Inspector 欄と `AudioSource` を持たせ、演出の開始時に、割り当てがあれば `PlayOneShot` する。シーン生成でカメラに `AudioListener` を付ける。
- **Rationale**: FR-S15。ユーザーが後で Inspector に音を入れるだけで鳴る。未設定なら何もしない。音のファイルはユーザーが用意するもので、本機能ではアセットを追加しない（Constitution VI）。
- **Alternatives considered**: コードで音を合成する（今回は範囲外と決まったので却下）。

## R9. 検証環境（unity-cli）

- **Decision**: unity-cli の Bridge（`com.akiojin.unity-cli-bridge` 0.19.1）はプロジェクトに入っているが、現在の端末には unity-cli 本体がない。unity-cli が使えるときは 001 と同じ手順で検証する。使えないときは、プロジェクトの作業用コピーで次の代替手順を使い、`verification.md` にその旨を記録する。
  - テスト：Unity をバッチモードで起動して `-runTests -testPlatform EditMode` を実行し、結果 XML の件数・合否を照合する。
  - Play 検証：作業用コピーでビルドした実行ファイルを `-batchmode` で動かし（画面にウィンドウを出さない）、カメラを画面外に描画して撮影し、公開状態をログに出力して照合する。
- **Rationale**: Constitution II・IV は「テスト件数と合否の照合」「操作と状態による実証」を求めている。手段が unity-cli でなくても、同じ根拠（件数・合否・状態・画像）を残せる。ユーザーは Editor を開いたまま作業しているため、本物のプロジェクトでバッチモードを動かさない。
- **Alternatives considered**: unity-cli 本体をインストールする（ユーザーの環境を変えるため、ユーザーの判断に委ねる）。
