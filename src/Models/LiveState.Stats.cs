/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using Match.Events;
using SwiftlyS2.Shared.GameEventDefinitions;
using SwiftlyS2.Shared.Misc;
using SwiftlyS2.Shared.Natives;
using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.SchemaDefinitions;

namespace Match;

public partial class LiveState
{
    private readonly Dictionary<int, List<(PlayerState, PlayerStats)>> _statsBackup = [];
    private readonly Dictionary<int, List<(PlayerTeam, TeamStats)>> _teamStatsBackup = [];
    private readonly Dictionary<Team, bool> _isTeamClutching = [];
    private readonly Dictionary<string, int> _roundClutchingCount = [];
    private readonly Dictionary<string, int> _roundKills = [];
    private readonly Dictionary<string, (Team, string, Team, long)> _playerKilledBy = [];

    // Last weapon that damaged each victim, resolved from the inflictor. Needed because
    // `player_death.weapon` reports fire kills as the raw `inferno` entity name, never
    // distinguishing molotov from incendiary.
    private readonly Dictionary<string, string> _lastDamageWeapon = [];

    // Deduplicates damage callbacks into hits. One shot may damage multiple players (pellets,
    // penetration, or an explosion), but it is still one hit in the weapon statistics.
    private readonly Dictionary<(string, string), int> _lastHitToken = [];
    private bool _hadOpeningDuel = false;
    private bool _isRestoring = false;
    private int _restoreRound = 0;

    // KAST
    private readonly Dictionary<string, bool> _playerDied = [];
    private readonly Dictionary<string, bool> _playerKilledOrAssistedOrTradedKill = [];
    private readonly Dictionary<string, bool> _playerPlayedRound = [];

    // Who last damaged each victim, and when. `player_death` only tells the player, who may have
    // taken over a bot, or died with it, after throwing the grenade that killed.
    private readonly Dictionary<string, (PlayerState Attacker, int Tick)> _lastDamage = [];

    // Who gets the assist, by the victim, the slot of the player who damaged or flashed them, and
    // whether it was a flash. They may have taken over a bot, or died with it, since then.
    private readonly Dictionary<(string, int, bool), PlayerState> _assistCredits = [];

    // When a player takes over a bot, what they do counts for the bot, whose pawn they are using.
    // Bots always count for themselves, as a bot that was taken over has the pawn of the player.
    // The pawn isn't read from the event, as SwiftlyS2 crashes if the event's player doesn't exist.
    private static PlayerState? GetCreditedState(IPlayer? player) =>
        (
            player?.IsFakeClient == false
                ? player.GetControlledPawn()?.OriginalController.Value?.GetState()
                : null
        ) ?? player?.GetState();

    // Grenades and fires count for the pawn that threw them, no matter who its player controls now.
    private static PlayerState? GetThrowerState(int entityId, IPlayer? player = null)
    {
        var owner = Runtime
            .Core.EntitySystem.GetEntityByIndex((uint)entityId)
            ?.As<CBaseEntity>()
            .OwnerEntity.Value;
        var pawn = owner is { DesignerName: "player" } ? owner.As<CCSPlayerPawn>() : null;
        return pawn?.OriginalController.Value?.GetState()
            ?? GetCreditedState(player ?? pawn?.Controller.Value?.ToPlayer());
    }

    public HookResult Stats_OnRoundStart(EventRoundStart @event)
    {
        if (_isRestoring)
        {
            if (_restoreRound == 0)
                Rules.ResetStats();
            else
                RestoreStats(_restoreRound);
            _isRestoring = false;
        }
        _isTeamClutching.Clear();
        _roundClutchingCount.Clear();
        _playerKilledBy.Clear();
        _lastDamageWeapon.Clear();
        _lastHitToken.Clear();
        _lastDamage.Clear();
        _assistCredits.Clear();
        _hadOpeningDuel = false;
        _playerDied.Clear();
        _playerKilledOrAssistedOrTradedKill.Clear();
        _playerPlayedRound.Clear();
        foreach (var player in Rules.GetAllPlayers())
        {
            _roundKills[player.Key] = 0;
            if (player.Handle != null && Rules.MapEndResult == null)
            {
                player.Stats.RoundsPlayed += 1;
                _playerPlayedRound[player.Key] = true;
            }
        }
        return HookResult.Continue;
    }

