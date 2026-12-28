/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using System.Numerics;
using System.Runtime.CompilerServices;
using Match.Events;
using SwiftlyS2.Shared.Events;
using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Natives;
using SwiftlyS2.Shared.SchemaDefinitions;

namespace Match;

public partial class LiveState : StartedMatchState
{
    public override string Name => "live";
    public static readonly List<string> PauseCmds = ["sw_pause", "sw_p", "sw_pausar"];
    public static readonly List<string> UnpauseCmds = ["sw_unpause", "sw_up", "sw_despausar"];
    public static readonly List<string> SurrenderCmds = ["sw_gg", "sw_desistir"];
    public long RoundStartedAt = 0;
    public int Round = -1;
    private long _bombPlantedAt = 0;
    private int? _lastPlantedBombZone = null;
    private readonly Dictionary<uint, ThrownUtility> _thrownUtilities = [];
    private readonly List<CancellationTokenSource> _utilityDetonateTimers = [];

    // When players died while controlling a bot, which their `PlayerPawn` doesn't tell.
    private readonly Dictionary<string, long> _diedWithBotAt = [];

    // Where the smokes are, until they expire.
    private readonly Dictionary<uint, Vector3> _smokes = [];

    // smokegrenade_detonate -> inferno_extinguish -> inferno_expire (always called)
    private readonly Dictionary<uint, bool> _didSmokeExtinguishMolotov = [];

    public override void Load()
    {
        Rules.SynchronizeBots();
        base.Load();
        RegisterCommand(SurrenderCmds, OnSurrenderCommand);
        RegisterCommand(PauseCmds, OnPauseCommand);
        RegisterCommand(UnpauseCmds, OnUnpauseCommand);
        RegisterCommand(["sw_restore"], OnRestoreCommand);
        HookCoreEvent<EventDelegates.OnTick>(OnTick);
        HookCoreEvent<EventDelegates.OnCommandExecuteHook>(OnCommandExecuteHook);
        HookGameEvent<EventRoundStart>(OnRoundStart);
        HookGameEvent<EventRoundStart>(Stats_OnRoundStart);
        HookGameEvent<EventRoundFreezeEnd>(Stats_OnRoundFreezeEnd);
        HookGameEvent<EventWeaponFire>(Stats_OnWeaponFire);
        HookGameEvent<EventGrenadeThrown>(OnGrenadeThrown);
        HookGameEvent<EventDecoyStarted>(OnDecoyStarted);
        HookGameEvent<EventHegrenadeDetonate>(OnHegrenadeDetonate);
        HookGameEvent<EventSmokegrenadeDetonate>(OnSmokegrenadeDetonate);
        HookGameEvent<EventSmokegrenadeExpired>(OnSmokegrenadeExpired);
        HookGameEvent<EventInfernoStartburn>(OnInfernoStartburn);
        HookGameEvent<EventInfernoExtinguish>(OnInfernoExtinguish);
        HookGameEvent<EventInfernoExpire>(OnInfernoExpire);
        HookGameEvent<EventFlashbangDetonate>(OnFlashbangDetonate);
        HookGameEvent<EventPlayerBlind>(Stats_OnPlayerBlind);
        AddHook(Natives.CCSPlayerPawn_OnTakeDamage_Alive, OnTakeDamage_Alive);
        HookGameEvent<EventPlayerDeath>(OnPlayerDeath);
        HookGameEvent<EventPlayerDeath>(Stats_OnPlayerDeath);
        HookGameEvent<EventBombPlanted>(Stats_OnBombPlanted);
        HookGameEvent<EventBombDefused>(Stats_OnBombDefused);
        HookGameEvent<EventBombExploded>(OnBombExploded);
        HookGameEvent<EventRoundMvp>(Stats_OnRoundMvp);
        HookGameEvent<EventRoundEnd>(OnRoundEndPre, HookMode.Pre);
        HookGameEvent<EventRoundEnd>(Stats_OnRoundEnd);
        HookGameEvent<EventPlayerDisconnect>(Stats_OnPlayerDisconnect);
        Runtime.Log("Executing live match configuration");
        Rules.SendEvent(GoingLiveEvent.Create());
        Config.ExecLive(
            maxRounds: ConVars.MaxRounds.Value,
            otMaxRounds: ConVars.OtMaxRounds.Value,
            isFriendlyPause: ConVars.IsFriendlyPause.Value,
            backupPath: Rules.GetGameBackupPrefix(),
            restartDelay: Rules.Maps.Count > 1 ? ConVars.TvDelay.Value : -1
        );
        var localize = Runtime.Core.Localizer;
        Runtime.Core.PlayerManager.SendChatRepeat(localize["match.live", Rules.GetChatPrefix()]);
        if (Rules.IsOvertimeEnabled)
            Runtime.Core.PlayerManager.SendChat(
                localize["match.live_disclaimer", Rules.GetChatPrefix()]
            );
        Rules.ClearSurrenders();
        // Keeps recording to the same demo if there was a knife round.
        Cstv.Record(Rules.GetDemoFilename());
        Runtime.Core.PlayerManager.ClearClans();
    }

