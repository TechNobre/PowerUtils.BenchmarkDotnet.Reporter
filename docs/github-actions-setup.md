# GitHub Actions Setup Guide

[← Back to README](../README.md)

This guide explains how to configure `PowerUtils.BenchmarkDotnet.Reporter` in a CI/CD pipeline using GitHub Actions to automatically analyze and compare benchmark performance between baseline and target reports.


## Overview

- Runs benchmarks on pull requests
- Compares the pull request with the branch it targets
- Publishes comparison reports as PR comments and job summaries
- Uploads artifacts for historical analysis



## Configurations

### Recommended: compare on the same machine

The job runs the benchmarks of the target branch and of the pull request, one after the other, and compares them.
There is no stored baseline, so every pull request is compared, small regressions can't add up over several pushes,
and both sides run on the same hardware. The job takes about twice as long.

```yaml
name: 'Benchmarks Check'

on:
  pull_request:
    branches:
      - main

env:
  PATH_BENCHMARKS_PROJECT: 'tests/Demo.Benchmarks/Demo.Benchmarks.csproj'
  THRESHOLD_MEAN: 10%
  THRESHOLD_ALLOCATION: 5%

jobs:
  benchmarks-check:
    name: 'Benchmarks Check'
    runs-on: 'ubuntu-latest'

    steps:
    - name: 'Checkout the target branch'
      uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1
      with:
        ref: ${{ github.event.pull_request.base.sha }}
        path: 'baseline'

    - name: 'Checkout the pull request'
      uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1
      with:
        path: 'target'

    - name: 'Setup .NET'
      uses: actions/setup-dotnet@26b0ec14cb23fa6904739307f278c14f94c95bf1
      with:
        dotnet-version: '10.x.x'

    - name: 'Run benchmarks of the target branch'
      working-directory: 'baseline'
      run: dotnet run --project ${{ env.PATH_BENCHMARKS_PROJECT }} -c Release -- --filter '*' --exporters fulljson

    - name: 'Run benchmarks of the pull request'
      working-directory: 'target'
      run: dotnet run --project ${{ env.PATH_BENCHMARKS_PROJECT }} -c Release -- --filter '*' --exporters fulljson

    - name: 'Install PowerUtils.BenchmarkDotnet.Reporter'
      run: dotnet tool install --global PowerUtils.BenchmarkDotnet.Reporter

    - name: 'Run benchmarks compare'
      run: pbreporter compare -b baseline/BenchmarkDotNet.Artifacts/results -t target/BenchmarkDotNet.Artifacts/results -f console -f markdown -tm ${{ env.THRESHOLD_MEAN }} -ta ${{ env.THRESHOLD_ALLOCATION }}

    - name: 'Publish benchmark report in Summary'
      if: always()
      run: cat BenchmarkReporter/benchmark-comparison-report.md >> $GITHUB_STEP_SUMMARY
```

* The arguments after `--` need a benchmarks project that passes them to `BenchmarkSwitcher`:
  `BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);`
