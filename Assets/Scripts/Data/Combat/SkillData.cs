using UnityEngine;


[CreateAssetMenu(fileName = "NewSkill", menuName = "RPG/Skill Data")]
public class SkillData : ScriptableObject
{
    public string skillName;
    [TextArea] 
    public string description;
    public Sprite icon;

    public int mpCost = 5;
    public int power = 20;
    public TargetType targetType = TargetType.SingleEnemy;
    public SkillType skillType = SkillType.Physical;

    [Header("Combat audio")]
    [Tooltip("Automatic uses magic for spells and healing, otherwise the caster's weapon.")]
    public WeaponSound weaponSound = WeaponSound.Automatic;

}
