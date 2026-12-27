/*---------------------------------------------------------------------------------------------
 *  Copyright (c) Ian Lucas. All rights reserved.
 *  Licensed under the MIT License. See License.txt in the project root for license information.
 *--------------------------------------------------------------------------------------------*/

using SwiftlyS2.Shared.Players;
using SwiftlyS2.Shared.SchemaDefinitions;

namespace Match;

public static class CCSGameRulesExtensions
{
    extension(CCSGameRules self)
    {
        public bool AreTeamsPlayingSwitchedSides()
        {
            return Natives.CCSGameRules_AreTeamsPlayingSwitchedSides.Call(self.Address) != 0;
        }

        public void HandleSwapTeams()
        {
            Natives.CCSGameRules_HandleSwapTeams.Call(self.Address);
        }

        public bool IsLastRoundBeforeHalfTime()
        {
            return Natives.CCSGameRules_IsLastRoundBeforeHalfTime.Call(self.Address) != 0;
        }

        public Team DetermineWinnerBySurvival()
        {
            var tHealths = GetAliveHealths(Runtime.Core.PlayerManager.GetT());
            var ctHealths = GetAliveHealths(Runtime.Core.PlayerManager.GetCT());
            int tAlive = tHealths.Count;
            int tHealth = tHealths.Sum();
            int ctAlive = ctHealths.Count;
            int ctHealth = ctHealths.Sum();
            if (ctAlive != tAlive)
            {
                var winner = ctAlive > tAlive ? Team.CT : Team.T;
                Runtime.Log(
                    $"Knife round winner determined by alive count: CT={ctAlive}, T={tAlive}, Winner={winner}"
                );
                return winner;
            }
            if (ctHealth != tHealth)
            {
                var winner = ctHealth > tHealth ? Team.CT : Team.T;
                Runtime.Log(
                    $"Knife round winner determined by health: CT={ctHealth}, T={tHealth}, Winner={winner}"
                );
                return winner;
            }
            var randomWinner = (Team)new Random().Next(2, 4);
            Runtime.Log($"Knife round winner determined randomly: {randomWinner}");
            return randomWinner;

            // Whoever took over a bot counts with its pawn, which must not count for the bot too.
            static List<int> GetAliveHealths(IEnumerable<IPlayer> players) =>
                [
                    .. players
                        .Select(player => player.GetControlledPawn())
                        .OfType<CCSPlayerPawn>()
                        .DistinctBy(pawn => pawn.Index)
                        .Select(pawn => pawn.Health)
                        .Where(health => health > 0),
                ];
        }
    }
}
