using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Evaluates turn order and outcomes without accessing scene objects.
/// </summary>
internal static class BattleRules
{

    internal static IReadOnlyList<BattleUnit> TurnOrder(IEnumerable<BattleUnit> heroes, IEnumerable<BattleUnit> enemies)
    {
        return heroes.Concat(enemies)
            .Where(unit => unit.IsAlive)
            .OrderByDescending(unit => unit.Data.speed)
            .ToList();
    }

    internal static BattleState Outcome(IEnumerable<BattleUnit> heroes, IEnumerable<BattleUnit> enemies)
    {
        if (!enemies.Any(unit => unit.IsAlive)) 
            return BattleState.Victory;
        
        if (!heroes.Any(unit => unit.IsAlive)) 
            return BattleState.Defeat;
        
        return BattleState.ExecuteTurn;
    }

}
