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
        }

        public void Show(string heading, IReadOnlyList<Row> rows)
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
                pairs[i].text = $"{row.Pairs} 組";
                places[i].color = names[i].color = scores[i].color = pairs[i].color = ink;
            }
            footer.text = "R　もう一度";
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
            view.title = UiText.Create("Title", view.card, "", 64, TextAnchor.MiddleCenter, 203, ink, FontRole.Mincho);
            view.title.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            view.subtitle = UiText.Create("Subtitle", view.card, "", 36, TextAnchor.MiddleCenter, 203, ink, FontRole.Mincho);
            view.subtitle.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            view.rule = UiText.Sprite("Rule", view.card, null, CardArt.Gold, 203);
            view.rule.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            view.rule.transform.localScale = new Vector3(6.4f, 0.025f, 1f);

            for (int i = 0; i < MaxRows; i++)
            {
                float y = 0.6f - i * 0.72f;
                view.places[i] = UiText.Create($"Place{i}", view.card, "", 54, TextAnchor.MiddleCenter, 203, ink, FontRole.Serif);
                view.places[i].transform.localPosition = new Vector3(-3.0f, y, 0f);
                view.names[i] = UiText.Create($"Name{i}", view.card, "", 38, TextAnchor.MiddleLeft, 203, ink);
                view.names[i].transform.localPosition = new Vector3(-2.3f, y, 0f);
                view.scores[i] = UiText.Create($"Score{i}", view.card, "", 50, TextAnchor.MiddleRight, 203, ink, FontRole.Serif);
                view.scores[i].transform.localPosition = new Vector3(1.9f, y, 0f);
                view.pairs[i] = UiText.Create($"Pairs{i}", view.card, "", 32, TextAnchor.MiddleRight, 203, ink);
                view.pairs[i].transform.localPosition = new Vector3(3.3f, y, 0f);
            }

            view.footer = UiText.Create("Footer", view.card, "", 30, TextAnchor.MiddleCenter, 203, new Color(ink.r, ink.g, ink.b, 0.6f), FontRole.Mincho);
            view.footer.transform.localPosition = new Vector3(0f, -2.5f, 0f);
            go.SetActive(false);
            return view;
        }
    }
}
