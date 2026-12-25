using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common.Reporting;

public static class JsonUtils
{
    private static readonly JsonSerializerOptions _options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
        // A number such as "Status": 1 means nothing to whoever reads the report
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper) }
    };


    public static string ToJson<T>(this T content)
        => JsonSerializer.Serialize(content, _options);
}
