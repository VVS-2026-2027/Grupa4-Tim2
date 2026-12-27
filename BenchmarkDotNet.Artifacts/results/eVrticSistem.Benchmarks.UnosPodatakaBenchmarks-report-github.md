```

BenchmarkDotNet v0.14.0, Windows 10 (10.0.19045.6466/22H2/2022Update)
12th Gen Intel Core i5-1235U, 1 CPU, 12 logical and 10 physical cores
.NET SDK 11.0.101
  [Host] : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX2

Job=InProcess  Toolchain=InProcessEmitToolchain  

```
| Method   | Mean     | Error    | StdDev   | Median   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|--------- |---------:|---------:|---------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Original | 94.26 μs | 2.047 μs | 5.875 μs | 92.06 μs |  1.00 |    0.09 | 13.6719 | 0.9766 |  89.02 KB |        1.00 |
