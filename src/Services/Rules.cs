/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text;
using IanLucas;
using Match.Events;
using SwiftlyS2.Shared.Players;

namespace Match;

public static partial class Rules
{
    private const ulong BotSteamIDBase = 1_000_000_000_000_000;
    private const ulong BotSteamIDMask = 0x000F_FFFF_FFFF_FFFF;
    public const string ClosedKickReason = "There is no match on this server.";
    public static readonly PlayerTeam Team1 = new(Team.T);
    public static readonly PlayerTeam Team2 = new(Team.CT);
    public static readonly List<PlayerTeam> Teams = [Team1, Team2];
    public static readonly List<Map> Maps = [];
    public static string? Id { get; private set; } = null;
    public static bool IsClinchSeries { get; private set; } = true;
    public static BaseState State { get; private set; } = new IdleState();

    // Whether the match comes from `match_load`. Otherwise it's a scrim.
    public static bool IsMatchLoaded { get; private set; } = false;
    public static bool IsSeriesStarted { get; private set; } = false;
    public static bool DidRestartFirstMap { get; private set; } = false;
    public static PlayerTeam? KnifeRoundWinner { get; set; }
    public static MapEndResult? MapEndResult { get; private set; } = null;
    public static MatchEventStore? EventStore { get; private set; }
    public static int Sequence { get; private set; } = 0;

    static Rules()
    {
        Team1.Opposition = Team2;
        Team2.Opposition = Team1;
    }

    public static bool IsReserved =>
        ConVars.Mode.Value.Trim().Equals("reserved", StringComparison.OrdinalIgnoreCase);

    // Without overtime, a map can end in a draw.
    public static bool IsOvertimeEnabled => ConVars.OtMaxRounds.Value > 0;

    // Who chooses the sides of the current map: the winner of the knife round or, if there wasn't one,
    // the team that picked the map.
    public static PlayerTeam? SidePicker =>
        KnifeRoundWinner
        ?? GetCurrentMap()?.Sides switch
        {
            "team1_choice" => Team1,
            "team2_choice" => Team2,
            _ => null,
        };

    // Teams are only open while a scrim is waiting for players.
    public static bool AreTeamsLocked => IsSeriesStarted || State is IdleState;

    // Whether players can't be in the server. It closes as soon as the series is decided, although
    // those who played it only leave once the map ends.
    public static bool IsClosed =>
        IsReserved
        && ConVars.IsReservedKickIdle.Value
        && (State is IdleState || MapEndResult?.IsSeriesOver == true);

    public static Team GetLockedTeam(PlayerState? player) =>
        player?.Team.CurrentTeam ?? Team.Spectator;

    // The game assigns players who are still joining, and only them, so everyone else has to be moved.
    public static void EnforceLockedTeams() =>
        Runtime.Core.Scheduler.NextWorldUpdate(() =>
        {
            if (!AreTeamsLocked)
                return;
            foreach (var player in Runtime.Core.PlayerManager.GetHumans())
            {
                var team = GetLockedTeam(player.GetState());
                if (player.Controller.Team != Team.None && player.Controller.Team != team)
                    player.ChangeTeam(team);
            }
        });

    public static string GetChatPrefix(bool stripColors = false)
    {
        return stripColors
            ? ConVars.ChatPrefix.Value.StripColors()
            : ConVars.ChatPrefix.Value.ApplyColors();
    }

    public static IEnumerable<PlayerState> GetAllPlayers()
    {
        return Teams.SelectMany(t => t.Players);
    }

    public static PlayerState? GetPlayerStateFromSteamID(ulong steamId)
    {
        return GetAllPlayers().FirstOrDefault(p => !p.IsBot && p.SteamID == steamId);
    }

    public static PlayerState? GetBotStateFromName(string name)
    {
        return GetAllPlayers().FirstOrDefault(p => p.IsBot && p.Name == name);
    }

    public static PlayerState? GetPlayerState(IPlayer player)
    {
        // With strict Steam auth, SwiftlyS2 has no SteamID for those whose auth is pending or failed.
        // It also fails when Steam cancels the ticket of someone already playing, e.g. if their game
        // crashes, so they're found by their session.
        if (!player.IsFakeClient)
            return player.SteamID != 0
                ? GetPlayerStateFromSteamID(player.SteamID)
                : GetAllPlayers().FirstOrDefault(p => !p.IsBot && p.SessionId == player.SessionId);
        // Bot controllers only exist after ClientPutInServer, which runs after player_connect.
        return player.Controller is { IsValid: true } controller
            ? GetBotStateFromName(controller.PlayerName)
            : null;
    }

