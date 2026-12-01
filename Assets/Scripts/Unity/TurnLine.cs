using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>A thin gold line that slides under the seat whose turn it is (v5, FR-029).</summary>
    public sealed class TurnLine : MonoBehaviour
    {
        public SpriteRenderer line;

        Vector3 target;
        bool placed;
        float alpha;
        bool visible = true;

        void Awake()
        {
            line.sprite = CardArt.Pixel;
        }

        public void MoveTo(Vector3 position)
        {
            target = position;
            if (!placed)
            {
                transform.position = target;
                placed = true;
            }
        }

        public void SetVisible(bool value) => visible = value;

        void Update()
        {
            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-10f * Time.deltaTime));
            alpha = Mathf.MoveTowards(alpha, visible ? 1f : 0f, Time.deltaTime * 3f);
            var c = CardArt.Gold;
            c.a = alpha;
            line.color = c;
        }

        public static TurnLine Create()
        {
            var go = new GameObject("TurnLine");
            var view = go.AddComponent<TurnLine>();
            view.line = UiText.Sprite("Line", go.transform, null, CardArt.Gold, 5);
            view.line.transform.localScale = new Vector3(4.1f, 0.035f, 1f);
            return view;
        }
    }
}
