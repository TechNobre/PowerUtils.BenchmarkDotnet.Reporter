# Test Data Documentation

[← Back to README](../README.md)

This document provides detailed information about the test data samples available in the `tests/test-data/` directory of this repository.



## Overview

The test data directory contains various benchmark report samples that can be used to test and demonstrate the functionality of PowerUtils.BenchmarkDotNet.Reporter. These samples are organized in numbered folders and represent different benchmark scenarios and configurations.

> **💡 NOTE**: For best results with `PowerUtils.BenchmarkDotNet.Reporter`, always use **Full Benchmark JSON** files, typically named `*-report-full.json` or `*-report-full-compressed.json`. If files were renamed, the extension may differ, but what matters is that the content is the full JSON format exported by BenchmarkDotNet.



## File Structure

Each test data folder typically contains the following files:

| File Type | Description | Required for Tool |
|-----------|-------------|-------------------|
| `*-report-full.json` | Full JSON report with complete benchmark data | ✅ **Supported** |
| `*-report-full-compressed.json` | Compressed full JSON report | ✅ **Supported** |
| `*-report-brief.json` | Brief JSON report with summary data | ✅ **Supported** |
| `*-report-brief-compressed.json` | Compressed brief JSON report | ✅ **Supported** |
| `*-report-github.md` | GitHub-formatted markdown report | ❌ Not supported |
| `*-report.csv` | CSV format report | ❌ Not supported |
| `*-report.html` | HTML format report | ❌ Not supported |



## Available Test Data Sets

### 📊 `report-01` - Basic String Operations
- **File**: `Benchmark-report-full.json`
- **Environment**: Windows 11 (10.0.26100.3323)
- **Purpose**: Basic benchmark with string concatenation methods

| Method       | Mean      | Allocated |
|--------------|-----------|-----------|
| StringConcat | 15.555 ns | 48 B      |
| StringJoin   | 16.705 ns | 48 B      |

**Best for**: Getting started, basic comparisons, testing tool functionality

---

### 📊 `report-02` - Similar Operations (Minor Differences)
- **File**: `Benchmark-report-full.json`
- **Environment**: Windows 11 (10.0.26100.3323)
- **Purpose**: Similar benchmark with slightly different performance results

| Method       | Mean      | Allocated |
|--------------|-----------|-----------|
| StringConcat | 15.125 ns | 48 B      |
| StringJoin   | 15.873 ns | 48 B      |

**Best for**: Testing small performance differences, threshold testing

---

### 📊 `report-03` - Method Changes
- **File**: `Benchmark-report-full.json`
- **Environment**: Windows 11 (10.0.26100.3323)
- **Purpose**: Benchmark with added/removed methods

| Method       | Mean      | Allocated |
|--------------|-----------|-----------|
| StringJoin   | 15.873 ns | 48 B      |
| MethodTest   | 15.125 ns | 48 B      |

**Best for**: Testing scenarios with new/removed benchmark methods

---

### 📊 `report-04` - Significant Performance Differences
- **File**: `Benchmark-report-full.json`
- **Environment**: Windows 10 (10.0.26100.3323) ⚠️ *Different OS*
- **Purpose**: Dramatically different performance results

| Method       | Mean      | Allocated  |
|--------------|-----------|------------|
| StringConcat | 26.089 ms | 361.859 MB |
| StringJoin   | 13.691 ms | 361.859 MB |

**Best for**: Testing large performance regressions, threshold violations, different environments

---

### 📊 `report-05` - Equivalent reports with different file names
- **Files**:
  - `Baseline-report-full.json`
  - `Target-report-full.json`
- **Purpose**: Identical benchmark results with different file names

---

### 📊 `report-10` - Multi-Benchmark Classes (Baseline)
- **Files**:
  - `Demo.Benchmarks.ArrayProcessorBenchmarks-report-full.json`
  - `Demo.Benchmarks.StringProcessorBenchmarks-report-full.json`
- **Environment**: Windows 11 (10.0.26100.3323)
- **Purpose**: Multi-class benchmark with array and string processing operations

