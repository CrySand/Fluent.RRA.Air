using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Fluent.RRA.Air.Meta;

/// <summary>Sophon metadata mixes JSON numbers and decimal strings for the same size/count fields.</summary>
internal sealed class FlexibleInt64Converter : JsonConverter<long>
{
    public override long Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out long n)) return n;
        if (reader.TokenType == JsonTokenType.String && long.TryParse(reader.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
        if (reader.TokenType == JsonTokenType.Null) return 0;
        throw new JsonException("Expected integer or decimal string");
    }
    public override void Write(Utf8JsonWriter writer, long value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
}

internal sealed class FlexibleUInt32Converter : JsonConverter<uint>
{
    public override uint Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetUInt32(out uint n)) return n;
        if (reader.TokenType == JsonTokenType.String && uint.TryParse(reader.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
        if (reader.TokenType == JsonTokenType.Null) return 0;
        throw new JsonException("Expected unsigned integer or decimal string");
    }
    public override void Write(Utf8JsonWriter writer, uint value, JsonSerializerOptions options) => writer.WriteNumberValue(value);
}
