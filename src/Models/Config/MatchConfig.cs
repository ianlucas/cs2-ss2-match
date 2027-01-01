/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json;
using System.Text.Json.Serialization;

namespace Match;

public class MatchConfig
{
    private static readonly JsonSerializerOptions _options = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private static readonly List<string> _mapSides =
    [
        "knife",
        "team1_t",
        "team1_ct",
        "switch",
        "team1_choice",
        "team2_choice",
    ];

    [JsonPropertyName("matchid")]
    public string? MatchId { get; set; }

    [JsonPropertyName("clinch_series")]
    public bool? ClinchSeries { get; set; }

    [JsonPropertyName("maplist")]
    [JsonConverter(typeof(MatchConfigMaplistJsonConverter))]
    public required List<string> Maplist { get; set; }

    [JsonPropertyName("map_sides")]
    public List<string>? MapSides { get; set; }

    [JsonPropertyName("team1")]
    public required MatchConfigTeam Team1 { get; set; }

    [JsonPropertyName("team2")]
    public MatchConfigTeam? Team2 { get; set; }

    [JsonPropertyName("cvars")]
    public Dictionary<string, JsonElement>? Cvars { get; set; }

    public static MatchConfig Read(string path)
    {
        var config = ReadJson<MatchConfig>(path);
        if (config.Maplist.Count == 0)
            throw new JsonException("The match has no maps.");
        if (config.MapSides != null && config.MapSides.Count != config.Maplist.Count)
            throw new JsonException("Expected a value in map_sides for each map of maplist.");
        foreach (var sides in config.MapSides ?? [])
            if (!_mapSides.Contains(sides))
                throw new JsonException($"Unknown value \"{sides}\" in map_sides.");
        config.Team1 = config.Team1.ReadFromFile();
        config.Team2 = config.Team2?.ReadFromFile();
        return config;
    }

    public static T ReadJson<T>(string path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(path), _options)
        ?? throw new JsonException($"{path} is empty.");

    // Files are looked up in the plugin's config folder first, and then in `game/csgo`.
    public static string ResolvePath(string name)
    {
        if (!name.EndsWith(".json"))
            name += ".json";
        var path = Runtime.Core.GetConfigPath($"/{name}");
        return File.Exists(path) ? path : Runtime.Core.GetCSGOPath(name);
    }
}
