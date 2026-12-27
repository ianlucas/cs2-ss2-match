/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class RoundEndEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "round_end";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("round_number")]
    public int RoundNumber { get; init; }

    [JsonPropertyName("round_time")]
    public long RoundTime { get; init; }

    [JsonPropertyName("reason")]
    public int Reason { get; init; }

    [JsonPropertyName("winner")]
    public object? Winner { get; init; }

    [JsonPropertyName("team1")]
    public object Team1 { get; init; } = null!;

    [JsonPropertyName("team2")]
    public object Team2 { get; init; } = null!;

    public static RoundEndEvent Create(PlayerTeam? winner, int reason) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = Rules.GetRoundNumber(),
            RoundTime = Rules.GetRoundTime(),
            Reason = reason,
            Winner = MatchEventHelpers.ToWinner(winner),
            Team1 = MatchEventHelpers.ToStatsTeam(Rules.Team1),
            Team2 = MatchEventHelpers.ToStatsTeam(Rules.Team2),
        };
}
