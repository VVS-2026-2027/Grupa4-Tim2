```

BenchmarkDotNet v0.14.0, Windows 10 (10.0.19045.6466/22H2/2022Update)
12th Gen Intel Core i5-1235U, 1 CPU, 12 logical and 10 physical cores
.NET SDK 11.0.101
  [Host] : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX2

Job=InProcess  Toolchain=InProcessEmitToolchain  

```
| Method   | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|--------- |----------:|---------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Original |  92.13 μs | 1.570 μs | 1.311 μs |  1.00 |    0.02 | 13.6719 | 0.9766 |  88.97 KB |        1.00 |
| Tuning1  | 104.20 μs | 2.208 μs | 6.441 μs |  1.13 |    0.07 | 14.4043 | 1.0986 |   88.4 KB |        0.99 |
| Tuning2  | 105.30 μs | 1.905 μs | 1.782 μs |  1.14 |    0.02 | 14.2822 | 1.0986 |  88.18 KB |        0.99 |
