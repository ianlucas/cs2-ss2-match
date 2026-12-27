/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class DecoyStartedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "decoygrenade_started";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("round_number")]
    public int RoundNumber { get; init; }

    [JsonPropertyName("round_time")]
    public long RoundTime { get; init; }

    [JsonPropertyName("player")]
    public object Player { get; init; } = null!;

    [JsonPropertyName("weapon")]
    public object Weapon { get; init; } = null!;

    public static DecoyStartedEvent Create(PlayerState player, string weapon) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = Rules.GetRoundNumber(),
            RoundTime = Rules.GetRoundTime(),
            Player = MatchEventHelpers.ToPlayer(player),
            Weapon = MatchEventHelpers.ToWeapon(weapon),
        };
}
