/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class KnifeRoundWonEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "knife_won";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("team")]
    public string Team { get; init; } = string.Empty;

    [JsonPropertyName("side")]
    public string Side { get; init; } = string.Empty;

    [JsonPropertyName("swapped")]
    public bool Swapped { get; init; }

    public static KnifeRoundWonEvent Create(PlayerTeam team, KnifeRoundVote decision) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            Team = MatchEventHelpers.ToTeamString(team),
            Side = MatchEventHelpers.ToSideString(team.StartingTeam),
            Swapped = decision == KnifeRoundVote.Switch,
        };
}
