# 005 パチンコ演出の削除と設定画面の転用

## 背景

002（先バレ）と 003（保留）で入れたパチンコ風の演出をやめる。右端の設定画面（つまみ・スライドするパネル）は残し、神経衰弱そのものの遊び方を変える設定に使う。

## 要件

- FR-R01：先バレ（プチュン・ポキュン）、保留、カスタムモード、期待度表示と、その効果音の設定欄を削除する。2枚目は選んだらすぐ表になる
- FR-R02：設定画面は「設定」つまみのクリック、または Tab で開閉する（操作は従来どおり）。開いている間はキーが盤面に届かない
- FR-R03：「ミスしたカードを戻す速さ」を はやい 0.5秒／ふつう 1.0秒（既定）／ゆっくり 1.8秒 から選べる
- FR-R04：「ミス減点」を ON（既定、-10点）／OFF（減点なし。ミス回数は数える）で切り替えられる。次にめくるカードから反映する
- FR-R05：選んだ設定は PlayerPrefs（`MemoryMatch.FlipBack`、`MemoryMatch.MissPenalty`）に保存し、次回起動時に復元する
- FR-R06：観戦の倍速は結果を変えない（004 SC-003）。どの戻し速度でも成り立つ

## unity-cli で読める状態（`MemoryGame`）

`settingsOpen`、`settingsSelection`、`flipBackSpeed`（Fast / Normal / Slow）、`missPenalty`。先バレ・保留の項目は削除した。

## テスト

`SettingsMenuTests`、`GameSessionTests`（戻し速度・減点 ON/OFF）、`SpeedInvarianceTests`（3速度）。
