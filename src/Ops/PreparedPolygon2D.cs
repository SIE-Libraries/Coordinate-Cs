using System;

public sealed class PreparedPolygon2D
{
    private readonly float[] _x;
    private readonly float[] _y;

    public PreparedPolygon2D(CoordinateView ring)
    {
        if (ring == null)
        {
            throw new ArgumentNullException(nameof(ring));
        }

        using var scope = ring.AcquireReadScope();
        var snapshot = Capture(scope);
        _x = snapshot.X;
        _y = snapshot.Y;
        MinX = snapshot.MinX;
        MinY = snapshot.MinY;
        MaxX = snapshot.MaxX;
        MaxY = snapshot.MaxY;
    }

    public PreparedPolygon2D(CoordinateIndexedView ring)
    {
        if (ring == null)
        {
            throw new ArgumentNullException(nameof(ring));
        }

        using var scope = ring.AcquireReadScope();
        var snapshot = Capture(scope);
        _x = snapshot.X;
        _y = snapshot.Y;
        MinX = snapshot.MinX;
        MinY = snapshot.MinY;
        MaxX = snapshot.MaxX;
        MaxY = snapshot.MaxY;
    }

    public int VertexCount { get { return _x.Length; } }
    public double MinX { get; }
    public double MinY { get; }
    public double MaxX { get; }
    public double MaxY { get; }

    public bool ContainsPoint(double x, double y)
    {
        ValidateTestPoint(x, nameof(x));
        ValidateTestPoint(y, nameof(y));
        return ContainsPointCore(x, y);
    }

    public int ContainsPoints(
        ReadOnlySpan<double> queryX,
        ReadOnlySpan<double> queryY,
        Span<bool> results)
    {
        if (queryX.Length != queryY.Length)
        {
            throw new ArgumentException("Query X and Y arrays must have the same length.");
        }

        if (results.Length < queryX.Length)
        {
            throw new ArgumentException(
                "The result span must be at least as long as the query spans.",
                nameof(results));
        }

        for (int i = 0; i < queryX.Length; i++)
        {
            ValidateTestPoint(queryX[i], nameof(queryX));
            ValidateTestPoint(queryY[i], nameof(queryY));
        }

        int containedCount = 0;
        for (int i = 0; i < queryX.Length; i++)
        {
            bool contains = ContainsPointCore(queryX[i], queryY[i]);
            results[i] = contains;
            if (contains)
            {
                containedCount++;
            }
        }

        return containedCount;
    }

    private bool ContainsPointCore(double x, double y)
    {
        if (x < MinX || x > MaxX || y < MinY || y > MaxY)
        {
            return false;
        }

        bool inside = false;
        for (int currentIndex = 0; currentIndex < _x.Length; currentIndex++)
        {
            int nextIndex = currentIndex + 1 == _x.Length ? 0 : currentIndex + 1;
            float currentX = _x[currentIndex];
            float currentY = _y[currentIndex];
            float nextX = _x[nextIndex];
            float nextY = _y[nextIndex];

            if (IsOnSegment(x, y, currentX, currentY, nextX, nextY))
            {
                return true;
            }

            if ((currentY > y) != (nextY > y))
            {
                double intersectionX =
                    ((double)nextX - currentX) * (y - currentY) /
                    ((double)nextY - currentY) +
                    currentX;
                if (x < intersectionX)
                {
                    inside = !inside;
                }
            }
        }

        return inside;
    }

    private static (
        float[] X,
        float[] Y,
        double MinX,
        double MinY,
        double MaxX,
        double MaxY) Capture(CoordinateReadScope scope)
    {
        if (scope.Length < 3)
        {
            throw new ArgumentException("A polygon ring must contain at least three vertices.");
        }

        var x = new float[scope.Length];
        var y = new float[scope.Length];
        double minX = double.PositiveInfinity;
        double minY = double.PositiveInfinity;
        double maxX = double.NegativeInfinity;
        double maxY = double.NegativeInfinity;

        for (int i = 0; i < scope.Length; i++)
        {
            int storeIndex = scope.GetStoreIndex(i);
            if (!scope.IsValid(storeIndex))
            {
                throw new InvalidOperationException(
                    "The polygon ring contains an invalid coordinate at local index " + i + ".");
            }

            float pointX = scope.X[storeIndex];
            float pointY = scope.Y[storeIndex];
            if (float.IsNaN(pointX) || float.IsInfinity(pointX) ||
                float.IsNaN(pointY) || float.IsInfinity(pointY))
            {
                throw new InvalidOperationException(
                    "The polygon ring contains a non-finite XY coordinate at local index " + i + ".");
            }

            x[i] = pointX;
            y[i] = pointY;
            minX = Math.Min(minX, pointX);
            minY = Math.Min(minY, pointY);
            maxX = Math.Max(maxX, pointX);
            maxY = Math.Max(maxY, pointY);
        }

        return (x, y, minX, minY, maxX, maxY);
    }

    private static bool IsOnSegment(
        double pointX,
        double pointY,
        double startX,
        double startY,
        double endX,
        double endY)
    {
        double cross =
            (pointX - startX) * (endY - startY) -
            (pointY - startY) * (endX - startX);
        return cross == 0 &&
            pointX >= Math.Min(startX, endX) &&
            pointX <= Math.Max(startX, endX) &&
            pointY >= Math.Min(startY, endY) &&
            pointY <= Math.Max(startY, endY);
    }

    private static void ValidateTestPoint(double value, string parameterName)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
