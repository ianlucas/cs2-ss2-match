/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Match;

// Reads either a list of maps, or an object with the file that has the list.
public class MatchConfigMaplistJsonConverter : JsonConverter<List<string>>
{
    public override List<string>? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.StartArray:
                return JsonSerializer.Deserialize<List<string>>(ref reader, options);

            case JsonTokenType.StartObject:
                var file = JsonSerializer.Deserialize<Dictionary<string, string>>(
                    ref reader,
                    options
                );
                if (file?.GetValueOrDefault("fromfile") is string name)
                    return MatchConfig.ReadJson<List<string>>(MatchConfig.ResolvePath(name));
                break;
        }

        throw new JsonException("Expected an array or an object with \"fromfile\" for maplist.");
    }

    public override void Write(
        Utf8JsonWriter writer,
        List<string> value,
        JsonSerializerOptions options
    ) => JsonSerializer.Serialize(writer, value, options);
}
