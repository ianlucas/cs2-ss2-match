/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Match.Events;
using SwiftlyS2.Shared.Commands;
using SwiftlyS2.Shared.Events;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.SchemaDefinitions;

namespace Match;

public partial class LiveState
{
    private class StatsBackup
    {
        [JsonPropertyName("starting_sides")]
        public Dictionary<int, Team> StartingSides { get; set; } = [];

        [JsonPropertyName("teams")]
        public Dictionary<int, TeamStats> Teams { get; set; } = [];

        [JsonPropertyName("players")]
        public Dictionary<string, PlayerStats> Players { get; set; } = [];
    }

    private static string? GetStatsBackupFilename(int round) =>
        Rules.GetBackupPrefix() is string prefix ? $"{prefix}_round{round:00}.stats.json" : null;

    private void BackupStats(int round)
    {
        _statsBackup[round] = [.. Rules.GetAllPlayers().Select(p => (p, p.Stats.Clone()))];
        _teamStatsBackup[round] = [.. Rules.Teams.Select(t => (t, t.Stats.Clone()))];
        WriteStatsBackupToDisk(round);
    }

    private void WriteStatsBackupToDisk(int round)
    {
        var filename = GetStatsBackupFilename(round);
        if (filename == null)
            return;
        try
        {
            var backup = new StatsBackup();
            foreach (var (team, teamStats) in _teamStatsBackup[round])
            {
                backup.StartingSides[team.Index] = team.StartingTeam;
                backup.Teams[team.Index] = teamStats;
            }
            foreach (var (playerState, playerStats) in _statsBackup[round])
                backup.Players[playerState.Key] = playerStats;
            File.WriteAllText(filename, JsonSerializer.Serialize(backup));
        }
        catch (Exception e)
        {
            Runtime.Log($"Failed to write stats backup {filename}: {e.Message}", force: true);
        }
    }

    private static StatsBackup? ReadStatsBackupFromDisk(int round)
    {
        var filename = GetStatsBackupFilename(round);
        if (filename == null || !File.Exists(filename))
            return null;
        try
        {
            return JsonSerializer.Deserialize<StatsBackup>(File.ReadAllText(filename));
        }
        catch (Exception e)
        {
            Runtime.Log($"Failed to read stats backup {filename}: {e.Message}", force: true);
            return null;
        }
    }

    private static bool TryRestoreStatsFromDisk(int round)
    {
        if (ReadStatsBackupFromDisk(round) is not StatsBackup backup)
            return false;
        Rules.ResetStats();
        foreach (var team in Rules.Teams)
            if (backup.Teams.TryGetValue(team.Index, out var teamStats))
                team.Stats = teamStats;
        foreach (var playerState in Rules.GetAllPlayers())
            if (backup.Players.TryGetValue(playerState.Key, out var playerStats))
                playerState.Stats = playerStats;
        return true;
    }

    // If the server crashed, the match may have gone live again with the teams on other sides than
    // when the round was saved, and the game gives the saved score to the sides.
    private static void RestoreStartingSides(int round)
    {
        var team = Rules.Teams.First();
        if (
            ReadStatsBackupFromDisk(round)?.StartingSides.TryGetValue(team.Index, out var side)
                != true
            || side == team.StartingTeam
        )
            return;
        Rules.SwapStartingSides();
        Runtime.Core.EntitySystem.GetGameRules()?.HandleSwapTeams();
    }

    private void RestoreStats(int round)
    {
        if (_statsBackup.TryGetValue(round, out var playerSnapshots))
        {
            // Bots that joined after the round aren't in its snapshot.
            Rules.ResetStats();
            foreach (var (playerState, playerStats) in playerSnapshots)
                playerState.Stats = playerStats.Clone();
            if (_teamStatsBackup.TryGetValue(round, out var teamSnapshots))
                foreach (var (team, teamStats) in teamSnapshots)
                    team.Stats = teamStats.Clone();
        }
        else if (!TryRestoreStatsFromDisk(round))
            Runtime.Log(
                sendToChat: true,
                force: true,
                message: Runtime.Core.Localizer[
                    "match.admin_restore_stats_warning",
                    Rules.GetChatPrefix(true),
                    round
                ]
            );
    }

    // The result of the map can't be taken back.
    private static bool CanRestore() =>
        Rules.MapEndResult == null && !Rules.Teams.Any(t => t.IsSurrendered);

