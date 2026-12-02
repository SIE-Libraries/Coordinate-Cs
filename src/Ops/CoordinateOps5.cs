using System;
using System.Collections.Generic;

public static class CoordinateOps5
{
    public static int[] FilterByBoundingBox2D(
        CoordinateView view,
        double minX,
        double minY,
        double maxX,
        double maxY)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        return FilterByBoundingBox(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            minX,
            minY,
            maxX,
            maxY,
            0,
            0,
            includeZ: false);
    }

    public static int[] FilterByBoundingBox2D(
        CoordinateIndexedView view,
        double minX,
        double minY,
        double maxX,
        double maxY)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        return FilterByBoundingBox(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            minX,
            minY,
            maxX,
            maxY,
            0,
            0,
            includeZ: false);
    }

    public static int[] FilterByBoundingBox3D(
        CoordinateView view,
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        ValidateBoundsAxis(minZ, maxZ, nameof(minZ), nameof(maxZ));
        return FilterByBoundingBox(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            minX,
            minY,
            maxX,
            maxY,
            minZ,
            maxZ,
            includeZ: true);
    }

    public static int[] FilterByBoundingBox3D(
        CoordinateIndexedView view,
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        ValidateBoundsAxis(minZ, maxZ, nameof(minZ), nameof(maxZ));
        return FilterByBoundingBox(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            minX,
            minY,
            maxX,
            maxY,
            minZ,
            maxZ,
            includeZ: true);
    }

    public static int[] FilterByRadius2D(
        CoordinateView view,
        double centerX,
        double centerY,
        double radius)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, 0, radius, includeZ: false);
        return FilterByRadius(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            centerX,
            centerY,
            0,
            radius,
            includeZ: false);
    }

    public static int[] FilterByRadius2D(
        CoordinateIndexedView view,
        double centerX,
        double centerY,
        double radius)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, 0, radius, includeZ: false);
        return FilterByRadius(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            centerX,
            centerY,
            0,
            radius,
            includeZ: false);
    }

    public static int[] FilterByRadius3D(
        CoordinateView view,
        double centerX,
        double centerY,
        double centerZ,
        double radius)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, centerZ, radius, includeZ: true);
        return FilterByRadius(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            centerX,
            centerY,
            centerZ,
            radius,
            includeZ: true);
    }

    public static int[] FilterByRadius3D(
        CoordinateIndexedView view,
        double centerX,
        double centerY,
        double centerZ,
        double radius)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, centerZ, radius, includeZ: true);
        return FilterByRadius(
            view.Length,
            view.GetStoreIndex,
            view.IsValid,
            view.GetCoordinate,
            centerX,
            centerY,
            centerZ,
            radius,
            includeZ: true);
    }

    public static int FilterByBoundingBox2D(
        CoordinateView view,
        double minX,
        double minY,
        double maxX,
        double maxY,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        using var scope = view.AcquireReadScope();
        return FilterByBoundingBox(
            scope,
            minX,
            minY,
            0,
            maxX,
            maxY,
            0,
            includeZ: false,
            destination: destination);
    }

    public static int FilterByBoundingBox2D(
        CoordinateIndexedView view,
        double minX,
        double minY,
        double maxX,
        double maxY,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        using var scope = view.AcquireReadScope();
        return FilterByBoundingBox(
            scope,
            minX,
            minY,
            0,
            maxX,
            maxY,
            0,
            includeZ: false,
            destination: destination);
    }

    public static int FilterByBoundingBox3D(
        CoordinateView view,
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        ValidateBoundsAxis(minZ, maxZ, nameof(minZ), nameof(maxZ));
        using var scope = view.AcquireReadScope();
        return FilterByBoundingBox(
            scope,
            minX,
            minY,
            minZ,
            maxX,
            maxY,
            maxZ,
            includeZ: true,
            destination: destination);
    }

    public static int FilterByBoundingBox3D(
        CoordinateIndexedView view,
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateBounds(minX, minY, maxX, maxY);
        ValidateBoundsAxis(minZ, maxZ, nameof(minZ), nameof(maxZ));
        using var scope = view.AcquireReadScope();
        return FilterByBoundingBox(
            scope,
            minX,
            minY,
            minZ,
            maxX,
            maxY,
            maxZ,
            includeZ: true,
            destination: destination);
    }

    public static int FilterByRadius2D(
        CoordinateView view,
        double centerX,
        double centerY,
        double radius,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, 0, radius, includeZ: false);
        using var scope = view.AcquireReadScope();
        return FilterByRadius(
            scope,
            centerX,
            centerY,
            0,
            radius,
            includeZ: false,
            destination: destination);
    }

    public static int FilterByRadius2D(
        CoordinateIndexedView view,
        double centerX,
        double centerY,
        double radius,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, 0, radius, includeZ: false);
        using var scope = view.AcquireReadScope();
        return FilterByRadius(
            scope,
            centerX,
            centerY,
            0,
            radius,
            includeZ: false,
            destination: destination);
    }

    public static int FilterByRadius3D(
        CoordinateView view,
        double centerX,
        double centerY,
        double centerZ,
        double radius,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, centerZ, radius, includeZ: true);
        using var scope = view.AcquireReadScope();
        return FilterByRadius(
            scope,
            centerX,
            centerY,
            centerZ,
            radius,
            includeZ: true,
            destination: destination);
    }

    public static int FilterByRadius3D(
        CoordinateIndexedView view,
        double centerX,
        double centerY,
        double centerZ,
        double radius,
        Span<int> destination)
    {
        if (view == null)
        {
            throw new ArgumentNullException(nameof(view));
        }

        ValidateRadius(centerX, centerY, centerZ, radius, includeZ: true);
        using var scope = view.AcquireReadScope();
        return FilterByRadius(
            scope,
            centerX,
            centerY,
            centerZ,
            radius,
            includeZ: true,
            destination: destination);
    }

    private static int FilterByBoundingBox(
        CoordinateReadScope scope,
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ,
        bool includeZ,
        Span<int> destination)
    {
        EnsureDestinationCapacity(destination.Length, scope.Length);
        ReadOnlySpan<float> x = scope.X;
        ReadOnlySpan<float> y = scope.Y;
        ReadOnlySpan<float> z = scope.Z;
        int matchCount = 0;

        for (int localIndex = 0; localIndex < scope.Length; localIndex++)
        {
            int storeIndex = scope.GetStoreIndex(localIndex);
            if (!scope.IsValid(storeIndex))
            {
                continue;
            }

            float pointX = x[storeIndex];
            float pointY = y[storeIndex];
            if (pointX >= minX && pointX <= maxX &&
                pointY >= minY && pointY <= maxY &&
                (!includeZ || (z[storeIndex] >= minZ && z[storeIndex] <= maxZ)))
            {
                destination[matchCount++] = storeIndex;
            }
        }

        return matchCount;
    }

    private static int FilterByRadius(
        CoordinateReadScope scope,
        double centerX,
        double centerY,
        double centerZ,
        double radius,
        bool includeZ,
        Span<int> destination)
    {
        EnsureDestinationCapacity(destination.Length, scope.Length);
        double radiusSquared = radius * radius;
        double minX = centerX - radius;
        double minY = centerY - radius;
        double maxX = centerX + radius;
        double maxY = centerY + radius;
        double minZ = includeZ ? centerZ - radius : 0;
        double maxZ = includeZ ? centerZ + radius : 0;
        ReadOnlySpan<float> x = scope.X;
        ReadOnlySpan<float> y = scope.Y;
        ReadOnlySpan<float> z = scope.Z;
        int matchCount = 0;

        for (int localIndex = 0; localIndex < scope.Length; localIndex++)
        {
            int storeIndex = scope.GetStoreIndex(localIndex);
            if (!scope.IsValid(storeIndex))
            {
                continue;
            }

            double pointX = x[storeIndex];
            double pointY = y[storeIndex];
            double pointZ = includeZ ? z[storeIndex] : 0;
            if (pointX < minX || pointX > maxX ||
                pointY < minY || pointY > maxY ||
                (includeZ && (pointZ < minZ || pointZ > maxZ)))
            {
                continue;
            }

            double dx = pointX - centerX;
            double dy = pointY - centerY;
            double dz = includeZ ? pointZ - centerZ : 0;
            if (IsWithinRadius(dx, dy, dz, radius, radiusSquared, includeZ))
            {
                destination[matchCount++] = storeIndex;
            }
        }

        return matchCount;
    }

    internal static bool IsWithinRadius(
        double dx,
        double dy,
        double dz,
        double radius,
        double radiusSquared,
        bool includeZ)
    {
        if (radius == 0)
        {
            return dx == 0 && dy == 0 && (!includeZ || dz == 0);
        }

        if (double.IsInfinity(radiusSquared) || radiusSquared == 0)
        {
            double scaledX = dx / radius;
            double scaledY = dy / radius;
            double scaledZ = includeZ ? dz / radius : 0;
            return scaledX * scaledX + scaledY * scaledY + scaledZ * scaledZ <= 1;
        }

        return dx * dx + dy * dy + (includeZ ? dz * dz : 0) <= radiusSquared;
    }

    private static void EnsureDestinationCapacity(int destinationLength, int requiredLength)
    {
        if (destinationLength < requiredLength)
        {
            throw new ArgumentException(
                "The destination must be at least as long as the view.",
                "destination");
        }
    }

    private static int[] FilterByBoundingBox(
        int length,
        Func<int, int> getStoreIndex,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate,
        double minX,
        double minY,
        double maxX,
        double maxY,
        double minZ,
        double maxZ,
        bool includeZ)
    {
        var matches = new List<int>();
        for (int i = 0; i < length; i++)
        {
            if (!isValid(i))
            {
                continue;
            }

            var coordinate = getCoordinate(i);
            if (coordinate.X >= minX && coordinate.X <= maxX &&
                coordinate.Y >= minY && coordinate.Y <= maxY &&
                (!includeZ || (coordinate.Z >= minZ && coordinate.Z <= maxZ)))
            {
                matches.Add(getStoreIndex(i));
            }
        }

        return matches.ToArray();
    }

    private static int[] FilterByRadius(
        int length,
        Func<int, int> getStoreIndex,
        Func<int, bool> isValid,
        Func<int, (float X, float Y, float Z, float M)> getCoordinate,
        double centerX,
        double centerY,
        double centerZ,
        double radius,
        bool includeZ)
    {
        double radiusSquared = radius * radius;
        double minX = centerX - radius;
        double minY = centerY - radius;
        double maxX = centerX + radius;
        double maxY = centerY + radius;
        double minZ = includeZ ? centerZ - radius : 0;
        double maxZ = includeZ ? centerZ + radius : 0;
        var matches = new List<int>();
        for (int i = 0; i < length; i++)
        {
            if (!isValid(i))
            {
                continue;
            }

            var coordinate = getCoordinate(i);
            if (coordinate.X < minX || coordinate.X > maxX ||
                coordinate.Y < minY || coordinate.Y > maxY ||
                (includeZ && (coordinate.Z < minZ || coordinate.Z > maxZ)))
            {
                continue;
            }

            double dx = (double)coordinate.X - centerX;
            double dy = (double)coordinate.Y - centerY;
            double dz = includeZ ? (double)coordinate.Z - centerZ : 0;
            if (IsWithinRadius(dx, dy, dz, radius, radiusSquared, includeZ))
            {
                matches.Add(getStoreIndex(i));
            }
        }

        return matches.ToArray();
    }

    private static void ValidateBounds(double minX, double minY, double maxX, double maxY)
    {
        ValidateFinite(minX, nameof(minX));
        ValidateFinite(minY, nameof(minY));
        ValidateFinite(maxX, nameof(maxX));
        ValidateFinite(maxY, nameof(maxY));
        ValidateBoundsAxis(minX, maxX, nameof(minX), nameof(maxX));
        ValidateBoundsAxis(minY, maxY, nameof(minY), nameof(maxY));
    }

    private static void ValidateBoundsAxis(
        double minimum,
        double maximum,
        string minimumName,
        string maximumName)
    {
        ValidateFinite(minimum, minimumName);
        ValidateFinite(maximum, maximumName);
        if (minimum > maximum)
        {
            throw new ArgumentException("A minimum bound cannot exceed its maximum bound.");
        }
    }

    private static void ValidateRadius(
        double centerX,
        double centerY,
        double centerZ,
        double radius,
        bool includeZ)
    {
        ValidateFinite(centerX, nameof(centerX));
        ValidateFinite(centerY, nameof(centerY));
        if (includeZ)
        {
            ValidateFinite(centerZ, nameof(centerZ));
        }

        ValidateFinite(radius, nameof(radius));
        if (radius < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(radius));
        }
    }

    private static void ValidateFinite(double value, string parameterName)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
