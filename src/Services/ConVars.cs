/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Runtime.CompilerServices;
using SwiftlyS2.Shared.Convars;

namespace Match;

public static class ConVars
{
    public static readonly IConVar<string> Mode = Runtime.Core.ConVar.CreateOrFind(
        "match_mode",
        "How matches start: \"scrim\" when players ready up, \"reserved\" only through match_load.",
        "scrim"
    );

    public static readonly IConVar<bool> IsReservedKickIdle = Runtime.Core.ConVar.CreateOrFind(
        "match_reserved_kick_idle",
        "Keep players out of a reserved server while no match is loaded.",
        true
    );

    public static readonly IConVar<string> ChatPrefix = Runtime.Core.ConVar.CreateOrFind(
        "match_chat_prefix",
        "Prefix displayed before chat messages.",
        "[{red}Match{default}]"
    );

    public static readonly IConVar<string> ServerGraphicUrl = Runtime.Core.ConVar.CreateOrFind(
        "match_server_graphic_url",
        "URL of the image displayed when a player dies.",
        ""
    );

    public static readonly IConVar<int> ServerGraphicDuration = Runtime.Core.ConVar.CreateOrFind(
        "match_server_graphic_duration",
        "Duration in seconds to display the server graphic.",
        5
    );

    public static readonly IConVar<string> ServerId = Runtime.Core.ConVar.CreateOrFind(
        "match_server_id",
        "Unique identifier for this server.",
        ""
    );

    public static readonly IConVar<bool> IsVerbose = Runtime.Core.ConVar.CreateOrFind(
        "match_verbose",
        "Enable verbose debug logging.",
        true
    );

    public static readonly IConVar<bool> IsTvRecord = Runtime.Core.ConVar.CreateOrFind(
        "match_tv_record",
        "Enable automatic demo recording.",
        true
    );

    public static readonly IConVar<int> TvDelay = Runtime.Core.ConVar.CreateOrFind(
        "match_tv_delay",
        "SourceTV broadcast delay in seconds.",
        105
    );

    public static readonly IConVar<bool> IsRestartFirstMap = Runtime.Core.ConVar.CreateOrFind(
        "match_restart_first_map",
        "Whether to restart the first map on load.",
        false
    );

    public static readonly IConVar<int> MaxRounds = Runtime.Core.ConVar.CreateOrFind(
        "match_max_rounds",
        "Maximum number of rounds per match.",
        24
    );

    public static readonly IConVar<int> OtMaxRounds = Runtime.Core.ConVar.CreateOrFind(
        "match_ot_max_rounds",
        "Number of overtime rounds to determine the winner, or 0 to disable overtime and allow draws.",
        6
    );

    public static readonly IConVar<int> PlayersNeeded = Runtime.Core.ConVar.CreateOrFind(
        "match_players_needed",
        "Total number of players required to start a match.",
        10
    );

    public static readonly IConVar<int> PlayersNeededPerTeam = Runtime.Core.ConVar.CreateOrFind(
        "match_players_needed_per_team",
        "Number of players required per team to start a match.",
        5
    );

    public static readonly IConVar<bool> IsBots = Runtime.Core.ConVar.CreateOrFind(
        "match_bots",
        "Allow bots to join and fill empty player slots.",
        false
    );

    public static readonly IConVar<int> ReadyTimeout = Runtime.Core.ConVar.CreateOrFind(
        "match_ready_timeout",
        "Time in seconds for the players of a loaded match to ready up.",
        300
    );

    public static readonly IConVar<bool> IsKnifeRoundEnabled = Runtime.Core.ConVar.CreateOrFind(
        "match_knife_round_enabled",
        "Enable knife rounds for side selection.",
        true
    );

    public static readonly IConVar<int> KnifeVoteTimeout = Runtime.Core.ConVar.CreateOrFind(
        "match_knife_vote_timeout",
        "Time in seconds to decide which side to start on after knife round.",
        60
    );

    public static readonly IConVar<bool> IsFriendlyPause = Runtime.Core.ConVar.CreateOrFind(
        "match_friendly_pause",
        "Allow teams to pause the match at any time.",
        false
    );

    public static readonly IConVar<bool> IsForfeitEnabled = Runtime.Core.ConVar.CreateOrFind(
        "match_forfeit_enabled",
        "Automatically forfeit teams with disconnected players.",
        true
    );

    public static readonly IConVar<int> ForfeitTimeout = Runtime.Core.ConVar.CreateOrFind(
        "match_forfeit_timeout",
        "Time in seconds before forfeiting a team with disconnected players.",
        120
    );

    public static readonly IConVar<int> SurrenderTimeout = Runtime.Core.ConVar.CreateOrFind(
        "match_surrender_timeout",
        "Time in seconds allowed for surrender voting.",
        30
    );

    public static readonly IConVar<bool> IsEventStore = Runtime.Core.ConVar.CreateOrFind(
        "match_event_store",
        "Store all emitted events to disk during a match.",
        false
    );

    public static readonly IConVar<bool> IsResultStore = Runtime.Core.ConVar.CreateOrFind(
        "match_result_store",
        "Store map results to disk after each map.",
        true
    );

    public static readonly IConVar<string> RemoteLogUrl = Runtime.Core.ConVar.CreateOrFind(
        "match_remote_log_url",
        "URL endpoint for sending match events.",
        ""
    );

    public static readonly IConVar<string> RemoteLogHeaderKey = Runtime.Core.ConVar.CreateOrFind(
        "match_remote_log_header_key",
        "Header key name for remote logging requests.",
        ""
    );

    public static readonly IConVar<string> RemoteLogHeaderValue = Runtime.Core.ConVar.CreateOrFind(
        "match_remote_log_header_value",
        "Header value for remote logging requests.",
        ""
    );

    public static void Initialize() =>
        RuntimeHelpers.RunClassConstructor(typeof(ConVars).TypeHandle);
}
