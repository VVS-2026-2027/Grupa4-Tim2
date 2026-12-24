```

BenchmarkDotNet v0.14.0, Windows 10 (10.0.19045.6466/22H2/2022Update)
12th Gen Intel Core i5-1235U, 1 CPU, 12 logical and 10 physical cores
.NET SDK 11.0.101
  [Host] : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX2

Job=InProcess  Toolchain=InProcessEmitToolchain  

```
| Method   | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|--------- |----------:|---------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Original |  95.97 μs | 1.895 μs | 2.778 μs |  1.00 |    0.04 | 13.6719 | 0.9766 |  89.26 KB |        1.00 |
| Tuning1  | 102.51 μs | 2.046 μs | 5.282 μs |  1.07 |    0.06 | 14.4043 | 1.0986 |   88.7 KB |        0.99 |
| Tuning2  | 109.09 μs | 2.155 μs | 1.911 μs |  1.14 |    0.04 | 14.4043 | 1.0986 |  88.48 KB |        0.99 |
