/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json.Serialization;

namespace Match.Events;

public sealed class LoadMatchConfigFailedEvent : MatchEvent
{
    [JsonPropertyName("event")]
    public override string EventName => "match_config_load_fail";

    [JsonPropertyName("reason")]
    public string Reason { get; init; } = string.Empty;

    public static LoadMatchConfigFailedEvent Create(string reason) => new() { Reason = reason };
}
