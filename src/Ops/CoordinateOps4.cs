using System;

public static class CoordinateOps4
{
    public static (double X, double Y, double Z) GetClosestPointOnSegment(
        float[] x,
        float[] y,
        float[] z,
        int indexA,
        int indexB,
        double pointX,
        double pointY,
        double pointZ)
    {
        var result = CalculatePointToSegment(
            x,
            y,
            z,
            indexA,
            indexB,
            pointX,
            pointY,
            pointZ);
        return (result.X, result.Y, result.Z);
    }

    public static double GetDistanceSquaredToSegment(
        float[] x,
        float[] y,
        float[] z,
        int indexA,
        int indexB,
        double pointX,
        double pointY,
        double pointZ)
    {
        return CalculatePointToSegment(
            x,
            y,
            z,
            indexA,
            indexB,
            pointX,
            pointY,
            pointZ).DistanceSquared;
    }

    public static double GetDistanceToSegment(
        float[] x,
        float[] y,
        float[] z,
        int indexA,
        int indexB,
        double pointX,
        double pointY,
        double pointZ)
    {
        return Math.Sqrt(GetDistanceSquaredToSegment(
            x,
            y,
            z,
            indexA,
            indexB,
            pointX,
            pointY,
            pointZ));
    }

    private static (
        double X,
        double Y,
        double Z,
        double DistanceSquared) CalculatePointToSegment(
        float[] x,
        float[] y,
        float[] z,
        int indexA,
        int indexB,
        double pointX,
        double pointY,
        double pointZ)
    {
        ValidateChannels(x, y, z);
        ValidateIndex(indexA, x.Length, nameof(indexA));
        ValidateIndex(indexB, x.Length, nameof(indexB));
        ValidateFinite(pointX, nameof(pointX));
        ValidateFinite(pointY, nameof(pointY));
        ValidateFinite(pointZ, nameof(pointZ));

        double ax = x[indexA];
        double ay = y[indexA];
        double az = z[indexA];
        double bx = x[indexB];
        double by = y[indexB];
        double bz = z[indexB];
        ValidateFinite(ax, nameof(x));
        ValidateFinite(ay, nameof(y));
        ValidateFinite(az, nameof(z));
        ValidateFinite(bx, nameof(x));
        ValidateFinite(by, nameof(y));
        ValidateFinite(bz, nameof(z));

        double abX = bx - ax;
        double abY = by - ay;
        double abZ = bz - az;
        double apX = pointX - ax;
        double apY = pointY - ay;
        double apZ = pointZ - az;
        double lengthSquared = abX * abX + abY * abY + abZ * abZ;
        double parameter = lengthSquared == 0
            ? 0
            : (apX * abX + apY * abY + apZ * abZ) / lengthSquared;
        parameter = Math.Max(0, Math.Min(1, parameter));

        double closestX = ax + parameter * abX;
        double closestY = ay + parameter * abY;
        double closestZ = az + parameter * abZ;
        double distanceX = pointX - closestX;
        double distanceY = pointY - closestY;
        double distanceZ = pointZ - closestZ;
        double distanceSquared =
            distanceX * distanceX +
            distanceY * distanceY +
            distanceZ * distanceZ;

        return (closestX, closestY, closestZ, distanceSquared);
    }

    private static void ValidateChannels(float[] x, float[] y, float[] z)
    {
        if (x == null)
        {
            throw new ArgumentNullException(nameof(x));
        }

        if (y == null)
        {
            throw new ArgumentNullException(nameof(y));
        }

        if (z == null)
        {
            throw new ArgumentNullException(nameof(z));
        }

        if (x.Length != y.Length || x.Length != z.Length)
        {
            throw new ArgumentException("X, Y, and Z arrays must have the same length.");
        }
    }

    private static void ValidateIndex(int index, int length, string parameterName)
    {
        if (index < 0 || index >= length)
        {
            throw new ArgumentOutOfRangeException(parameterName);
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
