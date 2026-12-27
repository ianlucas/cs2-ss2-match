/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Match;

// Reads either an object of SteamIDs and names, or a list of SteamIDs.
public class MatchConfigPlayersJsonConverter : JsonConverter<Dictionary<ulong, string>>
{
    public override Dictionary<ulong, string>? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        reader.TokenType switch
        {
            JsonTokenType.StartObject => JsonSerializer.Deserialize<Dictionary<ulong, string>>(
                ref reader,
                options
            ),
            JsonTokenType.StartArray => JsonSerializer
                .Deserialize<List<ulong>>(ref reader, options)
                ?.Distinct()
                .ToDictionary(steamId => steamId, _ => ""),
            _ => throw new JsonException("Expected an array or an object for players."),
        };

    public override void Write(
        Utf8JsonWriter writer,
        Dictionary<ulong, string> value,
        JsonSerializerOptions options
    ) => JsonSerializer.Serialize(writer, value, options);
}
