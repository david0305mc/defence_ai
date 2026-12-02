using System;
using System.IO;
using System.Threading.Tasks;
using DefenceAI.Application;
using DefenceAI.Domain;
using DefenceAI.Infrastructure;
using UnityEngine;

namespace DefenceAI.Bootstrap
{
    public sealed class FoundationBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset _config;
        [SerializeField] private string _accountId = "local-demo";
        [SerializeField] private bool _initializeOnStart = true;
        [SerializeField] private Vector2Int _demoPlacement;
        private readonly object _gate = new object();
        private Task _initialization;
        private Task _observedSave = Task.CompletedTask;
        private bool _shutdownRequested;
        private UserDataManager _session;
        public UserDataManager Session { get { lock (_gate) return _session; } }

        private async void Start()
        {
            if (!_initializeOnStart) return;
            try
            {
                await InitializeConfiguredAsync();
                if (this != null) Debug.Log("DefenceAI foundation session loaded. Local persistence only.", this);
            }
            catch (Exception exception) { if (this != null) Debug.LogException(exception, this); }
        }

        public Task InitializeConfiguredAsync()
        {
            if (_config == null) throw new InvalidOperationException("Assign a foundation config TextAsset.");
            return InitializeAsync(_config.text, Path.Combine(UnityEngine.Application.persistentDataPath,
                "DefenceAI", "foundation"), _accountId);
        }

        public Task InitializeAsync(string configJson, string saveRoot, string accountId)
        {
            lock (_gate)
            {
                if (_shutdownRequested) throw new ObjectDisposedException(nameof(FoundationBootstrap));
                return _initialization ?? (_initialization = InitializeCoreAsync(configJson, saveRoot, accountId));
            }
        }

        private async Task InitializeCoreAsync(string configJson, string saveRoot, string accountId)
        {
            var config = JsonGameConfig.Load(configJson);
            var store = new FileSaveStore(saveRoot, new JsonSaveCodec(config.Catalog));
            var session = await UserDataManager.OpenAsync(config.Catalog, store, new SystemClock(),
                config.SaveTiming, accountId).ConfigureAwait(false);
            lock (_gate) { _session = session; }
        }

        private void Update()
        {
            if (Session == null || !_observedSave.IsCompleted) return;
            if (_observedSave.IsFaulted) Debug.LogException(_observedSave.Exception.GetBaseException(), this);
            _observedSave = Session.SaveIfDueAsync();
        }

        [ContextMenu("Foundation/Place demo wall")]
        private void PlaceDemoWall()
        {
            if (Session == null) return;
            var result = Session.TryPlaceBuilding("wall", new GridPosition(_demoPlacement.x, _demoPlacement.y), 0,
                out long uid);
            Debug.Log($"Placement: {result}, UID: {uid}, Wood: {Session.User.Resources.Wood}", this);
        }

        [ContextMenu("Foundation/Flush save")]
        private void FlushSave()
        {
            if (Session == null) return;
            try { Session.FlushAsync().GetAwaiter().GetResult(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) FlushSave();
        }

        private void OnApplicationQuit() => ShutdownForExit();
        private void OnDestroy() => ShutdownForExit();

        public void ShutdownForExit()
        {
            Task initialization;
            lock (_gate)
            {
                if (_shutdownRequested) return;
                _shutdownRequested = true;
                initialization = _initialization;
            }
            try
            {
                // Initialization and file continuations do not wait for the Unity player loop.
                initialization?.GetAwaiter().GetResult();
                Session?.ShutdownForExit();
            }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }
    }
}
