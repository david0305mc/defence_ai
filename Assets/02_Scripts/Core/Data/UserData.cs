using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace DefenceAI.Domain
{
    public sealed class BuildingData
    {
        public long Uid { get; }
        public string DefinitionId { get; }
        public GridPosition Position { get; private set; }
        public int Rotation { get; private set; }
        public int Level { get; }
        public long HitPoints { get; }

        internal BuildingData(BuildingDataDto dto)
        {
            Uid = dto.Uid; DefinitionId = dto.DefinitionId; Position = new GridPosition(dto.X, dto.Z);
            Rotation = dto.Rotation; Level = dto.Level; HitPoints = dto.HitPoints;
        }

        internal void Move(GridPosition position, int rotation) { Position = position; Rotation = rotation; }
        public BuildingDataDto ToDto() => new BuildingDataDto
        {
            Uid = Uid, DefinitionId = DefinitionId, X = Position.X, Z = Position.Z,
            Rotation = Rotation, Level = Level, HitPoints = HitPoints
        };
    }

    public enum CommandError
    {
        None, WrongState, UnknownBuilding, InvalidPlacement, InsufficientResources,
        HeadquartersAlreadyExists, TimedConstructionNotImplemented, UidExhausted, SessionClosed
    }

    public sealed class UserData
    {
        private readonly GameCatalog _catalog;
        private readonly Dictionary<long, BuildingData> _buildings = new Dictionary<long, BuildingData>();
        private readonly long[] _occupancy;
        public IReadOnlyDictionary<long, BuildingData> Buildings { get; }
        public ResourceAmount Resources { get; private set; }
        public GridArea Territory { get; }
        public long NextPersistentUid { get; private set; }
        public int HighestClearedWave { get; }

        private UserData(GameCatalog catalog, UserDataDto dto)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            if (dto == null || dto.Resources == null || dto.Territory == null || dto.Buildings == null)
                throw new ArgumentException("Incomplete user data.");
            Resources = new ResourceAmount(dto.Resources.Gold, dto.Resources.Wood, dto.Resources.Stone);
            Territory = new GridArea(dto.Territory.X, dto.Territory.Z, dto.Territory.Width, dto.Territory.Height);
            if (!catalog.Grid.Bounds.Contains(Territory) || dto.HighestClearedWave < 0 || dto.NextPersistentUid <= 0)
                throw new ArgumentException("Invalid territory, progress or UID sequence.");
            _occupancy = new long[checked(catalog.Grid.Bounds.Width * catalog.Grid.Bounds.Height)];
            long maxUid = 0;
            int headquartersCount = 0;
            foreach (var row in dto.Buildings)
            {
                if (row == null || row.Uid <= 0) throw new ArgumentException("Invalid building UID.");
                var definition = catalog.GetBuilding(row.DefinitionId);
                var level = definition.GetLevel(row.Level);
                if (row.HitPoints < 0 || row.HitPoints > level.MaxHitPoints)
                    throw new ArgumentException("Invalid building health.");
                var footprint = definition.GetFootprint(new GridPosition(row.X, row.Z), row.Rotation);
                if (!CanOccupy(footprint, 0)) throw new ArgumentException("Invalid or overlapping saved footprint.");
                _buildings.Add(row.Uid, new BuildingData(row));
                SetOccupancy(footprint, row.Uid);
                maxUid = Math.Max(maxUid, row.Uid);
                if (definition.IsHeadquarters) headquartersCount++;
            }
            if (headquartersCount != 1 || dto.NextPersistentUid <= maxUid)
                throw new ArgumentException("Invalid headquarters count or UID sequence.");
            NextPersistentUid = dto.NextPersistentUid;
            HighestClearedWave = dto.HighestClearedWave;
            Buildings = new ReadOnlyDictionary<long, BuildingData>(_buildings);
        }

        public static UserData CreateNew(GameCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            var territory = catalog.InitialTerritory;
            return FromDto(catalog, new UserDataDto
            {
                NextPersistentUid = 2,
                Resources = new ResourceDataDto { Gold = catalog.InitialResources.Gold,
                    Wood = catalog.InitialResources.Wood, Stone = catalog.InitialResources.Stone },
                Territory = new TerritoryDataDto { X = territory.X, Z = territory.Z,
                    Width = territory.Width, Height = territory.Height },
                Buildings = new[] { new BuildingDataDto { Uid = 1, DefinitionId = catalog.HeadquartersId,
                    X = catalog.HeadquartersPosition.X, Z = catalog.HeadquartersPosition.Z, Level = 1,
                    HitPoints = catalog.GetBuilding(catalog.HeadquartersId).GetLevel(1).MaxHitPoints } }
            });
        }

        // Construct first, then replace the session reference: invalid saves never partially mutate live state.
        public static UserData FromDto(GameCatalog catalog, UserDataDto dto) => new UserData(catalog, dto);

        public UserDataDto ToDto()
        {
            var rows = new BuildingDataDto[_buildings.Count];
            int index = 0;
            foreach (var building in _buildings.Values) rows[index++] = building.ToDto();
            Array.Sort(rows, (left, right) => left.Uid.CompareTo(right.Uid));
            return new UserDataDto { NextPersistentUid = NextPersistentUid, HighestClearedWave = HighestClearedWave,
                Resources = new ResourceDataDto { Gold = Resources.Gold, Wood = Resources.Wood, Stone = Resources.Stone },
                Territory = new TerritoryDataDto { X = Territory.X, Z = Territory.Z,
                    Width = Territory.Width, Height = Territory.Height }, Buildings = rows };
        }

        internal CommandError TryPlaceBuilding(string definitionId, GridPosition position, int rotation, out long uid)
        {
            uid = 0;
            if (!_catalog.TryGetBuilding(definitionId, out var definition)) return CommandError.UnknownBuilding;
            if (definition.IsHeadquarters) return CommandError.HeadquartersAlreadyExists;
            if (rotation < 0 || rotation > 3) return CommandError.InvalidPlacement;
            var footprint = definition.GetFootprint(position, rotation);
            if (!CanOccupy(footprint, 0)) return CommandError.InvalidPlacement;
            var level = definition.GetLevel(1);
            if (level.ConstructionDurationSec != 0) return CommandError.TimedConstructionNotImplemented;
            if (!Resources.CanAfford(level.Cost)) return CommandError.InsufficientResources;
            if (NextPersistentUid == long.MaxValue) return CommandError.UidExhausted;
            uid = NextPersistentUid;
            var data = new BuildingData(new BuildingDataDto { Uid = uid, DefinitionId = definitionId,
                X = position.X, Z = position.Z, Rotation = rotation, Level = 1, HitPoints = level.MaxHitPoints });
            _buildings.Add(uid, data);
            SetOccupancy(footprint, uid);
            Resources = Resources.Subtract(level.Cost);
            NextPersistentUid++;
            return CommandError.None;
        }

        internal CommandError TryMoveBuilding(long uid, GridPosition position, int rotation)
        {
            if (!_buildings.TryGetValue(uid, out var building)) return CommandError.UnknownBuilding;
            if (rotation < 0 || rotation > 3) return CommandError.InvalidPlacement;
            var definition = _catalog.GetBuilding(building.DefinitionId);
            var next = definition.GetFootprint(position, rotation);
            if (!CanOccupy(next, uid)) return CommandError.InvalidPlacement;
            SetOccupancy(definition.GetFootprint(building.Position, building.Rotation), 0);
            SetOccupancy(next, uid);
            building.Move(position, rotation);
            return CommandError.None;
        }

        public long GetOccupant(GridPosition position) => _catalog.Grid.Bounds.Contains(position)
            ? _occupancy[position.X + position.Z * _catalog.Grid.Bounds.Width] : 0;

        public bool IsWalkable(GridPosition position)
        {
            if (!_catalog.Grid.Bounds.Contains(position)) return false;
            long uid = GetOccupant(position);
            return uid == 0 || _buildings[uid].HitPoints == 0 ||
                !_catalog.GetBuilding(_buildings[uid].DefinitionId).BlocksMovement;
        }

        private bool CanOccupy(GridArea area, long ignoredUid)
        {
            if (!Territory.Contains(area)) return false;
            for (int z = area.Z; z < (long)area.Z + area.Height; z++)
                for (int x = area.X; x < (long)area.X + area.Width; x++)
                {
                    long occupant = _occupancy[x + z * _catalog.Grid.Bounds.Width];
                    if (occupant != 0 && occupant != ignoredUid) return false;
                }
            return true;
        }

        private void SetOccupancy(GridArea area, long uid)
        {
            for (int z = area.Z; z < (long)area.Z + area.Height; z++)
                for (int x = area.X; x < (long)area.X + area.Width; x++)
                    _occupancy[x + z * _catalog.Grid.Bounds.Width] = uid;
        }
    }
}
