# Quickstart: 神経衰弱 対戦ゲーム

## 前提

- Unity 6000.2.11f1
- unity-cli v0.19.1（`unity-cli --output json system ping` が `versionCheck: match` を返すこと）
- リポジトリ直下が Unity プロジェクト

## 1. 接続

```sh
unity-cli --output json system ping
unity-cli doctor --output json
```

## 2. シーン構築

```sh
unity-cli raw execute_menu_item --json '{"action":"execute","menuPath":"MemoryMatch/Build Scene"}'
unity-cli raw get_hierarchy --json '{}'
```

期待：`Game`、`Card_00`〜`Card_51`、`Cursor`、`Hud` が存在する（`get_hierarchy` には `"maxObjects":500` を付ける）。

## 3. テスト（EditMode）

```sh
unity-cli --output json raw run_tests --json '{"testMode":"EditMode","namespace":"MemoryMatch.Core.Tests"}'
```

期待：全テストが合格し、失敗0・スキップ0。テスト名と件数を記録する。

unity-cli が使えないときの代替（実行経路を verification.md に記録する）：

```sh
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml
```

## 4. AI プレイ検証

1. Play に入る（`unity-cli raw play_game --json '{}'` など。ツール名は `unity-cli tool list --query play` で確認）
2. `contracts/game-state.md` の状態を取得する
3. 矢印・space・r を `input_keyboard` で送る
4. 状態を再取得して、受け入れシナリオ M1〜M11 と照合する
5. Game View のスクリーンショットを取得する
6. Stop し、入力を解除する

結果は `verification.md` に「操作・期待・実際・根拠・判定（確認済み／未成立／未確認）」の形で記録する。
