/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class SidePickedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "side_picked";

    [JsonPropertyName("team")]
    public string Team { get; init; } = string.Empty;

    [JsonPropertyName("map_name")]
    public string? MapName { get; init; }

    [JsonPropertyName("side")]
    public string Side { get; init; } = string.Empty;

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    public static SidePickedEvent Create(PlayerTeam team)
    {
        var map = Rules.GetCurrentMap();
        return new()
        {
            MatchId = Rules.Id,
            Team = MatchEventHelpers.ToTeamString(team),
            MapName = map?.MapName,
            Side = MatchEventHelpers.ToSideString(team.StartingTeam),
            MapNumber = Rules.FindMapIndex(map),
        };
    }
}
