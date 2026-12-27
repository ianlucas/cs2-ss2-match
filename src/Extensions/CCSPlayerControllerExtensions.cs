/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.SchemaDefinitions;

namespace Match;

public static class CCSPlayerControllerExtensions
{
    extension(CCSPlayerController self)
    {
        public PlayerState? GetState()
        {
            if (self.SteamID != 0)
                return Rules.GetPlayerStateFromSteamID(self.SteamID);
            return self.ToPlayer() is { IsFakeClient: false } player
                ? player.GetState()
                : Rules.GetBotStateFromName(self.PlayerName);
        }
    }
}
