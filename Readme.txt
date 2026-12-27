match_mode "scrim"
    How matches start on this server.

    scrim: Players join a team and !ready up, and the match starts once there
        are enough of them. Whoever joins after that spectates. When the match
        ends, players can ready up for another one.
    reserved: Only matches loaded with match_load are played. Whoever is not in
        the match spectates.

    When changed during a match, the new mode is used once that match ends.

match_reserved_kick_idle true
    Keep players out of a reserved server while no match is loaded. Everyone is
    kicked once the series ends, admins included, and nobody can join until
    another match is loaded. When disabled, they spectate instead.

match_chat_prefix "[{red}Match{default}]"
    Prefix displayed before chat messages.

match_server_graphic_url ""
    URL of the image displayed when a player dies.

match_server_graphic_duration 5
    Duration in seconds to display the server graphic.

match_server_id ""
    Unique identifier for this server, sent in the Match-ServerId header along
    with events.

match_verbose true
    Enable verbose debug logging.

match_tv_record true
    Enable automatic demo recording.

match_tv_delay 105
    SourceTV broadcast delay in seconds.

match_restart_first_map false
    Whether to restart the first map on load.

match_max_rounds 24
    Maximum number of rounds per match.

match_ot_max_rounds 6
    Number of overtime rounds to determine the winner. Set to 0 to disable
    overtime, in which case the match can end in a draw. A match with more than
    one map needs overtime, and fails to load without it.

match_players_needed 10
    Total number of ready players required to start a scrim.

match_players_needed_per_team 5
    Maximum number of players per team in a scrim, and the number of players that
    bots complete teams to.

match_bots false
    Allow bots to join and fill empty player slots.

match_ready_timeout 300
    Time in seconds for players to ready up on each map of a loaded match. If
    only one team is not ready by then, it forfeits the match. If neither is, the
    match is cancelled.

match_knife_round_enabled true
    Enable knife rounds for side selection.

match_knife_vote_timeout 60
    Time in seconds to decide which side to start on after knife round.

match_friendly_pause false
    Allow teams to pause the match at any time.

match_forfeit_enabled true
    Automatically forfeit teams with disconnected players.

match_forfeit_timeout 120
    Time in seconds before forfeiting a team with disconnected players.

match_surrender_timeout 30
    Time in seconds allowed for surrender voting.

match_event_store false
    Store all emitted events to disk during a match.

match_result_store true
    Store map results to disk after each map.

match_remote_log_url ""
    URL endpoint for sending match events.
    Not used while the plugin of CS2 Server Manager is active: events are sent
    through it instead, named "match:<event>".

match_remote_log_header_key ""
    Header key name for remote logging requests.

match_remote_log_header_value ""
    Header value for remote logging requests.

match_load <filename>
    Load a match from a JSON file (see "Match file" below). Only available in
    reserved mode, while no match is being played.
    Requires @css/config permission.

match_status
    Display the current match status, including state, teams, and players.
    Requires @css/config permission.

sw_start
    Force start the match, marking all players as ready. In scrim mode, everyone
    in a team gets in the match.
    Requires @css/config permission.

sw_restart
    Drop the current match and wait for the next one.
    Requires @css/config permission.

sw_map <mapname>
    Change to the specified map (must start with "de_"). Not available during a
    match.
    Requires @css/config permission.

sw_restore
    Restore match state from backup (available during live match).
    Requires @css/config permission.

sw_ready
sw_r
sw_pronto
    Mark yourself as ready to start the match.

sw_unready
sw_ur
sw_naopronto
    Mark yourself as not ready.

sw_stay
sw_ficar
    Vote to stay on the current side after winning the knife round.

sw_switch
sw_trocar
    Vote to switch sides after winning the knife round.

sw_pause
sw_p
sw_pausar
    Request to pause the match.

sw_unpause
sw_up
sw_despausar
    Request to unpause the match.

sw_gg
sw_desistir
    Vote to surrender the match.

Match file
    Looked up in addons/swiftlys2/configs/Match, and then in game/csgo. Only
    maplist and team1 are required.

    {
      "matchid": "1234",
      "clinch_series": true,
      "maplist": ["de_mirage", "de_nuke", "de_inferno"],
      "team1": {
        "id": "1",
        "name": "Team A",
        "series_score": 0,
        "leaderid": "76561198000000001",
        "players": { "76561198000000001": "Player 1" }
      },
      "team2": {
        "name": "Team B",
        "players": ["76561198000000002"]
      },
      "cvars": { "match_max_rounds": 24 }
    }

    cvars are set before the match is loaded, and keep their values after it.

    players is either an object of SteamIDs and names, or a list of SteamIDs.
    maplist and teams can also be read from another file, with
    { "fromfile": "<filename>" }.
