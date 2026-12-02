using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DefenceAI.Bootstrap.Editor
{
    public static class FoundationSceneUtility
    {
        [MenuItem("DefenceAI/Open Foundation Test Scene")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene("Assets/01_Scenes/Tests/Foundation.unity");
        }

        [MenuItem("DefenceAI/Create Foundation Scene")]
        public static void CreateScene()
        {
            const string path = "Assets/01_Scenes/Tests/Foundation.unity";
            if (File.Exists(path))
            {
                Debug.Log("Foundation scene already exists; it was not overwritten.");
                return;
            }
            Directory.CreateDirectory("Assets/01_Scenes/Tests");
            AssetDatabase.Refresh();
            var config = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Data/foundation-demo.json");
            if (config == null) throw new FileNotFoundException("Foundation config was not imported.");
            bool hasUntitledScene = false;
            bool hasDirtyScene = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var openScene = SceneManager.GetSceneAt(i);
                hasUntitledScene |= string.IsNullOrEmpty(openScene.path);
                hasDirtyScene |= openScene.isDirty;
            }
            // Unity refuses additive creation while an untitled scene is open. Never discard user edits.
            if (hasUntitledScene && hasDirtyScene)
                throw new InvalidOperationException("Save the open untitled scene before creating the foundation scene.");
            var mode = hasUntitledScene ? NewSceneMode.Single : NewSceneMode.Additive;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, mode);
            try
            {
                var root = new GameObject("FoundationBootstrap");
                SceneManager.MoveGameObjectToScene(root, scene);
                var bootstrap = root.AddComponent<FoundationBootstrap>();
                var serialized = new SerializedObject(bootstrap);
                serialized.FindProperty("_config").objectReferenceValue = config;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Could not save foundation scene.");
            }
            finally
            {
                if (mode == NewSceneMode.Additive) EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Created " + path + ". Open and Play to inspect the session; this is not a gameplay scene.");
        }
    }
}
