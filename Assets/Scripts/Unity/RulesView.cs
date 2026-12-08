using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The body of the rules screen (007 FR-E06): a short explanation and one row per hand with real example cards,
    /// its name and its points. Lives inside the menu cover; the heading and もどる row belong to <see cref="MenuView"/>.
    /// Example cards are built with the scene (like the table cards), so their Awake sees every part.
    /// </summary>
    public sealed class RulesView : MonoBehaviour
    {
        const int Order = 123;
        const int MaxRows = 8;
        const int MaxCards = 5;
        const float Gap = 0.4f;
        // Poker: two columns of four rows of up to five small cards. Classic: two rows of two full-size cards.
        const float PokerScale = 0.75f;
        const float PokerRowStep = 1.6f;
        static readonly float[] PokerColumns = { -8.9f, 0.5f };
        const float ClassicScale = 1f;
        const float ClassicRowStep = 2.3f;
        const float ClassicLeft = -5.2f;
        // 13衰弱: two columns of two rows of up to two full-size cards (008 FR-T17).
        static readonly float[] ThirteenColumns = { -9.4f, 0.6f };

        struct Example
        {
            public string Title;
            public string Detail;
            public string[] Cards;
        }

        static readonly Example[] PokerExamples =
        {
            Hand(PokerHand.OnePair, "同じ数字2枚", "S7", "H7"),
            Hand(PokerHand.ThreeOfAKind, "同じ数字3枚", "S9", "H9", "D9"),
            Hand(PokerHand.TwoPair, "2枚ずつ2組", "SK", "HK", "D4", "C4"),
            Hand(PokerHand.FourOfAKind, "同じ数字4枚", "SA", "HA", "DA", "CA"),
            Hand(PokerHand.Straight, "数字が5つ続く", "H5", "S6", "D7", "C8", "H9"),
            Hand(PokerHand.Flush, "同じマーク5枚", "D2", "D6", "D9", "DJ", "DK"),
            Hand(PokerHand.FullHouse, "3枚＋2枚", "SQ", "HQ", "DQ", "C3", "S3"),
            Hand(PokerHand.StraightFlush, "同じマークで連続", "S10", "SJ", "SQ", "SK", "SA"),
        };

        static readonly Example[] ClassicExamples =
        {
            new Example { Title = "そろった　+100 点", Detail = "同じ数字ならマークは違ってよい。続けてめくれる", Cards = new[] { "S7", "H7" } },
            new Example { Title = "ミス　-10 点", Detail = "違う数字。裏に戻って次の人の番", Cards = new[] { "S7", "DK" } },
        };

        static readonly Example[] ThirteenExamples =
        {
            new Example { Title = "足して13　+100 点", Detail = "Q は 12、A は 1。続けてめくれる", Cards = new[] { "DQ", "SA" } },
            new Example { Title = "K は1枚で取れる　+100 点", Detail = "2枚目に出たら K だけ取り、1枚目は裏へ", Cards = new[] { "HK" } },
            new Example { Title = "足して13　+100 点", Detail = "マークは違ってよい", Cards = new[] { "C7", "H6" } },
            new Example { Title = "ミス　-10 点", Detail = "足して14。裏に戻って次の人の番", Cards = new[] { "S9", "D5" } },
        };

        const string ThirteenIntro =
            "カードをめくり、足して13になる2枚を取ります。A は 1、J は 11、Q は 12、K は 13。\n" +
            "全部取ったら終わり。点数がいちばん高い人の勝ちです。";

        const string PokerIntro =
            "1枚ずつ5枚までめくり、めくったカード全部で役ができたら「勝負」で取れます。取ったら続けてめくれます。\n" +
            "役がないのに勝負するか、5枚めくって役がなければバースト。カードは裏に戻ります。\n" +
            "A は 2 の前にも K の後にも置けます（K-A-2 とは続きません）。ひとりで遊ぶときはバースト10回まで。";

        const string ClassicIntro =
            "52枚のトランプを裏向きに並べ、1回の手番で2枚めくります。\n" +
            "26組すべてそろったら終わり。点数がいちばん高い人の勝ちです。";

        // Mode tabs, shown when the rules were opened from the title (any mode can be read).
        const int TabCount = AppFlow.ModeCount;
        const float TabStep = 4.6f;
        const float TabY = 5.05f;
        static readonly string[] TabNames = { "クラシック", "ポーカー衰弱", "13衰弱" };
        public TextMesh[] tabs = new TextMesh[TabCount];
        public SpriteRenderer tabLine;

        public TextMesh intro;
        public TextMesh[] titles = new TextMesh[MaxRows];
        public TextMesh[] details = new TextMesh[MaxRows];

        public CardView[] cards = new CardView[MaxRows * MaxCards];

        static Example Hand(PokerHand hand, string shape, params string[] codes) => new Example
        {
            Title = PokerHands.DisplayName(hand),
            Detail = $"{PokerHands.Points(hand)} 点　{shape}",
            Cards = codes,
        };

        public void Hide() => gameObject.SetActive(false);

        void Awake() => tabLine.sprite = CardArt.Pixel;

        /// <summary>Tab under a world point while the tabs are shown, or null.</summary>
        public GameMode? TabAt(Vector2 world)
        {
            if (!gameObject.activeInHierarchy || !tabs[0].gameObject.activeSelf) return null;
            var local = world - (Vector2)transform.position;
            if (Mathf.Abs(local.y - TabY) > 0.5f) return null;
            for (int t = 0; t < TabCount; t++)
            {
                if (Mathf.Abs(local.x - TabPos(t)) <= TabStep / 2f) return (GameMode)t;
            }
            return null;
        }

        static float TabPos(int t) => (t - (TabCount - 1) / 2f) * TabStep;

        public void Show(GameMode mode, bool withTabs)
        {
            gameObject.SetActive(true);
            for (int t = 0; t < TabCount; t++)
            {
                tabs[t].gameObject.SetActive(withTabs);
                tabs[t].color = (int)mode == t ? (Color)CardArt.Gold : new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.55f);
            }
            tabLine.enabled = withTabs;
            tabLine.transform.localPosition = new Vector3(TabPos((int)mode), TabY - 0.5f, 0f);
            bool poker = mode == GameMode.Poker;
            bool thirteen = mode == GameMode.Thirteen;
            var examples = poker ? PokerExamples : thirteen ? ThirteenExamples : ClassicExamples;
            intro.text = poker ? PokerIntro : thirteen ? ThirteenIntro : ClassicIntro;

            // Poker: two columns of four. 13衰弱: two columns of two. Classic: one column of two.
            int perColumn = poker ? MaxRows / 2 : thirteen ? 2 : MaxRows;
            int slots = poker ? MaxCards : 2;
            float scale = poker ? PokerScale : ClassicScale;
            float step = CardView.Width * scale + 0.07f;
            float top = poker ? 2.3f : 1.6f;
            for (int row = 0; row < MaxRows; row++)
            {
                bool used = row < examples.Length;
                titles[row].gameObject.SetActive(used);
                details[row].gameObject.SetActive(used);
                for (int c = 0; c < MaxCards; c++) cards[row * MaxCards + c].gameObject.SetActive(used && c < examples[row].Cards.Length);
                if (!used) continue;

                float cellLeft = poker ? PokerColumns[row / perColumn]
                    : thirteen ? ThirteenColumns[row / perColumn] : ClassicLeft;
                float y = top - row % perColumn * (poker ? PokerRowStep : ClassicRowStep);
                var ex = examples[row];
                // Cards sit right-aligned against the text, so short hands stay next to their name.
                float textX = cellLeft + slots * step + Gap;
                int n = ex.Cards.Length;
                for (int c = 0; c < n; c++)
                {
                    var card = cards[row * MaxCards + c];
                    card.transform.localScale = new Vector3(scale, scale, 1f);
                    card.transform.localPosition = new Vector3(textX - Gap - (n - c) * step + step / 2f, y, 0f);
                    card.ShowStill(Id(ex.Cards[c]), Order);
                }
                titles[row].text = ex.Title;
                titles[row].transform.localPosition = new Vector3(textX, y + 0.27f, 0f);
                details[row].text = ex.Detail;
                details[row].transform.localPosition = new Vector3(textX, y - 0.33f, 0f);
            }
        }

        // "SA", "H10", "DK" → card id.
        public static int Id(string code)
        {
            int suit = "SHDC".IndexOf(code[0]);
            string rank = code.Substring(1);
            int r = rank == "A" ? 1 : rank == "J" ? 11 : rank == "Q" ? 12 : rank == "K" ? 13 : int.Parse(rank);
            return Card.Id(suit, r);
        }

        public static RulesView Create(Transform parent)
        {
            var go = new GameObject("Rules");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<RulesView>();
            view.intro = UiText.Create("Intro", go.transform, "", 52, TextAnchor.UpperCenter, Order, CardArt.TextSoft, FontRole.Mincho);
            view.intro.transform.localPosition = new Vector3(0f, 4.35f, 0f);
            view.intro.lineSpacing = 1.25f;
            for (int t = 0; t < TabCount; t++)
            {
                view.tabs[t] = UiText.Create($"Tab{t}", go.transform, TabNames[t], 80, TextAnchor.MiddleCenter, Order, CardArt.TextSoft, FontRole.Mincho);
                view.tabs[t].transform.localPosition = new Vector3(TabPos(t), TabY, 0f);
            }
            view.tabLine = UiText.Sprite("TabLine", go.transform, null, CardArt.Gold, Order);
            view.tabLine.transform.localScale = new Vector3(3.2f, 0.04f, 1f);
            for (int i = 0; i < MaxRows; i++)
            {
                view.titles[i] = UiText.Create($"Title{i}", go.transform, "", 68, TextAnchor.MiddleLeft, Order, CardArt.Gold, FontRole.Mincho);
                view.details[i] = UiText.Create($"Detail{i}", go.transform, "", 54, TextAnchor.MiddleLeft, Order, CardArt.TextSoft, FontRole.Mincho);
            }
            for (int i = 0; i < view.cards.Length; i++)
            {
                var card = CardView.Create($"Example{i}", Vector3.zero);
                card.transform.SetParent(go.transform, false);
                view.cards[i] = card;
            }
            go.SetActive(false);
            return view;
        }
    }
}
