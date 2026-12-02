using System;

public static class CoordinateOps3
{
    public static (double X, double Y) GetCentroid(float[] x, float[] y)
    {
        ValidateChannels(x, y);
        var (twiceArea, centroidXNumerator, centroidYNumerator) =
            CalculatePolygonMoments(x, y);

        if (twiceArea == 0)
        {
            throw new InvalidOperationException(
                "The centroid is undefined for a polygon with zero signed area.");
        }

        return (
            centroidXNumerator / (3 * twiceArea),
            centroidYNumerator / (3 * twiceArea));
    }

    public static PolygonWindingOrder GetWindingOrder(float[] x, float[] y)
    {
        ValidateChannels(x, y);
        var (twiceArea, _, _) = CalculatePolygonMoments(x, y);
        if (twiceArea > 0)
        {
            return PolygonWindingOrder.CounterClockwise;
        }

        if (twiceArea < 0)
        {
            return PolygonWindingOrder.Clockwise;
        }

        return PolygonWindingOrder.Degenerate;
    }

    private static (
        double TwiceArea,
        double CentroidXNumerator,
        double CentroidYNumerator) CalculatePolygonMoments(float[] x, float[] y)
    {
        double twiceArea = 0;
        double centroidXNumerator = 0;
        double centroidYNumerator = 0;

        for (int currentIndex = 0; currentIndex < x.Length; currentIndex++)
        {
            int nextIndex = (currentIndex + 1) % x.Length;
            double currentX = x[currentIndex];
            double currentY = y[currentIndex];
            double nextX = x[nextIndex];
            double nextY = y[nextIndex];
            double cross = currentX * nextY - nextX * currentY;

            twiceArea += cross;
            centroidXNumerator += (currentX + nextX) * cross;
            centroidYNumerator += (currentY + nextY) * cross;
        }

        return (twiceArea, centroidXNumerator, centroidYNumerator);
    }

    private static void ValidateChannels(float[] x, float[] y)
    {
        if (x == null)
        {
            throw new ArgumentNullException(nameof(x));
        }

        if (y == null)
        {
            throw new ArgumentNullException(nameof(y));
        }

        if (x.Length != y.Length)
        {
            throw new ArgumentException("X and Y arrays must have the same length.");
        }

        if (x.Length < 3)
        {
            throw new ArgumentException("A polygon ring must contain at least three vertices.");
        }

        for (int i = 0; i < x.Length; i++)
        {
            if (float.IsNaN(x[i]) || float.IsInfinity(x[i]) ||
                float.IsNaN(y[i]) || float.IsInfinity(y[i]))
            {
                throw new ArgumentException(
                    "Polygon coordinates must be finite values.",
                    nameof(x));
            }
        }
    }
}