    public override void Unload()
    {
        base.Unload();
        ClearUtilityDetonateTimers();
    }

    private void ClearUtilityDetonateTimers()
    {
        foreach (var cts in _utilityDetonateTimers)
            cts.Cancel();
        _utilityDetonateTimers.Clear();
    }

    public void OnTick()
    {
        DetectPauseChange();
        if (ConVars.ServerGraphicUrl.Value != "")
            foreach (var player in Rules.GetAllPlayers())
            {
                var deathTime = player.Handle?.PlayerPawn?.DeathTime?.Value;
                if (
                    Runtime.Core.Engine.GlobalVars.CurrentTime - deathTime
                        < ConVars.ServerGraphicDuration.Value
                    || TimeHelper.Now() - _diedWithBotAt.GetValueOrDefault(player.Key)
                        < ConVars.ServerGraphicDuration.Value * 1000L
                )
                    player.Handle?.SendCenterHTML($"<img src='{ConVars.ServerGraphicUrl.Value}'>");
            }
    }

    public HookResult OnPlayerDeath(EventPlayerDeath @event)
    {
        var player = @event.UserIdPlayer;
        if (
            player?.GetControlledPawn() is CCSPlayerPawn pawn
            && pawn.Index != player.PlayerPawn?.Index
            && player.GetState() is PlayerState playerState
        )
            _diedWithBotAt[playerState.Key] = TimeHelper.Now();
        return HookResult.Continue;
    }

    public HookResult OnRoundStart(EventRoundStart @event)
    {
        // The match goes live a tick before the warmup ends, and players may still be shooting.
        if (Round == -1)
        {
            Rules.ResetStats();
            _thrownUtilities.Clear();
        }
        // The game doesn't count the rounds nobody won.
        Round = Runtime.Core.EntitySystem.GetGameRules()?.TotalRoundsPlayed ?? Round + 1;
        RoundStartedAt = TimeHelper.Now();
        _canSurrender = true;
        // The bomb, for one, does its damage after the round ended.
        foreach (var report in Rules.GetAllPlayers().SelectMany(p => p.DamageReport.Values))
            report.Reset();
        ClearUtilityDetonateTimers();
        foreach (var entityId in _thrownUtilities.Keys.ToList())
            SendUtilityDetonatedEvent(entityId);
        _thrownUtilities.Clear();
        _smokes.Clear();
        _didSmokeExtinguishMolotov.Clear();
        // The next map starts a round before the state changes.
        if (Rules.MapEndResult == null)
            Rules.SendEvent(RoundStartEvent.Create());
        return HookResult.Continue;
    }

    public HookResult OnGrenadeThrown(EventGrenadeThrown @event)
    {
        var playerState = GetCreditedState(@event.UserIdPlayer);
        if (playerState != null)
            Rules.SendEvent(GrenadeThrownEvent.Create(playerState, weapon: @event.Weapon));
        return HookResult.Continue;
    }

    public HookResult OnDecoyStarted(EventDecoyStarted @event)
    {
        var playerState = GetThrowerState(@event.EntityID, @event.UserIdPlayer);
        if (playerState != null)
            Rules.SendEvent(DecoyStartedEvent.Create(playerState, weapon: "weapon_decoy"));
        return HookResult.Continue;
    }

    public HookResult OnHegrenadeDetonate(EventHegrenadeDetonate @event)
    {
        var playerState = GetThrowerState(@event.EntityID, @event.UserIdPlayer);
        if (playerState != null)
        {
            var entityId = (uint)@event.EntityID;
            _thrownUtilities[entityId] = new(
                Rules.GetRoundNumber(),
                Rules.GetRoundTime(),
                playerState,
                "weapon_hegrenade"
            );
            _utilityDetonateTimers.Add(
                Runtime.Core.Scheduler.Delay(4, () => SendUtilityDetonatedEvent(entityId))
            );
        }
        return HookResult.Continue;
    }

