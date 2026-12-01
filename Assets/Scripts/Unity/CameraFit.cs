using UnityEngine;

namespace MemoryMatch.Unity
{
    /// <summary>
    /// Keeps the whole table on screen at any aspect ratio (001 FR-034): the camera shows at least
    /// <see cref="HalfHeight"/> vertically and <see cref="HalfWidth"/> horizontally, zooming out on narrow screens
    /// (16:10, 4:3, a small Game view) instead of cutting off the board, the seats or the settings tab.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFit : MonoBehaviour
    {
        /// <summary>Seats, board, help line: the 16:9 layout's height.</summary>
        public const float HalfHeight = 6f;

        /// <summary>
        /// Four seats reach about ±9.0 and the board ±8.5; the closed settings tab needs 0.6 at the right edge
        /// beside the board. 9.7 leaves a small margin on both sides.
        /// </summary>
        public const float HalfWidth = 9.7f;

        Camera cam;

        void Awake()
        {
            cam = GetComponent<Camera>();
            Fit();
        }

        void Update() => Fit();

        void Fit()
        {
            if (cam == null || cam.aspect <= 0f) return;
            cam.orthographicSize = Mathf.Max(HalfHeight, HalfWidth / cam.aspect);
        }
    }
}
