# Coordinate Geometry vs. Shapely

## Native C# BenchmarkDotNet

The `benchmarks` project benchmarks the C# library directly, without Python.NET in the timed path. It includes polyline length, polygon area, point-in-polygon queries, 2D box/radius filters, caller-buffer filter overloads, prepared polygon batches, and uniform-grid point queries. The point-in-polygon comparison runs a batch loop in C# and includes a prepared `ReadOnlySpan<float>` kernel with precomputed ring bounds. The predicate-span baselines count matches without materializing result indices; the output-span filters and grid queries write to preallocated buffers.

The implemented optimization layers are:

1. Span-based scans over the SoA channels, with the buffer held under one read lock per batch.
2. Bounding-box rejection before radius distance checks; polygon containment also rejects against its cached AABB.
3. Batch filters and point-in-polygon queries write results to caller-provided spans.
4. `PreparedPolygon2D` snapshots ring coordinates and bounds for repeated queries.
5. `CoordinateGridIndex` provides a separate uniform-grid index over active point coordinates. It does not index arbitrary geometry envelopes.

Run the native benchmarks from the repository root with:

```powershell
$env:DOTNET_ROLL_FORWARD = "Major"
dotnet run --configuration Release --project benchmarks\CoordinateBenchmarks.csproj -- --filter "*GeometryBenchmarks*"
```

### Native Results

The benchmarks completed with BenchmarkDotNet `0.16.0-preview.2`. The projects target .NET 8, but the only installed runtime was .NET 11.0.0; `DOTNET_ROLL_FORWARD=Major` allowed the benchmark process to run on .NET 11.0.0. This is a direct C# run without Python.NET in the timed path.

| Benchmark | Mean | Allocated / operation |
|---|---:|---:|
| Polyline length XY, 10,000 vertices | 1.108 ms | 0 B |
| Polygon area, 256 vertices | 50.553 us | 112 B |
| Contains queries through C# API, 1,000 queries | 31.002 ms | 4,232,000 B |
| Contains queries, prepared span kernel, 1,000 queries | 299.449 us | 0 B |
| Contains queries, prepared polygon batch, 1,000 queries | 709.900 us | 0 B |
| Bounding-box filter, 30,000 points | 2.898 ms | 24,168 B |
| Bounding-box predicate span, 30,000 points | 54.843 us | 0 B |
| Bounding-box filter into caller span, 30,000 points | 141.193 us | 0 B |
| Radius filter, 30,000 points | 3.040 ms | 22,688 B |
| Radius predicate span, 30,000 points | 64.114 us | 0 B |
| Radius filter into caller span, 30,000 points | 129.287 us | 0 B |
| Grid bounding-box query, 30,000 indexed points | 7.313 us | 0 B |
| Grid radius query, 30,000 indexed points | 12.242 us | 0 B |

These are exploratory `ShortRun` measurements (one launch, three warmups, three measured iterations), not a rigorous performance claim. Several results have wide confidence intervals; in particular, the API filter and polygon-query comparisons should be rerun with a longer job on a machine with the intended .NET 8 runtime before drawing conclusions. Predicate-span methods only count matches; they are kernel baselines, not equivalent to materializing output indices. The grid was built in setup and only query costs are timed.

Environment: Windows 11 25H2, Intel Core i5-7200U @ 2.50 GHz (2 cores / 4 logical processors), 7.9 GB memory, .NET SDK 11.0.100, .NET runtime 11.0.0, x64 RyuJIT. The full BenchmarkDotNet CSV and Markdown exports are generated under `BenchmarkDotNet.Artifacts\results`.

## Native C# vs. Shapely

The table below replaces the earlier Python.NET comparison: C# values are from the native BenchmarkDotNet run above, and Shapely was freshly timed against the benchmark project's deterministic input formulas. Shapely geometry objects and point arrays were constructed before timing. Ratios are `C# / Shapely`; lower than `1x` means the C# row was faster in this run.

| Operation | C# implementation | C# native | Shapely | C# / Shapely |
|---|---|---:|---:|---:|
| Polyline length XY, 10,000 vertices | `CoordinateOps.GetPolylineLengthXY` | 1.108 ms | 0.0551 ms | 20.1x |
| Polygon area, 256 vertices | `CoordinateOps2.GetArea` | 50.553 us | 1.196 us | 42.3x |
| Point-in-polygon, 1,000 queries | Per-query `CoordinateOps2.ContainsPoint` | 31.002 ms | 0.1405 ms | 220.7x |
| Point-in-polygon, 1,000 queries | Prepared span kernel | 299.449 us | 0.1405 ms | 2.1x |
| Point-in-polygon, 1,000 queries | `PreparedPolygon2D.ContainsPoints` | 709.900 us | 0.1405 ms | 5.1x |
| Bounding box, 30,000 points | Allocating `FilterByBoundingBox2D` | 2.898 ms | 2.829 ms | 1.02x |
| Bounding box, 30,000 points | Caller-span `FilterByBoundingBox2D` | 141.193 us | 2.829 ms | 0.050x |
| Bounding box, 30,000 points | Predicate-only span kernel | 54.843 us | 2.829 ms | 0.019x |
| Radius, 30,000 points | Allocating `FilterByRadius2D` | 3.040 ms | 2.489 ms | 1.22x |
| Radius, 30,000 points | Caller-span `FilterByRadius2D` | 129.287 us | 2.489 ms | 0.052x |
| Radius, 30,000 points | Predicate-only span kernel | 64.114 us | 2.489 ms | 0.026x |

Shapely timings are medians of seven `timeit` repeats (1,000 calls for line length, 10,000 for area, 1,000 query batches, and 200 filter batches). The BDN figures are `ShortRun` means from three measured iterations. These timing methods and runtimes differ, so treat ratios as indicative rather than a controlled head-to-head result. Predicate-only kernels count matches without producing indices; do not compare them as full API replacements. The grid-query timings are C#-only and have no corresponding Shapely spatial-index benchmark here.

Both runs used Windows 11 on an Intel Core i5-7200U. C# ran under .NET 11.0.0 with BenchmarkDotNet `0.16.0-preview.2`; the project targets .NET 8 and used major-version roll-forward. Shapely ran under Python 3.14.7, NumPy 2.5.5, and Shapely 2.2.0. The input data matched the C# benchmark formulas: the line spans X=0..1000 with `y=sin(x*0.01)`, the polygon is a 256-vertex unit-circle ring, point-in-polygon uses 1,000 deterministic queries, and the filters use 30,000 deterministic points with a `[-0.25, 0.25]` box and radius `0.25`.