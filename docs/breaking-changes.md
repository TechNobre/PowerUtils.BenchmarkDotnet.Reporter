# Breaking Changes

[← Back to README](../README.md)



## 2.0.0

Runs that passed with 1.x can fail with 2.0.0.

- [A failed benchmark fails the run](#a-failed-benchmark-fails-the-run)
- [A change from zero is a regression](#a-change-from-zero-is-a-regression)



## A failed benchmark fails the run

A benchmark that failed to run is, for example, one that threw an exception.

| What changed | 1.x | 2.0.0 |
|--------------|-----|-------|
| Failed benchmark in `gate`, or in the `compare` target | Passed, or the whole report was rejected (with `MemoryDiagnoser`) | Listed under `Failures`, exit code `1`, even without `--fail-on-threshold-hit` |
| Failed benchmark only in the `compare` baseline | Passed, or the whole report was rejected (with `MemoryDiagnoser`) | Warning, exit code `2` with `--fail-on-warnings` |
| Run with a failed benchmark and also warnings or threshold hits | Exit code `2` or `3` | Exit code `1` |
| JSON output | No `Failures` field | New `Failures` field |



### How to proceed

1. **The run now exits with code `1`:** look at `Failures` in the output. Fix each benchmark listed there, or leave it out of the BenchmarkDotNet run.
2. **Your scripts check exit codes:** treat `1` as a failed run.
3. **You read the JSON output:** accept the new `Failures` field.
4. **You can't upgrade yet:** stay on 1.x.

```bash
dotnet tool uninstall --global PowerUtils.BenchmarkDotnet.Reporter
dotnet tool install --global PowerUtils.BenchmarkDotnet.Reporter --version 1.8.2
```



## A change from zero is a regression

| What changed (`compare`) | 1.x | 2.0.0 |
|--------------------------|-----|-------|
| Allocation grows from 0 B, with a percentage `-ta` | No hit | Hit (exit code `3` with `--fail-on-threshold-hit`) |
| GC collections go from 0 to more than 0 | `New` | `Worse` |
| GC collections go from more than 0 to 0 | `Removed` | `Better` |
| JSON output of those GC metrics | The zero side is `null` | The zero side is `0`, and `Status` is different |

You can now also use `-ta 0b` (and `0%` in `compare`), which 1.x rejected as invalid.



### How to proceed

1. **A new allocation hit:** remove the allocation, or give that benchmark its own budget, for example `-ta "MyNamespace.MyClass.MyMethod=100b"`. An absolute budget replaces the percentage rule for that benchmark.
2. **You read the JSON output:** expect `0` where a GC metric had `null`, and the new `Status` values.
