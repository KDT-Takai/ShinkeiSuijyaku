# Quickstart: ポーカー衰弱（006）の確認

## 前提

- Unity 6000.2.11f1、Unity CLI（`%LOCALAPPDATA%\Unity\bin\unity.exe`）。
- バッチモードのテストとシーン生成はエディタを閉じて行う（同じプロジェクトを2つ開けないため）。

## テスト

```sh
unity test <プロジェクトのパス> --mode EditMode --output results.xml
```

期待：全件 Passed。ポーカー衰弱の追加分として `PokerHandsTests`（役と境界、SC-001）、`PokerRulesTests`（めくる・勝負・バースト・終了・ひとりモード）、`PokerCpuStrategyTests`（確実な役・ペア狙い）、`PokerSessionTests`（時間・入力・観戦の速さの不変性 SC-004、全員 CPU が終了まで進む SC-003）、`AppFlowTests`・`MatchSetupTests`（モードと人数1人）がある。クラシックの既存テストもすべて通ること（SC-006）。

## シーン

メニュー `MemoryMatch/Build Scene`、またはバッチで `-executeMethod MemoryMatch.EditorTools.MemoryMatchSceneBuilder.Build`。

## 手で確かめる（spec の受け入れシナリオ）

1. Play → タイトルに「クラシック／ポーカー衰弱／あそびかた」（P15）。
2. ポーカー衰弱 → 人数 1人 → 開始。席にバースト残り 10（P1）。
3. 1枚めくる → 勝負ボタンは押せない（P2）。2枚目 → 役名が出る（P3）。
4. Enter で勝負：ペアなら取れて手番が続く（P4）、役なしならバースト（P6）。
5. マウスだけ、キーだけでそれぞれ最後まで遊べる（SC-002）。終了で得点と自己ベスト（P9）。もう一度起動しても自己ベストが残る（SC-005）。
6. 人数 2〜4・全員 CPU で観戦が最後まで進む（P14、SC-003）。
7. クラシックが今までどおり遊べる（SC-006）。画面下に操作ガイドが出ない（SC-007）。

公開状態は contracts/poker-state.md を参照。
