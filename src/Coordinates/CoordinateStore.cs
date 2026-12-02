using System;
using System.Threading;

internal enum CoordinateChannel
{
    X,
    Y,
    Z,
    M
}

internal ref struct CoordinateBufferReadScope
{
    private readonly CoordinateBuffer _owner;
    private bool _disposed;

    internal CoordinateBufferReadScope(
        CoordinateBuffer owner,
        float[] x,
        float[] y,
        float[] z,
        float[] m,
        ulong[] validity,
        int count)
    {
        _owner = owner;
        X = x;
        Y = y;
        Z = z;
        M = m;
        Validity = validity;
        Count = count;
        _disposed = false;
    }

    internal ReadOnlySpan<float> X { get; }
    internal ReadOnlySpan<float> Y { get; }
    internal ReadOnlySpan<float> Z { get; }
    internal ReadOnlySpan<float> M { get; }
    internal ReadOnlySpan<ulong> Validity { get; }
    internal int Count { get; }

    internal bool IsValid(int index)
    {
        if (index < 0 || index >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return (Validity[index / 64] & (1UL << (index % 64))) != 0;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _owner.ReleaseReadScope();
            _disposed = true;
        }
    }
}

public sealed class CoordinateBuffer
{
    private readonly object _sync = new object();
    private readonly ulong[] _validity;
    private readonly float[] _x;
    private readonly float[] _y;
    private readonly float[] _z;
    private readonly float[] _m;
    private int _count;

    public CoordinateBuffer(int size)
    {
        if (size < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        Size = size;
        _validity = new ulong[size / 64 + (size % 64 == 0 ? 0 : 1)];
        _x = new float[size];
        _y = new float[size];
        _z = new float[size];
        _m = new float[size];
    }

    public int Size { get; }

    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _count;
            }
        }
    }

    public float[] X { get { lock (_sync) return (float[])_x.Clone(); } }
    public float[] Y { get { lock (_sync) return (float[])_y.Clone(); } }
    public float[] Z { get { lock (_sync) return (float[])_z.Clone(); } }
    public float[] M { get { lock (_sync) return (float[])_m.Clone(); } }

    public void Add(float x, float y, float z, float m)
    {
        lock (_sync)
        {
            if (_count >= Size)
            {
                throw new InvalidOperationException("Buffer is full.");
            }

            _x[_count] = x;
            _y[_count] = y;
            _z[_count] = z;
            _m[_count] = m;
            SetValid(_count, true);
            _count++;
        }
    }

    public void Remove(int index)
    {
        lock (_sync)
        {
            ValidateIndex(index);

            for (int i = index; i < _count - 1; i++)
            {
                _x[i] = _x[i + 1];
                _y[i] = _y[i + 1];
                _z[i] = _z[i + 1];
                _m[i] = _m[i + 1];
                SetValid(i, IsValidCore(i + 1));
            }

            _count--;
            SetValid(_count, false);
        }
    }

    public bool IsValid(int index)
    {
        lock (_sync)
        {
            ValidateIndex(index);
            return IsValidCore(index);
        }
    }

    public (float X, float Y, float Z, float M) GetCoordinate(int index)
    {
        lock (_sync)
        {
            ValidateIndex(index);
            return (_x[index], _y[index], _z[index], _m[index]);
        }
    }

    internal void SetCoordinateAt(
        int index,
        float x,
        float y,
        float z,
        float m)
    {
        lock (_sync)
        {
            ValidateIndex(index);
            _x[index] = x;
            _y[index] = y;
            _z[index] = z;
            _m[index] = m;
        }
    }

    internal float GetChannelAt(int index, CoordinateChannel channel)
    {
        lock (_sync)
        {
            ValidateIndex(index);
            return GetChannelCore(index, channel);
        }
    }

    internal void SetChannelAt(
        int index,
        CoordinateChannel channel,
        float value)
    {
        lock (_sync)
        {
            ValidateIndex(index);
            SetChannelCore(index, channel, value);
        }
    }

    public (float[] X, float[] Y, float[] Z, float[] M, int Count) GetSnapshot()
    {
        lock (_sync)
        {
            return (
                CopyUsed(_x),
                CopyUsed(_y),
                CopyUsed(_z),
                CopyUsed(_m),
                _count);
        }
    }

    internal CoordinateBufferReadScope AcquireReadScope()
    {
        Monitor.Enter(_sync);
        return new CoordinateBufferReadScope(
            this,
            _x,
            _y,
            _z,
            _m,
            _validity,
            _count);
    }

    internal void ReleaseReadScope()
    {
        Monitor.Exit(_sync);
    }

    public void Clear()
    {
        lock (_sync)
        {
            Array.Clear(_validity, 0, _validity.Length);
            _count = 0;
        }
    }

    private void ValidateIndex(int index)
    {
        if (index < 0 || index >= _count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    private bool IsValidCore(int index)
    {
        return (_validity[index / 64] & (1UL << (index % 64))) != 0;
    }

    private float GetChannelCore(int index, CoordinateChannel channel)
    {
        switch (channel)
        {
            case CoordinateChannel.X:
                return _x[index];
            case CoordinateChannel.Y:
                return _y[index];
            case CoordinateChannel.Z:
                return _z[index];
            case CoordinateChannel.M:
                return _m[index];
            default:
                throw new ArgumentOutOfRangeException(nameof(channel));
        }
    }

    private void SetChannelCore(int index, CoordinateChannel channel, float value)
    {
        switch (channel)
        {
            case CoordinateChannel.X:
                _x[index] = value;
                break;
            case CoordinateChannel.Y:
                _y[index] = value;
                break;
            case CoordinateChannel.Z:
                _z[index] = value;
                break;
            case CoordinateChannel.M:
                _m[index] = value;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(channel));
        }
    }

    private void SetValid(int index, bool valid)
    {
        ulong bit = 1UL << (index % 64);
        if (valid)
        {
            _validity[index / 64] |= bit;
        }
        else
        {
            _validity[index / 64] &= ~bit;
        }
    }

    private float[] CopyUsed(float[] source)
    {
        var copy = new float[_count];
        Array.Copy(source, copy, _count);
        return copy;
    }
}
