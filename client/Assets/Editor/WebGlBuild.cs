using System.IO;
using LakaKwietna.Client.Board;
using LakaKwietna.Client.Game;
using LakaKwietna.Client.Network;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LakaKwietna.Client.EditorTools
{
    public static class WebGlBuild
    {
        public const string TestScenePath = "Assets/Scenes/TestPolaczenia.unity";

        public const string GameScenePath = "Assets/Scenes/Gra.unity";

        public const string Template = "PROJECT:LakaKwietna";

        private const string DefaultOutput = "../src/LakaKwietna.Server/wwwroot";

        [MenuItem("Łąka Kwietna/Utwórz scenę testu połączenia")]
        public static void CreateConnectionTestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.22f, 0.18f);
            camera.orthographic = true;

            new GameObject("Test połączenia").AddComponent<ConnectionTest>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, TestScenePath);
            Debug.Log($"Utworzono scenę {TestScenePath}.");
        }

        [MenuItem("Łąka Kwietna/Zbuduj test połączenia (WebGL)")]
        public static void BuildConnectionTest()
        {
            if (!File.Exists(TestScenePath))
            {
                CreateConnectionTestScene();
            }

            Build(TestScenePath, "test połączenia");
        }

        [MenuItem("Łąka Kwietna/Utwórz scenę gry")]
        public static void CreateGameScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            BoardSandbox.ConfigureCamera(camera);

            var game = new GameObject("Gra");
            var view = new GameObject("Łąka");
            view.transform.SetParent(game.transform, false);
            view.AddComponent<MeadowView>();
            game.AddComponent<GameApp>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, GameScenePath);
            Debug.Log($"Utworzono scenę {GameScenePath}.");
        }

        [MenuItem("Łąka Kwietna/Zbuduj grę (WebGL)")]
        public static void BuildGame()
        {
            if (!File.Exists(GameScenePath))
            {
                CreateGameScene();
            }

            Build(GameScenePath, "gra");
        }

        private static void Build(string scenePath, string what)
        {
            var output = Path.GetFullPath(BoardSceneSetup.ArgumentValue("-buildPath") ?? DefaultOutput);
            PlayerSettings.WebGL.template = Template;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"Build WebGL nie powiódł się ({summary.result}, błędów: {summary.totalErrors}).");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }

                return;
            }

            Debug.Log($"Zbudowano WebGL ({what}): {output} ({summary.totalSize / 1024} KB, {summary.totalTime:mm\\:ss}).");
        }
    }
}
