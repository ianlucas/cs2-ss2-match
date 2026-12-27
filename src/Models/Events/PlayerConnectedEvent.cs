/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;
using SwiftlyS2.Shared.Players;

namespace Match.Events;

public sealed class PlayerConnectedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "player_connect";

    [JsonPropertyName("player")]
    public object Player { get; init; } = null!;

    [JsonPropertyName("ip_address")]
    public string? IpAddress { get; init; }

    public static PlayerConnectedEvent Create(IPlayer player) =>
        new()
        {
            MatchId = Rules.Id,
            Player = MatchEventHelpers.ToPlayer(player),
            IpAddress = player.IPAddress,
        };
}
