# Breaking Changes

[← Back to README](../README.md)



## 2.0.0

A benchmark that failed to run (for example, because it threw an exception) now fails the run.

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
