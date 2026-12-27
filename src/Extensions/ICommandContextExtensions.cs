/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Commands;

namespace Match;

public static class ICommandContextExtensions
{
    extension(ICommandContext self)
    {
        // The server console is an admin too.
        public bool IsSentByAdmin()
        {
            return self.Sender == null
                || Runtime.Core.Permission.PlayerHasPermissions(
                    self.Sender.SteamID,
                    ["@css/config"]
                );
        }

        public string GetSenderName()
        {
            return self.Sender?.Controller.PlayerName ?? "Console";
        }
    }
}
