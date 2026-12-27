/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class BombExplodedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "bomb_exploded";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("round_number")]
    public int RoundNumber { get; init; }

    [JsonPropertyName("round_time")]
    public long RoundTime { get; init; }

    [JsonPropertyName("site")]
    public string Site { get; init; } = "none";

    public static BombExplodedEvent Create(int? site) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = Rules.GetRoundNumber(),
            RoundTime = Rules.GetRoundTime(),
            Site = MatchEventHelpers.ToSite(site),
        };
}
