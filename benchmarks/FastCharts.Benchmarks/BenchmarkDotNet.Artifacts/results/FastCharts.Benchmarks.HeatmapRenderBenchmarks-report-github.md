```

BenchmarkDotNet v0.14.0, Windows 11 (10.0.26200.9974)
Unknown processor
.NET SDK 11.0.100
  [Host]   : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX2
  ShortRun : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX2

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                   | GridSize | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated  | Alloc Ratio |
|------------------------- |--------- |----------:|----------:|----------:|------:|--------:|--------:|--------:|--------:|-----------:|------------:|
| **RenderCachedImage**        | **100**      |  **5.114 ms** |  **3.343 ms** | **0.1833 ms** |  **1.00** |    **0.04** |       **-** |       **-** |       **-** |   **17.89 KB** |        **1.00** |
| RenderAfterValuesChanged | 100      |  6.310 ms |  7.764 ms | 0.4256 ms |  1.23 |    0.08 |  7.8125 |       - |       - |   57.56 KB |        3.22 |
|                          |          |           |           |           |       |         |         |         |         |            |             |
| **RenderCachedImage**        | **1000**     |  **6.208 ms** |  **2.613 ms** | **0.1433 ms** |  **1.00** |    **0.03** |       **-** |       **-** |       **-** |   **17.89 KB** |        **1.00** |
| RenderAfterValuesChanged | 1000     | 34.339 ms | 10.175 ms | 0.5577 ms |  5.53 |    0.14 | 66.6667 | 66.6667 | 66.6667 | 3924.79 KB |      219.34 |
