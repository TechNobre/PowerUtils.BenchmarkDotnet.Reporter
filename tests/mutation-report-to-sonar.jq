# This jq filter transforms a mutation testing report to the SonarQube generic issue import format.
#
# Optional `--arg repositoryRoot <path>`, by default the folder the command runs from: the Stryker
# report has absolute file paths, but SonarQube only finds a file by its path relative to the
# repository root (e.g. `src/Program.cs`) and silently ignores the issues of any file it can't find.
# A file outside that root fails the conversion.

# The last "" makes the conversion fail when there is neither an argument nor a PWD
($ARGS.named.repositoryRoot // $ENV.PWD // "") as $repositoryRoot
| .framework.name as $frameworkName
| ($frameworkName // "Mutation Testing") as $engineId
| .files
| to_entries
| {
    rules: [
        {
            id: "MutantSurvived",
            name: "Surviving mutant",
            description: "A mutant survived after running the tests, which means the tests do not detect the introduced change.",
            engineId: $engineId,
            cleanCodeAttribute: "TESTED",
            impacts: [
                {
                    softwareQuality: "MAINTAINABILITY",
                    severity: "MEDIUM"
                }
            ]
        },
        {
            id: "MutantNoCoverage",
            name: "Uncovered mutant",
            description: "A mutant was not covered by any of the tests.",
            engineId: $engineId,
            cleanCodeAttribute: "TESTED",
            impacts: [
                {
                    softwareQuality: "MAINTAINABILITY",
                    severity: "LOW"
                }
            ]
        }
    ],
    issues: map(
        .value.mutants[] as $mutants
        | del(.value) as $file
        | $mutants
        | select(.status == ("Survived", "NoCoverage"))
        | (
            if .replacement then
                "The " + .mutatorName + " was mutated to " + .replacement + " without any tests failing."
            else
                "The " + .mutatorName + " was mutated without any tests failing."
            end
        ) as $mutation
        | {
            ruleId: ("Mutant" + .status),
            effortMinutes: 10,
            primaryLocation: {
                message: (
                    if .status == "NoCoverage" then
                        "A mutant was not covered by any of the tests. " + $mutation
                    else
                        "A mutant survived after running the tests. " + $mutation
                    end
                ),
                filePath: (
                    ($repositoryRoot | sub("/+$"; "") | . + "/") as $prefix
                    # An empty root would give the prefix "/", which every Linux path starts with
                    | if $repositoryRoot != "" and ($file.key | startswith($prefix)) then
                        $file.key | ltrimstr($prefix)
                    else
                        error("'\($file.key)' is not inside repositoryRoot '\($repositoryRoot)'")
                    end
                ),
                textRange: {
                    startLine: .location.start.line,
                    endLine: .location.end.line,
                    startColumn: (.location.start.column - 1),
                    endColumn: (.location.end.column - 1)
                }
            }
        }
    )
}
