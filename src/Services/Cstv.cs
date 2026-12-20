/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Events;
using SwiftlyS2.Shared.Misc;

namespace Match;

public static class Cstv
{
    public static string? Filename { get; set; }

    public static void Initialize()
    {
        Runtime.Core.Event.OnCommandExecuteHook += OnCommandExecuteHook;
    }

    public static void Shutdown()
    {
        Runtime.Core.Event.OnCommandExecuteHook -= OnCommandExecuteHook;
    }

    public static void OnCommandExecuteHook(IOnCommandExecuteHookEvent @event)
    {
        if (@event.HookMode == HookMode.Pre && @event.Command.Arg(0) == "changelevel")
            if (IsRecording())
            {
                // SourceTV starts broadcasting again on the next map.
                Stop(restartBroadcast: false);
                @event.Result = HookResult.Stop;
                var commandString = @event.Command.GetCommandString;
                if (commandString != null)
                    Runtime.Core.Engine.ExecuteCommand(commandString);
            }
    }

    public static bool IsRecording() => Filename != null;

    public static void Record(string? filename)
    {
        if (!IsEnabled() || IsRecording() || filename == null)
            return;
        Filename = filename;
        Runtime.Core.Engine.ExecuteCommand($"tv_record \"{filename}\"");
        Runtime.Log($"Demo recording started: {filename}");
    }

    public static void Stop(bool restartBroadcast = true)
    {
        if (IsRecording())
        {
            Filename = null;
            Runtime.Core.Engine.ExecuteCommand("tv_stoprecord");
            Runtime.Log("Demo recording stopped.");
            if (restartBroadcast)
                RestartBroadcast();
        }
    }

    public static bool IsBroadcasting() =>
        Runtime.Core.ConVar.Find<bool>("tv_broadcast")?.Value == true;

    /// <summary>
    /// Starts SourceTV's broadcast again: tv_stoprecord stops it along with the demo, and the game
    /// starts it again only once tv_broadcast changes or SourceTV starts on a map.
    /// </summary>
    private static void RestartBroadcast()
    {
        if (!IsEnabled() || !IsBroadcasting())
            return;
        Runtime.Core.Engine.ExecuteCommand("tv_broadcast 0");
        Runtime.Core.Engine.ExecuteCommand("tv_broadcast 1");
        Runtime.Log("Broadcast restarted.");
    }

    public static string? GetFilename() => Filename;

    public static bool IsEnabled() => Runtime.Core.ConVar.Find<bool>("tv_enable")?.Value == true;

    public static void Set(bool value)
    {
        if (value)
        {
            Runtime.Core.ConVar.Find<bool>("tv_enable")?.Value = true;
            Runtime.Core.ConVar.Find<int>("tv_record_immediate")?.Value = 1;
            Runtime.Core.ConVar.Find<int>("tv_delay")?.Value = ConVars.TvDelay.Value;
        }
        // SourceTV is kept for its broadcast, without recording demos.
        else if (!IsBroadcasting())
            Runtime.Core.ConVar.Find<bool>("tv_enable")?.Value = false;
    }
}
