/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class TeamReadyStatusChangedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "team_ready_status_changed";

    [JsonPropertyName("team")]
    public string Team { get; init; } = string.Empty;

    [JsonPropertyName("ready")]
    public bool Ready { get; init; }

    [JsonPropertyName("game_state")]
    public string GameState { get; init; } = string.Empty;

    public static TeamReadyStatusChangedEvent Create(PlayerTeam team) =>
        new()
        {
            MatchId = Rules.Id,
            Team = MatchEventHelpers.ToTeamString(team),
            Ready = team.IsReady,
            GameState = Rules.State.Name,
        };
}
