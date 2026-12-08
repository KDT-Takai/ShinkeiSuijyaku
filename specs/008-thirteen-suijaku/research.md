# Research: 13衰弱

## R1. ルールの持ち方

- **Decision**: クラシックの `MemoryRules` に「組の判定」`PairRule { SameRank, SumThirteen }` を持たせて共有する。`SumThirteen` のときだけ、K の単独取りと「2枚目が K のとき1枚目を見せてから裏に戻す」表示待ち（`TurnPhase.ShowingReturn`）が加わる。
- **Rationale**: 手番・得点（+100／-10、0 未満にしない）・ミスの見せ方・CPU の記憶・席・結果カードがクラシックと完全に同じ（FR-T11）。別クラスにすると `GameSession`・`CpuStrategy`・テスト補助がほぼ丸ごと複製になる。
- **Alternatives considered**: `ThirteenRules : ITable` と `ThirteenSession : IMatch` を新設（006 のポーカーと同じ形）→ 違いが判定だけなのに重複が大きいため不採用。

## R2. 終了の条件

- **Decision**: 終了は「盤面のカードが全部取られた」（取得済みの枚数が52）で判定する。クラシックの「26組そろった」もこれと同値なので、両方この条件にする。
- **Rationale**: 13衰弱では K を1枚ずつ取るので「組の数」では数えられない。A↔Q、2↔J … は必ず組で取られ残り枚数が等しいので、K 以外が残れば相手も残り、行き詰まりはない（spec の Edge Cases）。
- **Alternatives considered**: 「取れる組が残っていない」判定を足す → 起こらないので不要。

## R3. 2枚目が K のとき

- **Decision**: K を取得済みにして +100、取得数 +1。1枚目は表のまま `ShowingReturn` に入り、クラシックのミスと同じ待ち時間（1.0秒）の後に裏に戻す。手番は変えず、減点しない。表示用の「ミス」イベントは出さない（`ShowingMiss` は false）。
- **Rationale**: spec FR-T08 と Assumptions（成功扱い・減点なし・見せる時間はミスと同じ）。
- **Alternatives considered**: 1枚目をすぐ裏に戻す → 何が起きたか見えないので不採用。

## R4. CPU

- **Decision**: `CpuStrategy` が `PairRule.SumThirteen` のとき：1枚目は (1) 覚えている K、(2) 覚えている中で足して13になる組の片方（位置の小さい順で決定的に）、(3) 覚えていないカード、(4) 裏のどれか。2枚目は 1枚目と足して13の覚えているカード → 覚えていないカード → 裏のどれか（FR-T14・FR-T15）。
- **Rationale**: クラシックの選び方（同じ数字の組を探す）を「足して13」に置き換えただけで、記憶・乱数・覗かない原則は同じ。
- **Alternatives considered**: 2枚目に覚えている K を優先 → 1枚目が戻るだけで得点は同じ、相手を探す方が組を減らせるので不採用。

## R5. モードと設定・保存

- **Decision**: `GameMode.Thirteen` を加える。`AppFlow` に `ThirteenSetup`（人数 2〜4、初期値はクラシックと同じ）を持たせ、`Setup` はモードに応じて返す。保存キーは `MemoryMatch.ThirteenSetup`。タイトルは4項目（0 クラシック、1 ポーカー衰弱、2 13衰弱、3 ルール）。ルール画面（タイトルから）は ←→ で3つのモードを端で止まる形で移動する。
- **Rationale**: FR-T02・FR-T03・FR-T16。既存のクラシック・ポーカーの保存内容に影響しない。
- **Alternatives considered**: クラシックと設定を共有 → spec FR-T03 が別保存のため不採用。

## R6. タイトルとルール画面の配置

- **Decision**: タイトルのパネルは4枚とも同じ大きさ 4.3×4.6、間隔 4.75（全幅 約18.6。16:9 の可視幅 約21.3 に収まる）。カードの絵は少し縮める。13衰弱のパネルは Q と A を重ねた絵、説明「足して13を取る」。ルール画面のタブは3つを等間隔に並べ、13衰弱の例は2列×2行（Q+A、7+6 ／ K、9+5）。
- **Rationale**: FR-T01・FR-T17・SC-006。
- **Alternatives considered**: 2段に並べる → タイトルの横並びの統一感がなくなるので不採用。
