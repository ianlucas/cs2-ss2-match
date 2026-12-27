/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class DemoFinishedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "demo_finished";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("filename")]
    public string Filename { get; init; } = string.Empty;

    public static DemoFinishedEvent Create(string filename) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            Filename = filename,
        };
}
