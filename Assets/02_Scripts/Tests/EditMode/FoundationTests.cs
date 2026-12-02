using System;
using System.IO;
using System.Threading.Tasks;
using DefenceAI.Application;
using DefenceAI.Domain;
using DefenceAI.Infrastructure;
using NUnit.Framework;
using UnityEngine;

namespace DefenceAI.Tests
{
    public sealed class FoundationTests
    {
        private GameCatalog _catalog;
        private JsonSaveCodec _codec;
        private string _root;

        [SetUp]
        public void SetUp()
        {
            _catalog = JsonGameConfig.Load(File.ReadAllText(Path.Combine(UnityEngine.Application.dataPath,
                "Resources/Data/foundation-demo.json"))).Catalog;
            _codec = new JsonSaveCodec(_catalog);
            _root = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../TestResults/saves",
                Guid.NewGuid().ToString("N")));
        }

        [TearDown]
        public void TearDown()
        {
            string permitted = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "../TestResults/saves"))
                + Path.DirectorySeparatorChar;
            if (_root.StartsWith(permitted, StringComparison.OrdinalIgnoreCase) && Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        [Test]
        public void ConfigIsValidatedAndContainsExplicitDemoValues()
        {
            Assert.That(_catalog.Buildings.Count, Is.EqualTo(4));
            Assert.That(_catalog.GetBuilding("headquarters").GetLevel(2).MaxHitPoints, Is.EqualTo(2000));
            Assert.Throws<ArgumentException>(() => JsonGameConfig.Load("{}"));
            Assert.Throws<ArgumentException>(() => new BuildingDefinition("x", 1, 1, false, true,
                new[] { new BuildingLevel(2, 1, default, 0) }));
        }

        [Test]
        public void CoordinatesUseFloorAndRoundTripWithOffset()
        {
            var grid = new GridDefinition(10, 10, 2, -3, 7);
            Assert.That(grid.WorldToGrid(-3.01, 7).X, Is.EqualTo(-1));
            var cell = new GridPosition(4, 8);
            grid.GetCellCenter(cell, out double x, out double z);
            Assert.That(grid.WorldToGrid(x, z), Is.EqualTo(cell));
            Assert.Throws<ArgumentException>(() => new GridDefinition(1, 1, double.NaN, 0, 0));
        }

        [Test]
        public void ResourcesRejectNegativeValuesAndOverflow()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ResourceAmount(-1, 0, 0));
            Assert.Throws<OverflowException>(() => new ResourceAmount(long.MaxValue, 0, 0).Add(new ResourceAmount(1, 0, 0)));
        }

        [Test]
        public async Task PlacementAndRotationAreAtomicAndMovePreservesIdentity()
        {
            var session = await OpenFake();
            Assert.That(session.TryPlaceBuilding("archer_tower", new GridPosition(0, 0), 1, out long uid),
                Is.EqualTo(CommandError.None));
            var building = session.User.Buildings[uid];
            Assert.That(session.User.GetOccupant(new GridPosition(1, 0)), Is.EqualTo(uid));
            long gold = session.User.Resources.Gold;
            Assert.That(session.TryMoveBuilding(uid, new GridPosition(4, 4), 0), Is.EqualTo(CommandError.InvalidPlacement));
            Assert.That(building.Position, Is.EqualTo(new GridPosition(0, 0)));
            Assert.That(session.TryMoveBuilding(uid, new GridPosition(0, 1), 0), Is.EqualTo(CommandError.None));
            Assert.That(session.User.Buildings[uid], Is.SameAs(building));
            Assert.That(session.User.Resources.Gold, Is.EqualTo(gold));
            Assert.That(session.User.GetOccupant(new GridPosition(1, 0)), Is.Zero);
            Assert.That(session.User.GetOccupant(new GridPosition(0, 2)), Is.EqualTo(uid));
            Assert.That(building.Level, Is.EqualTo(1));
        }

        [Test]
        public async Task RejectedPlacementDoesNotSpendOrConsumeUid()
        {
            var session = await OpenFake();
            var before = session.User.ToDto();
            Assert.That(session.TryPlaceBuilding("wall", new GridPosition(10, 0), 0, out _),
                Is.EqualTo(CommandError.InvalidPlacement));
            Assert.That(session.TryPlaceBuilding("wall", new GridPosition(0, 0), 4, out _),
                Is.EqualTo(CommandError.InvalidPlacement));
            Assert.That(session.TryPlaceBuilding("gold_mine", new GridPosition(0, 0), 0, out _),
                Is.EqualTo(CommandError.TimedConstructionNotImplemented));
            Assert.That(session.TryPlaceBuilding("headquarters", new GridPosition(0, 0), 0, out _),
                Is.EqualTo(CommandError.HeadquartersAlreadyExists));
            Assert.That(JsonUtility.ToJson(session.User.ToDto()), Is.EqualTo(JsonUtility.ToJson(before)));
        }

        [Test]
        public async Task ResourceShortageDoesNotPartiallyChangeState()
        {
            var dto = UserData.CreateNew(_catalog).ToDto();
            dto.Resources.Wood = 0;
            var store = new FakeStore { Document = Document(dto) };
            var session = await OpenFake(store);
            Assert.That(session.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out _),
                Is.EqualTo(CommandError.InsufficientResources));
            Assert.That(session.User.Buildings.Count, Is.EqualTo(1));
            Assert.That(session.User.NextPersistentUid, Is.EqualTo(2));
        }

        [Test]
        public async Task BattleBlocksPlacementAndMove()
        {
            var session = await OpenFake();
            session.SetFlowState(GameFlowState.Battle);
            Assert.That(session.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out _), Is.EqualTo(CommandError.WrongState));
            Assert.That(session.TryMoveBuilding(1, new GridPosition(0, 0), 0), Is.EqualTo(CommandError.WrongState));
        }

        [Test]
        public void OccupancyUnlockAndWalkabilityAreIndependent()
        {
            var data = UserData.CreateNew(_catalog);
            Assert.That(data.Territory.Contains(new GridPosition(20, 20)), Is.False);
            Assert.That(data.IsWalkable(new GridPosition(20, 20)), Is.True);
            Assert.That(data.IsWalkable(new GridPosition(4, 4)), Is.False);
            var dto = data.ToDto();
            dto.Buildings[0].HitPoints = 0;
            var destroyed = UserData.FromDto(_catalog, dto);
            Assert.That(destroyed.GetOccupant(new GridPosition(4, 4)), Is.EqualTo(1));
            Assert.That(destroyed.IsWalkable(new GridPosition(4, 4)), Is.True);
        }

        [Test]
        public void DtoRoundTripIsDetachedAndRetainsLargeResourceValues()
        {
            var original = UserData.CreateNew(_catalog).ToDto();
            original.Resources.Gold = long.MaxValue;
            var decoded = _codec.Decode(_codec.Encode(Document(original)), "account");
            var user = UserData.FromDto(_catalog, decoded.User);
            original.Buildings[0].X = 99;
            var snapshot = user.ToDto();
            snapshot.Buildings[0].Level = 99;
            Assert.That(user.Buildings[1].Position.X, Is.EqualTo(4));
            Assert.That(user.Buildings[1].Level, Is.EqualTo(1));
            Assert.That(user.Resources.Gold, Is.EqualTo(long.MaxValue));
        }

        [TestCase("duplicate")]
        [TestCase("overlap")]
        [TestCase("missing")]
        [TestCase("health")]
        [TestCase("uid")]
        public void InvalidSavedStateIsRejected(string invalid)
        {
            var dto = UserData.CreateNew(_catalog).ToDto();
            if (invalid == "duplicate") dto.Buildings = new[] { dto.Buildings[0], dto.Buildings[0] };
            if (invalid == "overlap") dto.Buildings = new[] { dto.Buildings[0], new BuildingDataDto {
                Uid = 2, DefinitionId = "wall", X = 4, Z = 4, Level = 1, HitPoints = 100 } };
            if (invalid == "missing") dto.Buildings[0].DefinitionId = "missing";
            if (invalid == "health") dto.Buildings[0].HitPoints = -1;
            if (invalid == "uid") dto.NextPersistentUid = 1;
            Assert.Throws<InvalidDataException>(() => _codec.Decode(JsonUtility.ToJson(Document(dto)), "account"));
        }

        [Test]
        public void VersionOneMigratesAndFutureVersionFailsClosed()
        {
            var document = Document(UserData.CreateNew(_catalog).ToDto());
            document.SaveVersion = 1;
            document.User.NextPersistentUid = 0;
            var migrated = _codec.Decode(JsonUtility.ToJson(document), "account");
            Assert.That(migrated.SaveVersion, Is.EqualTo(2));
            Assert.That(migrated.User.NextPersistentUid, Is.EqualTo(2));
            document.SaveVersion = 999;
            Assert.Throws<SaveCompatibilityException>(() => _codec.Decode(JsonUtility.ToJson(document), "account"));
        }

        [Test]
        public void AccountAndContentMismatchCannotBeLoaded()
        {
            var document = Document(UserData.CreateNew(_catalog).ToDto());
            string json = _codec.Encode(document);
            Assert.Throws<SaveCompatibilityException>(() => _codec.Decode(json, "other"));
            document.ConfigVersion = "other";
            Assert.Throws<SaveCompatibilityException>(() => _codec.Decode(JsonUtility.ToJson(document), "account"));
        }

        [Test]
        public async Task FileStoreRoundTripAndAccountIsolation()
        {
            var store = new FileSaveStore(_root, _codec);
            var session = await Open(store);
            Assert.That(session.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out long uid), Is.EqualTo(CommandError.None));
            await session.ShutdownAsync();
            var restored = await Open(store);
            Assert.That(restored.User.Buildings.ContainsKey(uid), Is.True);
            Assert.That(restored.User.Resources.Wood, Is.EqualTo(990));
            Assert.That((await store.LoadAsync("other")).Document, Is.Null);
            Assert.That(store.GetSavePath("../../outside").StartsWith(_root + Path.DirectorySeparatorChar), Is.True);
        }

        [Test]
        public async Task RepeatedWritesKeepPreviousRevisionAsBackup()
        {
            var store = new FileSaveStore(_root, _codec);
            var session = await Open(store);
            await session.FlushAsync();
            for (int i = 0; i < 3; i++)
            {
                session.RequestSave(true);
                await session.FlushAsync();
            }
            Assert.That(session.Revision, Is.EqualTo(4));
            var backup = _codec.Decode(File.ReadAllText(store.GetSavePath("account") + ".bak"), "account");
            Assert.That(backup.Revision, Is.EqualTo(3));
        }

        [Test]
        public async Task CorruptPrimaryRecoversBackupAndRepairPreservesGoodBackup()
        {
            var store = new FileSaveStore(_root, _codec);
            var session = await Open(store);
            await session.FlushAsync();
            session.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out _);
            await session.FlushAsync();
            string path = store.GetSavePath("account");
            string backup = File.ReadAllText(path + ".bak");
            File.WriteAllText(path, "broken");
            var restored = await Open(store);
            Assert.That(restored.RecoveredFromBackup, Is.True);
            Assert.That(restored.User.Buildings.Count, Is.EqualTo(1));
            await restored.FlushAsync();
            Assert.That(File.ReadAllText(path + ".bak"), Is.EqualTo(backup));
            Assert.That(File.ReadAllText(path + ".corrupt"), Is.EqualTo("broken"));
            Assert.That((await store.LoadAsync("account")).RecoveredFromBackup, Is.False);
        }

        [Test]
        public async Task CorruptionWithoutBackupNeverCreatesNewUserOrOverwritesFile()
        {
            var store = new FileSaveStore(_root, _codec);
            var session = await Open(store);
            await session.FlushAsync();
            string path = store.GetSavePath("account");
            File.WriteAllText(path, "broken");
            await ExpectFailure<InvalidDataException>(() => Open(store));
            Assert.That(File.ReadAllText(path), Is.EqualTo("broken"));
        }

        [Test]
        public async Task NewerPrimaryDoesNotFallBackToOlderBackup()
        {
            var store = new FileSaveStore(_root, _codec);
            var session = await Open(store);
            await session.FlushAsync();
            session.RequestSave(true);
            await session.FlushAsync();
            var document = Document(session.User.ToDto());
            document.SaveVersion = 999;
            string path = store.GetSavePath("account");
            File.WriteAllText(path, JsonUtility.ToJson(document));
            await ExpectFailure<SaveCompatibilityException>(() => Open(store));
        }

        [Test]
        public async Task StaleSessionCannotOverwriteNewerRevision()
        {
            var store = new FileSaveStore(_root, _codec);
            var first = await Open(store);
            await first.FlushAsync();
            var stale = await Open(new FileSaveStore(_root, _codec));
            first.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out _);
            await first.FlushAsync();
            stale.TryPlaceBuilding("wall", new GridPosition(1, 0), 0, out _);
            await ExpectFailure<SaveConflictException>(() => stale.FlushAsync());
            Assert.That(stale.HasUnsavedChanges, Is.True);
            var loaded = await Open(store);
            Assert.That(loaded.User.GetOccupant(new GridPosition(0, 0)), Is.Not.Zero);
            Assert.That(loaded.User.GetOccupant(new GridPosition(1, 0)), Is.Zero);
        }

        [Test]
        public async Task TransientWriteFailureKeepsDirtyStateAndCanRetry()
        {
            var store = new FakeStore { FailNext = true };
            var session = await OpenFake(store);
            await ExpectFailure<IOException>(() => session.FlushAsync());
            Assert.That(session.HasUnsavedChanges, Is.True);
            await session.FlushAsync();
            Assert.That(session.HasUnsavedChanges, Is.False);
            Assert.That(session.Revision, Is.EqualTo(1));
        }

        [Test]
        public async Task SnapshotsAreOrderedAndShutdownWaitsForFinalState()
        {
            var store = new FakeStore { WriteGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously) };
            var session = await OpenFake(store);
            var first = session.FlushAsync();
            session.TryPlaceBuilding("wall", new GridPosition(0, 0), 0, out _);
            var shutdown = session.ShutdownAsync();
            Assert.That(shutdown.IsCompleted, Is.False);
            Assert.That(store.Writes, Is.EqualTo(1));
            Assert.That(store.FirstSnapshot.User.Buildings.Length, Is.EqualTo(1));
            Assert.That(session.TryMoveBuilding(1, new GridPosition(0, 0), 0), Is.EqualTo(CommandError.SessionClosed));
            store.WriteGate.SetResult(true);
            await first;
            await shutdown;
            Assert.That(store.Writes, Is.EqualTo(2));
            Assert.That(store.Document.User.Buildings.Length, Is.EqualTo(2));
            Assert.That(store.Document.Revision, Is.EqualTo(2));
            Assert.That(session.ShutdownAsync(), Is.SameAs(shutdown));
        }

        [Test]
        public async Task FrequentSaveRequestsRespectQuietPeriodAndMaximumDelay()
        {
            var clock = new FakeClock();
            var store = new FakeStore();
            var session = await OpenFake(store, clock);
            await session.FlushAsync();
            session.RequestSave(false);
            clock.ElapsedMs = 299;
            await session.SaveIfDueAsync();
            Assert.That(store.Writes, Is.EqualTo(1));
            clock.ElapsedMs = 300;
            await session.SaveIfDueAsync();
            Assert.That(store.Writes, Is.EqualTo(2));
            session.RequestSave(false);
            for (int time = 500; time < 2300; time += 200)
            {
                clock.ElapsedMs = time;
                session.RequestSave(false);
                await session.SaveIfDueAsync();
            }
            Assert.That(store.Writes, Is.EqualTo(2));
            clock.ElapsedMs = 2300;
            await session.SaveIfDueAsync();
            Assert.That(store.Writes, Is.EqualTo(3));
        }

        private static async Task ExpectFailure<TException>(Func<Task> action) where TException : Exception
        {
            try { await action(); }
            catch (TException) { return; }
            Assert.Fail("Expected " + typeof(TException).Name);
        }

        private SaveDocument Document(UserDataDto user) => new SaveDocument { SaveVersion = 2, Revision = 1,
            AccountId = "account", ConfigVersion = _catalog.Version, LastSavedAtUnixMs = 1000, User = user };
        private Task<UserDataManager> Open(ISaveStore store) => UserDataManager.OpenAsync(_catalog, store,
            new FakeClock(), new SaveTiming(300, 2000, 1000), "account");
        private Task<UserDataManager> OpenFake(FakeStore store = null, FakeClock clock = null) =>
            UserDataManager.OpenAsync(_catalog, store ?? new FakeStore(), clock ?? new FakeClock(),
                new SaveTiming(300, 2000, 1000), "account");

        private sealed class FakeClock : IClock
        {
            public long UnixTimeMs => 1000;
            public long ElapsedMs { get; set; }
        }

        private sealed class FakeStore : ISaveStore
        {
            public SaveDocument Document;
            public SaveDocument FirstSnapshot;
            public bool FailNext;
            public int Writes;
            public TaskCompletionSource<bool> WriteGate;
            public Task<SaveLoadResult> LoadAsync(string accountId) => Task.FromResult(new SaveLoadResult(Document, false));
            public async Task<long> SaveAsync(SaveDocument document, long expectedRevision)
            {
                Writes++;
                if (FirstSnapshot == null) FirstSnapshot = document;
                if (WriteGate != null) await WriteGate.Task.ConfigureAwait(false);
                if (FailNext) { FailNext = false; throw new IOException("Injected write failure."); }
                if ((Document?.Revision ?? 0) != expectedRevision) throw new SaveConflictException();
                document.Revision = expectedRevision + 1;
                Document = document;
                return document.Revision;
            }
        }
    }
}
