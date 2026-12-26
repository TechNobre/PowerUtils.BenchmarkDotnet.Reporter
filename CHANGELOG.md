# [2.0.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.8.2...v2.0.0) (2026-12-26)


### Bug Fixes

* always fail compare when a threshold is hit ([a18c651](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/a18c65165e201539ed6aeed543c3462f03d2c6b3))
* check every job of a benchmark ([6eff664](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/6eff664521486b5a1b642c94df126d6d1cc8df4f))
* fail the run when a benchmark has no results ([b2adab0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/b2adab03b9690015ab65f0a7484811292f69e60a))
* ignore time differences that are only noise ([0f66de7](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/0f66de71290a3a918ad89475f1c869b94a5269c3))
* load reports with counters larger than int ([91512ac](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/91512aca1e028337ad76f7cfb4caf27f82b87955))
* report runs that checked nothing ([7b371c1](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/7b371c1b0ddda4f9a2093228e5b8299a91580c4a))
* round the gc collections in the comparison table ([6d4c294](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/6d4c29466dd05a749dcb5f150509886648df8a45))
* treat growth from zero as a regression ([25db55e](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/25db55e118d9f15713f784acd10ca4155a79e47e))
* use 1024 based memory units in thresholds ([e06c0ae](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/e06c0ae6e65335afdf8327b978386419d4aa0af9))
* warn about ignored configuration settings ([c06c9e2](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/c06c9e2f03c6ed33e4abdafe3f00b839e027ef9a))
* warn about more environment differences ([0e0f6b4](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/0e0f6b4e884a3f108b01449d4cf9a5ca5a68d7a5))
* write the json status as text ([aa1f971](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/aa1f971b710cbed15c067f7ba8cc60df80f88378))


### Features

* add a noise floor for the mean and show the error ([bdd72df](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/bdd72df70e71c66549ec9f3fa2916cb36ac3eca7))


### BREAKING CHANGES

* a time difference below 0.3ns no longer hits a mean threshold in
compare. Use --noise-floor-mean 0 to turn the floor off. The console and markdown
tables have a new Error column when the reports have it.
* compare exits with 3 on a threshold hit, before warnings, and
--fail-on-threshold-hit (-ft) was removed. Short options can't be joined anymore.
* a time threshold in compare is hit only when the difference is
also significant (Mann-Whitney U, p < 0.05). See docs/breaking-changes.md.
* Status is now NEW, BETTER, EQUAL, WORSE or REMOVED. See
docs/breaking-changes.md.
* both now add a warning, which exits with code 2 under
--fail-on-warnings. See docs/breaking-changes.md.
* kb, mb and gb thresholds are now 1024 based. See
docs/breaking-changes.md.
* ignored settings now add a warning, which exits with code 2
under --fail-on-warnings. See docs/breaking-changes.md.
* every job is now checked, and different results for the same
benchmark and job exit with code 1. See docs/breaking-changes.md.
* a report without benchmarks now exits with code 1. The other
cases are new warnings, so they exit with code 2 with --fail-on-warnings, and
in compare they take priority over threshold hits. Rules on parameterized
benchmarks can produce new hits. See docs/breaking-changes.md.
* in compare, any allocation growth from 0 B now hits a
percentage threshold. In the JSON output, the zero side of a GC metric is 0
instead of null, and its Status changes. See docs/breaking-changes.md.
* a failed benchmark in the gate input or compare target now
exits with code 1, even without --fail-on-threshold-hit. The JSON output has a
new Failures field. See docs/breaking-changes.md.

## [1.8.2](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.8.1...v1.8.2) (2026-10-26)

## [1.8.1](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.8.0...v1.8.1) (2026-10-03)

# [1.8.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.7.0...v1.8.0) (2026-10-02)


### Features

* add `gate` command ([ef4d00a](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/ef4d00ac73bf7c481734cfb4ff5834fa0e44a49a))

# [1.7.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.6.0...v1.7.0) (2026-08-30)


### Bug Fixes

* enhance mutation report format for SonarQube integration ([510884b](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/510884b0508ff3eed5c6d29072ce7c98d4a3f04e))
* **thresholds:** fix parsing of decimal values for percentage ([2348fbd](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/2348fbd4e0aee98cb30e875e9f7bcd12e2f02aba))


### Features

* improve and extend the options ([0c0fb7d](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/0c0fb7d3c3026d8379656649603af83b39656591))

# [1.6.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.5.1...v1.6.0) (2026-08-16)


### Features

* **skills:** add skill to dotnet vulnerabilities manager ([76d44e8](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/76d44e804f0bf7d9d32bd54b20f22a8eb3cde384))

## [1.5.1](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.5.0...v1.5.1) (2026-03-06)


### Bug Fixes

* accept "us" as microseconds in -tm time format close [#104](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/issues/104) ([0335acd](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/0335acda13aa612078c65798560da48d48586950))
* warning when different baseline and target file name close [#101](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/issues/101) ([6a84c10](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/6a84c1009f9f33eab200fce67b8c4cb782fdbb78))

# [1.5.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.4.2...v1.5.0) (2026-02-01)


### Features

* add support for .NET 10.0 ([ed92759](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/ed927592724754ecf15075a38d722de2424860b2))

## [1.4.2](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.4.1...v1.4.2) (2025-12-11)

## [1.4.1](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.4.0...v1.4.1) (2025-11-13)

# [1.4.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.3.0...v1.4.0) (2025-06-22)


### Features

* add failOnWarnings and failOnThresholdHit options ([bf75bd8](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/bf75bd8f5788834546dc4457906bdce7cb9ca415))

# [1.3.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.2.2...v1.3.0) (2025-06-22)


### Features

* Add garbage collection operations in reporting ([1af4f9a](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/1af4f9a12c63332e6cb5378ab43b0003f26976d6))

## [1.2.2](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.2.1...v1.2.2) (2025-06-21)

## [1.2.1](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.2.0...v1.2.1) (2025-06-16)


### Bug Fixes

* property type for '$.Benchmarks[].Measurements[].Nanoseconds' ([2030596](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/20305962d224c056e78092ea4a0edd3f6d23a6b6))

# [1.2.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.1.0...v1.2.0) (2025-06-15)


### Features

* Add support for folders with multiple file reports ([7c32d0d](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/7c32d0d43f2b9fbb2e413f1e19b170f0785464d8))

# [1.1.0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/compare/v1.0.0...v1.1.0) (2025-06-12)


### Bug Fixes

* typo in `nuget-vulnerabilites.yml` ([a8f17f0](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/a8f17f0a4d826c34895b5f5fdefd715c2ad66fc5))


### Features

* Project Kickoff ([efeeb41](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/efeeb41fa2e64cf7c74ebea4d3ad55fefa69f685))

# 1.0.0 (2025-06-12)


### Bug Fixes

* typo in `nuget-vulnerabilites.yml` ([3b1c155](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/3b1c15582284452d55351db9380a815623aab9f2))


### Features

* Project Kickoff ([0d4c305](https://github.com/TechNobre/PowerUtils.BenchmarkDotnet.Reporter/commit/0d4c3056ed38888ffe881efb7613f3036551b6c5))