    public HookResult Stats_OnWeaponFire(EventWeaponFire @event)
    {
        var playerState = GetCreditedState(@event.UserIdPlayer);
        if (
            playerState != null
            && @event.Weapon != "world"
            && !ItemHelper.IsMeleeDesignerName(@event.Weapon)
        )
            playerState?.Stats
                .GetWeaponStats(
                    ItemHelper.NormalizeDesignerName(
                        @event.Weapon,
                        @event.UserIdPlayer?.GetControlledPawn()
                    )
                )
                .Shots += 1;
        return HookResult.Continue;
    }

    public HookResult Stats_OnPlayerBlind(EventPlayerBlind @event)
    {
        var attackerState = GetThrowerState(
            @event.EntityID,
            Runtime.Core.PlayerManager.GetPlayer(@event.Attacker)
        );
        var victimState = GetCreditedState(@event.UserIdPlayer);
        if (attackerState != null && victimState != null)
        {
            _assistCredits[(victimState.Key, @event.Attacker, true)] = attackerState;
            var friendlyFire = attackerState.Team == victimState.Team;
            if (@event.BlindDuration > 2.5f && attackerState != victimState)
                if (friendlyFire)
                    attackerState.Stats.FriendliesFlashed += 1;
                else
                    attackerState.Stats.EnemiesFlashed += 1;

            var entityId = (uint)@event.EntityID;
            if (_thrownUtilities.TryGetValue(entityId, out var utility))
            {
                var theVictim = utility.GetValueOrDefault(victimState.Key, new(victimState));
                theVictim.FriendlyFire = friendlyFire;
                theVictim.BlindDuration = @event.BlindDuration;
                utility[victimState.Key] = theVictim;
            }
        }
        return HookResult.Continue;
    }

    public HookResult Stats_OnPlayerDisconnect(EventPlayerDisconnect @event)
    {
        var playerState = @event.UserIdPlayer?.GetState();
        if (playerState != null)
            _playerDied[playerState.Key] = true;
        return HookResult.Continue;
    }

