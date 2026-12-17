using UnityEngine;

public class SkillAction : BattleAction
{
    
    public SkillData Skill;

    public override string Execute()
    {
        if (!Caster.SpendMP(Skill.mpCost))
            return $"{Caster.Data.characterName} n'a pas assez de PM !";

        string log = "";
        foreach (var target in Targets)
        {
            switch (Skill.skillType)
            {
                case SkillType.Heal:
                    target.Heal(Skill.power);
                    log += $"{Caster.Data.characterName} soigne {target.Data.characterName} ({Skill.power} PV). ";
                    break;

                case SkillType.Magical:
                    int magicDamage = Mathf.Max(1, Caster.Data.magicAttack + Skill.power - target.Data.magicDefense);
                    magicDamage = target.TakeDamage(magicDamage);
                    log += $"{target.Data.characterName} subit {magicDamage} dégâts magiques. ";
                    break;

                default:
                    int damage = Mathf.Max(1, Caster.Data.attack + Skill.power - target.Data.defense);
                    damage = target.TakeDamage(damage);
                    log += $"{target.Data.characterName} subit {damage} dégâts. ";
                    break;
            }
        }

        return log;
    }

}
