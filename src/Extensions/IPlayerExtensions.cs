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

        public bool IsBot()
        {
            return self.IsFakeClient && !self.ServerSideClient.IsHLTV;
        }
    }
}
