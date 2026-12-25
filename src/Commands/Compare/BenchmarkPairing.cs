using System;
using System.Collections.Generic;
using System.Linq;
using PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;

public static class BenchmarkPairing
{
    /// <summary>
    /// Returns the target of each baseline benchmark, or null when there is none, in the baseline order.
    /// A benchmark that ran once on each side is paired whatever its job, so changing the job settings or the
    /// runtime still compares it. With several jobs, each one is paired with the same job.
    /// </summary>
    public static BenchmarkReport?[] Pair(IReadOnlyList<BenchmarkReport> baseline, IReadOnlyList<BenchmarkReport> target)
    {
        var matches = new BenchmarkReport?[baseline.Count];
        var unmatched = target.ToList();

        // Exact names first, so that a name differing only in case can't take the pair of another one
        foreach(var comparison in new[] { StringComparison.Ordinal, StringComparison.OrdinalIgnoreCase })
        {
            for(var i = 0; i < baseline.Count; i++)
            {
                if(matches[i] is not null)
                {
                    continue;
                }

                var current = baseline[i];
                bool sameName(BenchmarkReport other) => string.Equals(other.FullName, current.FullName, comparison);

                var severalJobs = baseline.Count(sameName) > 1 || target.Count(sameName) > 1;

                matches[i] = unmatched.FirstOrDefault(t => sameName(t) && (!severalJobs || t.DisplayInfo == current.DisplayInfo));

                if(matches[i] is not null)
                {
                    unmatched.Remove(matches[i]!);
                }
            }
        }

        return matches;
    }
}
