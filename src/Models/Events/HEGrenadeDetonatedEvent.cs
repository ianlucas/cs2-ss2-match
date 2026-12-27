/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class HEGrenadeDetonatedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "hegrenade_detonated";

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

    [JsonPropertyName("damage_enemies")]
    public int DamageEnemies { get; init; }

    [JsonPropertyName("damage_friendlies")]
    public int DamageFriendlies { get; init; }

    public static HEGrenadeDetonatedEvent Create(ThrownUtility thrown) =>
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
                        killed = victim.Killed,
                        damage = victim.Damage,
                    })
                    .Cast<object>(),
            ],
            DamageEnemies = thrown.Values.Where(v => !v.FriendlyFire).Sum(v => v.Damage),
            DamageFriendlies = thrown.Values.Where(v => v.FriendlyFire).Sum(v => v.Damage),
        };
}
