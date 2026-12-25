# Breaking Changes

[← Back to README](../README.md)



## 2.0.0

Runs that passed with 1.x can fail with 2.0.0.

- [A failed benchmark fails the run](#a-failed-benchmark-fails-the-run)
- [A change from zero is a regression](#a-change-from-zero-is-a-regression)
- [Nothing checked is no longer success](#nothing-checked-is-no-longer-success)
- [Every job is checked](#every-job-is-checked)
- [Ignored settings are reported](#ignored-settings-are-reported)
- [Memory units are 1024 based](#memory-units-are-1024-based)
- [More environment checks](#more-environment-checks)
- [The JSON status is text](#the-json-status-is-text)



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



## Nothing checked is no longer success

| What changed | 1.x | 2.0.0 |
|--------------|-----|-------|
| Report without benchmarks | Exit code `0` | Error, exit code `1` |
| Threshold rule that matches no benchmark | Silent | Warning |
| Matched benchmark without the metric (for example `-ta` without `MemoryDiagnoser`) | Silent | Warning |
| Benchmark removed or renamed in `compare` | Silent | Warning |
| Rule without parameters, such as `N.T.Method`, and parameterized benchmarks | Matched none of them | Matches all of them |

Warnings only change the exit code with `--fail-on-warnings`. In `compare`, warnings take priority over threshold hits, so a run that exited with `3` can now exit with `2`.



### How to proceed

1. **`No benchmarks found`:** check the path, and that BenchmarkDotNet produced results.
2. **A rule matched no benchmark:** fix the pattern or remove the rule. If you only run some benchmarks (`--filter`), this warning is expected.
3. **A value wasn't checked:** add `[MemoryDiagnoser]`, or remove the allocation threshold for that benchmark.
4. **A benchmark was removed on purpose:** update the baseline.
5. **New threshold hits on parameterized benchmarks:** the rule was not being applied before. Set the budget you want, with or without parameters.



## Every job is checked

| What changed | 1.x | 2.0.0 |
|--------------|-----|-------|
| Benchmark with several jobs or runtimes | Only the first one found was checked | Every job is checked, and named in the output |
| Same benchmark and job with different results | The first file won, silently | Error, exit code `1` |
| Names that differ only in case, such as `M(Value: "a")` and `M(Value: "A")` | Only one was checked | Both are checked |



### How to proceed

1. **New hits or failures:** they come from jobs that were not checked before. Set the budgets you want.
2. **`has different results for the same job`:** the folder has more than one run. Clean `BenchmarkDotNet.Artifacts` before running, or point to one run.
3. **`has different results that can't be told apart`:** two parameter values have the same text. Override `ToString()` in the parameter type.
4. **Scripts that read the table:** a `Job` column appears when a benchmark has several jobs.



## Ignored settings are reported

| What changed | 1.x | 2.0.0 |
|--------------|-----|-------|
| Unknown `PBREPORTER_` variable, unknown section in the config file, or a setting with the wrong shape | Silent | Warning |

Warnings only change the exit code with `--fail-on-warnings`. See [Ignored Settings](configuration.md#ignored-settings).



### How to proceed

1. **A misspelled variable or section:** fix the name. The threshold it sets was not being checked, so new hits can appear.
2. **Your own variable starts with `PBREPORTER_`:** rename it.



## Memory units are 1024 based

The thresholds used 1 KB = 1000 B, while the reports used 1 KB = 1024 B. So a benchmark shown as `9.863 KB` (10 100 B) hit `-ta 10kb`. Both now use 1024.

| Threshold | 1.x | 2.0.0 |
|-----------|-----|-------|
| `10kb` | 10 000 B | 10 240 B |
| `10mb` | 10 000 000 B | 10 485 760 B |
| `1gb` | 1 000 000 000 B | 1 073 741 824 B |

This applies to `-ta`, the `PBREPORTER_` variables and the config file, in `compare` and `gate`. Time thresholds, `b` and `%` don't change.

Budgets in `kb`, `mb` or `gb` are now looser (2.4%, 4.9% and 7.4%), so a run that failed by a small margin can pass.



### How to proceed

1. **To keep exactly the same limit,** write it in bytes: `10kb` becomes `10000b`, `10mb` becomes `10000000b`.
2. **You chose the budget by reading a report** (for example `10kb` for a benchmark shown as `9.8 KB`): keep it, it now means what you read.
3. **You want the new units with the same strictness:** divide by 1.024 for `kb` (`10kb` becomes `9.765kb`), by 1.048576 for `mb`.
4. **Check what changes:** search your pipelines, `pbreporter.yml` and `PBREPORTER_` variables for `kb`, `mb` and `gb`.



## More environment checks

| What changed | 1.x | 2.0.0 |
|--------------|-----|-------|
| Baseline and target with different BenchmarkDotNet versions (`compare`) | Silent | Warning |
| Report executed with a debugger attached (`compare` and `gate`) | Silent | Warning |

Warnings only change the exit code with `--fail-on-warnings`.



### How to proceed

1. **Different BenchmarkDotNet versions:** after upgrading it, create a new baseline.
2. **Debugger attached:** run the benchmarks from the command line, not from the IDE debugger.



## The JSON status is text

In the `compare` JSON report, `Status` was a number. It is now a word in `SnakeCaseUpper`: upper case letters, with `_`
between words.

| 1.x | 2.0.0 |
|-----|-------|
| `0` | `"NEW"` |
| `1` | `"WORSE"` |
| `2` | `"EQUAL"` |
| `3` | `"BETTER"` |
| `4` | `"REMOVED"` |



### How to proceed

1. **Your scripts read the JSON report:** compare the text instead of the number, for example `.Mean.Status == "WORSE"` instead of `.Mean.Status == 1`.
2. **You store old JSON reports and mix them with new ones:** convert the numbers with the table above.