    public HookResult OnSmokegrenadeDetonate(EventSmokegrenadeDetonate @event)
    {
        var playerState = GetThrowerState(@event.EntityID, @event.UserIdPlayer);
        var entityId = (uint)@event.EntityID;
        _smokes[entityId] = new(@event.X, @event.Y, @event.Z);
        _didSmokeExtinguishMolotov.Remove(entityId);
        if (playerState != null)
        {
            _thrownUtilities[entityId] = new(
                Rules.GetRoundNumber(),
                Rules.GetRoundTime(),
                playerState,
                "weapon_smokegrenade"
            );
            _utilityDetonateTimers.Add(
                // A smoke may take more than a second to put a fire out.
                Runtime.Core.Scheduler.Delay(128, () => SendUtilityDetonatedEvent(entityId))
            );
        }
        return HookResult.Continue;
    }

    public HookResult OnSmokegrenadeExpired(EventSmokegrenadeExpired @event)
    {
        _smokes.Remove((uint)@event.EntityID);
        return HookResult.Continue;
    }

    public HookResult OnInfernoStartburn(EventInfernoStartburn @event)
    {
        var entity = Runtime.Core.EntitySystem.GetEntityByIndex<CBaseEntity>((uint)@event.EntityID);
        var playerState = GetThrowerState(@event.EntityID);
        if (entity != null && playerState != null)
            _thrownUtilities[entity.Index] = new(
                Rules.GetRoundNumber(),
                Rules.GetRoundTime(),
                playerState,
                ItemHelper.GetItemDesignerName(entity.As<CInferno>().SourceItemDefIndex)
                == "weapon_incgrenade"
                    ? "weapon_incgrenade"
                    : "weapon_molotov"
            );
        return HookResult.Continue;
    }

    public HookResult OnInfernoExtinguish(EventInfernoExtinguish @event)
    {
        // The event doesn't tell which smoke did it.
        var position = new Vector3(@event.X, @event.Y, @event.Z);
        if (_smokes.Count > 0)
            _didSmokeExtinguishMolotov[
                _smokes.MinBy(smoke => Vector3.DistanceSquared(smoke.Value, position)).Key
            ] = true;
        return HookResult.Continue;
    }

    public HookResult OnInfernoExpire(EventInfernoExpire @event)
    {
        SendUtilityDetonatedEvent((uint)@event.EntityID);
        return HookResult.Continue;
    }

    public HookResult OnFlashbangDetonate(EventFlashbangDetonate @event)
    {
        var playerState = GetThrowerState(@event.EntityID, @event.UserIdPlayer);
        if (playerState != null)
        {
            var entityId = (uint)@event.EntityID;
            _thrownUtilities[entityId] = new(
                Rules.GetRoundNumber(),
                Rules.GetRoundTime(),
                playerState,
                "weapon_flashbang"
            );
            _utilityDetonateTimers.Add(
                Runtime.Core.Scheduler.Delay(4, () => SendUtilityDetonatedEvent(entityId))
            );
        }
        return HookResult.Continue;
    }

