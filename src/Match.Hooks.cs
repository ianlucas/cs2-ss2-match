/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.ProtobufDefinitions;
using SwiftlyS2.Shared.SchemaDefinitions;

namespace Match;

public partial class Match
{
    public Natives.CCSPlayerController_ChangeTeamDelegate OnChangeTeam(
        Func<Natives.CCSPlayerController_ChangeTeamDelegate> next
    )
    {
        return (thisPtr, team) =>
        {
            var controller = Core.Memory.ToSchemaClass<CCSPlayerController>(thisPtr);
            if (Rules.AreTeamsLocked && controller.ToPlayer()?.IsFakeClient == false)
                team = (int)Rules.GetLockedTeam(controller.GetState());
            next()(thisPtr, team);
        };
    }

    public Natives.CCSBotManager_MaintainBotQuotaDelegate OnMaintainBotQuota(
        Func<Natives.CCSBotManager_MaintainBotQuotaDelegate> next
    )
    {
        return (thisPtr) =>
        {
            if (!ConVars.IsBots.Value)
            {
                if (_didKickBots)
                    return;
                Core.PlayerManager.KickAllBots("Kicked by match_bots' ConVar.");
                _didKickBots = true;
                return;
            }
            var isWaitingForPlayers =
                Rules.State is ReadyupWarmupState && !Core.PlayerManager.GetHumans().Any();
            if (Rules.State is IdleState || isWaitingForPlayers)
            {
                Core.PlayerManager.KickAllBots("Kicked by match_bots' ConVar.");
                return;
            }
            var neededPerTeam = ConVars.PlayersNeededPerTeam.Value;
            var teams = new[]
            {
                (Team: Team.CT, Players: Core.PlayerManager.GetCT().ToList()),
                (Team: Team.T, Players: Core.PlayerManager.GetT().ToList()),
            };
            var botsToKick = Core.PlayerManager.GetSpectators().Where(p => p.IsBot()).ToList();
            foreach (var (_, players) in teams)
                if (
                    players.Count > neededPerTeam
                    && players.Find(p => p.IsBot() && !p.IsControlledByPlayer()) is IPlayer bot
                )
                    botsToKick.Add(bot);
            foreach (var bot in botsToKick)
                bot.Kick(
                    "Kicked by match_bots' ConVar.",
                    ENetworkDisconnectionReason.NETWORK_DISCONNECT_KICKED
                );
            // A kicked bot's controller stays in its slot until the next frame starts, and a bot added
            // before that takes over the dying controller, which crashes the server.
            if (botsToKick.Count > 0)
                return;
            var botManager = new CCSBotManager(thisPtr);
            var freeSlots = Core.PlayerManager.MaxPlayers - Core.PlayerManager.GetOccupiedSlots();
            var didAddBot = false;
            foreach (var (team, players) in teams)
                if (players.Count < neededPerTeam && freeSlots-- > 0)
                    didAddBot |= botManager.BotAddCommand(team);
            // Bots only get a team after `player_connect`, and no other event tells they connected.
            if (didAddBot)
                Rules.SynchronizeBots();
        };
    }
}
