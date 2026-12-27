/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class KnifeRoundStartedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "knife_start";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    public static KnifeRoundStartedEvent Create() =>
        new() { MatchId = Rules.Id, MapNumber = Rules.GetCurrentMapIndex() };
}
