using System;
using System.Collections.Generic;

public sealed class CoordinateGridIndex
{
    private const double MaxLongExclusive = 9223372036854775808d;
    private readonly Dictionary<(long X, long Y), GridPoint[]> _cells;
    private readonly double _cellSize;
    private readonly double _minX;
    private readonly double _minY;
    private readonly double _maxX;
    private readonly double _maxY;

    public CoordinateGridIndex(CoordinateView view, double cellSize)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        if (double.IsNaN(cellSize) || double.IsInfinity(cellSize) || cellSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cellSize));
        }

        _cellSize = cellSize;
        var mutableCells = new Dictionary<(long X, long Y), List<GridPoint>>();
        double minX = double.PositiveInfinity;
        double minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity;
        double maxY = double.NegativeInfinity;
        int pointCount = 0;

        using (var scope = view.AcquireReadScope())
        {
            ReadOnlySpan<float> x = scope.X;
            ReadOnlySpan<float> y = scope.Y;
            for (int localIndex = 0; localIndex < scope.Length; localIndex++)
            {
                int storeIndex = scope.GetStoreIndex(localIndex);
                if (!scope.IsValid(storeIndex))
                {
                    continue;
                }

                float pointX = x[storeIndex];
                float pointY = y[storeIndex];
                if (float.IsNaN(pointX) || float.IsInfinity(pointX) ||
                    float.IsNaN(pointY) || float.IsInfinity(pointY))
                {
                    throw new InvalidOperationException(
                        "The indexed view contains a non-finite XY coordinate at local index " +
                        localIndex + ".");
                }

                var cell = (GetCellCoordinate(pointX), GetCellCoordinate(pointY));
                if (!mutableCells.TryGetValue(cell, out var points))
                {
                    points = new List<GridPoint>();
                    mutableCells.Add(cell, points);
                }

                points.Add(new GridPoint(storeIndex, pointX, pointY));
                minX = Math.Min(minX, pointX);
                minY = Math.Min(minY, pointY);
                maxX = Math.Max(maxX, pointX);
                maxY = Math.Max(maxY, pointY);
                pointCount++;
            }
        }

        _cells = new Dictionary<(long X, long Y), GridPoint[]>(mutableCells.Count);
        foreach (var entry in mutableCells)
        {
            _cells.Add(entry.Key, entry.Value.ToArray());
        }

        Count = pointCount;
        _minX = minX;
        _minY = minY;
        _maxX = maxX;
        _maxY = maxY;
    }

    public int Count { get; }
    public double CellSize { get { return _cellSize; } }

    public int QueryBoundingBox2D(
        double minX,
        double minY,
        double maxX,
        double maxY,
        Span<int> destination)
    {
        ValidateBounds(minX, minY, maxX, maxY);
        EnsureDestinationCapacity(destination.Length);
        return QueryBounds(
            minX,
            minY,
            maxX,
            maxY,
            0,
            0,
            0,
            useRadius: false,
            destination: destination);
    }

    public int QueryRadius2D(
        double centerX,
        double centerY,
        double radius,
        Span<int> destination)
    {
        ValidateFinite(centerX, nameof(centerX));
        ValidateFinite(centerY, nameof(centerY));
        ValidateFinite(radius, nameof(radius));
        if (radius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius));
        }

        EnsureDestinationCapacity(destination.Length);
        return QueryBounds(
            centerX - radius,
            centerY - radius,
            centerX + radius,
            centerY + radius,
            centerX,
            centerY,
            radius,
            useRadius: true,
            destination: destination);
    }

    private int QueryBounds(
        double minX,
        double minY,
        double maxX,
        double maxY,
        double centerX,
        double centerY,
        double radius,
        bool useRadius,
        Span<int> destination)
    {
        if (Count == 0)
        {
            return 0;
        }

        minX = Math.Max(minX, _minX);
        minY = Math.Max(minY, _minY);
        maxX = Math.Min(maxX, _maxX);
        maxY = Math.Min(maxY, _maxY);
        if (minX > maxX || minY > maxY)
        {
            return 0;
        }

        long minCellX = GetCellCoordinate(minX);
        long minCellY = GetCellCoordinate(minY);
        long maxCellX = GetCellCoordinate(maxX);
        long maxCellY = GetCellCoordinate(maxY);
        double radiusSquared = useRadius ? radius * radius : 0;
        int matchCount = 0;

        double cellWidth = (double)maxCellX - minCellX + 1;
        double cellHeight = (double)maxCellY - minCellY + 1;
        double visitedCellCount = cellWidth * cellHeight;
        if (!double.IsInfinity(visitedCellCount) &&
            visitedCellCount <= Math.Max(16, _cells.Count * 2.0))
        {
            for (long cellX = minCellX; ; cellX++)
            {
                for (long cellY = minCellY; ; cellY++)
                {
                    if (_cells.TryGetValue((cellX, cellY), out GridPoint[] points))
                    {
                        matchCount = AppendMatches(
                            points,
                            minX,
                            minY,
                            maxX,
                            maxY,
                            centerX,
                            centerY,
                            radius,
                            radiusSquared,
                            useRadius,
                            destination,
                            matchCount);
                    }

                    if (cellY == maxCellY)
                    {
                        break;
                    }
                }

                if (cellX == maxCellX)
                {
                    break;
                }
            }
        }
        else
        {
            foreach (var entry in _cells)
            {
                if (entry.Key.X < minCellX || entry.Key.X > maxCellX ||
                    entry.Key.Y < minCellY || entry.Key.Y > maxCellY)
                {
                    continue;
                }

                matchCount = AppendMatches(
                    entry.Value,
                    minX,
                    minY,
                    maxX,
                    maxY,
                    centerX,
                    centerY,
                    radius,
                    radiusSquared,
                    useRadius,
                    destination,
                    matchCount);
            }
        }

        return matchCount;
    }

    private static int AppendMatches(
        GridPoint[] points,
        double minX,
        double minY,
        double maxX,
        double maxY,
        double centerX,
        double centerY,
        double radius,
        double radiusSquared,
        bool useRadius,
        Span<int> destination,
        int matchCount)
    {
        foreach (GridPoint point in points)
        {
            if (point.X < minX || point.X > maxX ||
                point.Y < minY || point.Y > maxY)
            {
                continue;
            }

            if (useRadius)
            {
                double dx = point.X - centerX;
                double dy = point.Y - centerY;
                if (!CoordinateOps5.IsWithinRadius(
                    dx,
                    dy,
                    0,
                    radius,
                    radiusSquared,
                    includeZ: false))
                {
                    continue;
                }
            }

            destination[matchCount++] = point.StoreIndex;
        }

        return matchCount;
    }

    private long GetCellCoordinate(double value)
    {
        double cellCoordinate = Math.Floor(value / _cellSize);
        if (double.IsNaN(cellCoordinate) ||
            double.IsInfinity(cellCoordinate) ||
            cellCoordinate < long.MinValue ||
            cellCoordinate >= MaxLongExclusive)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "The coordinate and cell size produce an unsupported grid index.");
        }

        return (long)cellCoordinate;
    }

    private void EnsureDestinationCapacity(int destinationLength)
    {
        if (destinationLength < Count)
        {
            throw new ArgumentException(
                "The destination must be at least as long as the indexed point count.",
                "destination");
        }
    }

    private static void ValidateBounds(
        double minX,
        double minY,
        double maxX,
        double maxY)
    {
        ValidateFinite(minX, nameof(minX));
        ValidateFinite(minY, nameof(minY));
        ValidateFinite(maxX, nameof(maxX));
        ValidateFinite(maxY, nameof(maxY));
        if (minX > maxX || minY > maxY)
        {
            throw new ArgumentException("A minimum bound cannot exceed its maximum bound.");
        }
    }

    private static void ValidateFinite(double value, string parameterName)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    private readonly struct GridPoint
    {
        internal GridPoint(int storeIndex, float x, float y)
        {
            StoreIndex = storeIndex;
            X = x;
            Y = y;
        }

        internal int StoreIndex { get; }
        internal float X { get; }
        internal float Y { get; }
    }
}
