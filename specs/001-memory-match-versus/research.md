# Research: 神経衰弱 対戦ゲーム

## R1. unity-cli からのキー入力と、ゲーム側の入力の読み方

- **Decision**: ゲームの入力は Input System（`com.unity.inputsystem` 1.14.2、Editor 同梱）で、コード内で生成した `InputAction`（`<Keyboard>/space` などへのバインド）の `performed` を使って受け取る。Player Settings の Active Input Handling は Both（2）にする。
- **Rationale**: unity-cli の `input_keyboard` は、Bridge が仮想キーボード `UnityCliVirtualKeyboard` に `InputState.Change` で状態を書き込む方式。旧 Input Manager の `Input.GetKeyDown` には届かない。実機で確認したところ、`Keyboard.current.xKey.wasPressedThisFrame` でも反応しなかった（2026-11-24、Play 検証時）。InputAction ならすべてのキーボードにバインドされ、Bridge のコメントにあるとおり action monitor に通知が届く。`press` は `holdSeconds` を付けて送る。
- **Alternatives considered**: 旧 `Input.GetKeyDown`（シミュレーション入力が届かず AI プレイ検証できないので不採用）、`PlayerInput` + `.inputactions` アセット（3キーには過剰なので不採用）。

## R2. 時間に依存する振る舞い（確認待ち約1秒・CPU 間隔約0.6秒）のテスト方法

- **Decision**: 時間の経過は Core の `GameSession.Tick(float deltaSeconds)` で受け取り、Unity 層は `Time.deltaTime` を渡すだけにする。
- **Rationale**: EditMode テストから `Tick(0.5f)` のように時間を進め、確認待ちの解除や CPU の手を決定的に検証できる（原則 II・III）。
- **Alternatives considered**: MonoBehaviour のコルーチン（PlayMode テストが必要で遅く、非決定的になるので不採用）。

## R3. シード付き乱数

- **Decision**: Core に独自の xorshift32 乱数 `DeterministicRandom` を実装する。配置は Fisher–Yates でシャッフルする。CPU の「未見カードからの選択」と R による再シャッフルも、同じゲームの乱数列を使う。
- **Rationale**: `System.Random` の数列はランタイム実装に依存しうるが、独自実装なら Unity のバージョンや Mono/IL2CPP の違いに関係なく、FR-003 と M11 を保証できる。
- **Alternatives considered**: `System.Random`、`UnityEngine.Random`（Core が Unity に依存するので不可）。

## R4. 外部アセットなしでの表示

- **Decision**: カードは実行時に生成した 1×1 の白い Texture2D から作った Sprite を `SpriteRenderer` で色付けして表示し、絵柄は `TextMesh`（組み込みフォント `LegacyRuntime.ttf`）の英字 A〜H と8色の組み合わせで表す。HUD も `TextMesh` を使う。
- **Rationale**: 原則 VI（外部アセット禁止）を満たし、UGUI を使わなくても `get_component_values` と Game View の画像で状態を確認できる。
- **Alternatives considered**: UGUI Canvas（使えるが、ワールド座標の TextMesh の方がシーン構成が単純なので不採用）。

## R5. シーン構築の再現性

- **Decision**: Editor スクリプト `MemoryMatchSceneBuilder`（メニュー `MemoryMatch/Build Scene`）で `Assets/Scenes/MemoryMatch.unity` を作る。unity-cli の `execute_menu_item` で実行し、`get_hierarchy` で Card_00〜Card_51 を確認する。
- **Rationale**: unity-cli 経由でシーンを作り、結果を実物（Hierarchy）で確かめられる。何度実行しても同じシーンになる。
- **Alternatives considered**: unity-cli で GameObject を1つずつ作成する方法（16枚＋HUD で手順が長く、途中で失敗したときに部分状態が残りやすいので不採用）。

## R6. テスト実行

- **Decision**: Unity Test Framework 1.6.0（Editor 同梱）を使い、EditMode テストを `unity-cli raw run_tests --json '{"testMode":"EditMode"}'` で実行する。unity-cli が使えない間は、Unity の batchmode `-runTests -testPlatform EditMode` で同じテストを実行し、どちらの経路で実行したかを記録する。
- **Rationale**: 原則 II。経路を記録しておけば、unity-cli で検証したかどうかを偽らずに済む（原則 V）。

## R7. 演出と UI（v4）

- **Decision**: 演出は Unity 層の MonoBehaviour が、時間を基準に自前で補間して描く（拡大縮小・色・位置）。紙吹雪は小さな Sprite を実行時に生成して動かす。「何が起きたか」は、Core の `BoardEventDetector` が状態の差分から取り出す。
- **Rationale**: パッケージや外部アセットを増やさずに済む（Constitution VI）。イベントの検出は Unity に依存しないので EditMode でテストできる（Constitution II・III）。ルール側は何も変えないので、M1〜M11 の結果は変わらない。
- **Alternatives considered**: DOTween などのライブラリ（パッケージが増えるので不採用）、Animator やアニメーションクリップ（アセットが増えるので不採用）、ParticleSystem（紙吹雪程度なら Sprite で足りるので不採用）。

## R8. 日本語フォント（v4）

- **Decision**: `Font.CreateDynamicFontFromOSFont` で OS のフォント（Yu Gothic UI → Meiryo → MS Gothic → Arial の順に試す）を実行時に読み込み、すべての TextMesh に設定する。読み込めなかった場合は組み込みの LegacyRuntime.ttf を使う。
- **Rationale**: 組み込みフォントには日本語の字形がない。OS フォントならプロジェクトにアセットを追加せずに済む。
