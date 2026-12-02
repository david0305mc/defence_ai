using System;

namespace DefenceAI.Domain
{
    // DTOs are detached serialization values. Do not use them as live game state.
    [Serializable]
    public sealed class UserDataDto
    {
        public long NextPersistentUid;
        public ResourceDataDto Resources;
        public TerritoryDataDto Territory;
        public BuildingDataDto[] Buildings;
        public int HighestClearedWave;
    }

    [Serializable]
    public sealed class ResourceDataDto
    {
        public long Gold;
        public long Wood;
        public long Stone;
    }

    [Serializable]
    public sealed class TerritoryDataDto
    {
        public int X;
        public int Z;
        public int Width;
        public int Height;
    }

    [Serializable]
    public sealed class BuildingDataDto
    {
        public long Uid;
        public string DefinitionId;
        public int X;
        public int Z;
        public int Rotation;
        public int Level;
        public long HitPoints;
    }

    [Serializable]
    public sealed class SaveDocument
    {
        public const int CurrentVersion = 2;
        public int SaveVersion;
        public long Revision;
        public long LastSavedAtUnixMs;
        public string AccountId;
        public string ConfigVersion;
        public UserDataDto User;
    }
}
