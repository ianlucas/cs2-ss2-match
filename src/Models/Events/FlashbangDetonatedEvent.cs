/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class FlashbangDetonatedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "flashbang_detonated";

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

    [JsonPropertyName("victims")]
    public List<object> Victims { get; init; } = [];

    public static FlashbangDetonatedEvent Create(ThrownUtility thrown) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = thrown.RoundNumber,
            RoundTime = thrown.RoundTime,
            Player = MatchEventHelpers.ToPlayer(thrown.Player),
            Weapon = MatchEventHelpers.ToWeapon(thrown.Weapon),
            Victims =
            [
                .. thrown
                    .Values.Select(victim => new
                    {
                        player = MatchEventHelpers.ToPlayer(victim.Player),
                        friendly_fire = victim.FriendlyFire,
                        blind_duration = victim.BlindDuration,
                    })
                    .Cast<object>(),
            ],
        };
}