    // SwiftlyS2 throws when the handle of someone who left is used. Not found by SteamID, as they may
    // have reconnected already, and their new handle has to stay.
    public static void ReleaseHandle(IPlayer player) =>
        GetAllPlayers().FirstOrDefault(p => p.Handle?.SessionId == player.SessionId)?.Handle = null;

    public static ulong GetEventSteamID(IPlayer player) =>
        player.IsFakeClient ? GetBotSteamID(player.GetName())
        : player.SteamID != 0 ? player.SteamID
        : player.GetState()?.SteamID ?? 0;

    public static ulong GetBotSteamID(string name)
    {
        ulong hash = 14695981039346656037;
        foreach (var value in Encoding.UTF8.GetBytes(name))
        {
            hash ^= value;
            hash = unchecked(hash * 1099511628211);
        }
        return BotSteamIDBase + (hash & BotSteamIDMask);
    }

    public static void SynchronizeBots()
    {
        if (State is not LiveState)
            return;

        var bots = Runtime
            .Core.PlayerManager.GetAllValidPlayers()
            .Where(player => player.IsFakeClient)
            .Where(player => player.Controller.Team is Team.T or Team.CT)
            .ToList();
        var connectedBots = bots.ToHashSet();
        foreach (var player in GetAllPlayers().Where(player => player.IsBot))
            if (player.Handle != null && !connectedBots.Contains(player.Handle))
                player.Handle = null;

        // The bots that join while the map changes belong to the next one.
        if (MapEndResult != null)
            return;

        bool changed = false;
        foreach (var bot in bots)
        {
            var team = GetTeamByCurrentSide(bot.Controller.Team);
            if (team == null)
                continue;
            var player = GetBotStateFromName(bot.Controller.PlayerName);
            if (player == null)
            {
                player = new(0, bot.Controller.PlayerName, team, bot, isBot: true);
                team.AddPlayer(player);
                changed = true;
            }
            else
            {
                player.Handle = bot;
                if (player.Team != team)
                {
                    player.LeaveTeam();
                    player.Team = team;
                    team.AddPlayer(player);
                    changed = true;
                }
            }
        }
        if (changed)
            RebuildDamageReports(keepDamage: true);
    }

    private static void RebuildDamageReports(bool keepDamage = false)
    {
        foreach (var team in Teams)
        foreach (var player in team.Players)
        {
            var reports = player.DamageReport;
            player.DamageReport = [];
            foreach (var opponent in team.Opposition.Players)
                player.DamageReport[opponent.Key] =
                    keepDamage && reports.TryGetValue(opponent.Key, out var report)
                        ? report
                        : new(opponent);
        }
    }

    public static int GetNeededPlayerCount()
    {
        return IsMatchLoaded ? GetAllPlayers().Count() : ConVars.PlayersNeeded.Value;
    }

    // The side a team started the map on. Before the match goes live, that's the side it is on.
    public static PlayerTeam? GetTeamByStartingSide(Team side)
    {
        return Teams.FirstOrDefault(t => t.StartingTeam == side);
    }

    public static PlayerTeam? GetTeamByCurrentSide(Team side)
    {
        return Teams.FirstOrDefault(t => t.CurrentTeam == side);
    }

    public static int GetReadyPlayerCount()
    {
        return GetAllPlayers().Count(p => p.IsReady);
    }

    public static Map? GetCurrentMap()
    {
        return Maps.FirstOrDefault(m => m.Result == MapResult.None);
    }

    public static Map? GetNextMap()
    {
        var maps = Maps.Where(m => m.Result == MapResult.None).ToList();
        if (maps.Count > 1)
            return maps[1];
        return null;
    }

    public static int GetCurrentMapIndex()
    {
        // The map that just ended has a result already, but it's the current one until the next starts.
        if (MapEndResult != null)
            return MapEndResult.MapResultEvent.MapNumber;
        var map = GetCurrentMap();
        if (map == null)
            return 0;
        return Maps.IndexOf(map);
    }

    public static int FindMapIndex(Map? map)
    {
        return map != null ? Maps.IndexOf(map) : 0;
    }

    public static long GetRoundTime()
    {
        return State is LiveState state ? TimeHelper.Now() - state.RoundStartedAt : 0;
    }

    public static int GetRoundNumber() =>
        State is LiveState state
            ? state.Round > -1
                ? state.Round
                : 0
            : 0;

