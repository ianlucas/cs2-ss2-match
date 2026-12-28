/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Natives;
using SwiftlyS2.Shared.Players;

namespace Match;

// A state from which the current map can end.
public abstract class ActiveMatchState : BaseState
{
    public override void Load()
    {
        HookGameEvent<EventCsWinPanelMatch>(OnCsWinPanelMatch);
        HookGameEvent<EventRoundPrestart>(OnRoundPrestart);
    }

    protected void EnterWarmup(int warmupTime = -1)
    {
        var gameRules = Runtime.Core.EntitySystem.GetGameRules();
        if (gameRules != null)
        {
            // What is left from the previous map would tell that teams are on switched sides.
            gameRules.RoundsPlayedThisPhase = 0;
            gameRules.OvertimePlaying = 0;
        }
        HookGameEvent<EventItemPickup>(OnItemPickup);
        Config.ExecWarmup(warmupTime, isLockTeams: Rules.AreTeamsLocked);
    }

    // The game shows the win panel, and then restarts the match or changes the map.
    protected static void ForfeitMap(PlayerTeam loser)
    {
        Runtime.Log($"Map forfeited: loser={loser.Index}");
        Timers.ClearAll();
        loser.IsSurrendered = true;
        foreach (var team in Rules.Teams)
            team.ForfeitSide = team.CurrentTeam;
        Runtime
            .Core.EntitySystem.GetGameRules()
            ?.TerminateRound(
                loser.CurrentTeam == Team.T
                    ? RoundEndReason.TerroristsSurrender
                    : RoundEndReason.CTsSurrender,
                0
            );
    }

    protected static void CancelMap()
    {
        Runtime.Log("Map cancelled.");
        Timers.ClearAll();
        Rules.RecordMapResult(MapResult.Cancelled);
        Rules.FinishMap();
    }

    public HookResult OnCsWinPanelMatch(EventCsWinPanelMatch _)
    {
        Timers.ClearAll();
        var loser = Rules.Teams.FirstOrDefault(t => t.IsSurrendered);
        if (loser != null)
            Rules.RecordMapResult(MapResult.Forfeited, winner: loser.Opposition);
        else
            Rules.RecordMapResult(
                MapResult.Completed,
                winner: Rules.Teams.FirstOrDefault(t => t.Score > t.Opposition.Score)
            );
        AnnounceNextMap();
        return HookResult.Continue;
    }

    private static void AnnounceNextMap()
    {
        // The map that just ended has a result already, so the current one is the next to be played.
        if (Rules.MapEndResult?.IsSeriesOver == false && Rules.GetCurrentMap() is Map map)
            Runtime.Core.PlayerManager.SendChat(
                Runtime.Core.Localizer["match.next_map", Rules.GetChatPrefix(), map.DisplayName]
            );
    }

    public HookResult OnRoundPrestart(EventRoundPrestart _)
    {
        var gameRules = Runtime.Core.EntitySystem.GetGameRules();
        if (gameRules?.GamePhaseEnum == GamePhase.GAMEPHASE_MATCH_ENDED)
        {
            Rules.FinishMap();
            gameRules.GamePhaseEnum = GamePhase.GAMEPHASE_WARMUP_ROUND;
        }
        // If everyone left, the game starts the match over once someone is back, and in a warmup if this
        // has a time.
        else if (gameRules?.WarmupPeriod == false)
        {
            gameRules.WarmupPeriodStart.Value = -1;
            if (Rules.MapEndResult == null && Rules.State is LiveState { Round: > -1 })
                gameRules.CompleteReset = false;
        }
        return HookResult.Continue;
    }

    public static HookResult OnItemPickup(EventItemPickup @event)
    {
        var controller = @event.UserIdController;
        var inGameMoneyServices = controller.InGameMoneyServices;
        if (inGameMoneyServices != null)
        {
            inGameMoneyServices.Account = 16000;
            controller.InGameMoneyServicesUpdated();
        }
        return HookResult.Continue;
    }
}
