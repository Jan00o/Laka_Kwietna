using System;
using System.Collections.Generic;
using System.IO;
using LakaKwietna.Client.Board;
using LakaKwietna.Core.Domain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LakaKwietna.Client.EditorTools
{
    public static class BoardSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/Plansza.unity";

        [MenuItem("Łąka Kwietna/Utwórz scenę planszy")]
        public static void CreateBoardScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            BoardSandbox.ConfigureCamera(cameraObject.AddComponent<Camera>());

            var board = new GameObject("Plansza");
            var view = new GameObject("Łąka");
            view.transform.SetParent(board.transform, false);
            view.AddComponent<MeadowView>();
            board.AddComponent<BoardSandbox>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"Utworzono scenę {ScenePath} i ustawiono ją jako pierwszą w Build Profiles.");
        }

        [MenuItem("Łąka Kwietna/Zapisz podgląd planszy do PNG")]
        public static void SavePreview()
        {
            var path = ArgumentValue("-previewPath") ?? Path.GetFullPath("podglad-planszy.png");
            var meadow = BoardSandbox.CreateExampleMeadow();

            var root = new GameObject("Podgląd planszy");
            try
            {
                const int width = 1280;
                const int height = 720;
                var target = new RenderTexture(width, height, 24) { antiAliasing = 4 };

                var cameraObject = new GameObject("Kamera podglądu");
                cameraObject.transform.SetParent(root.transform, false);
                var camera = cameraObject.AddComponent<Camera>();
                BoardSandbox.ConfigureCamera(camera);
                camera.orthographicSize = 2.4f;
                camera.transform.position = new Vector3(0.6f, -0.3f, -10f);
                camera.targetTexture = target;
                camera.aspect = width / (float)height;

                var viewObject = new GameObject("Łąka");
                viewObject.transform.SetParent(root.transform, false);
                var view = viewObject.AddComponent<MeadowView>();
                view.Render(meadow, meadow.AllowedInsectPositions(InsectType.Beetle));

                // Sklep w trakcie tury: kafelek wzięty ze środkowego pola, pierwszy owad wybrany, pozostałe za drogie.
                var shop = BoardSandbox.CreateExampleShop(BoardSandbox.CreateConfig(), out _);
                shop.TakeTile(1);
                var shopView = new GameObject("Sklep").AddComponent<ShopView>();
                shopView.AttachTo(camera);
                shopView.Render(shop, new ShopViewState
                {
                    SelectedField = 1,
                    AffordableSlots = new HashSet<int> { 0 },
                    PendingSlot = 0,
                });

                camera.Render();

                var previous = RenderTexture.active;
                RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                RenderTexture.active = previous;

                File.WriteAllBytes(path, image.EncodeToPNG());
                camera.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(image);
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
                Debug.Log($"Zapisano podgląd planszy: {path}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        internal static string ArgumentValue(string name)
        {
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
