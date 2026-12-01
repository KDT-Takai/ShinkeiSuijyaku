using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>Green felt with a darker rim, sized to cover the camera view (v5, FR-030).</summary>
    public sealed class TableView : MonoBehaviour
    {
        public SpriteRenderer felt;

        void Awake()
        {
            felt.sprite = CardArt.Felt;
            Cover();
        }

        // The camera zooms with the screen shape (CameraFit), so the felt follows it every frame.
        void LateUpdate() => Cover();

        void Cover()
        {
            var cam = Camera.main;
            if (cam == null) return;
            float height = cam.orthographicSize * 2f * 1.06f;
            float width = Mathf.Max(height * cam.aspect, height * 16f / 9f) * 1.06f;
            var size = felt.sprite.bounds.size;
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 5f);
            transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
        }

        public static TableView Create()
        {
            var go = new GameObject("Table");
            var view = go.AddComponent<TableView>();
            view.felt = go.AddComponent<SpriteRenderer>();
            view.felt.sortingOrder = -100;
            return view;
        }
    }
}
