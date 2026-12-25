# Breaking Changes

[← Back to README](../README.md)



## 2.0.0

Runs that passed with 1.x can fail with 2.0.0, and a few that failed can pass: see [Noise is not a regression](#noise-is-not-a-regression).

- [A failed benchmark fails the run](#a-failed-benchmark-fails-the-run)
- [A change from zero is a regression](#a-change-from-zero-is-a-regression)
- [Nothing checked is no longer success](#nothing-checked-is-no-longer-success)
- [Every job is checked](#every-job-is-checked)
- [Ignored settings are reported](#ignored-settings-are-reported)
- [Memory units are 1024 based](#memory-units-are-1024-based)
- [More environment checks](#more-environment-checks)
- [The JSON status is text](#the-json-status-is-text)
- [Noise is not a regression](#noise-is-not-a-regression)
- [A threshold hit always fails `compare`](#a-threshold-hit-always-fails-compare)
- [Tiny time differences are ignored](#tiny-time-differences-are-ignored)



## A failed benchmark fails the run

A benchmark that failed to run is, for example, one that threw an exception.

| What changed | 1.x | 2.0.0 |
|--------------|-----|-------|
| Failed benchmark in `gate`, or in the `compare` target | Passed, or the whole report was rejected (with `MemoryDiagnoser`) | Listed under `Failures`, exit code `1`, even without setting a threshold |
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
| Allocation grows from 0 B, with a percentage `-ta` | No hit | Hit (exit code `3`) |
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



## Noise is not a regression

This applies to the time thresholds (`--threshold-mean`) of `compare`.



### The problem

BenchmarkDotNet measures each benchmark several times. Versions 1.x compared only the means of those values. When the
values vary a lot, two runs of the **same code** can have quite different means, and the run failed.



### The new rule

A time threshold, global or scoped, in `%` or in time units, is hit when **both** are true:

1. The difference between the means is above the threshold (as before).
2. The Mann-Whitney U test says that the two sets of values differ: two-sided, p < 0.05, fixed.

The test asks "is there a difference?", not "is the difference above the threshold?". The threshold still applies to
the mean.

The test uses the time of every iteration of both runs, and doesn't assume that times are normally distributed, which
benchmark times rarely are.



### Before and after

Two runs of a noisy benchmark:

| | Measured values (ns) | Mean |
|---|----------------------|------|
| Baseline | 62, 75, 180, 48, 135 | 100 |
| Target | 70, 98, 160, 52, 150 | 106 |

```bash
pbreporter compare -b baseline.json -t target.json -tm 5% -ft
```

**1.x**, exit code `3`:

```text
Mean threshold hit for 'Demo.Benchmarks.NoisyBenchmarks.Noisy'
```

**2.0.0**, without `-ft`, which [no longer exists](#a-threshold-hit-always-fails-compare) (p = 0.841), exit code `0`, or
`2` with `--fail-on-warnings`:

```text
Mean threshold not applied to 'Demo.Benchmarks.NoisyBenchmarks.Noisy': the difference is not significant (p = 0.841).
```

A real regression still fails. These are two jobs of the same benchmark, before and after a change:

| Job | Baseline | Target | Difference | Values | p | 1.x | 2.0.0 |
|-----|----------|--------|------------|--------|---|-----|-------|
| `Long` | 20.19 ns | 21.83 ns | +8.12% | 10 and 10 | 0.00001 | hit | hit |
| `Short` | 15.76 ns | 18.71 ns | +18.72% | 5 and 5 | 0.008 | hit | hit |



### Too few measurements

With few values the test can never reach p < 0.05, even when every new value is above every old one:

| Values on each side | Smallest possible p | Can be tested |
|---------------------|---------------------|---------------|
| 1 (dry run) | 1 | No |
| 3 (`ShortRun`) | 0.10 | No |
| 4 | 0.029 | Yes |
| 5 | 0.008 | Yes |

Treating these as "not significant" would let real regressions pass. So the threshold still counts, as in 1.x, with a
warning: `Noise of '...' wasn't checked: there are too few measurements.` The same happens with a report that doesn't
have the time of each iteration.



### Exit codes

| Case | 1.x, with `--fail-on-threshold-hit` | 2.0.0 |
|------|-------------------------------------|-------|
| Above the threshold and significant | `3` | `3` |
| Above the threshold, not significant | `3` | `0` |
| Above the threshold, not significant, with `--fail-on-warnings` | `3` or `2` | `2` |
| Above the threshold, too few measurements | `3` | `3` |



### How to proceed

1. **You want to catch small regressions in noisy benchmarks:** the test needs more values. Increase the iterations or
   the launches of the BenchmarkDotNet job.
2. **You use `ShortRun` or a dry run with `--fail-on-warnings`:** there are new warnings. A job with 4
   iterations or more can be tested.
3. **You want the run to fail when the result is inconclusive:** use `--fail-on-warnings`. It also fails on the other
   warnings.
4. **You read the JSON report:** `Mean` has a new `PValue` field, present when the noise could be tested.



### Why there is no option to turn it off

An option to turn it off was considered and left out:

- Comparing only the means is the problem this change fixes. An option to go back would likely be used to turn a failed
  run green, and the noise would return without anyone noticing.
- The cases the test can't handle are already covered: with too few measurements the threshold counts, with a warning.
- Every option has to be supported in the command line, environment variables and configuration file.
- It can be added later without breaking anything, if there is a real need. Removing it later would break.



## A threshold hit always fails `compare`

`compare` now behaves like `gate`. The `--fail-on-threshold-hit` (`-ft`) option was **removed**.



### Before and after

| Case in `compare` | 1.x | 2.0.0 |
|-------------------|-----|-------|
| Threshold hit, without `-ft` | `0`, the pipeline passes | `3` |
| Threshold hit, with `-ft` | `3` | Error: the option doesn't exist (`1`) |
| Threshold hit and warnings, with `--fail-on-warnings` | `2` | `3` |
| Threshold hit and a failed benchmark | `1` | `1` |

With 1.x, forgetting `-ft` let any regression pass, and a real regression could be reported as a warning.



### How to proceed

1. **You use `-ft` or `--fail-on-threshold-hit`:** remove it. Otherwise the command fails with
   `Unrecognized command or argument '-ft'`.

   To give this message, short options can no longer be joined: write `-f json`, not `-fjson`.
2. **You set thresholds without `-ft`, only to see the report:** the pipeline now fails. If it must not fail, **handle the
   exit code `3` in the pipeline**:

```bash
pbreporter compare -b baseline -t target -tm 5% || { code=$?; [ $code -eq 3 ] || exit $code; }
```

   See [Not failing the pipeline on a threshold hit](exit-codes.md#not-failing-the-pipeline-on-a-threshold-hit).
3. **Your scripts read `2` as "there are warnings":** they now get `3` when a threshold was also hit.



## Tiny time differences are ignored

`compare` has a **noise floor**, on by default: a time difference below `0.3ns` doesn't hit a mean threshold.



### Before and after

A method going from 1.00 ns to 1.10 ns, with stable measurements, and `-tm 5%`:

| | Result | Exit code |
|---|--------|-----------|
| 1.x, with `-ft` | `Mean threshold hit` | `3` |
| 2.0.0 | `Mean threshold not applied to '...': the difference (0.1 ns) is below the noise floor (0.3 ns).` | `0`, or `2` with `--fail-on-warnings` |



### How to proceed

**To go on as before**, turn the floor off with `-nfm 0` (or `PBREPORTER_COMPARE__NOISE_FLOOR_MEAN=0`, or `noiseFloorMean: 0` in
the configuration file):

```bash
pbreporter compare -b baseline -t target -tm 5% -nfm 0
```

`-nfm 0` only removes the floor. The [noise test](#noise-is-not-a-regression) stays on, so it isn't the same as 1.x.

See [why the default is 0.3 ns](commands/compare.md#noise-floor).



### Also in the output

The console and Markdown tables of `compare` and `gate` have a new `Error` column, when the reports have it, so scripts
that read those tables by position have to be adjusted. The JSON reports only gain fields: `Mean.BaselineError` and
`Mean.TargetError` in `compare`, and `MeanError` in `gate`.

