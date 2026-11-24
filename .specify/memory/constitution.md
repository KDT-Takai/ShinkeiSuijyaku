# ShinkeiSuijyaku（神経衰弱）Constitution

## Core Principles

### I. SPEC First

- 正しさの基準は `specs/` 配下の spec.md である。spec.md に書かれていないルール・挙動を plan.md・tasks.md・実装で追加してはならない（MUST NOT）。
- 新しいルールが必要になった場合は、実装を止めて spec.md を改訂し、承認を得てから進める（MUST）。
- 開発順序は Specify → Clarify → Plan → Tasks → Analyze → Implement に固定する。

理由：AI がゲームデザイナーになってしまう事故を防ぎ、AI・テスト・レビューが同じ基準で判断できるようにするため。

### II. Test-First（NON-NEGOTIABLE）

- 実装の前に、対象タスクの失敗するテストを書く（MUST）。
- テストは unity-cli から Unity Test Runner で実行し、Red（失敗）を確認してから最小実装で Green にし、全テストを再実行して Refactor する（MUST）。
- 「テストを実行した」だけでは合格としない。テスト名・件数・合否を照合し、0件・全スキップ・開始成功のみは「未確認」として扱う（MUST）。

### III. ロジックと表示の分離

- 配置・めくる規則・ペア判定・手番・得点・状態遷移・CPU の思考は、Unity に依存しない純粋な C#（アセンブリ `MemoryMatch.Core`、`noEngineReferences: true`）に置く（MUST）。
- Unity 層（`MemoryMatch.Unity`）の責務は、カード表示・カーソル・入力・CPU 手番の時間進行に限定し、ルール判定を持たない（MUST NOT）。

理由：EditMode テストでルールを高速かつ決定的に検証するため。

### IV. 検証可能性

- 配置はシード指定で再現できる（MUST）。
- ゲーム状態（各カードの表裏・取得済み、手番プレイヤー、各プレイヤーの取得ペア数、終了・勝者）は unity-cli の `get_component_values` で読める公開フィールド名で Unity 層に公開する（MUST）。
- 受け入れシナリオは Play モードでキー入力により実証し、`verification.md` に操作・期待・実際・根拠・判定を記録する。判定は「確認済み／未成立／未確認」を区別する（MUST）。

### V. 正直さ

- 状態を直接書き換えて「動いた」ことにしない（MUST NOT）。
- 裏向きカードの絵柄データを覗いてプレイ・検証しない（MUST NOT）。検証で裏の情報が必要な場合は、固定シードの配置を spec/テストで既知のものとして扱う。
- 失敗・未確認を成功として報告しない（MUST NOT）。部分的に進んだ場合は現状を再取得してから続ける。

### VI. シンプルさ

- 外部アセットを導入しない。絵柄は色と記号で区別する（MUST）。
- パッケージ追加は Unity Test Framework（`com.unity.test-framework`）、Input System（`com.unity.inputsystem`。unity-cli のキー入力シミュレーションが Input System のデバイスに入力するため）、unity-cli の Bridge パッケージに限る（MUST）。
- 1回の作業は1タスクに絞り、変更範囲は対象タスクのファイルとシーンに限定する（SHOULD）。

## 技術的制約

- エンジン：Unity 6000.2.11f1。言語：C#。
- テスト：Unity Test Framework（EditMode をロジック、必要に応じて PlayMode）。
- Editor 操作・テスト実行・Play 検証：unity-cli（akiojin/unity-cli v0.19.1 系）。
- シーン：`Assets/Scenes/MemoryMatch.unity`。カードの GameObject 名は `Card_00` 形式の連番とする。
- リポジトリに API キー・認証情報・個人設定・`Library/` 等の生成物を含めない（`.gitignore` で除外）。

## 開発ワークフローと品質ゲート

- 各タスク完了時：コンパイルエラー 0、全テスト Green、変更ファイルの確認を行う。
- 区切りではシーンとプロジェクトを保存し、Play と入力を残さない。
- 実装完了時：受け入れシナリオすべてを AI プレイで実証し、`verification.md` を更新する。新機能追加時は既存シナリオの回帰確認を行う。
- 対応の鎖（FR → 受け入れシナリオ → テスト → タスク）を tasks.md で追跡できるようにする。

## Governance

- 本 Constitution は他のすべての慣行に優先する。spec/plan/tasks/実装が本書と矛盾する場合は本書に従う。
- 改訂は本ファイルの変更として行い、Sync Impact Report を付け、バージョンを semver で更新する（原則の削除・非互換な再定義＝MAJOR、原則・節の追加＝MINOR、文言修正＝PATCH）。
- `/speckit-plan` の Constitution Check と `/speckit-analyze` で本書への準拠を確認する。

**Version**: 1.1.0 | **Ratified**: 2026-11-24 | **Last Amended**: 2026-11-24
