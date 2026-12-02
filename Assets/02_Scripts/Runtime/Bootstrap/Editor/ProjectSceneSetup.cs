using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DefenceAI.Bootstrap.Editor
{
    public static class ProjectSceneSetup
    {
        [MenuItem("DefenceAI/Setup Intro and Main Scenes")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Exit Play mode before setting up project scenes.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scene changes before setup.");
            AssetDatabase.Refresh();
            var config = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Data/foundation-demo.json");
            if (config == null) throw new FileNotFoundException("Foundation configuration is missing.");
            CreateIfMissing(GameSceneNames.IntroPath, () =>
            {
                var root = new GameObject("AppRoot");
                var owner = root.AddComponent<FoundationBootstrap>();
                var serialized = new SerializedObject(owner);
                serialized.FindProperty("_config").objectReferenceValue = config;
                serialized.FindProperty("_initializeOnStart").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                root.AddComponent<GameEntryPoint>();
                CreateCamera("LoadingCamera", null);
            });
            CreateIfMissing(GameSceneNames.MainPath, () =>
            {
                var world = new GameObject("World");
                new GameObject("UI");
                new GameObject("Runtime").AddComponent<MainSceneBindings>();
                var lighting = new GameObject("Lighting");
                CreateCamera("Main Camera", world.transform);
                var light = new GameObject("Directional Light").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.SetParent(lighting.transform);
                light.transform.rotation = Quaternion.Euler(50, -30, 0);
            });
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(GameSceneNames.IntroPath, true),
                new EditorBuildSettingsScene(GameSceneNames.MainPath, true)
            };
            foreach (var previous in EditorBuildSettings.scenes)
            {
                if (previous.path == GameSceneNames.IntroPath || previous.path == GameSceneNames.MainPath) continue;
                string path = previous.path == "Assets/Scenes/SampleScene.unity"
                    ? "Assets/01_Scenes/Templates/SampleScene.unity" : previous.path;
                bool testScene = path.Contains("/Tests/") || path.Contains("/Templates/");
                scenes.Add(new EditorBuildSettingsScene(path, previous.enabled && !testScene));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("DefenceAI scene setup complete: 01_Intro -> 02_Main. Existing scenes were not overwritten.");
        }

        [MenuItem("DefenceAI/Use Intro as Play Start Scene")]
        public static void SetPlayStartScene()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(GameSceneNames.IntroPath);
            if (scene == null) throw new FileNotFoundException("Create the Intro scene first.");
            EditorSceneManager.playModeStartScene = scene;
        }

        private static void CreateIfMissing(string path, Action populate)
        {
            if (File.Exists(path)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var previousSetup = EditorSceneManager.GetSceneManagerSetup();
            // Only clean scenes reach this method. Restore their layout after the isolated creation.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                populate();
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Failed to save " + path);
            }
            finally
            {
                // Headless startup can have no loaded scene. Such a setup cannot be restored.
                if (Array.Exists(previousSetup, setup => setup.isLoaded && setup.isActive && !string.IsNullOrEmpty(setup.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            }
        }

        private static void CreateCamera(string name, Transform parent)
        {
            var camera = new GameObject(name).AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 10;
            camera.transform.SetParent(parent);
            camera.transform.position = new Vector3(12, 14, -10);
            camera.transform.rotation = Quaternion.Euler(45, -35, 0);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.12f, 0.16f, 0.2f);
            camera.gameObject.AddComponent<AudioListener>();
        }
    }
}
