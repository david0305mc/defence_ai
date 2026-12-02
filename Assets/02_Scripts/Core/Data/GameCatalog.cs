using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace DefenceAI.Domain
{
    public sealed class BuildingLevel
    {
        public int Level { get; }
        public long MaxHitPoints { get; }
        public ResourceAmount Cost { get; }
        public long ConstructionDurationSec { get; }

        public BuildingLevel(int level, long maxHitPoints, ResourceAmount cost, long constructionDurationSec)
        {
            if (level <= 0 || maxHitPoints <= 0 || constructionDurationSec < 0)
                throw new ArgumentOutOfRangeException(nameof(level));
            Level = level; MaxHitPoints = maxHitPoints; Cost = cost;
            ConstructionDurationSec = constructionDurationSec;
        }
    }

    public sealed class BuildingDefinition
    {
        private readonly Dictionary<int, BuildingLevel> _levels = new Dictionary<int, BuildingLevel>();
        public string Id { get; }
        public int Width { get; }
        public int Height { get; }
        public bool IsHeadquarters { get; }
        public bool BlocksMovement { get; }
        public IReadOnlyList<BuildingLevel> Levels { get; }

        public BuildingDefinition(
            string id, int width, int height, bool isHeadquarters, bool blocksMovement, BuildingLevel[] levels)
        {
            if (string.IsNullOrWhiteSpace(id) || width <= 0 || height <= 0 || levels == null || levels.Length == 0)
                throw new ArgumentException("Invalid building definition.");
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] == null || levels[i].Level != i + 1)
                    throw new ArgumentException("Building levels must be contiguous from one.");
                _levels.Add(levels[i].Level, levels[i]);
            }
            Id = id; Width = width; Height = height; IsHeadquarters = isHeadquarters;
            BlocksMovement = blocksMovement;
            Levels = new ReadOnlyCollection<BuildingLevel>((BuildingLevel[])levels.Clone());
        }

        public BuildingLevel GetLevel(int level) => _levels.TryGetValue(level, out var row)
            ? row : throw new ArgumentException("Unknown building level.");

        public GridArea GetFootprint(GridPosition position, int rotation)
        {
            if (rotation < 0 || rotation > 3) throw new ArgumentOutOfRangeException(nameof(rotation));
            return new GridArea(position.X, position.Z, rotation % 2 == 0 ? Width : Height,
                rotation % 2 == 0 ? Height : Width);
        }
    }

    public sealed class GameCatalog
    {
        private readonly Dictionary<string, BuildingDefinition> _buildings =
            new Dictionary<string, BuildingDefinition>(StringComparer.Ordinal);
        public string Version { get; }
        public GridDefinition Grid { get; }
        public GridArea InitialTerritory { get; }
        public ResourceAmount InitialResources { get; }
        public string HeadquartersId { get; }
        public GridPosition HeadquartersPosition { get; }
        public IReadOnlyList<BuildingDefinition> Buildings { get; }

        public GameCatalog(
            string version,
            GridDefinition grid,
            GridArea initialTerritory,
            ResourceAmount initialResources,
            string headquartersId,
            GridPosition headquartersPosition,
            BuildingDefinition[] buildings)
        {
            if (string.IsNullOrWhiteSpace(version) || grid == null || buildings == null)
                throw new ArgumentException("A complete catalog is required.");
            if (!grid.Bounds.Contains(initialTerritory)) throw new ArgumentException("Territory outside map.");
            int headquartersCount = 0;
            foreach (var building in buildings)
            {
                if (building == null) throw new ArgumentException("Null building row.");
                _buildings.Add(building.Id, building);
                if (building.IsHeadquarters) headquartersCount++;
            }
            if (headquartersCount != 1 || !TryGetBuilding(headquartersId, out var headquarters) ||
                !headquarters.IsHeadquarters || !initialTerritory.Contains(headquarters.GetFootprint(headquartersPosition, 0)))
                throw new ArgumentException("Exactly one headquarters definition and a valid initial placement are required.");
            Version = version; Grid = grid; InitialTerritory = initialTerritory; InitialResources = initialResources;
            HeadquartersId = headquartersId; HeadquartersPosition = headquartersPosition;
            Buildings = new ReadOnlyCollection<BuildingDefinition>((BuildingDefinition[])buildings.Clone());
        }

        public bool TryGetBuilding(string id, out BuildingDefinition definition)
        {
            definition = null;
            return id != null && _buildings.TryGetValue(id, out definition);
        }

        public BuildingDefinition GetBuilding(string id) => TryGetBuilding(id, out var definition)
            ? definition : throw new ArgumentException("Unknown building definition: " + id);
    }
}
