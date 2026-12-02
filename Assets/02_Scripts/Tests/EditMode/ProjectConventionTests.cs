using System;
using System.IO;
using DefenceAI.Bootstrap;
using NUnit.Framework;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DefenceAI.Tests
{
    public sealed class ProjectConventionTests
    {
        [Test]
        public void BuildStartsAtIntroAndMainWhileTestScenesAreDisabled()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.That(scenes.Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(scenes[0].path, Is.EqualTo(GameSceneNames.IntroPath));
            Assert.That(scenes[1].path, Is.EqualTo(GameSceneNames.MainPath));
            Assert.That(scenes[0].enabled && scenes[1].enabled, Is.True);
            foreach (var scene in scenes)
            {
                Assert.That(File.Exists(scene.path), Is.True, scene.path);
                if (scene.path.Contains("/Tests/") || scene.path.Contains("/Templates/"))
                    Assert.That(scene.enabled, Is.False, scene.path);
            }
            Assert.That(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Data/foundation-demo.json"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/01_Scenes/Tests/Foundation.unity"), Is.Not.Null);
            Assert.That(Directory.Exists("Assets/_Game"), Is.False);
        }

        [Test]
        public void ProductScenesSeparateSessionOwnershipFromSceneBindings()
        {
            var intro = EditorSceneManager.OpenPreviewScene(GameSceneNames.IntroPath);
            try
            {
                int owners = 0;
                int entries = 0;
                foreach (var root in intro.GetRootGameObjects())
                {
                    entries += root.GetComponentsInChildren<GameEntryPoint>(true).Length;
                    foreach (var owner in root.GetComponentsInChildren<FoundationBootstrap>(true))
                    {
                        owners++;
                        var serialized = new SerializedObject(owner);
                        Assert.That(serialized.FindProperty("_config").objectReferenceValue, Is.Not.Null);
                        Assert.That(serialized.FindProperty("_initializeOnStart").boolValue, Is.False);
                    }
                }
                Assert.That(owners, Is.EqualTo(1));
                Assert.That(entries, Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(intro); }

            var main = EditorSceneManager.OpenPreviewScene(GameSceneNames.MainPath);
            try
            {
                int bindings = 0;
                foreach (var root in main.GetRootGameObjects())
                {
                    Assert.That(root.GetComponentsInChildren<FoundationBootstrap>(true), Is.Empty);
                    bindings += root.GetComponentsInChildren<MainSceneBindings>(true).Length;
                    foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                        Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), Is.Zero);
                }
                Assert.That(bindings, Is.EqualTo(1));
            }
            finally { EditorSceneManager.ClosePreviewScene(main); }
        }

        [Test]
        public void SelectedPackagesResolveToReviewedVersions()
        {
            var packages = PackageInfo.GetAllRegisteredPackages();
            AssertPackage(packages, "com.cysharp.unitask", "2.5.11");
            AssertPackage(packages, "com.unity.addressables", "2.9.1");
            AssertPackage(packages, "com.unity.mobile.android-logcat", "1.4.7");
            AssertPackage(packages, "com.david.popupmanager", "1.0.1");
            AssertPackage(packages, "com.david.utils", "1.1.0");
            AssertPackage(packages, "com.david.datamanager", "1.0.0");
            AssertPackage(packages, "com.cysharp.r3", "1.3.1");
            AssertPackage(packages, "com.github-glitchenzo.nugetforunity", "4.5.0");
            StringAssert.Contains("#ceac8d6946b1125fe782cd171fbcb245b567dbf9", File.ReadAllText("Packages/manifest.json"));
        }

        private static void AssertPackage(PackageInfo[] packages, string name, string version)
        {
            var package = Array.Find(packages, value => value.name == name);
            Assert.That(package, Is.Not.Null, name);
            Assert.That(package.version, Is.EqualTo(version), name);
        }
    }
}
