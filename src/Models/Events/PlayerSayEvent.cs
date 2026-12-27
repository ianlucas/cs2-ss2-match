/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;
using SwiftlyS2.Shared.Players;

namespace Match.Events;

public sealed class PlayerSayEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "player_say";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("round_number")]
    public int RoundNumber { get; init; }

    [JsonPropertyName("round_time")]
    public long RoundTime { get; init; }

    [JsonPropertyName("player")]
    public object Player { get; init; } = null!;

    [JsonPropertyName("command")]
    public string Command { get; init; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    public static PlayerSayEvent Create(IPlayer player, string command, string message) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = Rules.GetRoundNumber(),
            RoundTime = Rules.GetRoundTime(),
            Player = MatchEventHelpers.ToPlayer(player),
            Command = command,
            Message = message,
        };
}
