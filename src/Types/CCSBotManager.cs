/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Natives;
using SwiftlyS2.Shared.Players;

namespace Match;

public class CCSBotManager(nint address) : INativeHandle
{
    public nint Address { get; set; } = address;
    public bool IsValid => Address != nint.Zero;

    public void DangerouslySetAddress(nint address) => Address = address;

    // Unlike the bot_add commands, which are queued, this adds the bot right away.
    public bool BotAddCommand(Team team)
    {
        const int anyWeaponType = 12;
        const int defaultDifficulty = 4;
        return Natives.CCSBotManager_BotAddCommand.Call(
                Address,
                (int)team,
                0,
                nint.Zero,
                anyWeaponType,
                defaultDifficulty
            ) != 0;
    }
}
