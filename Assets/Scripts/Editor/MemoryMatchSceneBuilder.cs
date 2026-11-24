using MemoryMatch.Core;
using MemoryMatch.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MemoryMatch.EditorTools
{
    /// <summary>Builds Assets/Scenes/MemoryMatch.unity from scratch (v5 card table). Running it twice gives the same scene.</summary>
    public static class MemoryMatchSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MemoryMatch.unity";

        const float SpacingX = 1.0f;
        const float SpacingY = 1.4f;
        const float BoardOffsetY = -1.0f;

        [MenuItem("MemoryMatch/Build Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 6.0f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CardArt.FeltEdge;
            camera.transform.position = new Vector3(0f, 0f, -10f);

            TableView.Create();
            var game = new GameObject("Game").AddComponent<MemoryGame>();

            var cards = new CardView[Board.CardCount];
            for (int i = 0; i < Board.CardCount; i++)
            {
                int column = i % Board.Columns;
                int row = i / Board.Columns;
                var position = new Vector3(
                    (column - (Board.Columns - 1) / 2f) * SpacingX,
                    ((Board.Rows - 1) / 2f - row) * SpacingY + BoardOffsetY,
                    0f);
                cards[i] = CardView.Create($"Card_{i:00}", position);
            }

            var seatRoot = new GameObject("Seats").transform;
            var seats = new SeatView[MemoryRules.MaxPlayers];
            for (int i = 0; i < seats.Length; i++) seats[i] = SeatView.Create($"Seat_P{i + 1}", seatRoot);

            var info = UiText.Create("Info", null, "", 30, TextAnchor.MiddleCenter, 5,
                new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.7f), FontRole.Mincho);
            info.transform.position = new Vector3(0f, 3.25f, 0f);

            var help = UiText.Create("Help", null, "Arrows: move   Space: flip   R: restart", 28, TextAnchor.LowerCenter, 5,
                new Color(CardArt.TextSoft.r, CardArt.TextSoft.g, CardArt.TextSoft.b, 0.5f));
            help.transform.position = new Vector3(0f, -5.65f, 0f);

            game.cards = cards;
            game.cursor = CursorView.Create();
            game.seats = seats;
            game.turnLine = TurnLine.Create();
            game.resultCard = ResultCardView.Create();
            game.info = info;
            game.help = help;

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"[MemoryMatch] Scene built: {ScenePath}");
        }
    }
}
