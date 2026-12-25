using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static PowerUtils.BenchmarkDotnet.Reporter.Common.Configuration.PbReporterConfiguration;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common.Configuration;

public static class ConfigurationLoader
{
    private const string ENV_VAR_PREFIX = "PBREPORTER_";
    private static readonly string[] _segmentSeparator = ["__"];
    private static readonly string[] _defaultConfigFileNames = ["pbreporter.yml", "pbreporter.yaml"];

    private static readonly IReadOnlySet<string> _compareKnownKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "baseline", "target", "formats", "noiseFloorMean", "thresholds" };

    private static readonly IReadOnlySet<string> _gateKnownKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "input", "formats", "thresholds" };

    private static readonly IReadOnlySet<string> _thresholdEntryKnownKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "pattern", "thresholdMean", "thresholdAllocation" };


    // Precedence, lowest to highest: config file < environment variables < CLI arguments
    // (CLI arguments are applied on top of this by each command's own options parser).
    public static PbReporterConfiguration Load(string? explicitConfigFilePath = null)
        => Load(explicitConfigFilePath, Directory.GetCurrentDirectory());

    // Overload with an explicit working directory, so the default-config-file lookup can be
    // tested without mutating the real process working directory (which is shared, global state).
    public static PbReporterConfiguration Load(string? explicitConfigFilePath, string workingDirectory)
    {
        var fileConfiguration = _loadFromFile(explicitConfigFilePath, workingDirectory);
        var envConfiguration = ParseEnvironmentVariables(_readEnvironmentVariables());

        var configuration = new PbReporterConfiguration
        {
            Compare = _mergeCompareSections(fileConfiguration.Compare, envConfiguration.Compare),
            Gate = _mergeGateSections(fileConfiguration.Gate, envConfiguration.Gate)
        };
        configuration.Warnings.AddRange(fileConfiguration.Warnings);
        configuration.Warnings.AddRange(envConfiguration.Warnings);

        return configuration;
    }

    public static PbReporterConfiguration ParseEnvironmentVariables(IReadOnlyDictionary<string, string?> environmentVariables)
    {
        var configuration = new PbReporterConfiguration();
        var compareScopedEntries = new SortedDictionary<int, ScopedThresholdConfig>();
        var gateScopedEntries = new SortedDictionary<int, ScopedThresholdConfig>();

        // Sorted, so the warnings always come in the same order
        foreach(var (key, value) in environmentVariables.OrderBy(v => v.Key, StringComparer.Ordinal))
        {
            if(string.IsNullOrWhiteSpace(value) || !key.StartsWith(ENV_VAR_PREFIX, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var segments = key[ENV_VAR_PREFIX.Length..].Split(_segmentSeparator, StringSplitOptions.RemoveEmptyEntries);
            var isKnown = _applyCompare(configuration, compareScopedEntries, segments, value)
                || _applyGate(configuration, gateScopedEntries, segments, value);

            if(!isKnown)
            {
                configuration.Warnings.Add($"Unknown environment variable '{key}'. It was ignored.");
            }
        }

        _warnEntriesWithoutPattern(configuration, "COMPARE", compareScopedEntries);
        _warnEntriesWithoutPattern(configuration, "GATE", gateScopedEntries);

        if(compareScopedEntries.Count > 0)
        {
            configuration.Compare ??= new CompareConfigurationSection();
            configuration.Compare.Thresholds = compareScopedEntries.Values.ToList();
        }

        if(gateScopedEntries.Count > 0)
        {
            configuration.Gate ??= new GateConfigurationSection();
            configuration.Gate.Thresholds = gateScopedEntries.Values.ToList();
        }

        return configuration;
    }

    public static PbReporterConfiguration ParseYamlDocument(IReadOnlyDictionary<string, object?> document)
    {
        var configuration = new PbReporterConfiguration();

        foreach(var (name, node) in document)
        {
            var isCompare = name.Equals("compare", StringComparison.OrdinalIgnoreCase);
            if(!isCompare && !name.Equals("gate", StringComparison.OrdinalIgnoreCase))
            {
                configuration.Warnings.Add($"Unknown section '{name}' in the configuration file. It was ignored. Supported sections: compare, gate.");
            }
            else if(node is IReadOnlyDictionary<string, object?> mapping)
            {
                if(isCompare)
                {
                    configuration.Compare = _parseCompareSection(mapping, configuration.Warnings);
                }
                else
                {
                    configuration.Gate = _parseGateSection(mapping, configuration.Warnings);
                }
            }
            else if(node is not null)
            {
                configuration.Warnings.Add($"The '{name}' configuration section must be a mapping. It was ignored.");
            }
        }

        return configuration;
    }

    private static void _warnEntriesWithoutPattern(
        PbReporterConfiguration configuration,
        string section,
        SortedDictionary<int, ScopedThresholdConfig> scopedEntries)
    {
        foreach(var (index, _) in scopedEntries.Where(e => e.Value.Pattern is null))
        {
            configuration.Warnings.Add($"The environment variables '{ENV_VAR_PREFIX}{section}__THRESHOLDS__{index}__*' have no PATTERN. They were ignored.");
        }
    }


    private static bool _applyCompare(
        PbReporterConfiguration configuration,
        SortedDictionary<int, ScopedThresholdConfig> scopedEntries,
        string[] segments,
        string value)
    {
        if(segments.Length < 2 || !segments[0].Equals("COMPARE", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        configuration.Compare ??= new CompareConfigurationSection();

        if(segments.Length == 2 && segments[1].Equals("BASELINE", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Compare.Baseline = value;
        }
        else if(segments.Length == 2 && segments[1].Equals("TARGET", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Compare.Target = value;
        }
        else if(segments.Length == 2 && segments[1].Equals("NOISE_FLOOR_MEAN", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Compare.NoiseFloorMean = value;
        }
        else if(segments.Length == 2 && segments[1].Equals("FORMATS", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Compare.Formats = [value];
        }
        else if(segments.Length == 2 && segments[1].Equals("THRESHOLD_MEAN", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Compare.ThresholdMean = value;
        }
        else if(segments.Length == 2 && segments[1].Equals("THRESHOLD_ALLOCATION", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Compare.ThresholdAllocation = value;
        }
        else if(segments.Length == 4 && segments[1].Equals("THRESHOLDS", StringComparison.OrdinalIgnoreCase))
        {
            return _applyScopedThresholdField(scopedEntries, segments[2], segments[3], value);
        }
        else
        {
            return false;
        }

        return true;
    }

    private static bool _applyGate(
        PbReporterConfiguration configuration,
        SortedDictionary<int, ScopedThresholdConfig> scopedEntries,
        string[] segments,
        string value)
    {
        if(segments.Length < 2 || !segments[0].Equals("GATE", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        configuration.Gate ??= new GateConfigurationSection();

        if(segments.Length == 2 && segments[1].Equals("INPUT", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Gate.Input = value;
        }
        else if(segments.Length == 2 && segments[1].Equals("FORMATS", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Gate.Formats = [value];
        }
        else if(segments.Length == 2 && segments[1].Equals("THRESHOLD_MEAN", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Gate.ThresholdMean = value;
        }
        else if(segments.Length == 2 && segments[1].Equals("THRESHOLD_ALLOCATION", StringComparison.OrdinalIgnoreCase))
        {
            configuration.Gate.ThresholdAllocation = value;
        }
        else if(segments.Length == 4 && segments[1].Equals("THRESHOLDS", StringComparison.OrdinalIgnoreCase))
        {
            return _applyScopedThresholdField(scopedEntries, segments[2], segments[3], value);
        }
        else
        {
            return false;
        }

        return true;
    }

    // Shared mechanics only: each command still owns its section type, keys and env-var prefix.
    private static bool _applyScopedThresholdField(
        SortedDictionary<int, ScopedThresholdConfig> scopedEntries,
        string indexSegment,
        string fieldSegment,
        string value)
    {
        if(!int.TryParse(indexSegment, out var index))
        {
            return false;
        }

        if(!scopedEntries.TryGetValue(index, out var entry))
        {
            entry = new ScopedThresholdConfig();
            scopedEntries[index] = entry;
        }

        if(fieldSegment.Equals("PATTERN", StringComparison.OrdinalIgnoreCase))
        {
            entry.Pattern = value;
        }
        else if(fieldSegment.Equals("THRESHOLD_MEAN", StringComparison.OrdinalIgnoreCase))
        {
            entry.ThresholdMean = value;
        }
        else if(fieldSegment.Equals("THRESHOLD_ALLOCATION", StringComparison.OrdinalIgnoreCase))
        {
            entry.ThresholdAllocation = value;
        }
        else
        {
            return false;
        }

        return true;
    }

    private static void _assertNoUnknownKeys(
        IReadOnlyDictionary<string, object?> mapping,
        string context,
        IReadOnlySet<string> knownKeys)
    {
        foreach(var key in mapping.Keys)
        {
            if(!knownKeys.Contains(key))
            {
                var supported = string.Join(", ", knownKeys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase));
                throw new DomainException($"Unknown key '{key}' in {context}. Supported keys: {supported}.");
            }
        }
    }

    private static CompareConfigurationSection _parseCompareSection(IReadOnlyDictionary<string, object?> mapping, List<string> warnings)
    {
        _assertNoUnknownKeys(mapping, "the 'compare' configuration section", _compareKnownKeys);

        var section = new CompareConfigurationSection
        {
            Baseline = _getString(mapping, "baseline"),
            Target = _getString(mapping, "target"),
            NoiseFloorMean = _getString(mapping, "noiseFloorMean"),
            Formats = _getStringList(mapping, "formats")
        };

        if(_parseThresholds(mapping, "compare", warnings) is { } thresholds)
        {
            section.ThresholdMean = thresholds.GlobalMean;
            section.ThresholdAllocation = thresholds.GlobalAllocation;
            section.Thresholds = thresholds.Scoped;
        }

        return section;
    }

    private static GateConfigurationSection _parseGateSection(IReadOnlyDictionary<string, object?> mapping, List<string> warnings)
    {
        _assertNoUnknownKeys(mapping, "the 'gate' configuration section", _gateKnownKeys);

        var section = new GateConfigurationSection
        {
            Input = _getString(mapping, "input"),
            Formats = _getStringList(mapping, "formats")
        };

        if(_parseThresholds(mapping, "gate", warnings) is { } thresholds)
        {
            section.ThresholdMean = thresholds.GlobalMean;
            section.ThresholdAllocation = thresholds.GlobalAllocation;
            section.Thresholds = thresholds.Scoped;
        }

        return section;
    }

    private sealed record ParsedThresholds(List<ScopedThresholdConfig> Scoped, string? GlobalMean, string? GlobalAllocation);

    // Shared mechanics only: the caller decides which section receives the result.
    private static ParsedThresholds? _parseThresholds(IReadOnlyDictionary<string, object?> mapping, string sectionName, List<string> warnings)
    {
        if(!mapping.TryGetValue("thresholds", out var thresholdsNode) || thresholdsNode is null)
        {
            return null;
        }

        if(thresholdsNode is not IReadOnlyList<object?> thresholdsList)
        {
            warnings.Add($"'{sectionName}.thresholds' must be a list. It was ignored.");
            return null;
        }

        var scopedEntries = new List<ScopedThresholdConfig>();
        string? globalMean = null;
        string? globalAllocation = null;

        foreach(var node in thresholdsList)
        {
            if(node is not IReadOnlyDictionary<string, object?> item)
            {
                warnings.Add($"A '{sectionName}.thresholds' entry must be a mapping. It was ignored: '{node}'.");
                continue;
            }

            _assertNoUnknownKeys(item, $"a '{sectionName}.thresholds' entry", _thresholdEntryKnownKeys);

            var pattern = _getString(item, "pattern");
            var mean = _getString(item, "thresholdMean");
            var allocation = _getString(item, "thresholdAllocation");

            if(pattern is null)
            {
                // A thresholds entry with no pattern is the global rule for whichever metric(s) it sets.
                // If more than one such entry sets the same metric, the last one in the file wins.
                globalMean = mean ?? globalMean;
                globalAllocation = allocation ?? globalAllocation;
                continue;
            }

            scopedEntries.Add(new ScopedThresholdConfig
            {
                Pattern = pattern,
                ThresholdMean = mean,
                ThresholdAllocation = allocation
            });
        }

        return new ParsedThresholds(scopedEntries, globalMean, globalAllocation);
    }

    private static string? _getString(IReadOnlyDictionary<string, object?> mapping, string key)
        => mapping.TryGetValue(key, out var value) ? value as string : null;

    private static List<string>? _getStringList(IReadOnlyDictionary<string, object?> mapping, string key)
    {
        if(!mapping.TryGetValue(key, out var value))
        {
            return null;
        }

        if(value is string scalar)
        {
            return [scalar];
        }

        if(value is IReadOnlyList<object?> list)
        {
            var result = new List<string>();
            foreach(var item in list)
            {
                if(item is string s)
                {
                    result.Add(s);
                }
            }

            return result.Count > 0 ? result : null;
        }

        return null;
    }

    private static PbReporterConfiguration _loadFromFile(string? explicitPath, string workingDirectory)
    {
        var isExplicit = explicitPath is not null;
        var path = explicitPath ?? _resolveDefaultConfigFilePath(workingDirectory);

        // path is only ever null here when isExplicit is false (no default file found), so the
        // exception below can never fire for a null path.
        if(path is null || !File.Exists(path))
        {
            if(isExplicit)
            {
                throw new DomainException($"The configuration file '{path}' was not found.");
            }

            return new PbReporterConfiguration();
        }

        var document = YamlDocumentParser.Parse(File.ReadAllText(path));
        return ParseYamlDocument(document);
    }

    private static string? _resolveDefaultConfigFilePath(string workingDirectory)
    {
        foreach(var fileName in _defaultConfigFileNames)
        {
            var candidate = Path.Combine(workingDirectory, fileName);
            if(File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static CompareConfigurationSection? _mergeCompareSections(CompareConfigurationSection? lower, CompareConfigurationSection? higher)
    {
        if(lower is null && higher is null)
        {
            return null;
        }

        return new CompareConfigurationSection
        {
            Baseline = higher?.Baseline ?? lower?.Baseline,
            Target = higher?.Target ?? lower?.Target,
            NoiseFloorMean = higher?.NoiseFloorMean ?? lower?.NoiseFloorMean,
            Formats = higher?.Formats ?? lower?.Formats,
            ThresholdMean = higher?.ThresholdMean ?? lower?.ThresholdMean,
            ThresholdAllocation = higher?.ThresholdAllocation ?? lower?.ThresholdAllocation,
            Thresholds = _mergeThresholds(lower?.Thresholds, higher?.Thresholds)
        };
    }

    private static List<ScopedThresholdConfig>? _mergeThresholds(List<ScopedThresholdConfig>? lower, List<ScopedThresholdConfig>? higher)
    {
        if((lower is null || lower.Count == 0) && (higher is null || higher.Count == 0))
        {
            return null;
        }

        var merged = new Dictionary<string, ScopedThresholdConfig>(StringComparer.OrdinalIgnoreCase);

        foreach(var entry in lower ?? [])
        {
            if(entry.Pattern is not null)
            {
                merged[entry.Pattern] = new ScopedThresholdConfig
                {
                    Pattern = entry.Pattern,
                    ThresholdMean = entry.ThresholdMean,
                    ThresholdAllocation = entry.ThresholdAllocation
                };
            }
        }

        foreach(var entry in higher ?? [])
        {
            if(entry.Pattern is null)
            {
                continue;
            }

            if(!merged.TryGetValue(entry.Pattern, out var existing))
            {
                existing = new ScopedThresholdConfig { Pattern = entry.Pattern };
                merged[entry.Pattern] = existing;
            }

            existing.ThresholdMean = entry.ThresholdMean ?? existing.ThresholdMean;
            existing.ThresholdAllocation = entry.ThresholdAllocation ?? existing.ThresholdAllocation;
        }

        return merged.Values.ToList();
    }

    private static GateConfigurationSection? _mergeGateSections(GateConfigurationSection? lower, GateConfigurationSection? higher)
    {
        if(lower is null && higher is null)
        {
            return null;
        }

        return new GateConfigurationSection
        {
            Input = higher?.Input ?? lower?.Input,
            Formats = higher?.Formats ?? lower?.Formats,
            ThresholdMean = higher?.ThresholdMean ?? lower?.ThresholdMean,
            ThresholdAllocation = higher?.ThresholdAllocation ?? lower?.ThresholdAllocation,
            Thresholds = _mergeThresholds(lower?.Thresholds, higher?.Thresholds)
        };
    }

    private static Dictionary<string, string?> _readEnvironmentVariables()
    {
        var result = new Dictionary<string, string?>();

        foreach(DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if(entry.Key is string key)
            {
                result[key] = entry.Value as string;
            }
        }

        return result;
    }
}
