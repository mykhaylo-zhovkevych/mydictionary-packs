using System.Text.Json;
using System.Text.Json.Serialization;

namespace MyDictionary.PackBuilder;

// Only the fields the packs need. Everything else in a kaikki line
// (translations, sounds, inflection tables...) is skipped while parsing.
// Field list: https://github.com/tatuylonen/wiktextract (extractor/en/type_utils.py)

public sealed class KaikkiEntry
{
    [JsonPropertyName("word")] public string? Word { get; set; }
    [JsonPropertyName("lang")] public string? Lang { get; set; }
    [JsonPropertyName("lang_code")] public string? LangCode { get; set; }
    [JsonPropertyName("pos")] public string? Pos { get; set; }

    /// <summary>"1", "2"... Missing when the word has only one origin. Older dumps used numbers.</summary>
    [JsonPropertyName("etymology_number")]
    [JsonConverter(typeof(FlexibleIntConverter))]
    public int? EtymologyNumber { get; set; }

    [JsonPropertyName("etymology_text")] public string? EtymologyText { get; set; }
    [JsonPropertyName("senses")] public List<KaikkiSense>? Senses { get; set; }
}

public sealed class KaikkiSense
{
    /// <summary>Parent glosses first, this sense's own gloss last.</summary>
    [JsonPropertyName("glosses")] public List<string>? Glosses { get; set; }
    [JsonPropertyName("tags")] public List<string>? Tags { get; set; }
    [JsonPropertyName("form_of")] public List<JsonElement>? FormOf { get; set; }
    [JsonPropertyName("alt_of")] public List<JsonElement>? AltOf { get; set; }
    [JsonPropertyName("examples")] public List<KaikkiExample>? Examples { get; set; }
}

public sealed class KaikkiExample
{
    [JsonPropertyName("text")] public string? Text { get; set; }
    /// <summary>"example" (short usage example) or "quotation" (citation from a book).</summary>
    [JsonPropertyName("type")] public string? Type { get; set; }
    [JsonPropertyName("translation")] public string? Translation { get; set; }
    /// <summary>Older name of <see cref="Translation"/>.</summary>
    [JsonPropertyName("english")] public string? English { get; set; }
}

/// <summary>Reads 2, "2" or "2.1" as 2.</summary>
public sealed class FlexibleIntConverter : JsonConverter<int?>
{
    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number:
                return reader.TryGetInt32(out var number) ? number : (int)reader.GetDouble();
            case JsonTokenType.String:
                var text = reader.GetString() ?? "";
                var digits = new string(text.TakeWhile(char.IsAsciiDigit).ToArray());
                return int.TryParse(digits, out var parsed) ? parsed : null;
            default:
                reader.Skip();
                return null;
        }
    }

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options) =>
        throw new NotSupportedException();
}

[JsonSerializable(typeof(KaikkiEntry))]
internal sealed partial class KaikkiJsonContext : JsonSerializerContext;
