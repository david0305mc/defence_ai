using System;
using DefenceAI.Application;
using DefenceAI.Domain;
using UnityEngine;

namespace DefenceAI.Infrastructure
{
    public sealed class LoadedGameConfig
    {
        public GameCatalog Catalog { get; }
        public SaveTiming SaveTiming { get; }
        public LoadedGameConfig(GameCatalog catalog, SaveTiming saveTiming) { Catalog = catalog; SaveTiming = saveTiming; }
    }

    public static class JsonGameConfig
    {
        public static LoadedGameConfig Load(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Config is empty.");
            var dto = JsonUtility.FromJson<ConfigDto>(json);
            if (dto == null || dto.Grid == null || dto.InitialTerritory == null || dto.InitialResources == null ||
                dto.Buildings == null || dto.SaveTiming == null) throw new ArgumentException("Incomplete config.");
            var definitions = new BuildingDefinition[dto.Buildings.Length];
            for (int i = 0; i < definitions.Length; i++)
            {
                var row = dto.Buildings[i];
                if (row == null || row.Levels == null) throw new ArgumentException("Incomplete building row.");
                var levels = new BuildingLevel[row.Levels.Length];
                for (int j = 0; j < levels.Length; j++)
                {
                    var level = row.Levels[j];
                    if (level == null || level.Cost == null) throw new ArgumentException("Incomplete building level.");
                    levels[j] = new BuildingLevel(level.Level, level.MaxHitPoints,
                        ToAmount(level.Cost), level.ConstructionDurationSec);
                }
                definitions[i] = new BuildingDefinition(row.Id, row.Width, row.Height,
                    row.IsHeadquarters, row.BlocksMovement, levels);
            }
            var grid = dto.Grid;
            var area = dto.InitialTerritory;
            var catalog = new GameCatalog(dto.Version,
                new GridDefinition(grid.Width, grid.Height, grid.CellSize, grid.OriginX, grid.OriginZ),
                new GridArea(area.X, area.Z, area.Width, area.Height), ToAmount(dto.InitialResources),
                dto.HeadquartersId, new GridPosition(dto.HeadquartersX, dto.HeadquartersZ), definitions);
            return new LoadedGameConfig(catalog, new SaveTiming(dto.SaveTiming.QuietPeriodMs,
                dto.SaveTiming.MaxDelayMs, dto.SaveTiming.RetryDelayMs));
        }

        private static ResourceAmount ToAmount(ResourceDataDto dto) => new ResourceAmount(dto.Gold, dto.Wood, dto.Stone);

        [Serializable] private sealed class ConfigDto
        {
            public string Version;
            public GridDto Grid;
            public TerritoryDataDto InitialTerritory;
            public ResourceDataDto InitialResources;
            public string HeadquartersId;
            public int HeadquartersX;
            public int HeadquartersZ;
            public BuildingDto[] Buildings;
            public TimingDto SaveTiming;
        }

        [Serializable] private sealed class GridDto
        {
            public int Width, Height;
            public double CellSize, OriginX, OriginZ;
        }

        [Serializable] private sealed class BuildingDto
        {
            public string Id;
            public int Width, Height;
            public bool IsHeadquarters, BlocksMovement;
            public LevelDto[] Levels;
        }

        [Serializable] private sealed class LevelDto
        {
            public int Level;
            public long MaxHitPoints, ConstructionDurationSec;
            public ResourceDataDto Cost;
        }

        [Serializable] private sealed class TimingDto
        {
            public long QuietPeriodMs, MaxDelayMs, RetryDelayMs;
        }
    }
}
