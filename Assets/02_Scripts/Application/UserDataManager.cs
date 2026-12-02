using System;
using System.Threading.Tasks;
using DefenceAI.Domain;

namespace DefenceAI.Application
{
    public enum GameFlowState { Initialization, Preparation, WaveWarning, Battle, Result, Recovery }

    // One owner per account session. Public methods are commands; callers receive read-only runtime data.
    public sealed class UserDataManager
    {
        private readonly object _gate = new object();
        private readonly GameCatalog _catalog;
        private readonly ISaveStore _store;
        private readonly IClock _clock;
        private readonly SaveTiming _timing;
        private readonly string _accountId;
        private Task _saveTask = Task.CompletedTask;
        private Task _shutdownTask;
        private long _revision;
        private long _changeVersion;
        private long _persistedVersion;
        private long _capturedVersion = -1;
        private long _firstPendingMs;
        private long _lastPendingMs;
        private long _retryAfterMs;
        private bool _urgent;
        private bool _closed;
        private SaveConflictException _conflict;
        public UserData User { get; }
        public bool RecoveredFromBackup { get; }
        public GameFlowState State { get; private set; } = GameFlowState.Preparation;
        public long Revision { get { lock (_gate) return _revision; } }
        public bool HasUnsavedChanges { get { lock (_gate) return _changeVersion != _persistedVersion; } }

        private UserDataManager(
            GameCatalog catalog, ISaveStore store, IClock clock, SaveTiming timing, string accountId, SaveLoadResult loaded)
        {
            _catalog = catalog; _store = store; _clock = clock; _timing = timing; _accountId = accountId;
            var document = loaded.Document;
            if (document != null)
            {
                if (document.SaveVersion != SaveDocument.CurrentVersion || document.AccountId != accountId ||
                    document.ConfigVersion != catalog.Version || document.Revision <= 0)
                    throw new SaveCompatibilityException("Save store returned incompatible account data.");
                User = UserData.FromDto(catalog, document.User);
                _revision = document.Revision;
            }
            else
            {
                User = UserData.CreateNew(catalog);
                MarkChanged(true);
            }
            RecoveredFromBackup = loaded.RecoveredFromBackup;
            if (RecoveredFromBackup) MarkChanged(true);
        }

        public static async Task<UserDataManager> OpenAsync(
            GameCatalog catalog, ISaveStore store, IClock clock, SaveTiming timing, string accountId)
        {
            if (catalog == null || store == null || clock == null || timing == null)
                throw new ArgumentNullException(nameof(catalog));
            if (string.IsNullOrWhiteSpace(accountId)) throw new ArgumentException("Account ID is required.");
            var loaded = await store.LoadAsync(accountId).ConfigureAwait(false);
            return new UserDataManager(catalog, store, clock, timing, accountId,
                loaded ?? throw new InvalidOperationException("Save store returned no load result."));
        }

        public CommandError TryPlaceBuilding(string definitionId, GridPosition position, int rotation, out long uid)
        {
            lock (_gate)
            {
                uid = 0;
                if (_closed) return CommandError.SessionClosed;
                if (State != GameFlowState.Preparation) return CommandError.WrongState;
                var result = User.TryPlaceBuilding(definitionId, position, rotation, out uid);
                if (result == CommandError.None) MarkChanged(true);
                return result;
            }
        }

        public CommandError TryMoveBuilding(long uid, GridPosition position, int rotation)
        {
            lock (_gate)
            {
                if (_closed) return CommandError.SessionClosed;
                if (State != GameFlowState.Preparation) return CommandError.WrongState;
                var result = User.TryMoveBuilding(uid, position, rotation);
                if (result == CommandError.None) MarkChanged(true);
                return result;
            }
        }

        // Integration boundary for the future Battle controller; this is not a complete wave state machine.
        public void SetFlowState(GameFlowState state)
        {
            lock (_gate)
            {
                ThrowIfClosed();
                if (!Enum.IsDefined(typeof(GameFlowState), state)) throw new ArgumentOutOfRangeException(nameof(state));
                State = state;
            }
        }

        public void RequestSave(bool important)
        {
            lock (_gate) { ThrowIfClosed(); MarkChanged(important); }
        }

        public Task SaveIfDueAsync()
        {
            lock (_gate)
            {
                if (_closed || _conflict != null || _changeVersion == _persistedVersion ||
                    _clock.ElapsedMs < _retryAfterMs) return Task.CompletedTask;
                long now = _clock.ElapsedMs;
                return _urgent || now - _lastPendingMs >= _timing.QuietPeriodMs ||
                    now - _firstPendingMs >= _timing.MaxDelayMs ? FlushCore() : Task.CompletedTask;
            }
        }

        public Task FlushAsync()
        {
            lock (_gate) { ThrowIfClosed(); return FlushCore(); }
        }

        public Task ShutdownAsync()
        {
            lock (_gate)
            {
                if (_shutdownTask != null) return _shutdownTask;
                _closed = true;
                return _shutdownTask = FlushCore();
            }
        }

        public void ShutdownForExit() => ShutdownAsync().GetAwaiter().GetResult();

        private Task FlushCore()
        {
            if (_conflict != null) return Task.FromException(_conflict);
            if (_changeVersion == _persistedVersion || _changeVersion == _capturedVersion) return _saveTask;
            long version = _changeVersion;
            var document = new SaveDocument { SaveVersion = SaveDocument.CurrentVersion, AccountId = _accountId,
                ConfigVersion = _catalog.Version, LastSavedAtUnixMs = _clock.UnixTimeMs, User = User.ToDto() };
            _capturedVersion = version;
            _urgent = false;
            _saveTask = WriteAfterAsync(_saveTask, document, version);
            return _saveTask;
        }

        private async Task WriteAfterAsync(Task previous, SaveDocument snapshot, long version)
        {
            try { await previous.ConfigureAwait(false); }
            catch { /* A transient previous failure must not poison a newer snapshot. */ }
            try
            {
                long expected;
                lock (_gate)
                {
                    if (_conflict != null) throw _conflict;
                    expected = _revision;
                }
                long revision = await _store.SaveAsync(snapshot, expected).ConfigureAwait(false);
                lock (_gate)
                {
                    if (revision != checked(expected + 1))
                        throw new InvalidOperationException("Save store returned an unexpected revision.");
                    _revision = revision;
                    _persistedVersion = Math.Max(_persistedVersion, version);
                    _retryAfterMs = 0;
                }
            }
            catch (Exception exception)
            {
                lock (_gate)
                {
                    if (_capturedVersion == version) _capturedVersion = -1;
                    _retryAfterMs = _clock.ElapsedMs + _timing.RetryDelayMs;
                    if (exception is SaveConflictException conflict) _conflict = conflict;
                }
                throw;
            }
        }

        private void MarkChanged(bool important)
        {
            if (_changeVersion == _persistedVersion) _firstPendingMs = _clock.ElapsedMs;
            _lastPendingMs = _clock.ElapsedMs;
            _changeVersion = checked(_changeVersion + 1);
            _urgent |= important;
        }

        private void ThrowIfClosed()
        {
            if (_closed) throw new ObjectDisposedException(nameof(UserDataManager));
        }
    }
}
