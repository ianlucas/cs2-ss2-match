/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class PlayerBecameMVPEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "round_mvp";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("round_number")]
    public int RoundNumber { get; init; }

    [JsonPropertyName("player")]
    public object Player { get; init; } = null!;

    [JsonPropertyName("reason")]
    public int Reason { get; init; }

    public static PlayerBecameMVPEvent Create(PlayerState player, int reason) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = Rules.GetRoundNumber(),
            Player = MatchEventHelpers.ToPlayer(player),
            Reason = reason,
        };
}
