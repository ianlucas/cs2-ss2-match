/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class BombDefusedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "bomb_defused";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("round_number")]
    public int RoundNumber { get; init; }

    [JsonPropertyName("round_time")]
    public long RoundTime { get; init; }

    [JsonPropertyName("player")]
    public object Player { get; init; } = null!;

    [JsonPropertyName("site")]
    public string Site { get; init; } = "none";

    [JsonPropertyName("bomb_time_remaining")]
    public long BombTimeRemaining { get; init; }

    public static BombDefusedEvent Create(PlayerState player, int? site, long bombTimeRemaining) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = Rules.GetRoundNumber(),
            RoundTime = Rules.GetRoundTime(),
            Player = MatchEventHelpers.ToPlayer(player),
            Site = MatchEventHelpers.ToSite(site),
            BombTimeRemaining = bombTimeRemaining,
        };
}
