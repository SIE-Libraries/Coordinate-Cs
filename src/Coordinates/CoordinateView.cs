using System;

public sealed class CoordinateView
{
    private readonly CoordinateBuffer _buffer;

    public CoordinateView(
        CoordinateBuffer buffer,
        int startIndex,
        int length,
        bool writable = false)
    {
        _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        ValidateWindow(_buffer, startIndex, length);

        StartIndex = startIndex;
        Length = length;
        IsWritable = writable;
        X = new CoordinateChannelView(this, CoordinateChannel.X);
        Y = new CoordinateChannelView(this, CoordinateChannel.Y);
        Z = new CoordinateChannelView(this, CoordinateChannel.Z);
        M = new CoordinateChannelView(this, CoordinateChannel.M);
    }

    public int StartIndex { get; }
    public int Length { get; }
    public bool IsWritable { get; }

    public CoordinateChannelView X { get; }
    public CoordinateChannelView Y { get; }
    public CoordinateChannelView Z { get; }
    public CoordinateChannelView M { get; }

    public int GetStoreIndex(int localIndex)
    {
        return ResolveStoreIndex(localIndex);
    }

    public (float X, float Y, float Z, float M) GetCoordinate(int localIndex)
    {
        return _buffer.GetCoordinate(ResolveStoreIndex(localIndex));
    }

    public CoordinatePointView GetPointView(int localIndex)
    {
        GetValidCoordinate(localIndex);
        return new CoordinatePointView(this, localIndex);
    }

    public void SetCoordinate(int localIndex, float x, float y, float z, float m)
    {
        EnsureWritable();
        _buffer.SetCoordinateAt(ResolveStoreIndex(localIndex), x, y, z, m);
    }

    public bool IsValid(int localIndex)
    {
        return _buffer.IsValid(ResolveStoreIndex(localIndex));
    }

    public int[] GetValidOffsets()
    {
        ValidateWindow(_buffer, StartIndex, Length);
        var offsets = new int[Length];
        int validCount = 0;
        for (int i = 0; i < Length; i++)
        {
            if (IsValid(i))
            {
                offsets[validCount++] = i;
            }
        }

        Array.Resize(ref offsets, validCount);
        return offsets;
    }

    internal float GetChannel(int localIndex, CoordinateChannel channel)
    {
        return _buffer.GetChannelAt(ResolveStoreIndex(localIndex), channel);
    }

    internal CoordinateReadScope AcquireReadScope()
    {
        var bufferScope = _buffer.AcquireReadScope();
        if (StartIndex < 0 || StartIndex > bufferScope.Count)
        {
            bufferScope.Dispose();
            throw new ArgumentOutOfRangeException(nameof(StartIndex));
        }

        if (Length < 0 || Length > bufferScope.Count - StartIndex)
        {
            bufferScope.Dispose();
            throw new ArgumentOutOfRangeException(nameof(Length));
        }

        return new CoordinateReadScope(
            bufferScope,
            StartIndex,
            Length,
            ReadOnlySpan<int>.Empty,
            hasStoreIndices: false);
    }

    internal void SetChannel(int localIndex, CoordinateChannel channel, float value)
    {
        EnsureWritable();
        _buffer.SetChannelAt(ResolveStoreIndex(localIndex), channel, value);
    }

    internal (float X, float Y, float Z, float M) GetValidCoordinate(int localIndex)
    {
        int storeIndex = ResolveStoreIndex(localIndex);
        if (!_buffer.IsValid(storeIndex))
        {
            throw new InvalidOperationException("The coordinate at the specified index is invalid.");
        }

        return _buffer.GetCoordinate(storeIndex);
    }

    private void EnsureWritable()
    {
        if (!IsWritable)
        {
            throw new InvalidOperationException("The coordinate view is read-only.");
        }
    }

    private int ResolveStoreIndex(int localIndex)
    {
        ValidateWindow(_buffer, StartIndex, Length);
        if (localIndex < 0 || localIndex >= Length)
        {
            throw new ArgumentOutOfRangeException(nameof(localIndex));
        }

        return StartIndex + localIndex;
    }

    private static void ValidateWindow(CoordinateBuffer buffer, int startIndex, int length)
    {
        int count = buffer.Count;
        if (startIndex < 0 || startIndex > count)
        {
            throw new ArgumentOutOfRangeException(nameof(startIndex));
        }

        if (length < 0 || length > count - startIndex)
        {
            throw new ArgumentOutOfRangeException(nameof(length));
        }
    }
}

public sealed class CoordinateChannelView
{
    private readonly CoordinateView _view;
    private readonly CoordinateChannel _channel;

    internal CoordinateChannelView(CoordinateView view, CoordinateChannel channel)
    {
        _view = view;
        _channel = channel;
    }

    public int Length
    {
        get { return _view.Length; }
    }

    public float this[int localIndex]
    {
        get { return _view.GetChannel(localIndex, _channel); }
        set { _view.SetChannel(localIndex, _channel, value); }
    }
}