    public HookResult Stats_OnPlayerDeath(EventPlayerDeath @event)
    {
        // Changing the map kills the players that are still in it.
        if (_isRestoring || Rules.MapEndResult != null)
            return HookResult.Continue;
        var attacker = Runtime.Core.PlayerManager.GetPlayer(@event.Attacker);
        var attackerState = GetCreditedState(attacker);
        var victimState = GetCreditedState(@event.UserIdPlayer);
        if (victimState == null)
            return HookResult.Continue;
        if (
            attacker != null
            && _lastDamage.TryGetValue(victimState.Key, out var lastDamage)
            && lastDamage.Tick == Runtime.Core.Engine.GlobalVars.TickCount
        )
            attackerState = lastDamage.Attacker;
        var victimTeam = victimState.Team.CurrentTeam;
        if (!_isTeamClutching.ContainsKey(victimTeam))
        {
            var aliveTeammates = Runtime.Core.EntitySystem.GetAlivePawnsInTeam(victimTeam).ToList();
            if (aliveTeammates.Count == 1)
            {
                _isTeamClutching[victimTeam] = true;
                var clutcherState = aliveTeammates[0]
                    .OriginalController.Value?.As<CCSPlayerController>()
                    .GetState();
                if (clutcherState != null)
                    _roundClutchingCount[clutcherState.Key] = Runtime
                        .Core.EntitySystem.GetAlivePawnsInTeam(victimTeam.Toggle())
                        .Count();
            }
        }
        var killedByBomb = @event.Weapon == "planted_c4";
        var killedWithKnife = ItemHelper.IsMeleeDesignerName(@event.Weapon);
        var isSuicide =
            (attackerState == null || attackerState.Key == victimState.Key) && !killedByBomb;
        var headshot = @event.Headshot;
        var eventWeapon = @event.Weapon;
        if (
            eventWeapon == "inferno"
            && _lastDamageWeapon.TryGetValue(victimState.Key, out var lastDamageWeapon)
        )
            eventWeapon = lastDamageWeapon;
        var normalizedWeapon = ItemHelper.NormalizeDesignerName(eventWeapon);
        var assisterState = _assistCredits.TryGetValue(
            (victimState.Key, @event.Assister, @event.AssistedFlash),
            out var assistCredit
        )
            ? assistCredit
            : GetCreditedState(Runtime.Core.PlayerManager.GetPlayer(@event.Assister));
        if (assisterState != null && assisterState.Team != victimState.Team)
            if (@event.AssistedFlash)
                assisterState.Stats.FlashbangAssists += 1;
            else
            {
                assisterState.Stats.Assists += 1;
                _playerKilledOrAssistedOrTradedKill[assisterState.Key] = true;
            }
        victimState.Stats.Deaths += 1;
        _playerDied[victimState.Key] = true;
        if (isSuicide)
            victimState.Stats.Suicides += 1;
        else if (!killedByBomb)
        {
            if (attackerState?.Team == victimState.Team)
                attackerState.Stats.Teamkills += 1;
            else if (attackerState != null)
            {
                var weaponStats = attackerState.Stats.GetWeaponStats(normalizedWeapon);
                weaponStats.Kills += 1;
                if (headshot)
                    weaponStats.Headshots += 1;
                var attackerTeam = attackerState.Team.CurrentTeam;
                if (!_hadOpeningDuel)
                {
                    _hadOpeningDuel = true;
                    if (attackerTeam == Team.T)
                        attackerState.Stats.FirstKillsT += 1;
                    else
                        attackerState.Stats.FirstKillsCT += 1;
                    if (victimTeam == Team.T)
                        victimState.Stats.FirstDeathsT += 1;
                    else
                        victimState.Stats.FirstDeathsCT += 1;
                }
                // Whoever joined after the round started has no entry yet.
                _roundKills[attackerState.Key] =
                    _roundKills.GetValueOrDefault(attackerState.Key) + 1;
                _playerKilledBy[victimState.Key] = (
                    victimTeam,
                    attackerState.Key,
                    attackerTeam,
                    TimeHelper.Now()
                );
                var isTradeKill = false;
                foreach (
                    var (
                        aVictim,
                        (theVictimTeam, theVictimAttacker, theVictimAttackerTeam, theVictimKilledAt)
                    ) in _playerKilledBy
                )
                    if (
                        attackerTeam == theVictimTeam
                        && victimState.Key == theVictimAttacker
                        && victimTeam == theVictimAttackerTeam
                        && (TimeHelper.Now() - theVictimKilledAt) <= 2_000
                    )
                    {
                        isTradeKill = true;
                        _playerKilledOrAssistedOrTradedKill[aVictim] = true;
                    }
                if (isTradeKill)
                    attackerState.Stats.TradeKills += 1;
                attackerState.Stats.Kills += 1;
                _playerKilledOrAssistedOrTradedKill[attackerState.Key] = true;
                if (headshot)
                    attackerState.Stats.HeadshotKills += 1;
                if (killedWithKnife)
                    attackerState.Stats.KnifeKills += 1;
            }
        }
        Rules.SendEvent(
            PlayerDeathEvent.Create(
                player: victimState,
                attackerState,
                assisterState,
                weapon: normalizedWeapon,
                isKilledByBomb: killedByBomb,
                isHeadshot: headshot,
                isThruSmoke: @event.ThruSmoke,
                isPenetrated: @event.Penetrated,
                isAttackerBlind: @event.AttackerBlind,
                isNoScope: @event.NoScope,
                isSuicide: isSuicide,
                isFriendlyFire: victimState.Team == attackerState?.Team,
                isFlashAssist: @event.AssistedFlash
            )
        );
        return HookResult.Continue;
    }

