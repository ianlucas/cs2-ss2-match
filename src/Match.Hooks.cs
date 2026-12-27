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
            if (controller.ToPlayer()?.IsFakeClient == false)
            {
                var playerState = controller.GetState();
                if (Rules.AreTeamsLocked())
                    if (playerState != null)
                    {
                        var currentTeam = (int)playerState.Team.CurrentTeam;
                        if (team != currentTeam)
                            team = currentTeam;
                    }
                    else
                        team = (int)Team.Spectator;
            }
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
                if (DidKickBots)
                    return;
                Core.PlayerManager.KickAllBots("Kicked by match_bots' ConVar.");
                DidKickBots = true;
                return;
            }
            var connectedHumans = Core.PlayerManager.GetActualPlayers();
            if (!connectedHumans.Any() && Rules.State is ReadyupWarmupState)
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
                if (players.Count > neededPerTeam && players.Find(p => p.IsBot()) is IPlayer bot)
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
            var freeSlots = Core.PlayerManager.MaxPlayers - Core.PlayerManager.GetOccupiedSlots();
            foreach (var (team, players) in teams)
                if (players.Count < neededPerTeam && freeSlots-- > 0)
                    AddBot(thisPtr, team);
        };
    }

    // Unlike the bot_add commands, which are queued, this adds the bot right away, so nobody can
    // disconnect between checking the slots and taking one.
    private static void AddBot(nint botManager, Team team)
    {
        const int anyWeaponType = 12;
        const int defaultDifficulty = 4;
        Natives.CCSBotManager_BotAddCommand.Call(
            botManager,
            (int)team,
            0,
            nint.Zero,
            anyWeaponType,
            defaultDifficulty
        );
    }
}
