using System;

public static class CoordinateOps
{
    public static double GetPolylineLengthXY(CoordinateView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        return CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: false,
            cumulativeDistances: Array.Empty<double>());
    }

    public static double GetPolylineLengthXY(CoordinateIndexedView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        return CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: false,
            cumulativeDistances: Array.Empty<double>());
    }

    public static double GetPolylineLengthXYZ(CoordinateView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        return CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: true,
            cumulativeDistances: Array.Empty<double>());
    }

    public static double GetPolylineLengthXYZ(CoordinateIndexedView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        return CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: true,
            cumulativeDistances: Array.Empty<double>());
    }

    public static double[] GetCumulativeDistancesXY(CoordinateView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        var distances = new double[view.Length];
        CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: false,
            cumulativeDistances: distances);
        return distances;
    }

    public static double[] GetCumulativeDistancesXY(CoordinateIndexedView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        var distances = new double[view.Length];
        CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: false,
            cumulativeDistances: distances);
        return distances;
    }

    public static double[] GetCumulativeDistancesXYZ(CoordinateView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        var distances = new double[view.Length];
        CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: true,
            cumulativeDistances: distances);
        return distances;
    }

    public static double[] GetCumulativeDistancesXYZ(CoordinateIndexedView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        var distances = new double[view.Length];
        CalculatePolyline(
            view.Length,
            view.IsValid,
            view.GetCoordinate,
            includeZ: true,
            cumulativeDistances: distances);
        return distances;
    }

    public static (
        double MinX,
        double MinY,
        double MinZ,
        double MaxX,
        double MaxY,
        double MaxZ) GetBoundsXYZ(CoordinateView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        return CalculateBounds(view.Length, view.IsValid, view.GetCoordinate);
    }

    public static (
        double MinX,
        double MinY,
        double MinZ,
        double MaxX,
        double MaxY,
        double MaxZ) GetBoundsXYZ(CoordinateIndexedView view)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        return CalculateBounds(view.Length, view.IsValid, view.GetCoordinate);
    }

    private static double CalculatePolyline(
        int vertexCount,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate,
        bool includeZ,
        double[] cumulativeDistances)
    {
        ValidatePolylineLength(vertexCount);

        if (cumulativeDistances.Length != 0)
        {
            cumulativeDistances[0] = 0;
        }

        var previous = GetValidCoordinate(0, isValid, getCoordinate);
        double total = 0;
        for (int i = 1; i < vertexCount; i++)
        {
            var current = GetValidCoordinate(i, isValid, getCoordinate);
            double dx = (double)current.X - previous.X;
            double dy = (double)current.Y - previous.Y;
            double dz = includeZ ? (double)current.Z - previous.Z : 0;
            total += Math.Sqrt(dx * dx + dy * dy + dz * dz);

            if (cumulativeDistances.Length != 0)
            {
                cumulativeDistances[i] = total;
            }

            previous = current;
        }

        return total;
    }

    private static (
        double MinX,
        double MinY,
        double MinZ,
        double MaxX,
        double MaxY,
        double MaxZ) CalculateBounds(
        int vertexCount,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate)
    {
        ValidatePolylineLength(vertexCount);
        var first = GetValidCoordinate(0, isValid, getCoordinate);
        double minX = first.X;
        double minY = first.Y;
        double minZ = first.Z;
        double maxX = first.X;
        double maxY = first.Y;
        double maxZ = first.Z;

        for (int i = 1; i < vertexCount; i++)
        {
            var coordinate = GetValidCoordinate(i, isValid, getCoordinate);
            minX = Math.Min(minX, coordinate.X);
            minY = Math.Min(minY, coordinate.Y);
            minZ = Math.Min(minZ, coordinate.Z);
            maxX = Math.Max(maxX, coordinate.X);
            maxY = Math.Max(maxY, coordinate.Y);
            maxZ = Math.Max(maxZ, coordinate.Z);
        }

        return (minX, minY, minZ, maxX, maxY, maxZ);
    }

    private static (float X, float Y, float Z, float M) GetValidCoordinate(
        int localIndex,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate)
    {
        if (!isValid(localIndex))
        {
            throw new InvalidOperationException(
                "The polyline contains an invalid coordinate at local index " + localIndex + ".");
        }

        return getCoordinate(localIndex);
    }

    private static void ValidatePolylineLength(int vertexCount)
    {
        if (vertexCount < 2)
        {
            throw new ArgumentException("A polyline must contain at least two vertices.");
        }
    }
}