using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>Thin gold outline that glides to the selected card and breathes slowly (v5, FR-030).</summary>
    public sealed class CursorView : MonoBehaviour
    {
        public SpriteRenderer frame;

        Vector3 target;
        bool hasTarget;
        bool visible = true;

        void Awake()
        {
            frame.sprite = CardArt.Cursor;
        }

        public void MoveTo(Vector3 position)
        {
            target = new Vector3(position.x, position.y, position.z - 0.05f);
            if (!hasTarget)
            {
                transform.position = target;
                hasTarget = true;
            }
        }

        public void SetVisible(bool value) => visible = value;

        void Update()
        {
            transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-22f * Time.deltaTime));
            float breathe = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f);
            var c = CardArt.Gold;
            c.a = visible ? Mathf.Lerp(0.55f, 1f, breathe) : 0f;
            frame.color = c;
        }

        public static CursorView Create()
        {
            var go = new GameObject("Cursor");
            var view = go.AddComponent<CursorView>();
            view.frame = go.AddComponent<SpriteRenderer>();
            view.frame.sortingOrder = 60;
            return view;
        }
    }
}
