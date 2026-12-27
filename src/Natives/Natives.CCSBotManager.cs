/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Memory;

namespace Match;

public static partial class Natives
{
    public delegate void CCSBotManager_MaintainBotQuotaDelegate(nint thisPtr);

    public static readonly IUnmanagedFunction<CCSBotManager_MaintainBotQuotaDelegate> CCSBotManager_MaintainBotQuota =
        ResolveFunction<CCSBotManager_MaintainBotQuotaDelegate>("CCSBotManager::MaintainBotQuota");

    public delegate byte CCSBotManager_BotAddCommandDelegate(
        nint thisPtr,
        int team,
        int isAutomatic,
        nint profileName,
        int weaponType,
        int difficulty
    );

    public static readonly IUnmanagedFunction<CCSBotManager_BotAddCommandDelegate> CCSBotManager_BotAddCommand =
        ResolveFunction<CCSBotManager_BotAddCommandDelegate>("CCSBotManager::BotAddCommand");
}
