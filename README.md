# ShinkeiSuijyaku（神経衰弱）

Unity で作る、2〜4人（人間／CPU）対戦の神経衰弱です。ワークショップ資料「SPECから始めて、Unityで実証する」に沿って、GitHub Spec Kit による SDD と、EditMode テストによる TDD で開発し、unity-cli を使った AI プレイで受け入れ条件を実証しています。

## 遊び方

- Unity 6000.2.11f1 でこのフォルダを開き、`Assets/Scenes/MemoryMatch.unity` を Play する
- 操作：矢印キーでカーソル移動、Space またはマウスの左クリックでカードをめくる、R でシャッフルしてやり直す
- メニュー（タイトル・対戦の設定・あそびかた・一時停止・結果）はキーボードとマウスの両方で操作できる
  - キーボード：上下で選ぶ、左右で値を変える、Enter／Space で決定、Esc でもどる
  - マウス：乗せた行が選ばれ、クリックで決定。対戦の設定の値は右側（›）のクリックで進み、左側（‹）のクリックで戻る
  - プレイ中は右下の「メニュー」ボタン（または Esc）で一時停止メニューを開く
- 画面：上部にプレイヤーごとの色付きパネル（スコア・ペア・ミス。手番の人が光る、CPU は「考え中」）。手番が替わると中央にバナーが出る
- 演出：めくりアニメ、成立で光って「+100」、ミスで赤く揺れて「ミス -10」、クリアで結果パネル（順位・スコア）と紙吹雪
- 盤面はトランプ52枚（ジョーカーなし、13列×4行）で、最初はすべて裏向き
- 1ターンに2枚めくる
  - 同じ数字なら（スートは問わない）成立：カードは表のまま、+100点。同じ人がもう一度めくれる
  - 違う数字ならミス：-10点（0点未満にはならない）。約1秒後に裏に戻り、次の人の番になる
- 26ペアすべてがそろえばクリア。スコアが最も高い人の勝ち（同点なら引き分け）。ミスの回数に上限はない

### 対戦の構成

`Game` オブジェクトの `MemoryGame` コンポーネントで設定します。

- `Player Kinds`：2〜4席。各席を Human か Cpu にする（既定は Human, Cpu）。人間同士は1台を交代で操作する
- `Use Fixed Seed` / `Seed`：配置を固定したいときに使う

CPU が覚えているのは、誰かがめくって表になったカードだけです。同じ数字の2枚の位置がわかっていれば、それを取ります。

以前あった先バレ・保留の演出と右端の設定画面は削除しました（`specs/005-remove-pachinko/`。旧仕様 `specs/002`・`specs/003` は履歴として残しています）。

## 開発

| 成果物 | 場所 |
|---|---|
| Constitution | `.specify/memory/constitution.md` |
| 仕様・計画・タスク | `specs/001-memory-match-versus/`（spec.md, plan.md, tasks.md, research.md, data-model.md, contracts/, quickstart.md） |
| 検証記録と根拠 | `specs/001-memory-match-versus/verification.md`、`evidence/` |
| ルール（Unity 非依存） | `Assets/Scripts/Core/` |
| 表示・入力 | `Assets/Scripts/Unity/` |
| シーン生成 | メニュー `MemoryMatch/Build Scene` |
| テスト | `Assets/Tests/EditMode/` |

```sh
unity-cli --output json system ping
unity-cli --output json raw run_tests --json '{"testMode":"EditMode","namespace":"MemoryMatch.Core.Tests"}'
unity-cli raw execute_menu_item --json '{"action":"execute","menuPath":"MemoryMatch/Build Scene"}'
unity-cli --output json raw get_component_values --json '{"gameObjectName":"Game","componentType":"MemoryGame"}'
unity-cli --output json raw input_keyboard --json '{"key":"space","action":"press","holdSeconds":0.05}'
```

Unity Editor が背面にあると、Play のフレームが止まります。自動操作するときは Editor を前面に出しておくか、`verification.md` の「検証中に見つかった問題と対処」を参照してください。
