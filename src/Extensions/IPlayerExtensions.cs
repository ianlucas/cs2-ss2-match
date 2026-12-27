/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.SchemaDefinitions;

namespace Match;

public static class IPlayerExtensions
{
    extension(IPlayer self)
    {
        public bool SetClan(string clan)
        {
            if (self.Controller.Clan != clan)
            {
                self.Controller.Clan = clan;
                self.Controller.ClanUpdated();
                return true;
            }
            return false;
        }

        // Players who are still connecting may not have one yet.
        public CCSPlayerController? GetController()
        {
            return self.Controller is { IsValid: true } controller ? controller : null;
        }

        public string GetName()
        {
            return self.GetController()?.PlayerName ?? self.Name;
        }

        // Of their own pawn, even while someone else controls it.
        public int GetHealth()
        {
            return Math.Max(self.PlayerPawn?.Health ?? 0, 0);
        }

        public PlayerState? GetState()
        {
            return Rules.GetPlayerState(self);
        }

        // The pawn of the bot they took over, if any, unlike `PlayerPawn`, which is always their own.
        // Someone dead or spectating may have an observer pawn, which isn't a `CCSPlayerPawn`.
        public CCSPlayerPawn? GetControlledPawn()
        {
            return self.Pawn is { IsValid: true, DesignerName: "player" } pawn
                ? pawn.As<CCSPlayerPawn>()
                : null;
        }

        // Whether a player took over this bot, and is still alive with it.
        public bool IsControlledByPlayer()
        {
            return self.PlayerPawn is { IsValid: true, LifeState: 0 } pawn
                && pawn.Controller.Value is { IsValid: true } controller
                && controller.Index != self.Controller.Index;
        }

        public bool IsBot()
        {
            return self.IsFakeClient && !self.ServerSideClient.IsHLTV;
        }
    }
}
