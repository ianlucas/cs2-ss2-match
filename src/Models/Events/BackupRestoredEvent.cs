/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class BackupRestoredEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "backup_loaded";

    [JsonPropertyName("map_number")]
    public int MapNumber { get; init; }

    [JsonPropertyName("round_number")]
    public int RoundNumber { get; init; }

    [JsonPropertyName("filename")]
    public string Filename { get; init; } = string.Empty;

    public static BackupRestoredEvent Create(string filename, int roundNumber) =>
        new()
        {
            MatchId = Rules.Id,
            MapNumber = Rules.GetCurrentMapIndex(),
            RoundNumber = roundNumber,
            Filename = filename,
        };
}
