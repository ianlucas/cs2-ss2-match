/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class PauseBeganEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "pause_began";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("team")]
    public string Team { get; init; } = string.Empty;

    [JsonPropertyName("pause_type")]
    public string PauseType { get; init; } = string.Empty;

    public static PauseBeganEvent Create(PlayerTeam? team, string pauseType) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            Team = MatchEventHelpers.ToTeamString(team),
            PauseType = pauseType,
        };
}