    public HookResult Stats_OnBombPlanted(EventBombPlanted @event)
    {
        _bombPlantedAt = TimeHelper.Now();
        _lastPlantedBombZone = @event.UserIdPlayer?.GetControlledPawn()?.WhichBombZone;
        var playerState = GetCreditedState(@event.UserIdPlayer);
        if (playerState != null)
        {
            playerState.Stats.BombPlants += 1;
            Rules.SendEvent(BombPlantedEvent.Create(playerState, site: _lastPlantedBombZone));
        }
        return HookResult.Continue;
    }

    public HookResult Stats_OnBombDefused(EventBombDefused @event)
    {
        var playerState = GetCreditedState(@event.UserIdPlayer);
        if (playerState != null)
        {
            playerState.Stats.BombDefuses += 1;
            var plantedC4 = Runtime
                .Core.EntitySystem.GetAllEntitiesByDesignerName<CPlantedC4>("planted_c4")
                .FirstOrDefault();
            long bombTimeRemaining;
            if (plantedC4 != null)
                bombTimeRemaining = (long)(
                    (plantedC4.C4Blow.Value - Runtime.Core.Engine.GlobalVars.CurrentTime) * 1000
                );
            else
            {
                Runtime.Log("No planted_c4 entity found, falling back to wall clock.");
                var timeToDefuse = TimeHelper.Now() - _bombPlantedAt;
                var c4Timer = (Runtime.Core.ConVar.Find<int>("mp_c4timer")?.Value ?? 0) * 1000;
                bombTimeRemaining = c4Timer - timeToDefuse;
            }
            if (bombTimeRemaining < 0)
            {
                Runtime.Log($"bombTimeRemaining={bombTimeRemaining} is negative!");
                bombTimeRemaining = 0;
            }
            Rules.SendEvent(
                BombDefusedEvent.Create(playerState, site: _lastPlantedBombZone, bombTimeRemaining)
            );
        }
        return HookResult.Continue;
    }

    public HookResult Stats_OnRoundMvp(EventRoundMvp @event)
    {
        var playerState = GetCreditedState(@event.UserIdPlayer);
        if (playerState != null)
        {
            playerState.Stats.MVPs += 1;
            Rules.SendEvent(PlayerBecameMVPEvent.Create(playerState, reason: @event.Reason));
        }
        return HookResult.Continue;
    }

    private void Stats_TrackAttacker(CCSPlayerPawn victimPawn, CEntityInstance? attacker)
    {
        var victimState = victimPawn.OriginalController.Value?.GetState();
        if (victimState == null)
            return;
        _lastDamage.Remove(victimState.Key);
        var attackerPawn = attacker is { DesignerName: "player" }
            ? attacker.As<CCSPlayerPawn>()
            : null;
        var attackerState = attackerPawn?.OriginalController.Value?.GetState();
        if (attackerState == null)
            return;
        _lastDamage[victimState.Key] = (attackerState, Runtime.Core.Engine.GlobalVars.TickCount);
        if (attackerPawn?.Controller.Value?.ToPlayer() is IPlayer player)
            _assistCredits[(victimState.Key, player.Slot, false)] = attackerState;
    }

    public void Stats_OnTakeDamage_Alive(
        PlayerState attackerState,
        string weaponDesignerName,
        int damage,
        HitGroup_t hitGroup,
        int hitToken
    )
    {
        if (ItemHelper.IsUtilityDesignerName(weaponDesignerName))
            attackerState.Stats.UtilDamage += damage;
        attackerState.Stats.Damage += damage;
        var weaponStats = attackerState.Stats.GetWeaponStats(
            ItemHelper.NormalizeDesignerName(weaponDesignerName, null)
        );
        weaponStats.Damage += damage;
        var hitKey = (attackerState.Key, weaponDesignerName);
        if (_lastHitToken.TryGetValue(hitKey, out var lastToken) && lastToken == hitToken)
            return;
        _lastHitToken[hitKey] = hitToken;
        weaponStats.Hits += 1;
        switch (hitGroup)
        {
            case HitGroup_t.HITGROUP_HEAD:
                weaponStats.HeadHits += 1;
                break;
            case HitGroup_t.HITGROUP_NECK:
                weaponStats.NeckHits += 1;
                break;
            case HitGroup_t.HITGROUP_CHEST:
                weaponStats.ChestHits += 1;
                break;
            case HitGroup_t.HITGROUP_STOMACH:
                weaponStats.StomachHits += 1;
                break;
            case HitGroup_t.HITGROUP_LEFTARM:
                weaponStats.LeftArmHits += 1;
                break;
            case HitGroup_t.HITGROUP_RIGHTARM:
                weaponStats.RightArmHits += 1;
                break;
            case HitGroup_t.HITGROUP_LEFTLEG:
                weaponStats.LeftLegHits += 1;
                break;
            case HitGroup_t.HITGROUP_RIGHTLEG:
                weaponStats.RightLegHits += 1;
                break;
            case HitGroup_t.HITGROUP_GEAR:
                weaponStats.GearHits += 1;
                break;
        }
    }

