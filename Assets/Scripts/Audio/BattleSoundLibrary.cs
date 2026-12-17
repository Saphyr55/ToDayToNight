using System.Collections.Generic;
using UnityEngine;


internal sealed class BattleSoundLibrary
{

    private readonly Dictionary<string, AudioClip> _clips = new();

    internal BattleSoundLibrary(IEnumerable<AudioClip> clips)
    {
        foreach (var clip in clips)
        {
            if (clip)
                _clips[clip.name] = clip;
        }
    }

    internal AudioClip Find(string key) => _clips.TryGetValue(key, out var clip) ? clip : null;

    internal AudioClip FindAction(BattleAction action)
    {
        if (action is DefendAction)
            return Find("Guard");

        bool isSkill = action is SkillAction;

        string key = GetWeaponClipKey(ResolveWeaponSound(action), isSkill);

        return key != null && _clips.TryGetValue(key, out var clip) ? clip : Find(isSkill ? "Skill" : "Attack");
    }

    private static WeaponSound ResolveWeaponSound(BattleAction action)
    {
        if (action is SkillAction skillAction && skillAction.Skill)
        {
            var skill = skillAction.Skill;
            
            if (skill.weaponSound != WeaponSound.Automatic) 
                return skill.weaponSound;
            
            if (skill.skillType is SkillType.Magical or SkillType.Heal) 
                return WeaponSound.Magic;
        }

        var caster = action.Caster?.Data;
        return caster ? caster.weaponSound : WeaponSound.Automatic;
    }

    private static string GetWeaponClipKey(WeaponSound sound, bool isSkill)
    {
        return sound switch
        {
            WeaponSound.Sword => isSkill ? "Skill_Sword" : "Attack_Sword",
            WeaponSound.Staff => isSkill ? "Skill_Staff" : "Attack_Staff",
            WeaponSound.Magic => isSkill ? "Skill_Magic" : "Attack_Magic",
            _ => null
        };
    }
    
}
