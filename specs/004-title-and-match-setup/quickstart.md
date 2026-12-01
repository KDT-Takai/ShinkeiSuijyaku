# Quickstart: タイトル・対戦設定・メニューの検証

[contracts/app-state.md](contracts/app-state.md)、[data-model.md](data-model.md) を参照。002 research R9 の代替手順（作業用コピー、バッチモード、ウィンドウなし、キー入力のみ）で行う。検証で作った `PlayerPrefs` は前後に削除する。

1. EditMode テスト：`MatchSetupTests`、`AppFlowTests`、`SpeedInvarianceTests` を含め全件合格。
2. Play：起動 → `screen=Title` → Enter → `Setup` → 人数を 3、全席 CPU、強さ 弱い、速さ 4倍 → 開始 → `spectating=true`・`speed=4` で入力なしに終了まで進む（T1〜T4、SC-002）。
3. 対戦中 Esc → `Paused`、数秒待って盤面・得点が変わらない（SC-004）→ つづける／やり直す／タイトルへ（T7〜T10）。
4. 結果カードで もう一度／タイトルへ（T11）。
5. タイトル・設定・一時停止を 16:9・16:10・4:3 で撮影（SC-005）。