    private static void PrepareGameForRestore()
    {
        var gameRules = Runtime.Core.EntitySystem.GetGameRules();
        if (gameRules == null)
            return;
        // The game only restarts the round after a restore if the round isn't over, otherwise the
        // match gets stuck.
        gameRules.RoundWinStatus = 0;
        // At halftime, everyone is waiting to switch sides, and would still do it in the restored round.
        // Whoever left gets the same controller back.
        gameRules.SwitchingTeamsAtRoundReset = false;
        foreach (
            var controller in Runtime.Core.EntitySystem.GetAllEntitiesByDesignerName<CCSPlayerController>(
                "cs_player_controller"
            )
        )
            controller.SwitchTeamsOnNextRoundReset = false;
    }

    private void PrepareForRestore(int roundAsInt)
    {
        RestoreStartingSides(roundAsInt);
        _thrownUtilities.Clear();
        _roundKills.Clear();
        _playerDied.Clear();
        _playerKilledOrAssistedOrTradedKill.Clear();
        _playerPlayedRound.Clear();
        _roundClutchingCount.Clear();
        _isTeamClutching.Clear();
        _playerKilledBy.Clear();
        _lastDamageWeapon.Clear();
        _lastHitToken.Clear();
        _lastDamage.Clear();
        _hadOpeningDuel = false;
        _restoreRound = roundAsInt;
        _isRestoring = true;
    }

    public void OnCommandExecuteHook(IOnCommandExecuteHookEvent @event)
    {
        if (
            @event.HookMode != HookMode.Pre
            || @event.Command.Arg(0) != "mp_backup_restore_load_file"
        )
            return;
        if (!CanRestore())
        {
            @event.Result = HookResult.Stop;
            return;
        }
        var filename = @event.Command.Arg(1) ?? "";
        // The game refuses this path, so nothing gets restored.
        if (!Rules.IsGameBackupPathAllowed(filename))
            return;
        var path = Path.Combine(Runtime.Core.GameFilesDirectory, filename);
        if (File.Exists(path))
            PrepareGameForRestore();
        if (_isRestoring)
            return;
        var match = Regex.Match(filename, @"_round(\d+)\.txt$", RegexOptions.IgnoreCase);
        if (match.Success && File.Exists(path))
        {
            Runtime.Log(
                $"Out-of-band backup restore detected ({filename}), restoring stats.",
                force: true
            );
            var round = int.Parse(match.Groups[1].Value);
            PrepareForRestore(round);
            Rules.SendEvent(BackupRestoredEvent.Create(path, roundNumber: round));
        }
        else
            Runtime.Log(
                $"Out-of-band backup restore detected ({filename}), but the round could not be determined. Stats may be desynced.",
                force: true
            );
    }

    public void OnRestoreCommand(ICommandContext context)
    {
        if (!context.IsSentByAdmin())
            return;
        var player = context.Sender;
        if (context.Args.Length != 1)
        {
            player?.SendChat(
                Runtime.Core.Localizer["match.admin_restore_syntax", Rules.GetChatPrefix(true)]
            );
            return;
        }
        if (!CanRestore())
        {
            player?.SendChat(
                Runtime.Core.Localizer["match.admin_restore_ended", Rules.GetChatPrefix(true)]
            );
            return;
        }
        var round = context.Args[0].ToLower().Trim().PadLeft(2, '0');
        var filename = $"{Rules.GetBackupPrefix()}_round{round}.txt";
        if (File.Exists(filename) && int.TryParse(round, out var roundAsInt))
        {
            Runtime.Log(
                sendToChat: true,
                message: Runtime.Core.Localizer[
                    "match.admin_restore",
                    Rules.GetChatPrefix(true),
                    context.GetSenderName()
                ]
            );
            // Besides a missing file, `mp_backup_restore_load_file` only fails without the
            // `-allow_round_backup_files` launch option, which saving the file also needed.
            PrepareForRestore(roundAsInt);
            Rules.SendEvent(BackupRestoredEvent.Create(filename, roundNumber: roundAsInt));
            Runtime.Core.Engine.ExecuteCommand(
                $"mp_backup_restore_load_file \"{Rules.GetGameBackupPrefix()}_round{round}.txt\""
            );
        }
        else
            player?.SendChat(
                Runtime.Core.Localizer[
                    "match.admin_restore_error",
                    Rules.GetChatPrefix(true),
                    round
                ]
            );
    }
}
