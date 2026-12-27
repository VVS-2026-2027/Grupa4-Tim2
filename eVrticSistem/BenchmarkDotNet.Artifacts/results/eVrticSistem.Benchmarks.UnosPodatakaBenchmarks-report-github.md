```

BenchmarkDotNet v0.14.0, Windows 10 (10.0.19045.6466/22H2/2022Update)
12th Gen Intel Core i5-1235U, 1 CPU, 12 logical and 10 physical cores
.NET SDK 11.0.101
  [Host] : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX2

Job=InProcess  Toolchain=InProcessEmitToolchain  

```
| Method   | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|--------- |----------:|---------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Original |  99.15 μs | 1.922 μs | 1.704 μs |  1.00 |    0.02 | 13.6719 | 0.9766 |  89.08 KB |        1.00 |
| Tuning1  | 110.74 μs | 2.206 μs | 4.251 μs |  1.12 |    0.05 | 14.4043 | 1.0986 |  88.52 KB |        0.99 |
| Tuning2  | 110.87 μs | 2.170 μs | 2.030 μs |  1.12 |    0.03 | 14.4043 | 1.0986 |   88.3 KB |        0.99 |
| Tuning3  | 104.78 μs | 1.616 μs | 1.432 μs |  1.06 |    0.02 | 14.4043 | 1.0986 |  88.29 KB |        0.99 |
