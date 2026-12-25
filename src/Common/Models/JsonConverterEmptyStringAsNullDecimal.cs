using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PowerUtils.BenchmarkDotnet.Reporter.Common.Models;

/// <summary>
/// BenchmarkDotNet writes "" for a statistic that it can't calculate, for example with less than three measurements.
/// </summary>
public sealed class JsonConverterEmptyStringAsNullDecimal : JsonConverter<decimal?>
{
    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.TokenType == JsonTokenType.String && reader.ValueTextEquals(string.Empty)
            ? null
            : reader.GetDecimal();

    // The serializer writes null by itself (HandleNull is false), so the value is never null here.
    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value!.Value);
}