* The benchmarks project must already exist in the target branch.
* A threshold hit fails the job. To only see the report, [handle the exit code `3`](exit-codes.md#not-failing-the-pipeline-on-a-threshold-hit).
* A time threshold ignores differences that are [only noise](commands/compare.md#measurement-noise) inside a run.
* Shared runners are still noisy between runs. Start with a loose mean threshold and tighten it after seeing how much your
  benchmarks vary between runs. Allocations are stable.
* A benchmark that fails in the pull request fails the job. Add `-fw` to also fail on warnings, such as a removed
  benchmark. It also fails on noisy results that are above the threshold but not significant.

### Alternative: cached baseline

This is faster, because only the pushed code runs. The baseline is the last run of `main`, kept in the cache, and
it has limits:

* The first run has no baseline, so nothing is compared.
* The baseline can come from another machine, so timings differ more. Don't use `-fw` here, because a different
  processor adds a warning.

The sections from here to [Example workflows](#example-workflows) extend this configuration. The tool installation
options and the report steps also work with the recommended one, without the `steps.cache` conditions.

```yaml
name: 'Benchmarks Check'

on:
  workflow_dispatch:
  push:
    branches:
      - main    # Creates and updates the baseline
  pull_request:
    types: [opened, reopened, edited, synchronize]
    branches:
      - main

env:
  PATH_BENCHMARKS_PROJECT: 'tests/Demo.Benchmarks/Demo.Benchmarks.csproj'
  DIR_BASELINE_REPORTS: 'baseline-benchmarks-reports'
  DIR_TARGET_REPORTS: 'BenchmarkDotNet.Artifacts/results'
  CACHE_KEY: 'baseline-benchmarks-reports'
  THRESHOLD_MEAN: 5%
  THRESHOLD_ALLOCATION: 5%

jobs:
  benchmarks-check:
    name: 'Benchmarks Check'
    runs-on: 'ubuntu-latest'

    steps:
    - name: 'Checkout'
      uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1

    - name: 'Setup .NET'
      uses: actions/setup-dotnet@26b0ec14cb23fa6904739307f278c14f94c95bf1
      with:
        dotnet-version: '10.x.x'

    - name: 'Restore Baseline benchmark reports'
      uses: actions/cache/restore@55cc8345863c7cc4c66a329aec7e433d2d1c52a9
      id: cache
      with:
        path: ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}
        key: ${{ env.CACHE_KEY }}

    - name: 'Install PowerUtils.BenchmarkDotnet.Reporter'
      if: steps.cache.outputs.cache-matched-key != ''
      run: dotnet tool install --global PowerUtils.BenchmarkDotnet.Reporter

    - name: 'Restore dependencies'
      run: dotnet restore

    - name: 'Build projects'
      run: dotnet build -c Release --no-restore ${{ github.workspace }}/${{ env.PATH_BENCHMARKS_PROJECT }}

    - name: 'Run benchmarks'
      run: dotnet run --project ${{ github.workspace }}/${{ env.PATH_BENCHMARKS_PROJECT }} -c Release -- --filter '*' --exporters fulljson

    - name: 'Run benchmarks compare'
      if: steps.cache.outputs.cache-matched-key != ''
      run: pbreporter compare -b ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }} -t ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} -f console -tm ${{ env.THRESHOLD_MEAN }} -ta ${{ env.THRESHOLD_ALLOCATION }}

    - name: 'Move target reports to baseline'
      if: github.ref == 'refs/heads/main' && !cancelled()
      run: |
        echo "Moving target reports to baseline reports"
        rm -rf ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}
        mv ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}

    - name: 'Save current benchmark reports for next run'
      if: github.ref == 'refs/heads/main' && !cancelled()
      uses: actions/cache/save@55cc8345863c7cc4c66a329aec7e433d2d1c52a9
      with:
        path: ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}
        key: ${{ env.CACHE_KEY }}-${{ github.run_number }}
```

### Cache

The cache is important for storing baseline benchmarks from previous runs, allowing comparisons against current benchmarks. It is recommended to use different actions for restoring and saving the cache. This approach provides flexibility in controlling when the cache should be updated. For example, you might want to only update the cache when the current benchmarks don't throw any warnings or hit the thresholds by adding appropriate conditions to the cache save step.

```yaml
...

env:
  DIR_BASELINE_REPORTS: 'baseline-benchmarks-reports'
  DIR_TARGET_REPORTS: 'BenchmarkDotNet.Artifacts/results'
  CACHE_KEY: 'baseline-benchmarks-reports'


jobs:
  benchmarks-check:
    ...

    steps:
    ...

    - name: 'Restore Baseline benchmark reports'
      uses: actions/cache/restore@55cc8345863c7cc4c66a329aec7e433d2d1c52a9
      id: cache
      with:
        path: ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}
        key: ${{ env.CACHE_KEY }}

    ...

    - name: 'Move target reports to baseline'
      if: github.ref == 'refs/heads/main' && !cancelled()
      run: |
        echo "Moving target reports to baseline reports"
        rm -rf ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}
        mv ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}

    - name: 'Save current benchmark reports for next run'
      if: github.ref == 'refs/heads/main' && !cancelled()
      uses: actions/cache/save@55cc8345863c7cc4c66a329aec7e433d2d1c52a9
      with:
        path: ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}
        key: ${{ env.CACHE_KEY }}-${{ github.run_number }}
```
> Only runs of `main` update the baseline. If a pull request saved it, each push would be compared with the previous one, and small regressions would add up without ever failing. `!cancelled()` also runs these steps when the comparison fails: `main` is the reference even then.

![Threshold Hits](../media/threshold-hits.png)

### Cache Id

The cache Id is useful to prevent executing actions when it isn't possible to restore the baseline reports. This can happen on the first run.

**Example**:

```yaml
...

jobs:
  benchmarks-check:
    ...

    steps:
    ...

    - name: 'Restore Baseline benchmark reports'
      uses: actions/cache/restore@55cc8345863c7cc4c66a329aec7e433d2d1c52a9
      id: cache
      with:
        path: ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }}
        key: ${{ env.CACHE_KEY }}

    - name: 'Install PowerUtils.BenchmarkDotnet.Reporter'
      if: steps.cache.outputs.cache-matched-key != ''
      run: dotnet tool install --global PowerUtils.BenchmarkDotnet.Reporter

    ...

    - name: 'Run benchmarks compare'
      if: steps.cache.outputs.cache-matched-key != ''
      run: pbreporter compare -b ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }} -t ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} -f console -tm ${{ env.THRESHOLD_MEAN }} -ta ${{ env.THRESHOLD_ALLOCATION }}

    ...
```

> In the example above, both the `Install PowerUtils.BenchmarkDotnet.Reporter` and `Run benchmarks compare` steps are conditional on a successful cache restore. When there is no cache match (e.g., first run or a cache miss), both steps are skipped; when a cache entry is restored, they execute normally.


### Tool Installation

You can configure GitHub Actions to use either local or global tool installation:

#### Option 1: Using Local Tool Installation

```yaml
...

jobs:
  benchmarks-check:
    ...

    steps:
    ...

    - name: 'Restore .NET Tools'
      run: dotnet tool restore

    ...

    - name: 'Run benchmarks compare'
      run: dotnet pbreporter compare -b ${{ github.workspace }}/baseline-benchmarks-reports -t ${{ github.workspace }}/BenchmarkDotNet.Artifacts/results -f console
```

#### Option 2: Using Global Tool Installation

```yaml
...

jobs:
  benchmarks-check:
    ...

    steps:
    ...

    - name: 'Install PowerUtils.BenchmarkDotnet.Reporter'
      run: dotnet tool install --global PowerUtils.BenchmarkDotnet.Reporter

    - name: 'Run benchmarks compare'
      run: pbreporter compare -b ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }} -t ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} -f console -f markdown -f json
```

> NOTE: When using local tool installation, it is necessary to use the `dotnet pbreporter ...` command instead of the `pbreporter ...` command to ensure the tool is executed correctly within the context of the project.

#### Option 3: Using dnx (.NET 10+)

Starting with .NET 10, you can run the tool directly without installing it:

```yaml
...

jobs:
  benchmarks-check:
    ...

    steps:
    ...

    - name: 'Run benchmarks compare'
      if: steps.cache.outputs.cache-matched-key != ''
      run: dnx PowerUtils.BenchmarkDotnet.Reporter compare -b ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }} -t ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} -f console -tm ${{ env.THRESHOLD_MEAN }} -ta ${{ env.THRESHOLD_ALLOCATION }}
```

> No installation step is required. `dnx` fetches and runs the tool on demand.


### Upload comparison results

Sometimes, you may want to consult the comparison results after the workflow has completed. You can use the `actions/upload-artifact` action to upload the comparison results as artifacts.

```yaml
...

env:
  DIR_COMPARE_REPORTS: 'BenchmarkReporter'

jobs:
  benchmarks-check:
    ...

    steps:
    ...

    - name: 'Upload compare benchmark report'
      uses: actions/upload-artifact@043fb46d1a93c77aae656e7c1c64a875d1fc6a0a
      if: steps.cache.outputs.cache-matched-key != '' && always()
      with:
        name: 'benchmark-comparison-reports'
        path: ${{ github.workspace }}/${{ env.DIR_COMPARE_REPORTS }}/*
        if-no-files-found: error
```

> The condition `steps.cache.outputs.cache-matched-key != ''` ensures that the upload step only runs if the comparison was executed. The `always()` function ensures that the upload step runs even if previous steps fail, allowing you to review the comparison results regardless of the outcome of the benchmarks.

![Artifacts](../media/artifacts.png)


### Publish results in GitHub Actions Summary

You can also publish the comparison results directly in the GitHub Actions summary. This is useful for quickly reviewing the results without needing to download artifacts.

```yaml
...

env:
  DIR_BASELINE_REPORTS: 'baseline-benchmarks-reports'
  DIR_TARGET_REPORTS: 'BenchmarkDotNet.Artifacts/results'
  DIR_COMPARE_REPORTS: 'BenchmarkReporter'

jobs:
  benchmarks-check:
    ...

    steps:
    ...

    - name: 'Run benchmarks compare'
      if: steps.cache.outputs.cache-matched-key != ''
      run: pbreporter compare -b ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }} -t ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} -f markdown

    ...

    - name: 'Publish benchmark report in Summary'
      if: steps.cache.outputs.cache-matched-key != '' && always()
      run: cat ${{ github.workspace }}/${{ env.DIR_COMPARE_REPORTS }}/benchmark-comparison-report.md > $GITHUB_STEP_SUMMARY
```

> The `GITHUB_STEP_SUMMARY` environment variable allows you to write directly to the summary of the GitHub Actions run, making it easy to review the results without leaving the workflow page. To publish the results in the summary, you should configure the `pbreporter compare` command to output the results in markdown format (`-f markdown`).
> The condition `steps.cache.outputs.cache-matched-key != ''` ensures that the summary is only updated if the comparison was executed. The `always()` function ensures that the summary update runs even if previous steps fail, allowing you to review the comparison results regardless of the outcome of the benchmarks.

![GitHub Actions Summary](../media/gitaction-summary.png)


### Publish results in Pull Request Comment

To have the best experience and facilitate the code review process, you can publish the comparison results in a pull request comment. This allows reviewers to see the benchmark results directly in the pull request.

```yaml
...


env:
  DIR_BASELINE_REPORTS: 'baseline-benchmarks-reports'
  DIR_TARGET_REPORTS: 'BenchmarkDotNet.Artifacts/results'
  DIR_COMPARE_REPORTS: 'BenchmarkReporter'


jobs:
  benchmarks-check:
    ...
    permissions:
      pull-requests: write

    steps:
    ...

    - name: 'Run benchmarks compare'
      if: steps.cache.outputs.cache-matched-key != ''
      run: pbreporter compare -b ${{ github.workspace }}/${{ env.DIR_BASELINE_REPORTS }} -t ${{ github.workspace }}/${{ env.DIR_TARGET_REPORTS }} -f markdown

    ...

    - name: 'Add compare benchmark report in PR Comment'
      uses: marocchino/sticky-pull-request-comment@5770ad5eb8f42dd2c4f34da00c94c5381e49af88
      if: github.event_name == 'pull_request' && steps.cache.outputs.cache-matched-key != '' && always()
      with:
        header: compare-benchmark-report
        hide_and_recreate: true
        hide_classify: "OUTDATED"
        path: ${{ github.workspace }}/${{ env.DIR_COMPARE_REPORTS }}/benchmark-comparison-report.md
```

> The `marocchino/sticky-pull-request-comment` action is used to add the comparison report in a pull request comment. The `hide_and_recreate: true` option ensures that the comment is updated with the latest results, and the `hide_classify: "OUTDATED"` option hides the comment if it is outdated.
> To comment on a Pull Request, the `permissions` section must be configured to allow writing to pull requests. This is necessary for the action to create or update comments on the pull request. `pull-requests: write` permission is required to allow the action to post comments on pull requests.
> The condition `github.event_name == 'pull_request'` ensures that the comment is only added when the workflow is triggered by a pull request event. The `steps.cache.outputs.cache-matched-key != ''` condition ensures that the comment is only added if the comparison was executed. The `always()` function ensures that the comment update runs even if previous steps fail, allowing you to review the comparison results regardless of the outcome of the benchmarks.

![Pull Request Comment](../media/pull-request-comment.png)



## Example workflows

These examples use the cached baseline.

- Minimal configuration: [examples/minimal.yml](https://github.com/NelsonBN/demo-powerutils-benchmarkdotnet-reporter/blob/main/.github/workflows/benchmarks-check-minimal-example.yml)
- Full example: [examples/full-example.yml](https://github.com/NelsonBN/demo-powerutils-benchmarkdotnet-reporter/blob/main/.github/workflows/benchmarks-check-full-example.yml)
- dnx example (.NET 10+): [examples/dnx-example.yml](https://github.com/NelsonBN/demo-powerutils-benchmarkdotnet-reporter/blob/main/.github/workflows/benchmarks-check-dnx-example.yml)
