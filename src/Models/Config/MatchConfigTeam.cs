/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Match;

public class MatchConfigTeam
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("players")]
    [JsonConverter(typeof(MatchConfigPlayersJsonConverter))]
    public Dictionary<ulong, string>? Players { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("series_score")]
    public int? SeriesScore { get; set; }

    [JsonPropertyName("leaderid")]
    public string? LeaderId { get; set; }

    [JsonPropertyName("fromfile")]
    public string? FromFile { get; set; }

    public MatchConfigTeam ReadFromFile()
    {
        var team =
            FromFile != null
                ? MatchConfig.ReadJson<MatchConfigTeam>(MatchConfig.ResolvePath(FromFile))
                : this;
        return team.Players is { Count: > 0 }
            ? team
            : throw new JsonException($"Team \"{team.Name}\" has no players.");
    }
}
