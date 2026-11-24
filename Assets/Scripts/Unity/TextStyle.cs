using UnityEngine;

namespace MemoryMatch.Unity
{
    public enum FontRole { Gothic, Mincho, Serif }

    /// <summary>Applies the OS font for this text's role when the game starts (research R8, FR-031).</summary>
    [RequireComponent(typeof(TextMesh))]
    public sealed class TextStyle : MonoBehaviour
    {
        public FontRole role;

        void Awake()
        {
            UiText.Apply(GetComponent<TextMesh>(), UiText.FontFor(role));
        }
    }
}
