# Verification: パチンコ風の保留・保留変化とカスタム設定

**環境・手順**: 002 の verification.md と同じ。unity-cli 本体はこの端末に無いため、作業用コピー（スクラッチ領域の `shot/proj`）をバッチモードで動かした**参考結果**である。ウィンドウは出していない。入力は Input System の仮想キーボードへのイベントで行い、ゲームの状態を直接書き換えていない。unity-cli での再実行は未実施（未確認）。

## 1. EditMode テスト

| 時点 | total | passed | failed | 備考 |
|---|---|---|---|---|
| 変更前（002 完了時） | 205 | 205 | 0 | |
| Red（003 のテスト追加後） | — | — | — | コンパイルエラー（`CustomMode`・`EffectProfile` が未定義）。002 では振る舞いの Red をスタブで確認したが、003 は新しい型が多いためコンパイルの Red で記録した |
| 実装後 1回目 | — | — | — | コンパイルエラー：テスト補助メソッド名 `Sakibare(int)` がクラス `Sakibare` を隠した → `SakibareOnly` に改名 |
| 実装後 2回目 | 243 | 241 | 2 | `HoryuTests.Draw_FollowsTheProfileTables(Normal,False)`・`(SakiyomiChance,False)`：外れ時の白の割合が 39.5%・39.1%（期待 45±5）。下の「問題と対処」 |
| 修正後 | 245 | 245 | 0 | `evidence/tests-final.xml`。001 の既存テストは変更なしで合格 |

## 2. 受け入れシナリオ（4人 CPU、固定シード 7、キー入力で設定）

| シナリオ | 期待 | 実際 | 根拠 | 判定 |
|---|---|---|---|---|
| H1 保留が出る | 2枚目は裏のまま、白で出る | `horyu-start`：`horyuActive=True`、`horyuColor='White'`、`heldCode=-`、`lastEffect='Horyu 39 P4'` | `evidence/state.log`、`b_horyu_White.png` | 確認済み（参考経路） |
| H2 保留変化 | 白から1段ずつ上がる | 同じ保留で White（10.98）→ Purple（11.43）→ Red（11.88）、0.45 秒刻み（timeScale 2 の Time.time）。5色すべてを撮影 | `state.log`、`b_horyu_*.png` | 確認済み（参考経路） |
| H3 判定 | 演出後に表になって判定 | `HoryuEnd Red 39 P4` の後、P4 のスコア 100 → 90（外れ）。`HoryuEnd Gold 28 P2` の後 P2 +100（当たり） | `state.log` | 確認済み（参考経路） |
| H4 期待度 | 高い色ほど当たりやすい | EditMode：当たりの基準率 10/30/60% で 20 万回ずつ抽選し、白 < 紫 < 赤 < 金 < 激アツ。Play では赤が外れ・当たり両方、金は2回とも当たり | tests-final.xml、`state.log` | 確認済み（EditMode＋参考経路） |
| H5 先バレとの組み合わせ | 先バレ → 保留の順 | `sakibare-then-horyu`：先バレの段が終わった直後に `horyuActive=True`・`White`、`horyuCount` が増える | `state.log`、`c_sakibare_then_horyu.png` | 確認済み（参考経路） |
| H6 演出中は操作できない | 盤面は変わらない、R は効く | EditMode `WhileHeld_KeysAndClicksChangeNothing_AndCpuWaits`、`Restart_DropsTheHold_AndKeepsTheCount` | tests-final.xml | 確認済み（EditMode） |
| H7 外れ・1枚目 | 保留なし | EditMode `FirstCard_IsNeverDrawn`、`NoProfile_IsOff_NoHold` | tests-final.xml | 確認済み（EditMode） |
| H8 カスタムを選ぶ | 選んだカスタムになる | Tab → ↓×4 → Space（期待度表示 ON）→ ↑ → Space で `customMode=Merihari`、↑×3 → Space で `Normal` | `state.log`、`a_settings.png` | 確認済み（参考経路） |
| H9 引き継ぎ | R・再起動で保たれる | 再起動後 `customMode=Normal`・`showExpectation=True`（R は EditMode `LoadSettings_AppliesModeAndDisplay_AndRestartKeepsThem`） | `state-relaunch.log` | 確認済み（参考経路＋EditMode）。再起動後の確認は Normal のみ（Merihari での再起動は未実施） |
| H10 設定中は盤面を操作しない | 002 S9 と同じ | 設定操作の間 `cursorIndex=0` のまま。EditMode `WhileSettingsOpen_KeysDriveTheMenuNotTheBoard` | `state.log`、tests-final.xml | 確認済み |
| H11 数字の表示 | 色に応じた期待度 | 激アツの保留の右に `98%` | `b_horyu_Gekiatsu.png` ほか | 確認済み（参考経路） |
| H12 OFF | 数字が出ない | 期待度表示 OFF での撮影は未実施（コード上は ON のときだけ表示） | — | 未確認 |
| H13 引き継ぎ | ON／OFF が保たれる | 再起動後 `showExpectation=True` | `state-relaunch.log` | 確認済み（参考経路） |

