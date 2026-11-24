using MemoryMatch.Core;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// A player's place at the table (v5, FR-028): colour dot, name, kind, serif score that counts
    /// up and down, misses, and the pile of won cards. No boxes.
    /// </summary>
    public sealed class SeatView : MonoBehaviour
    {
        const float CountDuration = 0.45f;
        const int PileLayers = 6;
        static readonly string[] SuitGlyphs = { "♠", "♥", "♦", "♣" };

        public SpriteRenderer dot;
        public TextMesh title;
        public TextMesh score;
        public TextMesh misses;
        public TextMesh status;
        public Transform pile;
        public SpriteRenderer[] pileCards = new SpriteRenderer[PileLayers];
        public TextMesh pileTop;
        public TextMesh pileCount;

        int shownScore;
        int fromScore;
        int targetScore;
        float countTime = -1f;
        int pileCardsCount;
        int lastPileCard = -1;
        bool current;

        public int PilePairs => pileCardsCount / 2;

        /// <summary>Where a won card should land.</summary>
        public Vector3 PileAnchor => pile.position + new Vector3(0.018f * Mathf.Min(pileCardsCount, PileLayers - 1), 0.018f * Mathf.Min(pileCardsCount, PileLayers - 1), 0f);

        void Awake()
        {
            foreach (var r in pileCards) r.sprite = CardArt.Face;
            dot.sprite = CardArt.Pixel;
            ResetPile();
        }

        public void Set(Color color, string name, string kind, int scoreValue, int missCount, bool isCurrent, bool isThinking)
        {
            current = isCurrent;
            dot.color = color;
            title.text = $"{name}　<color=#{ColorUtility.ToHtmlStringRGB(color)}>{kind}</color>";
            misses.text = $"ミス {missCount}";
            if (scoreValue != targetScore)
            {
                fromScore = shownScore;
                targetScore = scoreValue;
                countTime = 0f;
            }
            if (!isCurrent) status.text = "";
            else status.text = isThinking ? "考え中" + new string('.', 1 + (int)(Time.time * 2.5f) % 3) : "あなたの番";
        }

        public void AddToPile(int card)
        {
            pileCardsCount++;
            lastPileCard = card;
            DrawPile();
        }

        public void ResetPile()
        {
            pileCardsCount = 0;
            lastPileCard = -1;
            shownScore = fromScore = targetScore = 0;
            countTime = -1f;
            score.text = "0";
            DrawPile();
        }

        void DrawPile()
        {
            int layers = Mathf.Min(pileCardsCount, PileLayers);
            for (int i = 0; i < pileCards.Length; i++)
            {
                pileCards[i].enabled = i < layers;
                pileCards[i].transform.localPosition = new Vector3(0.018f * i, 0.018f * i, 0f);
            }
            pileTop.gameObject.SetActive(lastPileCard >= 0);
            if (lastPileCard >= 0)
            {
                pileTop.text = Card.RankLabel(lastPileCard) + "\n" + SuitGlyphs[Card.Suit(lastPileCard)];
                pileTop.color = Card.IsRed(lastPileCard) ? CardArt.CardRed : CardArt.Ink;
                pileTop.transform.localPosition = new Vector3(0.018f * (layers - 1), 0.018f * (layers - 1), 0f);
            }
            pileCount.text = pileCardsCount == 0 ? "" : $"{pileCardsCount / 2} 組";
        }

        void Update()
        {
            if (countTime >= 0f)
            {
                countTime += Time.deltaTime;
                float t = countTime / CountDuration;
                shownScore = ArtMath.CountUp(fromScore, targetScore, t);
                if (t >= 1f) countTime = -1f;
                score.text = shownScore.ToString();
            }
            float a = current ? 1f : 0.62f;
            var soft = CardArt.TextSoft;
            title.color = new Color(soft.r, soft.g, soft.b, a);
            score.color = new Color(soft.r, soft.g, soft.b, current ? 1f : 0.8f);
            misses.color = new Color(soft.r, soft.g, soft.b, 0.55f);
        }

        public static SeatView Create(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<SeatView>();

            view.dot = UiText.Sprite("Dot", go.transform, null, Color.white, 5);
            view.dot.transform.localPosition = new Vector3(-1.62f, 0.47f, 0f);
            view.dot.transform.localScale = new Vector3(0.11f, 0.11f, 1f);

            view.title = UiText.Create("Title", go.transform, "", 34, TextAnchor.MiddleLeft, 5, CardArt.TextSoft);
            view.title.richText = true;
            view.title.transform.localPosition = new Vector3(-1.48f, 0.47f, 0f);
            view.status = UiText.Create("Status", go.transform, "", 30, TextAnchor.MiddleRight, 5, CardArt.Gold, FontRole.Mincho);
            view.status.transform.localPosition = new Vector3(1.75f, 0.47f, 0f);
            view.score = UiText.Create("Score", go.transform, "0", 84, TextAnchor.MiddleLeft, 5, CardArt.TextSoft, FontRole.Serif);
            view.score.transform.localPosition = new Vector3(-1.66f, -0.12f, 0f);
            view.misses = UiText.Create("Misses", go.transform, "", 28, TextAnchor.MiddleLeft, 5, CardArt.TextSoft);
            view.misses.transform.localPosition = new Vector3(-1.62f, -0.62f, 0f);

            view.pile = new GameObject("Pile").transform;
            view.pile.SetParent(go.transform, false);
            view.pile.localPosition = new Vector3(1.25f, -0.12f, 0f);
            view.pile.localScale = new Vector3(0.5f, 0.5f, 1f);
            for (int i = 0; i < PileLayers; i++)
            {
                view.pileCards[i] = UiText.Sprite($"PileCard{i}", view.pile, null, Color.white, 6 + i);
            }
            view.pileTop = UiText.Create("PileTop", view.pile, "", 64, TextAnchor.MiddleCenter, 6 + PileLayers, CardArt.Ink, FontRole.Serif);
            view.pileCount = UiText.Create("PileCount", go.transform, "", 28, TextAnchor.MiddleCenter, 5, CardArt.TextSoft);
            view.pileCount.transform.localPosition = new Vector3(1.25f, -0.62f, 0f);
            return view;
        }
    }
}