| Method         | Mean      | Allocated |
|----------------|-----------|-----------|
| GenerateArray  | 17.952 μs | 21.547 KB |
| GenerateString | 1.457 ms  | 33.313 MB |

- **Memory units**: `ArrayProcessorBenchmarks` allocates 22064 B (`21.547 KB`), so `-ta 21.6kb` passes and `-ta 21.5kb` is a hit

**Best for**: Testing multi-benchmark scenarios, complex project structures, baseline for report-11

---

### 📊 `report-11` - Multi-Benchmark Classes (Comparison)
- **Files**:
  - `Demo.Benchmarks.ArrayProcessorBenchmarks-report-full.json`
  - `Demo.Benchmarks.StringProcessorBenchmarks-report-full.json`
- **Environment**: Windows 11 (10.0.26100.3323)
- **Purpose**: Similar multi-class benchmark with slight performance variations

| Method         | Mean      | Allocated |
|----------------|-----------|-----------|
| GenerateArray  | 17.946 μs | 21.563 KB |
| GenerateString | 1.45 ms   | 36.606 MB |

**Best for**: Testing complex comparisons, multi-file scenarios, memory allocation changes

---

### 📊 `report-12` - Multi-Benchmark Classes (Comparison)
- **Files**:
  - `Demo.Benchmarks.ArrayProcessorBenchmarks-report-full.json`
  - `Demo.Benchmarks.StringProcessorBenchmarks-report-full.json`
- **Environment**: Linux Ubuntu 24.04.2 LTS (Noble Numbat)

| Method         | Mean      | Allocated |
|----------------|-----------|-----------|
| GenerateArray  | 11.266 μs | 21.516 KB |
| GenerateString | 1.915 ms  | 35.19 MB  |

**Best for**: Testing decimal precision for $.Benchmarks[].Measurements[].Nanoseconds

---

### 📊 `report-20`, `report-21` - All Json formats
- **Files**:
  - `Demo.Benchmarks.ArrayProcessorBenchmarks-report-full.json`
  - `Demo.Benchmarks.ArrayProcessorBenchmarks-report-full-compressed.json`
  - `Demo.Benchmarks.ArrayProcessorBenchmarks-report-brief.json`
  - `Demo.Benchmarks.ArrayProcessorBenchmarks-report-brief-compressed.json`
  - `Demo.Benchmarks.StringProcessorBenchmarks-report-full.json`
  - `Demo.Benchmarks.StringProcessorBenchmarks-report-full-compressed.json`
  - `Demo.Benchmarks.StringProcessorBenchmarks-report-brief.json`
  - `Demo.Benchmarks.StringProcessorBenchmarks-report-brief-compressed.json`
- **Purpose**: Test handling of all JSON report formats (full, brief, compressed)

---

### 📊 `report-30` - Parser Operations (Healthy Baseline)
- **File**: `Demo.Benchmarks.ParserBenchmarks-report-full.json`
- **Environment**: Windows 11 (10.0.26300), BenchmarkDotNet 0.15.8, with `MemoryDiagnoser`
- **Purpose**: Baseline for `report-31` and `report-32`

| Method | Mean      | Allocated |
|--------|-----------|-----------|
| Concat | 10.819 ns | 56 B      |
| Join   | 16.679 ns | 56 B      |
| Parse  | 11.492 ns | 0 B       |

---

### 📊 `report-31`, `report-32` - A Failed Benchmark
- **File**: `Demo.Benchmarks.ParserBenchmarks-report-full.json` in each folder
- **Environment**: Same as `report-30`
- **Purpose**: `Parse` throws an exception, so it has `"Statistics": null`. `Concat` and `Join` run normally
  - `report-31`: with `MemoryDiagnoser`, so it also has `"BytesAllocatedPerOperation": null`
  - `report-32`: without `MemoryDiagnoser`

