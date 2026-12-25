# Exit Codes

[← Back to README](../README.md)

- [Exit Codes](#exit-codes)



## Exit Codes

| Code | Meaning |
|------|---------|
| `0` | Success - no issues detected |
| `1` | Generic error, such as invalid configuration, missing files, or invalid threshold values, a report without benchmarks, different results for the same benchmark and job, or a benchmark that failed to run (in the `gate` input or the `compare` target) |
| `2` | Warnings detected when `--fail-on-warnings` is enabled |
| `3` | Performance thresholds exceeded |

A benchmark that failed to run has no results in the report. When that happens in the `gate` input or the `compare` target, it is listed under `Failures` and the command returns code `1`, which takes precedence over codes `2` and `3`. No option is needed to enable this. A benchmark that failed only in the `compare` baseline is a warning. See the [`compare`](commands/compare.md#failed-benchmarks) and [`gate`](commands/gate.md#failed-benchmarks) references.

For `compare`, code `3` is returned only when `--fail-on-threshold-hit` is enabled. For `gate`, threshold hits always return code `3`.

When both warnings and threshold hits qualify for failure, `compare` returns code `2`, while `gate` returns code `3`.