using System.Collections.Generic;
using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// The result shown on an ivory card that rises from the bottom while the table dims (v5, FR-027).
    /// No confetti.
    /// </summary>
    public sealed class ResultCardView : MonoBehaviour
    {
        const float RiseDuration = 0.6f;
        const float RestY = -0.3f;
        const float StartY = -10f;
        public const int MaxRows = 4;

        public SpriteRenderer dim;
        public Transform card;
        public SpriteRenderer paper;
        public SpriteRenderer paperShadow;
        public TextMesh title;
        public TextMesh subtitle;
        public TextMesh[] places = new TextMesh[MaxRows];
        public TextMesh[] names = new TextMesh[MaxRows];
        public TextMesh[] scores = new TextMesh[MaxRows];
        public TextMesh[] pairs = new TextMesh[MaxRows];
        public SpriteRenderer rule;
        public TextMesh footer;
        public TextMesh[] options = new TextMesh[2];
        public SpriteRenderer optionMark;

        const float OptionY = -2.95f;
        const float OptionX = 1.7f;

        float age = -1f;

        public bool Visible => age >= 0f;

        public struct Row
        {
            public int Place;
            public string Name;
            public int Score;
            public int Pairs;
            public Color Color;
        }

        void Awake()
        {
            paper.sprite = CardArt.Panel;
            paperShadow.sprite = CardArt.Panel;
            dim.sprite = CardArt.Pixel;
            rule.sprite = CardArt.Pixel;
            optionMark.sprite = CardArt.Pixel;
        }

        /// <summary>Highlights the chosen option (004 FR-T11): 0 = もう一度, 1 = タイトルへ.</summary>
        public void SetSelection(int selection)
        {
            for (int i = 0; i < options.Length; i++)
            {
                bool on = i == selection;
                options[i].color = on ? new Color32(0x8A, 0x6A, 0x22, 0xFF) : new Color(CardArt.Ink.r, CardArt.Ink.g, CardArt.Ink.b, 0.7f);
            }
            optionMark.transform.localPosition = new Vector3(selection == 0 ? -OptionX : OptionX, OptionY - 0.32f, 0f);
        }

        /// <summary>Option under a world point (0 or 1), or -1.</summary>
        public int OptionAt(Vector2 world)
        {
            if (!Visible) return -1;
            Vector2 local = world - (Vector2)card.position;
            if (Mathf.Abs(local.y - OptionY) > 0.45f) return -1;
            if (Mathf.Abs(local.x + OptionX) <= 1.4f) return 0;
            if (Mathf.Abs(local.x - OptionX) <= 1.4f) return 1;
            return -1;
        }

        /// <param name="unit">What <see cref="Row.Pairs"/> counts: 組 (classic pairs) or 役 (ポーカー衰弱 hands).</param>
        public void Show(string heading, IReadOnlyList<Row> rows, string unit = "組")
        {
            title.text = "結　果";
            subtitle.text = heading;
            for (int i = 0; i < MaxRows; i++)
            {
                bool used = i < rows.Count;
                places[i].gameObject.SetActive(used);
                names[i].gameObject.SetActive(used);
                scores[i].gameObject.SetActive(used);
                pairs[i].gameObject.SetActive(used);
                if (!used) continue;
                var row = rows[i];
                var ink = row.Place == 1 ? new Color32(0x8A, 0x6A, 0x22, 0xFF) : (Color32)CardArt.Ink;
                places[i].text = row.Place.ToString();
                names[i].text = row.Name;
                scores[i].text = row.Score.ToString();
                pairs[i].text = $"{row.Pairs} {unit}";
                places[i].color = names[i].color = scores[i].color = pairs[i].color = ink;
            }
            footer.text = "";
            SetSelection(0);
            age = 0f;
            gameObject.SetActive(true);
            Apply(0f);
        }

        public void Hide()
        {
            age = -1f;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (age < 0f) return;
            age += Time.deltaTime;
            Apply(age / RiseDuration);
        }

        void Apply(float t)
        {
            float k = Ease.OutCubic(t);
            dim.color = new Color(0f, 0f, 0f, 0.5f * k);
            card.localPosition = new Vector3(0f, Mathf.Lerp(StartY, RestY, k), 0f);
        }

        public static ResultCardView Create()
        {
            var go = new GameObject("ResultCard");
            go.transform.position = new Vector3(0f, 0f, -3f);
            var view = go.AddComponent<ResultCardView>();
            view.dim = UiText.Sprite("Dim", go.transform, null, Color.clear, 200);
            view.dim.transform.localScale = new Vector3(40f, 30f, 1f);

            view.card = new GameObject("Card").transform;
            view.card.SetParent(go.transform, false);
            view.paperShadow = UiText.Sprite("Shadow", view.card, null, new Color(0f, 0f, 0f, 0.35f), 201);
            view.paperShadow.transform.localPosition = new Vector3(0.12f, -0.18f, 0f);
            view.paper = UiText.Sprite("Paper", view.card, null, Color.white, 202);

            var ink = (Color)CardArt.Ink;
            view.title = UiText.Create("Title", view.card, "", 76, TextAnchor.MiddleCenter, 203, ink, FontRole.Mincho);
            view.title.transform.localPosition = new Vector3(0f, 2.8f, 0f);
            view.subtitle = UiText.Create("Subtitle", view.card, "", 52, TextAnchor.MiddleCenter, 203, ink, FontRole.Mincho);
            view.subtitle.transform.localPosition = new Vector3(0f, 2.0f, 0f);
            view.rule = UiText.Sprite("Rule", view.card, null, CardArt.Gold, 203);
            view.rule.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            view.rule.transform.localScale = new Vector3(8.0f, 0.03f, 1f);

            for (int i = 0; i < MaxRows; i++)
            {
                float y = 0.82f - i * 0.86f;
                view.places[i] = UiText.Create($"Place{i}", view.card, "", 64, TextAnchor.MiddleCenter, 203, ink, FontRole.Serif);
                view.places[i].transform.localPosition = new Vector3(-3.7f, y, 0f);
                view.names[i] = UiText.Create($"Name{i}", view.card, "", 50, TextAnchor.MiddleLeft, 203, ink, FontRole.Mincho);
                view.names[i].transform.localPosition = new Vector3(-2.9f, y, 0f);
                view.scores[i] = UiText.Create($"Score{i}", view.card, "", 62, TextAnchor.MiddleRight, 203, ink, FontRole.Serif);
                view.scores[i].transform.localPosition = new Vector3(2.4f, y, 0f);
                view.pairs[i] = UiText.Create($"Pairs{i}", view.card, "", 44, TextAnchor.MiddleRight, 203, ink, FontRole.Mincho);
                view.pairs[i].transform.localPosition = new Vector3(4.1f, y, 0f);
            }

            view.footer = UiText.Create("Footer", view.card, "", 44, TextAnchor.MiddleCenter, 203, new Color(ink.r, ink.g, ink.b, 0.85f), FontRole.Mincho);
            view.footer.transform.localPosition = new Vector3(0f, -2.95f, 0f);
            string[] labels = { "もう一度", "タイトルへ" };
            for (int i = 0; i < 2; i++)
            {
                view.options[i] = UiText.Create($"Option{i}", view.card, labels[i], 54, TextAnchor.MiddleCenter, 203, ink, FontRole.Mincho);
                view.options[i].transform.localPosition = new Vector3(i == 0 ? -OptionX : OptionX, OptionY, 0f);
            }
            view.optionMark = UiText.Sprite("OptionMark", view.card, null, CardArt.Gold, 203);
            view.optionMark.transform.localScale = new Vector3(2.2f, 0.04f, 1f);
            go.SetActive(false);
            return view;
        }
    }
}
