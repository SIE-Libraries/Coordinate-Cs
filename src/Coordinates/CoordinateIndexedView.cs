using System;
using System.Collections.Generic;
using System.Linq;

public sealed class CoordinateIndexedView
{
    private readonly CoordinateBuffer _buffer;
    private readonly int[] _storeIndices;

    public CoordinateIndexedView(
        CoordinateBuffer buffer,
        IEnumerable<int> storeIndices,
        bool writable = false)
    {
        _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
        if (storeIndices == null)
        {
            throw new ArgumentNullException(nameof(storeIndices));
        }

        _storeIndices = storeIndices.ToArray();
        int storeCount = _buffer.Count;
        for (int i = 0; i < _storeIndices.Length; i++)
        {
            if (_storeIndices[i] < 0 || _storeIndices[i] >= storeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(storeIndices));
            }
        }

        IsWritable = writable;
        X = new CoordinateIndexedChannelView(this, CoordinateChannel.X);
        Y = new CoordinateIndexedChannelView(this, CoordinateChannel.Y);
        Z = new CoordinateIndexedChannelView(this, CoordinateChannel.Z);
        M = new CoordinateIndexedChannelView(this, CoordinateChannel.M);
    }

    public int Length { get { return _storeIndices.Length; } }
    public bool IsWritable { get; }

    public CoordinateIndexedChannelView X { get; }
    public CoordinateIndexedChannelView Y { get; }
    public CoordinateIndexedChannelView Z { get; }
    public CoordinateIndexedChannelView M { get; }

    public int GetStoreIndex(int localIndex)
    {
        return _storeIndices[ValidateLocalIndex(localIndex)];
    }

    public int[] GetStoreIndices()
    {
        return (int[])_storeIndices.Clone();
    }

    public (float X, float Y, float Z, float M) GetCoordinate(int localIndex)
    {
        return _buffer.GetCoordinate(GetStoreIndex(localIndex));
    }

    public void SetCoordinate(int localIndex, float x, float y, float z, float m)
    {
        EnsureWritable();
        _buffer.SetCoordinateAt(GetStoreIndex(localIndex), x, y, z, m);
    }

    public bool IsValid(int localIndex)
    {
        return _buffer.IsValid(GetStoreIndex(localIndex));
    }

    public int[] GetValidOffsets()
    {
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
        return _buffer.GetChannelAt(GetStoreIndex(localIndex), channel);
    }

    internal CoordinateReadScope AcquireReadScope()
    {
        var bufferScope = _buffer.AcquireReadScope();
        for (int i = 0; i < _storeIndices.Length; i++)
        {
            if (_storeIndices[i] >= bufferScope.Count)
            {
                bufferScope.Dispose();
                throw new InvalidOperationException(
                    "The indexed view references a coordinate outside the current store.");
            }
        }

        return new CoordinateReadScope(
            bufferScope,
            0,
            _storeIndices.Length,
            _storeIndices,
            hasStoreIndices: true);
    }

    internal void SetChannel(int localIndex, CoordinateChannel channel, float value)
    {
        EnsureWritable();
        _buffer.SetChannelAt(GetStoreIndex(localIndex), channel, value);
    }

    private int ValidateLocalIndex(int localIndex)
    {
        if (localIndex < 0 || localIndex >= Length)
        {
            throw new ArgumentOutOfRangeException(nameof(localIndex));
        }

        return localIndex;
    }

    private void EnsureWritable()
    {
        if (!IsWritable)
        {
            throw new InvalidOperationException("The coordinate view is read-only.");
        }
    }
}

public sealed class CoordinateIndexedChannelView
{
    private readonly CoordinateIndexedView _view;
    private readonly CoordinateChannel _channel;

    internal CoordinateIndexedChannelView(
        CoordinateIndexedView view,
        CoordinateChannel channel)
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
