/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;
using SwiftlyS2.Shared.Commands;
using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;

namespace Match;

public class KnifeVoteWarmupState : StartedMatchState
{
    public override string Name => "waiting_for_knife_decision";
    public static readonly List<string> StayCmds = ["sw_stay", "sw_ficar"];
    public static readonly List<string> SwitchCmds = ["sw_switch", "sw_trocar"];

    public override void Load()
    {
        base.Load();
        HookGameEvent<EventPlayerTeam>(OnPlayerTeamPre, HookMode.Pre);
        RegisterCommand(StayCmds, OnStayCommand);
        RegisterCommand(SwitchCmds, OnSwitchCommand);
        Timers.SetEveryChatInterval("KnifeVoteInstructions", SendKnifeVoteInstructions);
        Timers.Set("KnifeVoteTimeout", ConVars.KnifeVoteTimeout.Value - 1, OnKnifeVoteTimeout);
        Runtime.Log("Executing knife vote warmup");
        EnterWarmup(warmupTime: ConVars.KnifeVoteTimeout.Value);
        Runtime.Core.PlayerManager.ClearClans();
    }

    public HookResult OnPlayerTeamPre(EventPlayerTeam @event)
    {
        return HookResult.Stop;
    }

    public void SendKnifeVoteInstructions()
    {
        var team = Rules.SidePicker;
        var leader = team?.InGameLeader;
        if (team != null && leader != null)
            Runtime.Core.PlayerManager.SendChat(
                Runtime.Core.Localizer[
                    Rules.KnifeRoundWinner != null ? "match.knife_vote" : "match.pick_vote",
                    Rules.GetChatPrefix(),
                    team.DisplayName,
                    leader.Name
                ]
            );
    }

    public void OnStayCommand(ICommandContext context) => OnVote(context, KnifeRoundVote.Stay);

    public void OnSwitchCommand(ICommandContext context) => OnVote(context, KnifeRoundVote.Switch);

    private static void OnVote(ICommandContext context, KnifeRoundVote vote)
    {
        // The other team may have forfeited the map already.
        if (Rules.MapEndResult != null || Rules.Teams.Any(t => t.IsSurrendered))
            return;
        // Only the leader of the picking team decides.
        var player = context.Sender?.GetState();
        if (player != null && player == Rules.SidePicker?.InGameLeader)
            ApplyKnifeDecision(vote);
    }

    public void OnKnifeVoteTimeout()
    {
        ApplyKnifeDecision(KnifeRoundVote.None);
    }

    private static void ApplyKnifeDecision(KnifeRoundVote decision)
    {
        Runtime.Log($"Knife round decision: {decision}");
        if (Rules.SidePicker is PlayerTeam picker)
        {
            if (decision != KnifeRoundVote.None)
                AnnounceKnifeDecision(picker, decision);
            if (decision == KnifeRoundVote.Switch)
            {
                Rules.SwapStartingSides();
                Runtime.Core.EntitySystem.GetGameRules()?.HandleSwapTeams();
            }
            Rules.SendEvent(SidePickedEvent.Create(team: picker));
            if (Rules.KnifeRoundWinner != null)
                Rules.SendEvent(KnifeRoundWonEvent.Create(team: picker, decision));
        }
        Rules.SetState(new LiveState());
    }

    private static void AnnounceKnifeDecision(PlayerTeam picker, KnifeRoundVote decision)
    {
        var localize = Runtime.Core.Localizer;
        Runtime.Core.PlayerManager.SendChat(
            localize[
                "match.knife_decision",
                Rules.GetChatPrefix(),
                picker.DisplayName,
                localize[
                    decision == KnifeRoundVote.Switch
                        ? "match.knife_decision_switch"
                        : "match.knife_decision_stay"
                ]
            ]
        );
    }
}
