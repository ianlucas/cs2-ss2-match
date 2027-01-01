/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;

namespace Match;

public static partial class Rules
{
    public static void SetState(BaseState newState)
    {
        if (newState.Name != State.Name)
            SendEvent(GameStateChangedEvent.Create(oldState: State, newState));
        State.Unload();
        Runtime.Log($"Unloaded {State.GetType().FullName}");
        State = newState;
        State.Load();
        Runtime.Log($"Loaded {State.GetType().FullName}");
    }

    // Drops the current match, if any, and waits for the next one: a reserved server for
    // `match_load`, and a scrim one for players to ready up.
    public static void WaitForNextMatch()
    {
        Reset();
        SetState(IsReserved ? new IdleState() : new ReadyupWarmupState());
    }

    // Waits for players on the current map of a loaded match. A scrim only exists on the map it
    // started on, so it's dropped.
    public static void ResumeSeries()
    {
        if (IsMatchLoaded)
            SetState(new ReadyupWarmupState());
        else
            WaitForNextMatch();
    }

    public static void LoadMatch(MatchConfig config)
    {
        Reset();
        SetNextLevel(null);
        IsMatchLoaded = true;
        Id = config.MatchId;
        IsClinchSeries = config.ClinchSeries ?? true;
        Maps.AddRange(
            config.Maplist.Select((mapName, i) => new Map(mapName) { Sides = config.MapSides?[i] })
        );
        Team1.LoadConfig(config.Team1);
        if (config.Team2 != null)
            Team2.LoadConfig(config.Team2);
        StartSeries();
        SetState(new ReadyupWarmupState());
    }

    public static void StartScrim()
    {
        Maps.Add(new Map(Runtime.Core.Engine.GlobalVars.MapName));
        StartSeries();
        EnforceLockedTeams();
    }

    private static void StartSeries()
    {
        if (string.IsNullOrEmpty(Id))
            Id = Guid.NewGuid().ToString();
        IsSeriesStarted = true;
        SetTeamNames();
        RebuildDamageReports();
        CreateMatchFolder();
        if (ConVars.IsEventStore.Value)
            EventStore = new MatchEventStore(GetMatchPath());
        Sequence = 0;
        SendEvent(SeriesStartEvent.Create());
    }

    // The result is sent once the map ends (see `FinishMap`), after the game shows the win panel.
    public static void RecordMapResult(MapResult result, PlayerTeam? winner = null)
    {
        if (MapEndResult != null)
            return;
        Runtime.Log($"Recording map result: result={result}, winner={winner?.Index}");
        var map = GetCurrentMap() ?? new(Runtime.Core.Engine.GlobalVars.MapName);
        map.DemoFilename = Cstv.Filename;
        map.KnifeRoundWinner = KnifeRoundWinner?.Index;
        map.Team1Side = Team1.StartingTeam;
        map.Result = result;
        map.Stats = Teams.Select(t => t.Players.Select(p => p.Stats.Clone()).ToList()).ToList();
        map.Winner = winner;
        map.Scores = Teams.Select(t => t.Score).ToList();
        // A forfeited or cancelled map ends the series, no matter the score so far.
        var isSeriesInterrupted = result != MapResult.Completed;
        if (isSeriesInterrupted)
            foreach (var team in Teams)
                team.SeriesScore = 0;
        if (winner != null)
            winner.SeriesScore += 1;
        var seriesScoreToWin = Maps.Count / 2 + 1;
        var isSeriesOver =
            isSeriesInterrupted
            || GetCurrentMap() == null
            || (IsClinchSeries && Teams.Any(t => t.SeriesScore >= seriesScoreToWin));
        // The warm-up points `nextlevel` at the next map; clear it so the series ends on the
        // restart's round prestart, or when the next map loads.
        // No map change follows either, so there's no need to wait for SourceTV's delay.
        if (isSeriesOver && IsMatchLoaded)
        {
            SetNextLevel(null);
            SetMatchRestartDelay(Config.MatchRestartDelay);
        }
        MapEndResult = new MapEndResult
        {
            MapResultEvent = MapResultEvent.Create(map),
            SeriesEndEvent = isSeriesOver ? SeriesEndEvent.Create(GetSeriesLeader(), map) : null,
        };
        if (Cstv.IsRecording() && GetDemoFilename() is string filename)
            SendEvent(DemoFinishedEvent.Create(filename));
        Cstv.Stop();
    }

    public static void FinishMap()
    {
        if (MapEndResult == null)
        {
            Runtime.Log("The map ended without a result.");
            ResumeSeries();
            return;
        }
        var mapResultEvent = MapEndResult.MapResultEvent;
        var seriesEndEvent = MapEndResult.SeriesEndEvent;
        MapEndResult = null;
        if (ConVars.IsResultStore.Value)
            IoHelper.WriteJson(
                GetMatchPath("results.json"),
                Maps.Where(m => m.Result != MapResult.None)
            );
        SendEvent(mapResultEvent);
        if (seriesEndEvent == null)
        {
            ResumeSeries();
            return;
        }
        SendEvent(seriesEndEvent);
        EventStore?.Complete();
        EventStore = null;
        WaitForNextMatch();
    }

    private static PlayerTeam? GetSeriesLeader() =>
        Team1.SeriesScore > Team2.SeriesScore ? Team1
        : Team2.SeriesScore > Team1.SeriesScore ? Team2
        : null;

    private static void Reset()
    {
        if (IsMatchLoaded)
            SetNextLevel(null);
        EventStore?.Cancel();
        EventStore = null;
        Id = null;
        IsClinchSeries = true;
        IsMatchLoaded = false;
        IsSeriesStarted = false;
        KnifeRoundWinner = null;
        MapEndResult = null;
        Maps.Clear();
        Sequence = 0;
        foreach (var team in Teams)
            team.Reset();
    }

    public static void SetNextLevel(Map? map) =>
        Runtime.Core.ConVar.Find<string>("nextlevel")?.Value = map?.MapName ?? "";

    private static void SetMatchRestartDelay(int seconds) =>
        Runtime.Core.ConVar.Find<int>("mp_match_restart_delay")?.Value = seconds;

    // Returns whether the map is about to change, in which case there's nothing to set up on this one.
    public static bool ChangeMapIfNeeded()
    {
        var currentMap = Runtime.Core.Engine.GlobalVars.MapName;
        var neededMap = GetCurrentMap()?.MapName ?? currentMap;
        if (neededMap != currentMap)
        {
            // The game is already changing to it.
            if (Runtime.Core.ConVar.Find<string>("nextlevel")?.Value == neededMap)
                return true;
        }
        else if (!ConVars.IsRestartFirstMap.Value || DidRestartFirstMap)
            return false;
        DidRestartFirstMap = true;
        Runtime.Log($"Need to change map to {neededMap}");
        Runtime.Core.Engine.ExecuteCommand($"changelevel {neededMap}");
        return true;
    }
}
