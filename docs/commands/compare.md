# `compare` Command Reference

[← Back to README](../../README.md)

Compares two benchmark reports and generates a report with the differences.

> [!IMPORTANT]
> **To decide whether the time of two benchmarks really differs, `compare` uses the Mann-Whitney U test, with p < 0.05.**
> A `--threshold-mean` is hit only when the difference is above the threshold **and** the test says it isn't just noise.
> See [Measurement Noise](#measurement-noise) for how it works.

**Example:**
```bash
pbreporter compare -b baseline-full.json -t target-full.json
```

- [Options](#options)
  - [Scoped Thresholds](#scoped-thresholds)
- [Example of usage](#example-of-usage)
- [Output Metrics](#output-metrics)
- [Measurement Noise](#measurement-noise)
  - [Noise Floor](#noise-floor)
- [Failed Benchmarks](#failed-benchmarks)
- [Unchecked Benchmarks and Rules](#unchecked-benchmarks-and-rules)
- [Several Jobs or Runtimes](#several-jobs-or-runtimes)
- [Error Handling Options](#error-handling-options)



## Options

* (`-b`, `--baseline`) `<baseline>`: Path to the folder or file with Baseline report. **[Required, unless set via env var or config file]**
* (`-t`, `--target`) `<target>`: Path to the folder or file with target reports. **[Required, unless set via env var or config file]**
* (`-tm`, `--threshold-mean`) `<threshold-mean>`: Throw an error when the mean threshold is met. Examples: 5%, 10ms, 10us, 100ns, 1s. Repeatable. See [Scoped Thresholds](#scoped-thresholds).
* (`-ta`, `--threshold-allocation`) `<threshold-allocation>`: Throw an error when the allocation threshold is met. Examples: 5%, 10b, 10kb, 100mb, 1gb. Repeatable. See [Scoped Thresholds](#scoped-thresholds).
* (`-nfm`, `--noise-floor-mean`) `<time>`: A time difference smaller than this doesn't hit a mean threshold. `0` turns it off. See [Noise Floor](#noise-floor). **[default: 0.3ns]**
* (`-f`, `--format`) `<console|hit-txt|json|markdown>`: Output format for the report. Repeatable. Can also be set via the `PBREPORTER_COMPARE__FORMATS` environment variable (single value) or the `formats` key in the YAML config file (scalar or list: `formats: [json, markdown]` or block-style `- json`). **[default: console]**
* (`-o`, `--output`) `<output>`: Output directory to export the diff report. **[default: ./BenchmarkReporter]**
* (`-fw`, `--fail-on-warnings`): Exit with error code when any warnings are generated during comparison (e.g., a different machine or BenchmarkDotNet version, or a debugger attached). **[default: disabled]**
* (`-c`, `--config`): Path to a YAML configuration file. Works on any command (not `compare`-specific). Defaults to `pbreporter.yml` or `pbreporter.yaml` in the current directory when present. See [Configuration](../configuration.md).
* (`-?`, `-h`, `--help`): Show help and usage information

> Every option above (including `-b`/`-t`) can also be set via an environment variable or the YAML config file instead of a CLI argument. See [Configuration](../configuration.md) for the full naming convention and precedence order.

See [Threshold Units](../threshold-units.md#threshold-units) for supported threshold units, including percentage thresholds relative to the baseline.

### Scoped Thresholds

`-tm`/`--threshold-mean` and `-ta`/`--threshold-allocation` can be repeated to apply different thresholds to different benchmarks, instead of one global value for every benchmark. Each occurrence is a token in one of two forms:
* `<value>`: a bare value (e.g. `5%`) applies to **every** benchmark. This is exactly the same as writing `*=5%`.
* `<pattern>=<value>`: applies only to benchmarks whose full name (`Namespace.Type.Method`) matches `<pattern>`.

A pattern is either an exact full name (e.g. `DemoApi.Controllers.CreateController.Create`), or a prefix ending in `*` (e.g. `DemoApi.Controllers.CreateController.*` for every method in that class, or `DemoApi.*` for everything under that namespace). `*` is only allowed as the very last character of a pattern.

An exact name without parameters also matches every variant of a parameterized benchmark: `N.T.Method` matches `N.T.Method(Size: 1)` and `N.T.Method(Size: 10)`. A rule that includes the parameters is more specific and wins.

When more than one rule matches the same benchmark, the **most specific** one wins: an exact match beats any wildcard, and among wildcards the one with the longer literal prefix wins. This lets you set a loose default and tighten it for specific namespaces, classes, or methods:

```bash
pbreporter compare -b baseline-full.json -t target-full.json \
  -tm 5% \
  -tm "DemoApi.Controllers.*=10ms" \
  -tm "DemoApi.Controllers.CreateController.Create=2ms"
```

Here, `Create` is checked against `2ms`, every other method on `CreateController` (and any other controller) is checked against `10ms`, and everything else in the report falls back to the global `5%`. If no rule at all matches a benchmark (no bare value and no matching pattern), that benchmark isn't checked against a threshold.

Scoped thresholds can also be set via environment variables or the YAML config file. See
[Configuration](../configuration.md).



## Example of usage

**Simple usage**
```bash
pbreporter compare -b baseline-full.json -t target-full.json
```

**Passing folder paths**
```bash
pbreporter compare -b ./baseline-reports -t ./target-reports
```
> Note: You can pass a file path, a folder or mix both. The tool will automatically find the supported report files in the provided paths.

**With output format and directory**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -f json -f markdown -o ./out
```

**With thresholds**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -tm 5% -ta 12b
```

**With thresholds and output threshold report**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -tm 5% -f hit-txt
```
> Note: The `hit-txt` format generates when at least one threshold is hit, or a warning or failure is present.

**Protecting a zero-allocation benchmark**
```bash
pbreporter compare -b baseline-full.json -t target-full.json \
  -ta "DemoApi.Parsers.*=0b"
```
> Note: Any growth is a hit. See [Zero Allocation](../threshold-units.md#zero-allocation).

**With scoped thresholds**
```bash
pbreporter compare -b baseline-full.json -t target-full.json \
  -tm 5% -tm "DemoApi.Controllers.CreateController.*=1ms"
```
> Note: See [Scoped Thresholds](#scoped-thresholds) for the `pattern=value` syntax and how the most specific matching rule is chosen.

**With console output**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -f console
```
> Note: The `console` format displays the comparison report directly in the terminal instead of creating a file.

**With Markdown output**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -f markdown
```
> Note: The `markdown` format is ideal for generating reports to upload to GitHub or other platforms that support Markdown rendering.

**With multiple formats**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -f json -f markdown -f console
```

**With no CLI paths, using a config file**. See [Configuration](../configuration.md) for the full example.
```bash
pbreporter compare
```



## Output Metrics

The comparison report includes the following metrics for each benchmark:

| Metric | Description |
|--------|-------------|
| **Mean** | Mean execution time per operation (baseline/target), scaled for display; % change shown when available |
| **Error** | Half of the 99.9% confidence interval of the mean, as in BenchmarkDotNet. Shown when the reports have it |
| **Gen0** | Gen0 collections per 1,000 operations (baseline/target; % change shown when available) |
| **Gen1** | Gen1 collections per 1,000 operations (baseline/target; % change shown when available) |
| **Gen2** | Gen2 collections per 1,000 operations (baseline/target; % change shown when available) |
| **Allocated** | Bytes allocated per operation (baseline/target), scaled for display; % change shown when available |

> Note: A change from 0 (allocation or GC collections) is shown without a percentage, because there is none. It still counts as worse.

> Note: GC collection columns (Gen0, Gen1, Gen2) are only shown when at least one benchmark in the report has non-zero GC data. The `json` format always includes `Gen0Collections`, `Gen1Collections`, and `Gen2Collections` fields in each comparison object.

> Note: The console and Markdown tables round the GC collections to 4 decimal places, and show `<0.0001` for smaller values. The `json` format keeps the full value.

> Note: In the `json` format, the `Status` of each metric is one of `"NEW"`, `"BETTER"`, `"EQUAL"`, `"WORSE"` or `"REMOVED"`, written in `SnakeCaseUpper`.



## Measurement Noise

`compare` uses the **Mann-Whitney U test** with a **significance level of 0.05** (two-sided, fixed) to tell a real change
in time from measurement noise.



### Why

Running the same code twice gives different times. When `compare` looked only at the means, two runs of the **same code**
could hit a threshold just because one had a few slow iterations, and the CI failed for no reason.

This test was chosen because:

- It doesn't assume that times are normally distributed, which benchmark times rarely are.
- One very slow iteration has little weight.
- It only needs what BenchmarkDotNet already writes in its reports.



### How the tool uses it

The test uses the time of every iteration of both runs, not only the means. It matters only when a
`--threshold-mean` is exceeded, and the difference is not below the [noise floor](#noise-floor):

| Above the threshold and | Result |
|-------------------------|--------|
| p < 0.05 | **Threshold hit** |
| p ≥ 0.05 | **No hit.** A warning: `Mean threshold not applied to '...': the difference is not significant (p = 0.841).` |
| Too few iterations to test | **Threshold hit**, and a warning: `Noise of '...' wasn't checked: there are too few measurements.` |

Within the threshold nothing happens and there is no warning.



### What you need to know

- **It is always on.** There is no option to turn it off. See [why](../breaking-changes.md#why-there-is-no-option-to-turn-it-off).
- **Number of iterations:** 4 on each side are enough to test. With 3 on each side, as in `ShortRun`, no difference
  can reach p < 0.05, so the threshold counts without the test.
- **Exit codes:** an ignored difference doesn't fail the run. Both warnings count for `--fail-on-warnings`.
- **Reports:** the `json` format has the `PValue` of each `Mean` that could be tested.
- **Not affected:** allocation thresholds, the GC columns and the `gate` command.
- **One run only:** the values come from a single run, so the test filters the noise inside a run, not the differences
  between machines. Run both sides on the same machine, as in the [CI guide](../github-actions-setup.md).

### Noise Floor

On very fast methods the measurements can be so stable that a tiny difference is significant. From 1.00 ns to 1.10 ns is
10% more, but only 0.1 ns. So a time difference smaller than the **noise floor** never hits a mean threshold:

```text
Mean threshold not applied to '...': the difference (0.1 ns) is below the noise floor (0.3 ns).
```

A difference equal to the floor counts. It applies to percentage and time thresholds, and not to allocations, GC or
`gate`.

**Why `0.3ns` by default:** it is about one CPU cycle at 3.3 GHz. A difference smaller than that on a single operation
usually comes from the measurement and not from your code. It is also the default documented by
[ResultsComparer](https://github.com/dotnet/performance/tree/main/src/tools/ResultsComparer), a comparison tool of the
.NET team. A processor can run several instructions per cycle, so a real difference can be smaller: if you measure very
small operations and trust your machine, lower the floor.

**The default doesn't adapt to the machine.** A cycle is shorter on a faster processor and longer on a slower one, and
shared CI runners can be noisier than that. To choose a value for your machine, compare two runs of the same code: the
differences you see between them are noise.

```bash
pbreporter compare -b baseline -t target -tm 5% -nfm 1ns
pbreporter compare -b baseline -t target -tm 5% -nfm 0    # no floor
```

It can also be set with `PBREPORTER_COMPARE__NOISE_FLOOR_MEAN`, or in the configuration file:

```yaml
compare:
  noiseFloorMean: 1ns
```

A threshold in time units below the floor, such as `-tm 0.1ns`, can only be hit with a lower floor.

> **Breaking change in 2.0.0:** versions 1.x compared only the means. See [Breaking Changes](../breaking-changes.md#noise-is-not-a-regression).



## Failed Benchmarks

BenchmarkDotNet writes no statistics for a benchmark it couldn't measure, for example when it throws. One that failed in the target is listed under `Failures` in every output format and the run exits with code `1`. One that failed only in the baseline is a warning. The other results are still reported.

| Where it failed | Result |
|-----------------|--------|
| Target (with or without a healthy baseline) | Failure, exit code `1`, even without a threshold. No comparison row |
| Baseline only | Warning (exit code `2` with `--fail-on-warnings`). The target is shown as `[NEW]` |
| Baseline only, and removed from the target | Warning |

> **Breaking change in 2.0.0:** versions 1.x passed these runs (without `MemoryDiagnoser`) or rejected the whole report (with it). To get a passing run, fix the benchmark or leave it out of the BenchmarkDotNet run. See [Breaking Changes](../breaking-changes.md).



## Unchecked Benchmarks and Rules

A report without any benchmark (an empty list, or a `.json` file that isn't a BenchmarkDotNet report) is an error: exit code `1`.

These cases are warnings, so they exit with code `2` when `--fail-on-warnings` is enabled:

- A threshold rule matches no benchmark with results
- A benchmark matched by a rule has no value for the metric (for example `-ta` without `MemoryDiagnoser`)
- A benchmark is in the baseline but not in the target (removed or renamed)

A new benchmark isn't reported, because there is nothing to compare it with.

## Several Jobs or Runtimes

A benchmark that ran in several jobs or runtimes is checked once per job:

- A `Job` column is added to the table and a `Job` field to the JSON, and messages name the job, such as `N.T.Method [Short]`
- Threshold rules apply to every job of a matched benchmark
- In `compare`, each job is compared with the same job, identified by the job ID and its settings. A benchmark with a single job on each side is compared even if the job changed

The same benchmark and job found twice is read once when the results are equal, for example when several JSON exporters are active. Different results are an error (exit code `1`): keep only one run in the folder. This includes separate runs for different runtimes with the same job, so run them in one go (`--runtimes net8.0 net10.0`) or keep them in separate folders.

## Error Handling Options

The tool provides options to control exit codes for CI/CD integration and automated quality gates.

**Fail on warnings**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -fw
```
> Note: Exits with code 2 if any warnings are generated during comparison (e.g., environment differences between baseline and target).

**Fail on threshold hits**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -tm 5% -ta 10%
```
> Note: Exits with code 3 if any performance thresholds are exceeded during comparison.

**Both error handling options**
```bash
pbreporter compare -b baseline-full.json -t target-full.json -tm 5% -fw
```
> Note: If both conditions are met, the threshold hit takes priority and the tool exits with code 3.

See [Exit Codes](../exit-codes.md#exit-codes) for all command exit codes.
