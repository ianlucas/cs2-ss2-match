/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class ReadyForPlayersEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "ready_for_players";

    [JsonPropertyName("map_name")]
    public string MapName { get; init; } = string.Empty;

    public static ReadyForPlayersEvent Create() =>
        new() { MatchId = Rules.Id, MapName = Rules.GetCurrentMap()?.MapName ?? string.Empty };
}