**Best for**: Testing [failed benchmarks](commands/compare.md#failed-benchmarks)

---

### 📊 `report-33` - Less Than Three Measurements
- **Files**:
  - `OneMeasurement-report-full.json`
  - `TwoMeasurements-report-full.json`
- **Environment**: Same as `report-30`
- **Purpose**: BenchmarkDotNet writes `""` for the statistics it can't calculate: `Skewness` and `Kurtosis` (one measurement), and the `ConfidenceInterval` bounds (one or two)

**Best for**: Testing that reports from very short runs are read

---

### 📊 `report-34` - A Benchmark Starts Allocating
- **File**: `Demo.Benchmarks.ParserBenchmarks-report-full.json`
- **Environment**: Same as `report-30`
- **Purpose**: Same benchmarks as `report-30`, but `Parse` now allocates

| Method | Mean      | Allocated | Gen0 collections (`report-30` → `report-34`) |
|--------|-----------|-----------|----------------------------------------------|
| Concat | 11.266 ns | 56 B      | 224 → 224                                    |
| Join   | 15.93 ns  | 56 B      | 224 → 224                                    |
| Parse  | 19.83 ns  | 40 B      | 0 → 160                                      |

**Best for**: Testing changes from zero, `-ta 0b` and allocation thresholds

---

### 📊 `report-35` - Parameterized Benchmark without Memory Data
- **File**: `Demo.Benchmarks.RepeatBenchmarks-report-full.json`
- **Environment**: Same as `report-30`, without `MemoryDiagnoser`

| Method            | Mean     |
|-------------------|----------|
| Repeat(Size: 1)   | 7.86 ns  |
| Repeat(Size: 10)  | 9.96 ns  |

**Best for**: Testing rules on parameterized benchmarks, and thresholds that can't be checked

---

### 📊 `report-36` - One Benchmark in Two Jobs
- **File**: `Demo.Benchmarks.JoinBenchmarks-report-full.json`
- **Environment**: Same as `report-30`, with the jobs `Short` and `Long`

| Method | Job   | Mean     | Allocated |
|--------|-------|----------|-----------|
| Join   | Long  | 20.19 ns | 56 B      |
| Join   | Short | 15.76 ns | 56 B      |

**Best for**: Testing several jobs or runtimes of the same benchmark

---

### 📊 `report-37` - Two Jobs after a Regression
- **File**: `Demo.Benchmarks.JoinBenchmarks-report-full.json`
- **Environment**: Same as `report-36`, joining a longer text

| Method | Job   | Mean     | Allocated | Compared with `report-36`   |
|--------|-------|----------|-----------|-----------------------------|
| Join   | Long  | 21.83 ns | 80 B      | +8.12% time, +42.86% memory |
| Join   | Short | 18.71 ns | 80 B      | +18.72% time, +42.86% memory |

**Best for**: Comparing two reports job by job

---

### 📊 `report-38` - Another BenchmarkDotNet Version With a Debugger
- **Files**: `Demo.Benchmarks.ParserBenchmarks-report-full.json`
- **Purpose**: A copy of `report-30`, edited by hand: BenchmarkDotNet `0.15.1` instead of `0.15.8` and `HasAttachedDebugger` set to `true`
- **Expected**: `compare` against `report-30` warns about each difference for each of the 3 benchmarks; `gate` warns about the debugger

### 📊 `report-39` and `report-40` - Measurement Noise
- **File**: `Demo.Benchmarks.NoisyBenchmarks-report-full.json`
- **Purpose**: Test the noise check. Copies of `report-36` with the measured values and the statistics derived from them edited by hand; other fields, such as the confidence interval and percentiles, are the original ones

| Method  | `report-39` values (ns)  | `report-40` values (ns)  | Expected in `compare -tm 5%` |
|---------|--------------------------|--------------------------|------------------------------|
| Noisy   | 62, 75, 180, 48, 135     | 70, 98, 160, 52, 150     | Warning, not significant     |
| FewRuns | 19, 20, 21               | 23, 24, 25               | Threshold hit and warning    |

### 📊 `report-41` and `report-42` - Noise Floor
- **File**: `Demo.Benchmarks.TinyBenchmarks-report-full.json`
- **Purpose**: Test the noise floor. Copies of `report-36` with the measured values, the statistics derived from them and the error edited by hand; other fields are the original ones

| Method | `report-41` mean | `report-42` mean | Expected in `compare -tm 5%`                      |
|--------|------------------|------------------|---------------------------------------------------|
| Add    | 1.00 ns          | 1.10 ns          | Warning, 0.1 ns is below the floor; hit with `-nfm 0` |

### 📄 `config-mistakes.yml` - A Configuration With Mistakes
- **File**: `config-mistakes.yml`
- **Purpose**: A `gates:` section (instead of `gate:`) and `thresholds` written as a mapping (instead of a list). Both are ignored with a warning, see [Ignored Settings](configuration.md#ignored-settings)

### 📄 `config.yml` - YAML Configuration File Fixture
- **File**: `config.yml`
- **Purpose**: A `compare:` YAML config section (global and scoped `thresholds`, `formats`) pointing at `report-01`/`report-02`, used as the literal example backing [Configuration](configuration.md)'s config-file walkthrough

**Best for**: Reference example when writing or testing YAML config-file support for a command

> `gate`'s own tests reuse the existing single-report fixtures above (e.g. `report-01`, `report-10`) rather than adding new ones - `gate` checks one report's raw values against absolute thresholds, so any fixture with `Mean`/`Allocated` data works.


## Sample Comparisons

### 🔄 `report-01` vs `report-02` - Minor Performance Variations
- **Baseline**: `report-01`
- **Target**: `report-02`

**Expected Results**:
- **StringConcat**: Mean improvement of `-2.77%` (faster)
- **StringJoin**: Mean improvement of `-4.98%` (faster)

**Use Case**: Test detection of small performance improvements

---

### 🔄 `report-01` vs `report-03` - Method Changes
- **Baseline**: `report-01`
- **Target**: `report-03`

**Expected Results**:
- **StringConcat**: `REMOVED` ❌
- **StringJoin**: Mean improvement of `-4.98%` (faster)
- **MethodTest**: `NEW` ✅

**Use Case**: Test handling of added/removed benchmark methods

---

### 🔄 `report-01` vs `report-04` - Major Performance Regression
- **Baseline**: `report-01`
- **Target**: `report-04`

**Expected Results**:
- **StringConcat**:
  - Mean: `+167,721,298.63%` (major regression) 🚨
  - Allocated: `+790,492,641.67%` (major regression) 🚨
- **StringJoin**:
  - Mean: `+81,955,304.02%` (major regression) 🚨
  - Allocated: `+790,492,629.17%` (major regression) 🚨
- **Environment**: Different OS (Windows 11 → Windows 10)

**Use Case**: Test threshold violations, major performance regressions

---

### 🔄 `report-10` vs `report-11` - Multi-Benchmark Minor Changes
- **Baseline**: `report-10`
- **Target**: `report-11`

**Expected Results**:
- **GenerateArray**:
  - Mean: `-0.03%`
  - Allocated: `+0.08%`
- **GenerateString**:
  - Mean: `-0.48%`
  - Allocated: `+9.89%`

---

### 🔄 `report-30` vs `report-31` or `report-32` - A Benchmark Starts Failing
- **Baseline**: `report-30`
- **Target**: `report-31` or `report-32`

**Expected Results**:
- **Parse**: listed under `Failures`, no comparison row
- **Exit code**: `1`

Swapping baseline and target gives a warning for **Parse**, shows it as `[NEW]` and exits with `0`.

**Use Case**: Test that a failed benchmark fails the run

---

### 🔄 `report-30` vs `report-34` - A Zero-Allocation Benchmark Starts Allocating
- **Baseline**: `report-30`
- **Target**: `report-34`

**Expected Results**:
- **Parse**: Allocated `0 B` → `40 B`, without a percentage. Hits any allocation threshold, such as `5%` or `0b`
- **Parse**: Gen0 is `Worse`

**Use Case**: Test that losing a zero-allocation guarantee is detected
