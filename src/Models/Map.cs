/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

namespace Match;

using System.Text.Json.Serialization;
using SwiftlyS2.Shared.Players;

public class Map(string mapName)
{
    [JsonPropertyName("mapName")]
    public string MapName { get; set; } = mapName;

    // How players know it, e.g. "Dust2" for "de_dust2".
    [JsonIgnore]
    public string DisplayName
    {
        get
        {
            var name = MapName.StartsWith("de_") ? MapName[3..] : MapName;
            return $"{char.ToUpperInvariant(name[0])}{name[1..]}";
        }
    }

    // How its sides are decided, from `map_sides` of the match file. Null if it doesn't tell.
    [JsonIgnore]
    public string? Sides { get; set; }

    // The side team1 started on. Only known once the map is over.
    [JsonIgnore]
    public Team Team1Side { get; set; }

    // Null if the map was a draw, was cancelled, or wasn't played.
    [JsonIgnore]
    public PlayerTeam? Winner { get; set; }

    [JsonPropertyName("winner")]
    public int? WinnerIndex => Winner?.Index;

    [JsonPropertyName("scores")]
    public List<int> Scores { get; set; } = [];

    [JsonPropertyName("result")]
    public MapResult Result { get; set; } = MapResult.None;

    [JsonPropertyName("stats")]
    public List<List<PlayerStats>> Stats { get; set; } = [];

    [JsonPropertyName("demoFilename")]
    public string? DemoFilename { get; set; }

    [JsonPropertyName("knifeRoundWinner")]
    public int? KnifeRoundWinner { get; set; }
}
