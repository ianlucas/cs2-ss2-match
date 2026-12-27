/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Players;

namespace Match.Events;

public static class MatchEventHelpers
{
    public static string ToSideString(Team team) =>
        team switch
        {
            Team.T => "t",
            Team.CT => "ct",
            _ => "spec",
        };

    public static string ToTeamString(PlayerTeam? team) =>
        team != null ? $"team{team.Index + 1}" : "spec";

    public static object ToStatsTeam(PlayerTeam team) =>
        new
        {
            id = team.Id,
            name = team.Name,
            series_score = team.SeriesScore,
            score = team.Score,
            score_ct = team.Stats.ScoreCT,
            score_t = team.Stats.ScoreT,
            side = ToSideString(team.CurrentTeam),
            starting_side = ToSideString(team.StartingTeam),
            players = team
                .Players.Select(player => new
                {
                    steamid = player.EventSteamID.ToString(),
                    name = player.Name,
                    stats = player.Stats.Clone(),
                    is_bot = player.IsBot,
                    ping = player.Handle?.GetController()?.Ping,
                })
                .ToList(),
        };

    public static object? ToWinner(PlayerTeam? team) =>
        team != null
            ? new { side = ToSideString(team.CurrentTeam), team = ToTeamString(team) }
            : null;

    public static object ToPlayer(PlayerState player) =>
        new
        {
            steamid = player.EventSteamID.ToString(),
            name = player.Name,
            user_id = player.Handle?.UserID,
            side = ToSideString(player.Team.CurrentTeam),
            is_bot = player.IsBot,
            ping = player.Handle?.GetController()?.Ping,
        };

    public static object ToPlayer(IPlayer player) =>
        new
        {
            steamid = Rules.GetEventSteamID(player).ToString(),
            name = player.GetName(),
            user_id = player.UserID,
            // Players who are connecting aren't in a team yet, even if the match has one for them.
            side = ToSideString(
                player.GetState()?.Team.CurrentTeam ?? player.GetController()?.Team ?? Team.None
            ),
            is_bot = player.IsFakeClient,
            ping = player.GetController()?.Ping ?? 0,
        };

    public static object ToWeapon(string weapon)
    {
        var name = weapon.Replace("weapon_", "");
        return new { name, id = ItemHelper.GetItemDefIndex($"weapon_{name}") };
    }

    public static string ToSite(int? site) =>
        site switch
        {
            1 => "a",
            2 => "b",
            _ => "none",
        };
}
