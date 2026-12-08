using UnityEditor;
using UnityEditor.SceneManagement;

namespace MemoryMatch.EditorTools
{
    /// <summary>
    /// Makes the memory-match scene the project's default in the Editor: Play always starts from it, and when the
    /// Editor opens on an empty, unsaved scene (a fresh clone has no last-opened scene) it opens it instead.
    /// A scene someone has open and saved is never replaced.
    /// </summary>
    [InitializeOnLoad]
    static class DefaultSceneLoader
    {
        const string OpenedKey = "MemoryMatch.DefaultSceneOpened";

        static DefaultSceneLoader()
        {
            EditorApplication.delayCall += Apply;
        }

        static void Apply()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MemoryMatchSceneBuilder.ScenePath);
            if (scene == null) return;
            EditorSceneManager.playModeStartScene = scene;

            // Once per Editor session, so script reloads never switch scenes under the user.
            if (SessionState.GetBool(OpenedKey, false)) return;
            SessionState.SetBool(OpenedKey, true);

            var active = EditorSceneManager.GetActiveScene();
            bool untitledAndEmpty = string.IsNullOrEmpty(active.path) && !active.isDirty && active.rootCount <= 2;
            if (untitledAndEmpty && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorSceneManager.OpenScene(MemoryMatchSceneBuilder.ScenePath);
            }
        }
    }
}
