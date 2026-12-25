using System;
using System.Collections.Generic;
using System.Linq;

namespace PowerUtils.BenchmarkDotnet.Reporter.Commands.Compare;

/// <summary>
/// Mann-Whitney U test, two-sided: tells whether the measurements of two runs differ more than their noise explains.
/// It compares the order of the values, so it doesn't assume that the times are normally distributed.
/// </summary>
public static class MannWhitneyTest
{
    public const double SIGNIFICANCE_LEVEL = 0.05;

    // The exact distribution gets expensive, and the normal approximation is good above this number of pairs
    private const int MAX_PAIRS_FOR_EXACT = 400;


    /// <summary>
    /// Returns the probability of a difference like this one when both runs behave the same, or null when there are
    /// too few measurements for any difference to be significant.
    /// </summary>
    public static double? PValue(IReadOnlyCollection<decimal>? baseline, IReadOnlyCollection<decimal>? target)
    {
        if(baseline is null || target is null || !_canBeSignificant(baseline.Count, target.Count))
        {
            return null;
        }

        var ranks = _doubledRanks(baseline.Concat(target).ToArray());
        var baselineRankSum = ranks.Take(baseline.Count).Sum();

        return baseline.Count * target.Count <= MAX_PAIRS_FOR_EXACT
            ? _exact(ranks, baseline.Count, baselineRankSum)
            : _approximate(ranks, baseline.Count, baselineRankSum);
    }


    // Even with every value of one run above every value of the other, p is 2 / C(n + m, n)
    private static bool _canBeSignificant(int baselineSize, int targetSize)
    {
        var combinations = 1d;
        for(var i = 1; i <= baselineSize; i++)
        {
            combinations = combinations * (targetSize + i) / i;
        }

        return 2 / combinations < SIGNIFICANCE_LEVEL;
    }


    // Tied values share the average of their positions. It is doubled so that it stays a whole number.
    private static int[] _doubledRanks(decimal[] values)
    {
        var sorted = values.OrderBy(value => value).ToList();

        return values
            .Select(value => sorted.IndexOf(value) + sorted.LastIndexOf(value) + 2)
            .ToArray();
    }


    // Counts, among all the ways of choosing the baseline values, the ones at least as far from the middle
    private static double _exact(int[] ranks, int size, int rankSum)
    {
        var maxSum = ranks.Sum();
        var ways = new double[size + 1, maxSum + 1];
        ways[0, 0] = 1;

        foreach(var rank in ranks)
        {
            for(var chosen = size; chosen > 0; chosen--)
            {
                for(var sum = maxSum; sum >= rank; sum--)
                {
                    ways[chosen, sum] += ways[chosen - 1, sum - rank];
                }
            }
        }

        var mean = size * (ranks.Length + 1);
        var distance = Math.Abs(rankSum - mean);
        var total = 0d;
        var extreme = 0d;

        for(var sum = 0; sum <= maxSum; sum++)
        {
            total += ways[size, sum];
            if(Math.Abs(sum - mean) >= distance)
            {
                extreme += ways[size, sum];
            }
        }

        return extreme / total;
    }


    // Normal approximation, corrected for ties and continuity
    private static double _approximate(int[] ranks, int size, int rankSum)
    {
        double count = ranks.Length;
        double otherSize = ranks.Length - size;

        var ties = ranks
            .GroupBy(rank => rank)
            .Sum(group => Math.Pow(group.Count(), 3) - group.Count());

        var variance = size * otherSize / 12 * (count + 1 - ties / (count * (count - 1)));
        if(variance <= 0)
        {
            return 1; // Every value is the same
        }

        var distance = Math.Abs(rankSum - size * (count + 1)) / 2;
        var z = Math.Max(distance - 0.5, 0) / Math.Sqrt(variance);

        // The approximation of erfc can go slightly above 1
        return Math.Min(1, _erfc(z / Math.Sqrt(2)));
    }


    // Complementary error function (Numerical Recipes), with a relative error below 1.2e-7
    private static double _erfc(double x)
    {
        var t = 1 / (1 + (0.5 * x));
        double[] coefficients = [-1.26551223, 1.00002368, 0.37409196, 0.09678418, -0.18628806, 0.27886807, -1.13520398, 1.48851587, -0.82215223, 0.17087277];

        var polynomial = coefficients.Reverse().Aggregate(0d, (result, coefficient) => (result * t) + coefficient);

        return t * Math.Exp((-x * x) + polynomial);
    }
}
