# Threshold Units

[← Back to README](../README.md)

- [Threshold Units](#threshold-units)
  - [Percentage Thresholds](#percentage-thresholds)



## Threshold Units

Use these units with `--threshold-mean` (`-tm`) and `--threshold-allocation` (`-ta`).

**Time (`-tm`):**

| Unit | Description | Example |
|------|-------------|---------|
| `ns` | Nanoseconds | `100ns` |
| `us` | Microseconds | `10us` |
| `ms` | Milliseconds | `10ms` |
| `s` | Seconds | `1s` |

**Memory (`-ta`):**

| Unit | Description | Example |
|------|-------------|---------|
| `b` | Bytes | `10b` |
| `kb` | Kilobytes | `10kb` |
| `mb` | Megabytes | `10mb` |
| `gb` | Gigabytes | `1gb` |

1 `kb` is 1024 `b`, 1 `mb` is 1024 `kb` and 1 `gb` is 1024 `mb`, as in BenchmarkDotNet and in the reports of this tool. Time units step by 1000.

### Zero Allocation

`-ta` accepts zero (`0b`, and `0%` in `compare`), which means that no allocation growth is allowed. In `gate`, `-ta 0b` fails any benchmark that allocates. `-tm` doesn't accept zero.

### Percentage Thresholds

`compare` also accepts `%` for time and memory thresholds. A percentage is relative to the baseline value, for example `5%`. When the baseline allocation is 0 B there is no percentage to compute, so any growth hits an allocation threshold. This doesn't apply to the mean: a mean of 0 is measurement noise.

`gate` accepts only absolute time and memory thresholds because it checks one report without a baseline. It does not accept `%`.



## Time Thresholds and Noise

In `compare`, a time threshold counts only when the difference is also statistically significant. See [Measurement Noise](commands/compare.md#measurement-noise).

A time difference below the [noise floor](commands/compare.md#noise-floor) (`0.3ns` by default) doesn't count either.

