namespace PowerUtils.BenchmarkDotnet.Reporter.Common;

public static class Constants
{
    /// <summary>
    /// What the process returns, so that a CI pipeline knows what happened. When more than one applies, the order is
    /// <see cref="ERROR"/>, <see cref="THRESHOLD_HIT"/>, <see cref="WARNING"/>. They are explained to users in
    /// docs/exit-codes.md, which has to be updated with them.
    /// </summary>
    public static class ExitCodes
    {
        /// <summary>The command ran and nothing has to fail the pipeline.</summary>
        public const int SUCCESS = 0;

        /// <summary>
        /// The results can't be trusted: invalid options, configuration or reports, or a benchmark that failed to run.
        /// </summary>
        public const int ERROR = 1;

        /// <summary>There are warnings and <c>--fail-on-warnings</c> was set. No threshold was hit.</summary>
        public const int WARNING = 2;

        /// <summary>At least one performance threshold was hit. No option is needed to get it.</summary>
        public const int THRESHOLD_HIT = 3;
    }
}