### 成功基準

| SC | 結果 |
|---|---|
| SC-001 | 上表のとおり。H12 は未確認、unity-cli での再実行は未実施 |
| SC-002・SC-006 | EditMode `Off_AllCpuGame_NoSakibareNoHold`（OFF で1ゲーム、先バレ・保留0回）。001 の既存テストは変更なしで合格 |
| SC-003 | EditMode `Draw_FollowsTheProfileTables`（各カスタム・当たり／外れ、約4000回以上の保留）、`Merihari_NeverShowsGekiatsuOnAMiss`（2万回） |
| SC-004 | EditMode `HigherColours_HitMoreOften`（基準率 10/30/60%、標準・メリハリ） |
| SC-005 | 演出中の `heldCode=-`（state.log の全 `horyu-start`・`colour-*`）。最終色は保留の終了まで `lastHoryu` に出ない（EditMode `Hold_KeepsTheCardFaceDown_AndRisesFromWhite` の `HasLastHoryu=false`） |
| SC-007 | 激アツでも 2.3 秒（EditMode `Duration_PerFinalColour`） |

## 3. 検証中に見つかった問題と対処

| 問題 | 原因 | 対処 |
|---|---|---|
| 外れ時の保留で白の割合が期待より低い（約39%、期待 45%） | 同じ xorshift の乱数を2回続けて引くと相関があり、「発生する（小さい値）」の直後の色の抽選が偏った | 1回の抽選（0〜99999）を、上位で発生、下3桁で色に分けて使うように変更。外れ時の検証回数も約4000回の保留が得られる数に増やした。002 の先バレ（種類の抽選）にも同じ偏りがないかテストを追加し、偏りがないことを確認した（`Draw_AtLowRates_StillPicksPuchunAndPokyunAboutEqually`） |
| テストのコンパイルエラー | テスト補助メソッド `Sakibare(int)` がクラス名 `Sakibare` を隠した | 補助メソッドを `SakibareOnly` に改名 |
| 検証で作った保存値 | 実行ファイル用の PlayerPrefs に `MemoryMatch.Custom`・`MemoryMatch.ShowExpectation` が残る | 検証後に、その2つの値だけを削除した |

## 4. デバッグテスト（2026-12-01、v9 の調整後）

| 項目 | 結果 |
|---|---|
| EditMode テスト | 252 件すべて合格（`HoryuInGameTests` を追加） |
| 通し確認（実行ファイル、バッチモード、P1 は人間役のボットがキー入力、P2〜P4 は CPU） | 5カスタム × 2ゲーム。毎フレームの検査（演出中の2枚目が裏のまま、演出中に盤面の入力が効かない、保留の色が下がらない、公開される最終色＝最後に見せた色、成立数の合計、得点が負にならない、OFF で演出が出ない）で違反 0、例外・エラーのログ 0。演出中の入力の検査は約4.8万回。演出中の R と設定画面の開閉も確認 |
| 実際の対戦での保留の色の割合（ノーマル、CPU 4人×60ゲーム、保留 726 回） | 当たり時：白 5.5／紫 19.2／赤 29.7／金 32.3／激アツ 13.3%（表 5／20／30／30／15%）。外れ時：白 42.3／紫 33.3／赤 17.9／金 6.5／激アツ 0.0%（表 45／35／15／4.8／0.2%） |
| 気づいた点 | 通し確認のノーマルでは保留 21 回中 9 回が激アツだったが、上の 726 回の集計では表どおりのため、少ない回数による偏りと判断した |

