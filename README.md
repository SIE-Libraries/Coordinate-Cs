SoA Coordinate Geometry Tool (C#)

A lightweight, thread-safe Structure-of-Arrays (SoA) coordinate store and index-based geometry view layer in C# for games and general spatial computing.

Architecture Overview

Instead of storing points as an Array of Structures (AoS), coordinates are stored in separate contiguous channel arrays alongside a packed bitmask:

Coordinate Channels (X, Y, Z, M): Parallel flat arrays of equal capacity for cache-friendly access and span/SIMD-friendly processing.

Active Bitmask (ulong[]): 64-bit words tracking active (1) vs. deleted (0) coordinate slots in place without shifting or reallocating coordinate arrays.

Synchronization: Coordinate buffer reads and writes are protected by a monitor lock. Span-based batch filters hold one read scope for the duration of a scan.

Index-Based Geometry Views: Shapes (points, polylines, polygon rings) reference coordinate indices or slice ranges rather than copying coordinate tuples.

Project Layout

src/ — The .NET library project.

src/Coordinates/ — X, Y, Z, M coordinate buffer and range/index view abstractions.

src/Ops/ — Geometric and spatial algorithms operating over indices and spans.

Python.NET Wrapper

Install the Python dependency with `python -m pip install -r requirements.txt`. The wrapper loads CoreCLR and builds the C# project if its Debug assembly is missing.

```python
from wrapper import CoordinateBuffer, CoordinateOps

buffer = CoordinateBuffer(2)
buffer.add(0, 0, 0)
buffer.add(3, 4, 0)
line = buffer.range_view(0, 2)

print(CoordinateOps.polyline_length_xyz(line))
```

NuGet Package

Create a Release package with `dotnet pack src\coordinatetool.csproj --configuration Release --output artifacts`. The package metadata sets version `1.0.0` and includes this README and the Apache 2.0 license.

Implemented Capabilities

Coordinate Store: Fixed-capacity parallel X, Y, Z, M channels, active checks, and range slicing.

Coordinate & Shape Views: Index-based access for points, polylines, and closed polygon rings.

Geometry Algorithms: Polyline length and cumulative distance, point-to-segment distance, 2D polygon area, winding order and centroid, and point-in-polygon tests.

Batch Filters: 2D/3D bounding-box and radius filters can write store indices to caller-provided `Span<int>` buffers. The destination must be at least as long as the input view; matches are written in view order.

Prepared Polygon: `PreparedPolygon2D` snapshots a ring's XY arrays and bounds for repeated point queries. `ContainsPoints` accepts query spans and writes results to a caller-provided `Span<bool>`.

Point Grid Index: `CoordinateGridIndex` builds a uniform grid over active finite XY coordinates in a range view. It supports bounding-box and radius queries into caller-provided buffers; result order follows grid traversal, not source-view order.

Prepared polygons and grid indexes are immutable snapshots. Rebuild them after changing source coordinates or active slots. Batch filters read the coordinate arrays and validity bitmask under one buffer lock. `CoordinateGridIndex` is a point index, not an index over polygon or polyline envelopes.

Design Conventions

Private fields use a leading underscore (_x, _y, _z, _m, _activeMask, _count).

Structs and spans use ref / in / ReadOnlySpan<T> thoughtfully where avoiding copies or mutating state/buffers matters.

Roadmap

[x] Polyline length and cumulative distance

[x] Point-to-segment closest point and distance

[x] Point-in-2D-polygon testing

[x] Batch bounding-box and radius filtering

[ ] Active popcount and slot compaction with index remapping

[x] Prepared polygon bounds and span-based batch containment

[x] Uniform-grid index for active points

Run the focused optimization smoke checks with:

```powershell
dotnet run --configuration Release --project tests\CoordinateTool.SmokeTests.csproj
```

License

Licensed under the Apache License, Version 2.0.