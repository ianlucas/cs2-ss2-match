/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Players;

namespace Match;

// A match that players already started. A team that everyone left forfeits it.
public abstract class StartedMatchState : ActiveMatchState
{
    private readonly HashSet<PlayerTeam> _forfeitingTeams = [];

    public override void Load()
    {
        base.Load();
        HookGameEvent<EventPlayerConnect>(OnPlayerConnect);
        HookGameEvent<EventPlayerConnectFull>(OnPlayerConnectFull);
        HookGameEvent<EventPlayerDisconnect>(OnPlayerDisconnect);
        CheckAbandonedTeams();
    }

    public HookResult OnPlayerConnect(EventPlayerConnect @event)
    {
        OnPlayerConnected(@event.UserIdPlayer);
        return HookResult.Continue;
    }

    public HookResult OnPlayerConnectFull(EventPlayerConnectFull @event)
    {
        OnPlayerConnected(@event.UserIdPlayer);
        return HookResult.Continue;
    }

    private void OnPlayerConnected(IPlayer? player)
    {
        if (player?.IsFakeClient == true)
            Rules.SynchronizeBots();
        CheckAbandonedTeams();
    }

    public HookResult OnPlayerDisconnect(EventPlayerDisconnect _)
    {
        CheckAbandonedTeams();
        return HookResult.Continue;
    }

    private void CheckAbandonedTeams()
    {
        if (!ConVars.IsForfeitEnabled.Value || Rules.MapEndResult != null)
            return;
        foreach (var team in Rules.Teams)
            if (!team.IsAbandoned)
                CancelForfeit(team);
            else if (_forfeitingTeams.Add(team))
                StartForfeit(team);
    }

    private void StartForfeit(PlayerTeam team)
    {
        // The countdown goes on when the match moves from the knife round to going live.
        var now = TimeHelper.NowSeconds();
        if (team.ForfeitsAt == null)
        {
            team.ForfeitsAt = now + ConVars.ForfeitTimeout.Value;
            Runtime.Log($"Forfeit started: team={team.Index}");
            Runtime.Core.PlayerManager.SendChat(
                Runtime.Core.Localizer[
                    "match.forfeit_start",
                    Rules.GetChatPrefix(true),
                    team.DisplayName,
                    ConVars.ForfeitTimeout.Value
                ]
            );
        }
        Timers.Set(GetForfeitTimerName(team), Math.Max(1, team.ForfeitsAt.Value - now), () =>
            OnForfeitTimeout(team)
        );
    }

    private void CancelForfeit(PlayerTeam team)
    {
        team.ForfeitsAt = null;
        if (!_forfeitingTeams.Remove(team))
            return;
        Timers.Clear(GetForfeitTimerName(team));
        Runtime.Log($"Forfeit cancelled: team={team.Index}");
    }

    private void OnForfeitTimeout(PlayerTeam team)
    {
        if (!team.IsAbandoned)
        {
            CancelForfeit(team);
            return;
        }
        // Ending a round that is already over would count it twice.
        if (Runtime.Core.EntitySystem.GetGameRules()?.RoundWinStatus > 0)
        {
            Timers.Set(GetForfeitTimerName(team), 1, () => OnForfeitTimeout(team));
            return;
        }
        if (team.Opposition.IsAbandoned)
            CancelMap();
        else
            ForfeitMap(team);
    }

    private static string GetForfeitTimerName(PlayerTeam team) => $"ForfeitTimeout_{team.Index}";
}
