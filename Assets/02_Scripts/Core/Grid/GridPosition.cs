using System;

namespace DefenceAI.Domain
{
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int X { get; }
        public int Z { get; }

        public GridPosition(int x, int z) { X = x; Z = z; }
        public bool Equals(GridPosition other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Z);
    }

    public readonly struct GridArea
    {
        public int X { get; }
        public int Z { get; }
        public int Width { get; }
        public int Height { get; }

        public GridArea(int x, int z, int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            X = x; Z = z; Width = width; Height = height;
        }

        public bool Contains(GridPosition position) => position.X >= X && position.Z >= Z &&
            (long)position.X < (long)X + Width && (long)position.Z < (long)Z + Height;

        public bool Contains(GridArea area) => area.X >= X && area.Z >= Z &&
            (long)area.X + area.Width <= (long)X + Width && (long)area.Z + area.Height <= (long)Z + Height;
    }

    public sealed class GridDefinition
    {
        public GridArea Bounds { get; }
        public double CellSize { get; }
        public double OriginX { get; }
        public double OriginZ { get; }

        public GridDefinition(int width, int height, double cellSize, double originX, double originZ)
        {
            if (!IsFinite(cellSize) || cellSize <= 0 || !IsFinite(originX) || !IsFinite(originZ))
                throw new ArgumentException("Grid dimensions must be finite and cell size positive.");
            Bounds = new GridArea(0, 0, width, height);
            checked { _ = width * height; }
            CellSize = cellSize; OriginX = originX; OriginZ = originZ;
        }

        public GridPosition WorldToGrid(double worldX, double worldZ)
        {
            if (!IsFinite(worldX) || !IsFinite(worldZ)) throw new ArgumentOutOfRangeException(nameof(worldX));
            return new GridPosition(checked((int)Math.Floor((worldX - OriginX) / CellSize)),
                checked((int)Math.Floor((worldZ - OriginZ) / CellSize)));
        }

        public void GetCellCenter(GridPosition position, out double worldX, out double worldZ)
        {
            worldX = OriginX + (position.X + 0.5) * CellSize;
            worldZ = OriginZ + (position.Z + 0.5) * CellSize;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
