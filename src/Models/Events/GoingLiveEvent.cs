/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class GoingLiveEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "going_live";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    public static GoingLiveEvent Create() =>
        new() { MatchId = Rules.Id, MapNumber = Rules.GetCurrentMapIndex() };
}
