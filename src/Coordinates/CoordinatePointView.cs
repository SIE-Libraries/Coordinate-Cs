using System;

public sealed class CoordinatePointView
{
    private readonly CoordinateView _view;

    internal CoordinatePointView(CoordinateView view, int localIndex)
    {
        _view = view;
        Index = localIndex;
    }

    public int Index { get; }

    public float X { get { return GetCoordinate().X; } }
    public float Y { get { return GetCoordinate().Y; } }
    public float Z { get { return GetCoordinate().Z; } }
    public float M { get { return GetCoordinate().M; } }

    public (float X, float Y, float Z, float M) GetCoordinate()
    {
        return _view.GetValidCoordinate(Index);
    }

    public (double X, double Y, double Z, double M) GetDeltaTo(CoordinatePointView other)
    {
        if (other == null)
        {
            throw new ArgumentNullException(nameof(other));
        }

        var first = GetCoordinate();
        var second = other.GetCoordinate();
        return (
            (double)second.X - first.X,
            (double)second.Y - first.Y,
            (double)second.Z - first.Z,
            (double)second.M - first.M);
    }

    public double GetDistanceXYTo(CoordinatePointView other)
    {
        var delta = GetDeltaTo(other);
        return Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
    }

    public double GetDistanceXYZTo(CoordinatePointView other)
    {
        var delta = GetDeltaTo(other);
        return Math.Sqrt(
            delta.X * delta.X +
            delta.Y * delta.Y +
            delta.Z * delta.Z);
    }

    public double GetDistanceXYZMTo(CoordinatePointView other)
    {
        var delta = GetDeltaTo(other);
        return Math.Sqrt(
            delta.X * delta.X +
            delta.Y * delta.Y +
            delta.Z * delta.Z +
            delta.M * delta.M);
    }
}
