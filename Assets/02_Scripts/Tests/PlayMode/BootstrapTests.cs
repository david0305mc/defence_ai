using System;
using System.Collections;
using System.IO;
using DefenceAI.Application;
using DefenceAI.Bootstrap;
using DefenceAI.Domain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DefenceAI.Tests
{
    public sealed class BootstrapTests
    {
        [UnityTest]
        public IEnumerator EntryTransitionKeepsOneSessionAndBindsMain()
        {
            string config = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Data/foundation-demo.json"));
            string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,
                "../TestResults/playmode", Guid.NewGuid().ToString("N")));
            var appRoot = new GameObject("AppRoot test");
            var owner = appRoot.AddComponent<FoundationBootstrap>();
            owner.enabled = false;
            GameObject duplicate = null;
            AsyncOperation unloading = null;
            try
            {
                var opening = owner.InitializeAsync(config, root, "scene-transition-test");
                yield return new WaitUntil(() => opening.IsCompleted);
                opening.GetAwaiter().GetResult();
                var session = owner.Session;
                Assert.That(session.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out long uid),
                    Is.EqualTo(CommandError.None));
                var entry = appRoot.AddComponent<GameEntryPoint>();
                entry.enabled = false;
                var starting = entry.StartGameAsync();
                Assert.That(entry.StartGameAsync(), Is.SameAs(starting));
                yield return new WaitUntil(() => starting.IsCompleted);
                starting.GetAwaiter().GetResult();
                Assert.That(entry.IsReady, Is.True);
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(GameSceneNames.Main));
                Assert.That(owner.Session, Is.SameAs(session));
                Assert.That(owner.Session.User.Buildings.ContainsKey(uid), Is.True);
                var bindings = UnityEngine.Object.FindFirstObjectByType<MainSceneBindings>();
                Assert.That(bindings.Session, Is.SameAs(session));
                duplicate = new GameObject("Duplicate AppRoot test");
                duplicate.AddComponent<FoundationBootstrap>().enabled = false;
                duplicate.AddComponent<GameEntryPoint>().enabled = false;
                yield return null;
                Assert.That(duplicate == null, Is.True);
                Assert.That(UnityEngine.Object.FindObjectsByType<GameEntryPoint>(FindObjectsSortMode.None).Length,
                    Is.EqualTo(1));
            }
            finally
            {
                if (duplicate != null) UnityEngine.Object.DestroyImmediate(duplicate);
                if (appRoot != null) UnityEngine.Object.DestroyImmediate(appRoot);
                var main = SceneManager.GetSceneByName(GameSceneNames.Main);
                if (main.IsValid() && main.isLoaded)
                {
                    var cleanup = SceneManager.CreateScene("SceneTransitionTestCleanup");
                    SceneManager.SetActiveScene(cleanup);
                    unloading = SceneManager.UnloadSceneAsync(main);
                }
                string permitted = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../TestResults/playmode"))
                    + Path.DirectorySeparatorChar;
                if (root.StartsWith(permitted, StringComparison.OrdinalIgnoreCase) && Directory.Exists(root))
                    Directory.Delete(root, true);
            }
            if (unloading != null) yield return unloading;
        }

        [UnityTest]
        public IEnumerator SceneOwnerFlushesAndNextSessionRestores()
        {
            string config = File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Data/foundation-demo.json"));
            string root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,
                "../TestResults/playmode", Guid.NewGuid().ToString("N")));
            var firstObject = new GameObject("Foundation test owner");
            var first = firstObject.AddComponent<FoundationBootstrap>();
            first.enabled = false;
            GameObject secondObject = null;
            try
            {
                var opening = first.InitializeAsync(config, root, "playmode-account");
                yield return new WaitUntil(() => opening.IsCompleted);
                opening.GetAwaiter().GetResult();
                Assert.That(first.Session.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out long uid),
                    Is.EqualTo(CommandError.None));
                UnityEngine.Object.DestroyImmediate(firstObject);
                secondObject = new GameObject("Restored foundation owner");
                var second = secondObject.AddComponent<FoundationBootstrap>();
                second.enabled = false;
                opening = second.InitializeAsync(config, root, "playmode-account");
                yield return new WaitUntil(() => opening.IsCompleted);
                opening.GetAwaiter().GetResult();
                Assert.That(second.Session.User.Buildings.ContainsKey(uid), Is.True);
                Assert.That(second.Session.User.Resources.Wood, Is.EqualTo(990));
                Assert.That(second.Session.Revision, Is.EqualTo(1));
            }
            finally
            {
                if (firstObject != null) UnityEngine.Object.DestroyImmediate(firstObject);
                if (secondObject != null) UnityEngine.Object.DestroyImmediate(secondObject);
                string permitted = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../TestResults/playmode"))
                    + Path.DirectorySeparatorChar;
                if (root.StartsWith(permitted, StringComparison.OrdinalIgnoreCase) && Directory.Exists(root))
                    Directory.Delete(root, true);
            }
        }
    }
}
