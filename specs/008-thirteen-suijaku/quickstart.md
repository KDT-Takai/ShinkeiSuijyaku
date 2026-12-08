# Quickstart: 13衰弱の検証

## 前提

- Unity 6000.2.11f1、プロジェクト `ShinkeiSuijyaku`。シーン `Assets/Scenes/MemoryMatch.unity` を `MemoryMatchSceneBuilder.Build` で作り直してあること。

## 1. ロジック（EditMode）

```powershell
& "$env:LOCALAPPDATA\Unity\bin\unity.exe" test "<project>" --mode EditMode --output tests.xml --no-banner
```

期待：全テスト合格。新規の `ThirteenRulesTests`・`ThirteenCpuTests` が含まれ、既存のクラシック・ポーカーのテストも合格（SC-001・SC-003・SC-004・SC-005）。

## 2. 画面（Play モード）

| 手順 | 期待 |
|------|------|
| 起動 | タイトルに4枚のパネル（クラシック／ポーカー衰弱／13衰弱／ルール）が同じ大きさで並ぶ（T10・SC-006） |
| ←→ とクリックで 13衰弱 を選んで決定 | 見出し「13衰弱」の対戦の設定（2〜4人）に進む（T11・T12） |
| 全員 CPU で開始 | 入力なしに盤面が空になるまで進み、結果カードが出る（T9・SC-003） |
| P1 人間で開始、K をめくる | K だけ取られ +100、手番が続く（T2） |
| 合計13の2枚をめくる | 2枚とも取られ +100（T3） |
| 合計13以外 | 約1秒見せて裏に戻り -10、次の人（T4・T5） |
| 1枚目 K 以外 → 2枚目 K | K だけ取られ +100、1枚目は約1秒後に裏、同じ人（T6） |
| タイトル → ルール → 13衰弱タブ | Q+A、7+6、K、9+5 の実際のカードの例と説明（T13） |
| プレイ中に右端メニュー → ルール | 13衰弱のルール（T14） |

結果は `verification.md` に記録する。
