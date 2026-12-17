using UnityEngine;

public class AttackAction : BattleAction
{
    
    public override string Execute()
    {
        var target = Targets[0];
        int damage = Mathf.Max(1, Caster.Data.attack - target.Data.defense);
        damage = target.TakeDamage(damage);
        return $"{Caster.Data.characterName} attaque {target.Data.characterName} ({damage} dégâts)";
    }

}
