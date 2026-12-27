```

BenchmarkDotNet v0.14.0, Windows 10 (10.0.19045.6466/22H2/2022Update)
12th Gen Intel Core i5-1235U, 1 CPU, 12 logical and 10 physical cores
.NET SDK 11.0.101
  [Host] : .NET 8.0.34 (8.0.3426.52217), X64 RyuJIT AVX2

IterationCount=10  LaunchCount=1  WarmupCount=3  

```
| Method   | BrojDjece | Mean | Error | Ratio | RatioSD | Alloc Ratio |
|--------- |---------- |-----:|------:|------:|--------:|------------:|
| Original | 50        |   NA |    NA |     ? |       ? |           ? |

Benchmarks with issues:
  OdgajateljPregledBenchmarks.Original: Job-RDRWNV(IterationCount=10, LaunchCount=1, WarmupCount=3) [BrojDjece=50]
