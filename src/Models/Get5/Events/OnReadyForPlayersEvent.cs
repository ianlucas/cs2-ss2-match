/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Get5.Events;

public sealed class OnReadyForPlayersEvent : Get5Event
{
    [JsonPropertyName("event")]
    public override string EventName => "ready_for_players";

    [JsonPropertyName("map_name")]
    public string MapName { get; init; } = string.Empty;

    public static OnReadyForPlayersEvent Create() =>
        new() { MatchId = Rules.Id, MapName = Rules.GetMap()?.MapName ?? string.Empty };
}
