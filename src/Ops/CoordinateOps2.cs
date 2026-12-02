using System;

public enum PolygonWindingOrder
{
    Clockwise = -1,
    Degenerate = 0,
    CounterClockwise = 1
}

public static class CoordinateOps2
{
    public static double GetSignedArea(CoordinateView ring)
    {
        if (ring == null)
        {
            throw new ArgumentNullException(nameof(ring));
        }

        return CalculateSignedArea(ring.Length, ring.IsValid, ring.GetCoordinate);
    }

    public static double GetSignedArea(CoordinateIndexedView ring)
    {
        if (ring == null)
        {
            throw new ArgumentNullException(nameof(ring));
        }

        return CalculateSignedArea(ring.Length, ring.IsValid, ring.GetCoordinate);
    }

    public static double GetArea(CoordinateView ring)
    {
        return Math.Abs(GetSignedArea(ring));
    }

    public static double GetArea(CoordinateIndexedView ring)
    {
        return Math.Abs(GetSignedArea(ring));
    }

    public static PolygonWindingOrder GetWindingOrder(CoordinateView ring)
    {
        return GetWindingOrderFromSignedArea(GetSignedArea(ring));
    }

    public static PolygonWindingOrder GetWindingOrder(CoordinateIndexedView ring)
    {
        return GetWindingOrderFromSignedArea(GetSignedArea(ring));
    }

    public static bool ContainsPoint(CoordinateView ring, double x, double y)
    {
        if (ring == null)
        {
            throw new ArgumentNullException(nameof(ring));
        }

        return ContainsPoint(ring.Length, ring.IsValid, ring.GetCoordinate, x, y);
    }

    public static bool ContainsPoint(CoordinateIndexedView ring, double x, double y)
    {
        if (ring == null)
        {
            throw new ArgumentNullException(nameof(ring));
        }

        return ContainsPoint(ring.Length, ring.IsValid, ring.GetCoordinate, x, y);
    }

    private static double CalculateSignedArea(
        int vertexCount,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate)
    {
        ValidateRingLength(vertexCount);
        double twiceArea = 0;
        for (int currentIndex = 0; currentIndex < vertexCount; currentIndex++)
        {
            int nextIndex = (currentIndex + 1) % vertexCount;
            var current = GetValidCoordinate(currentIndex, isValid, getCoordinate);
            var next = GetValidCoordinate(nextIndex, isValid, getCoordinate);
            twiceArea += (double)current.X * next.Y - (double)next.X * current.Y;
        }

        return twiceArea * 0.5;
    }

    private static bool ContainsPoint(
        int vertexCount,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate,
        double x,
        double y)
    {
        ValidateRingLength(vertexCount);
        ValidateTestPoint(x, nameof(x));
        ValidateTestPoint(y, nameof(y));

        var vertices = new (float X, float Y, float Z, float M)[vertexCount];
        vertices[0] = GetValidCoordinate(0, isValid, getCoordinate);
        double minX = vertices[0].X;
        double minY = vertices[0].Y;
        double maxX = vertices[0].X;
        double maxY = vertices[0].Y;
        for (int i = 1; i < vertexCount; i++)
        {
            vertices[i] = GetValidCoordinate(i, isValid, getCoordinate);
            minX = Math.Min(minX, vertices[i].X);
            minY = Math.Min(minY, vertices[i].Y);
            maxX = Math.Max(maxX, vertices[i].X);
            maxY = Math.Max(maxY, vertices[i].Y);
        }

        if (x < minX || x > maxX || y < minY || y > maxY)
        {
            return false;
        }

        bool inside = false;
        for (int currentIndex = 0; currentIndex < vertexCount; currentIndex++)
        {
            int nextIndex = (currentIndex + 1) % vertexCount;
            var current = vertices[currentIndex];
            var next = vertices[nextIndex];

            if (IsOnSegment(x, y, current.X, current.Y, next.X, next.Y))
            {
                return true;
            }

            if ((current.Y > y) != (next.Y > y))
            {
                double intersectionX =
                    ((double)next.X - current.X) * (y - current.Y) /
                    ((double)next.Y - current.Y) +
                    current.X;
                if (x < intersectionX)
                {
                    inside = !inside;
                }
            }
        }

        return inside;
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

    private static PolygonWindingOrder GetWindingOrderFromSignedArea(double signedArea)
    {
        if (signedArea > 0)
        {
            return PolygonWindingOrder.CounterClockwise;
        }

        if (signedArea < 0)
        {
            return PolygonWindingOrder.Clockwise;
        }

        return PolygonWindingOrder.Degenerate;
    }

    private static (float X, float Y, float Z, float M) GetValidCoordinate(
        int localIndex,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate)
    {
        if (!isValid(localIndex))
        {
            throw new InvalidOperationException(
                "The polygon ring contains an invalid coordinate at local index " + localIndex + ".");
        }

        var coordinate = getCoordinate(localIndex);
        if (float.IsNaN(coordinate.X) ||
            float.IsInfinity(coordinate.X) ||
            float.IsNaN(coordinate.Y) ||
            float.IsInfinity(coordinate.Y))
        {
            throw new InvalidOperationException(
                "The polygon ring contains a non-finite XY coordinate at local index " + localIndex + ".");
        }

        return coordinate;
    }

    private static void ValidateTestPoint(double value, string parameterName)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }

    private static void ValidateRingLength(int vertexCount)
    {
        if (vertexCount < 3)
        {
            throw new ArgumentException("A polygon ring must contain at least three vertices.");
        }
    }
}