    public unsafe Natives.CCSPlayerPawn_OnTakeDamage_AliveDelegate OnTakeDamage_Alive(
        Func<Natives.CCSPlayerPawn_OnTakeDamage_AliveDelegate> next
    ) =>
        (a1, a2) =>
        {
            var victimPawn = Runtime.Core.Memory.ToSchemaClass<CCSPlayerPawn>(a1);
            ref CTakeDamageResult result = ref Unsafe.AsRef<CTakeDamageResult>((void*)a2);
            var info = result.OriginatingInfo;
            // Has to be known by the time the victim's death is handled.
            if (victimPawn.DesignerName == "player")
                Stats_TrackAttacker(
                    victimPawn,
                    info->Attacker.Value,
                    info->GetInflictorDesignerName()
                );
            var ret = next()(a1, a2);
            if (victimPawn.DesignerName != "player")
                return ret;
            var attacker = info->Attacker;
            if (attacker.Value?.DesignerName != "player")
                return ret;
            var victimState = victimPawn.OriginalController.Value?.GetState();
            var attackerPawn = attacker.Value?.As<CCSPlayerPawn>();
            var attackerController =
                attackerPawn?.OriginalController.Value?.As<CCSPlayerController>();
            var attackerState = attackerController?.GetState();
            if (victimState == null || attackerState == null)
                return ret;
            var inflictor = info->Inflictor.Value?.As<CBaseEntity>();
            var weaponDesignerName = info->GetInflictorDesignerName();
            if (inflictor == null || weaponDesignerName == null || weaponDesignerName == "worldent")
                return ret;
            var damage = result.HealthLost;
            var isFriendlyFire = victimState.Team == attackerState.Team;
            if (
                ItemHelper.IsUtilityDesignerName(weaponDesignerName)
                && _thrownUtilities.TryGetValue(inflictor.Index, out var utility)
            )
            {
                var victim = utility.GetValueOrDefault(victimState.Key, new(victimState));
                if (victimPawn.Health <= 0)
                    victim.Killed = true;
                victim.Damage += damage;
                victim.FriendlyFire = isFriendlyFire;
                utility[victimState.Key] = victim;
            }
            if (isFriendlyFire)
                return ret;
            if (
                victimState.DamageReport.TryGetValue(
                    attackerState.Key,
                    out var attackerDamageReport
                )
            )
            {
                attackerDamageReport.From.Value += damage;
                attackerDamageReport.From.Hits += 1;
            }
            if (attackerState.DamageReport.TryGetValue(victimState.Key, out var victimDamageReport))
            {
                victimDamageReport.To.Value += damage;
                victimDamageReport.To.Hits += 1;
            }
            var hitGroup =
                info->Trace != null && info->Trace->HitBox != null
                    ? info->Trace->HitBox->m_nGroupId
                    : HitGroup_t.HITGROUP_GENERIC;
            Stats_OnTakeDamage_Alive(
                attackerState,
                weaponDesignerName,
                damage,
                hitGroup,
                hitToken: ItemHelper.IsUtilityDesignerName(weaponDesignerName)
                    ? (int)inflictor.Index
                    : Runtime.Core.Engine.GlobalVars.TickCount
            );
            return ret;
        };

    public HookResult OnBombExploded(EventBombExploded _)
    {
        Rules.SendEvent(BombExplodedEvent.Create(_lastPlantedBombZone));
        return HookResult.Continue;
    }

    public HookResult OnRoundEndPre(EventRoundEnd @event)
    {
        if (_isRestoring)
            return HookResult.Continue;
        _canSurrender = false;
        var localize = Runtime.Core.Localizer;
        var home = Rules.Teams.First();
        var away = Rules.Teams.Last();
        foreach (var player in Runtime.Core.PlayerManager.GetAllPlayers())
            player.SendChat(
                localize[
                    "match.round_end_score",
                    Rules.GetChatPrefix(),
                    home.DisplayName,
                    home.Score,
                    away.Score,
                    away.DisplayName
                ]
            );
        foreach (var playerState in Rules.Teams.SelectMany(t => t.Players))
        {
            foreach (var report in playerState.DamageReport.Values)
            {
                playerState.Handle?.SendChat(
                    localize[
                        "match.round_end_damage",
                        Rules.GetChatPrefix(),
                        report.To.Value,
                        report.To.Hits,
                        report.From.Value,
                        report.From.Hits,
                        report.Player.Name,
                        report.Player.Handle?.GetHealth() ?? 0
                    ]
                );
                report.Reset();
            }
        }
        return HookResult.Continue;
    }

    public void SendUtilityDetonatedEvent(uint entityId)
    {
        if (!_thrownUtilities.TryGetValue(entityId, out var thrown))
            return;
        switch (thrown.Weapon)
        {
            case "weapon_hegrenade":
                Rules.SendEvent(HEGrenadeDetonatedEvent.Create(thrown));
                break;
            case "weapon_flashbang":
                Rules.SendEvent(FlashbangDetonatedEvent.Create(thrown));
                break;
            case "weapon_molotov":
            case "weapon_incgrenade":
                Rules.SendEvent(MolotovDetonatedEvent.Create(thrown));
                break;
            case "weapon_smokegrenade":
                Rules.SendEvent(
                    SmokeGrenadeDetonatedEvent.Create(
                        thrown.RoundNumber,
                        thrown.RoundTime,
                        thrown.Player,
                        weapon: thrown.Weapon,
                        didExtinguishMolotovs: _didSmokeExtinguishMolotov.ContainsKey(entityId)
                    )
                );
                break;
        }
        _thrownUtilities.Remove(entityId);
    }
}
