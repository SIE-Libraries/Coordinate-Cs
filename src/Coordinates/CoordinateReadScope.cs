using System;

internal ref struct CoordinateReadScope
{
    private CoordinateBufferReadScope _bufferScope;
    private readonly int _startIndex;
    private readonly ReadOnlySpan<int> _storeIndices;
    private readonly bool _hasStoreIndices;

    internal CoordinateReadScope(
        CoordinateBufferReadScope bufferScope,
        int startIndex,
        int length,
        ReadOnlySpan<int> storeIndices,
        bool hasStoreIndices)
    {
        _bufferScope = bufferScope;
        _startIndex = startIndex;
        Length = length;
        _storeIndices = storeIndices;
        _hasStoreIndices = hasStoreIndices;
    }

    internal int Length { get; }
    internal ReadOnlySpan<float> X { get { return _bufferScope.X; } }
    internal ReadOnlySpan<float> Y { get { return _bufferScope.Y; } }
    internal ReadOnlySpan<float> Z { get { return _bufferScope.Z; } }
    internal ReadOnlySpan<float> M { get { return _bufferScope.M; } }

    internal int GetStoreIndex(int localIndex)
    {
        if (localIndex < 0 || localIndex >= Length)
        {
            throw new ArgumentOutOfRangeException(nameof(localIndex));
        }

        return _hasStoreIndices
            ? _storeIndices[localIndex]
            : _startIndex + localIndex;
    }

    internal bool IsValid(int storeIndex)
    {
        return _bufferScope.IsValid(storeIndex);
    }

    public void Dispose()
    {
        _bufferScope.Dispose();
    }
}