    public HookResult Stats_OnRoundEnd(EventRoundEnd @event)
    {
        if (_isRestoring)
            return HookResult.Continue;
        // `Game_Commencing` is a full match reset, not a played round; and any `round_end` arriving
        // after the map result was recorded must not mutate it retroactively.
        if ((RoundEndReason)@event.Reason == RoundEndReason.GameCommencing)
            return HookResult.Continue;
        if (Rules.MapEndResult != null)
            return HookResult.Continue;
        var gameRules = Runtime.Core.EntitySystem.GetGameRules();
        if (gameRules == null)
            return HookResult.Continue;
        var winner = (Team)@event.Winner;
        var winnerTeam = Rules.Teams.FirstOrDefault(t => t.CurrentTeam == winner);
        switch (winnerTeam?.CurrentTeam)
        {
            case Team.T:
                winnerTeam.Stats.ScoreT += 1;
                break;
            case Team.CT:
                winnerTeam.Stats.ScoreCT += 1;
                break;
        }
        var completedRounds = gameRules.TotalRoundsPlayed + 1;
        _statsBackup[completedRounds] = [];
        _teamStatsBackup[completedRounds] = [];
        foreach (var team in Rules.Teams)
        {
            _teamStatsBackup[completedRounds].Add((team, team.Stats.Clone()));
            foreach (var player in team.Players)
            {
                if (player.Handle?.GetController() is CCSPlayerController controller)
                    player.Stats.Score = controller.Score;
                if (_roundKills.TryGetValue(player.Key, out var kills))
                    switch (kills)
                    {
                        case 1:
                            player.Stats.K1 += 1;
                            break;
                        case 2:
                            player.Stats.K2 += 1;
                            break;
                        case 3:
                            player.Stats.K3 += 1;
                            break;
                        case 4:
                            player.Stats.K4 += 1;
                            break;
                        case 5:
                            player.Stats.K5 += 1;
                            break;
                    }
                if (
                    player.Team.CurrentTeam == winner
                    && _roundClutchingCount.TryGetValue(player.Key, out var opponents)
                )
                    switch (opponents)
                    {
                        case 1:
                            player.Stats.V1 += 1;
                            break;
                        case 2:
                            player.Stats.V2 += 1;
                            break;
                        case 3:
                            player.Stats.V3 += 1;
                            break;
                        case 4:
                            player.Stats.V4 += 1;
                            break;
                        case 5:
                            player.Stats.V5 += 1;
                            break;
                    }

                if (_playerPlayedRound.ContainsKey(player.Key))
                    if (
                        _playerKilledOrAssistedOrTradedKill.ContainsKey(player.Key)
                        || !_playerDied.ContainsKey(player.Key)
                    )
                        player.Stats.KAST += 1;

                _statsBackup[completedRounds].Add((player, player.Stats.Clone()));
            }
        }
        WriteStatsBackupToDisk(completedRounds);
        Rules.SendEvent(RoundEndEvent.Create(winner: winnerTeam, reason: @event.Reason));
        Rules.SendEvent(RoundStatsUpdatedEvent.Create());
        return HookResult.Continue;
    }
}
