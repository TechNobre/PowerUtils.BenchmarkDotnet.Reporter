# Exit Codes

[← Back to README](../README.md)

- [Exit Codes](#exit-codes)



## Exit Codes

The codes are the same for `compare` and `gate`. They are defined in [`Constants.cs`](../src/Common/Constants.cs).

| Code | Name | Meaning |
|------|------|---------|
| `0` | `SUCCESS` | The command ran and nothing has to fail the pipeline |
| `1` | `ERROR` | The results can't be trusted |
| `2` | `WARNING` | There are warnings, and `--fail-on-warnings` is set |
| `3` | `THRESHOLD_HIT` | At least one performance threshold was exceeded |



### `0` - Success

No threshold was hit and nothing failed. There can still be warnings in the output: they only change the exit code with
`--fail-on-warnings`.



### `1` - Error

- An invalid option, configuration value or threshold, or a missing file.
- A report without benchmarks, or with different results for the same benchmark and job.
- A benchmark that failed to run, in the `gate` input or the `compare` target. It is listed under `Failures`. A benchmark
  that failed only in the `compare` baseline is a warning. See the [`compare`](commands/compare.md#failed-benchmarks) and
  [`gate`](commands/gate.md#failed-benchmarks) references.



### `2` - Warnings

Something may make the results less reliable, for example reports from different machines, a debugger attached, a
benchmark removed from the target or a time difference that was only noise. Returned only with `--fail-on-warnings`.



### `3` - Threshold hit

A benchmark is above a `--threshold-mean` or `--threshold-allocation`. No option is needed: setting a threshold is enough.
In `compare`, a time threshold also needs the difference to be [significant](commands/compare.md#measurement-noise).



### When more than one applies

| Priority | Code |
|----------|------|
| 1 | `1` - Error |
| 2 | `3` - Threshold hit |
| 3 | `2` - Warnings |
| 4 | `0` - Success |



## Not failing the pipeline on a threshold hit

To see the report without failing the pipeline, handle code `3` in the pipeline. Handle only that code, so that errors
still fail.

**Bash (the default on Linux runners)**
```bash
pbreporter compare -b baseline -t target -tm 5% || { code=$?; [ $code -eq 3 ] || exit $code; }
```

**PowerShell**
```powershell
pbreporter compare -b baseline -t target -tm 5%
if($LASTEXITCODE -notin 0, 3) { exit $LASTEXITCODE }
exit 0
```

With `--fail-on-warnings`, a run with both hits and warnings returns `3`, so handling it also lets those warnings pass.

Avoid `continue-on-error: true` in GitHub Actions for this: it ignores every code, errors included.
