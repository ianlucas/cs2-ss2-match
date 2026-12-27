/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class MapResultEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "map_result";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("team1")]
    public object Team1 { get; init; } = null!;

    [JsonPropertyName("team2")]
    public object Team2 { get; init; } = null!;

    [JsonPropertyName("winner")]
    public object? Winner { get; init; }

    [JsonPropertyName("result")]
    public MapResult Result { get; init; }

    public static MapResultEvent Create(Map map) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.FindMapIndex(map),
            Team1 = MatchEventHelpers.ToStatsTeam(Rules.Team1),
            Team2 = MatchEventHelpers.ToStatsTeam(Rules.Team2),
            Winner = MatchEventHelpers.ToWinner(map.Winner),
            Result = map.Result,
        };
}
