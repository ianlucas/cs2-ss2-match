/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Players;

namespace Match;

public static class IPlayerExtensions
{
    extension(IPlayer self)
    {
        public bool SetPlayerClan(string clan)
        {
            if (self.Controller.Clan != clan)
            {
                self.Controller.Clan = clan;
                self.Controller.ClanUpdated();
                return true;
            }
            return false;
        }

        public int GetHealth()
        {
            return self.Controller.GetHealth();
        }

        public PlayerState? GetState()
        {
            return Rules.GetPlayerState(self);
        }

        public bool IsRootAdmin()
        {
            return Runtime.Core.Permission.PlayerHasPermission(self.SteamID, "@css/root");
        }

        public bool IsBot()
        {
            return self.IsFakeClient && !self.ServerSideClient.IsHLTV;
        }
    }
}