    public static string GetMatchFolder()
    {
        return Id != null ? $"/{(IsMatchLoaded ? "Matches" : "Scrims")}/{Id}" : "";
    }

    public static string GetMatchPath(string filename = "") =>
        Runtime.Core.GetConfigPath($"{GetMatchFolder()}{(filename != "" ? $"/{filename}" : "")}");

    public static DirectoryInfo CreateMatchFolder()
    {
        return Directory.CreateDirectory(GetMatchPath());
    }

    public static string? GetBackupPrefix()
    {
        return Id != null ? GetMatchPath(Runtime.Core.Engine.GlobalVars.MapName) : null;
    }

    // The game refuses round backup paths that are absolute or contain `..` or `:`, and resolves
    // the others against `game/csgo`.
    public static bool IsGameBackupPathAllowed(string path) =>
        !Path.IsPathRooted(path)
        && !path.StartsWith('\\')
        && !path.Contains("..")
        && !path.Contains(':');

    public static string? GetGameBackupPrefix() =>
        GetBackupPrefix() is string prefix
            ? Path.GetRelativePath(Runtime.Core.GameFilesDirectory, prefix)
            : null;

    public static string? GetDemoFilename()
    {
        return Id != null ? GetMatchPath($"{Runtime.Core.Engine.GlobalVars.MapName}.dem") : null;
    }

    public static void SwapStartingSides()
    {
        foreach (var team in Teams)
            team.StartingTeam = team.StartingTeam.Toggle();
        SetTeamNames();
    }

    // The game takes the names by starting side, so they're set again when teams swap.
    private static void SetTeamNames()
    {
        foreach (var team in Teams)
            Runtime.Core.Engine.SetTeamName(team.StartingTeam, team.ServerName);
    }

    // The warmup of a map can be loaded more than once, so it switches from the sides of the previous
    // map, instead of the current ones.
    public static void SetStartingSidesForMap()
    {
        var previousMap = Maps.LastOrDefault(m => m.Result != MapResult.None);
        var team1Side = GetCurrentMap()?.Sides switch
        {
            "team1_t" => Team.T,
            "team1_ct" => Team.CT,
            "switch" when previousMap != null => previousMap.Team1Side.Toggle(),
            _ => Team1.StartingTeam,
        };
        if (team1Side != Team1.StartingTeam)
            SwapStartingSides();
    }

    public static void ResetTeamsForMap()
    {
        KnifeRoundWinner = null;
        foreach (var team in Teams)
        {
            team.Stats = new();
            team.ForfeitsAt = null;
            // The game replaces the bots on every map, they're added back once the match goes live.
            foreach (var bot in team.Players.Where(p => p.IsBot).ToList())
                bot.LeaveTeam();
            foreach (var player in team.Players)
            {
                player.IsReady = false;
                player.Stats = new(player.EventSteamID);
            }
        }
        RebuildDamageReports();
    }

    public static void ResetStats()
    {
        foreach (var player in GetAllPlayers())
            player.Stats = new(player.EventSteamID);

        foreach (var team in Teams)
            team.Stats = new();
    }

    public static void ClearUnpauseRequests()
    {
        foreach (var team in Teams)
            team.HasRequestedUnpause = false;
    }

    public static void ClearSurrenders()
    {
        foreach (var team in Teams)
        {
            team.IsSurrendered = false;
            team.ForfeitSide = null;
            team.SurrenderVotes.Clear();
        }
    }

    public static void SendEvent(MatchEvent data)
    {
        data.Sequence = Sequence++;
        if (CSM.Current is ICSM csm)
        {
            Runtime.Log($"CSM='{csm.Server}' event='{data.EventName}'");
            csm.Emit($"match:{data.EventName}", data);
        }
        else
            SendEventToRemoteLog(data);
        EventStore?.Enqueue(data);
    }

    private static void SendEventToRemoteLog(MatchEvent data)
    {
        var url = ConVars.RemoteLogUrl.Value;
        Runtime.Log($"RemoteLogUrl='{url}' event='{data.EventName}'");
        if (url != "")
        {
            var headers = new Dictionary<string, string>();
            if (ConVars.ServerId.Value != "")
                headers.Add("Match-ServerId", ConVars.ServerId.Value);
            if (ConVars.RemoteLogHeaderKey.Value != "" && ConVars.RemoteLogHeaderValue.Value != "")
                headers.Add(ConVars.RemoteLogHeaderKey.Value, ConVars.RemoteLogHeaderValue.Value);
            HttpHelper.SendJson(url, data, headers);
        }
    }
}
