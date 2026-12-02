using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DefenceAI.Bootstrap
{
    [RequireComponent(typeof(FoundationBootstrap))]
    public sealed class GameEntryPoint : MonoBehaviour
    {
        private FoundationBootstrap _sessionOwner;
        private Task _startup;
        private bool _ownsLifetime;
        public bool IsReady { get; private set; }
        public string StartupError { get; private set; }
        public FoundationBootstrap SessionOwner => _sessionOwner;

        private void Awake()
        {
            // Duplicate entry scenes must not create a second account session. No global Instance accessor is exposed.
            foreach (var entry in FindObjectsByType<GameEntryPoint>(FindObjectsSortMode.None))
            {
                if (entry != this && entry._ownsLifetime)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            _sessionOwner = GetComponent<FoundationBootstrap>();
            _ownsLifetime = true;
            DontDestroyOnLoad(gameObject);
        }

        private async void Start()
        {
            if (!_ownsLifetime) return;
            try { await StartGameAsync(); }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            {
                if (this != null) Debug.LogException(exception, this);
            }
        }

        public Task StartGameAsync()
        {
            if (!_ownsLifetime) throw new InvalidOperationException("This entry point does not own the session.");
            return _startup ?? (_startup = StartCoreAsync().AsTask());
        }

        private async UniTask StartCoreAsync()
        {
            var cancellationToken = destroyCancellationToken;
            try
            {
                if (_sessionOwner.Session == null) await _sessionOwner.InitializeConfiguredAsync().AsUniTask();
                cancellationToken.ThrowIfCancellationRequested();
                var operation = SceneManager.LoadSceneAsync(GameSceneNames.Main, LoadSceneMode.Single);
                if (operation == null) throw new InvalidOperationException("Main scene could not be loaded.");
                await operation.WithCancellation(cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                MainSceneBindings bindings = null;
                foreach (var root in SceneManager.GetSceneByName(GameSceneNames.Main).GetRootGameObjects())
                {
                    foreach (var candidate in root.GetComponentsInChildren<MainSceneBindings>(true))
                    {
                        if (bindings != null) throw new InvalidOperationException("Main scene has multiple binding roots.");
                        bindings = candidate;
                    }
                }
                if (bindings == null) throw new InvalidOperationException("MainSceneBindings is missing.");
                bindings.Initialize(_sessionOwner.Session);
                IsReady = true;
            }
            catch (Exception exception)
            {
                StartupError = exception.Message;
                throw;
            }
        }
    }
}
