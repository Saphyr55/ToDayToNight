using UnityEngine;
using System.Collections.Generic;


[CreateAssetMenu(fileName = "NewCharacter", menuName = "RPG/Character Data")]
public class CharacterData : ScriptableObject
{
    [Header("Identité")]
    public string characterName;
    public Sprite battleSprite;      
    public Sprite portrait; 

    [Header("Statistiques de base")]
    public int maxHP = 100;
    public int maxMP = 30;
    public int attack = 10;
    public int defense = 8;
    public int magicAttack = 10;
    public int magicDefense = 8;
    public int speed = 10;

    [Header("Combat audio")]
    [Tooltip("Default sound for attacks and physical skills. Automatic uses generic clips.")]
    public WeaponSound weaponSound;

    [Header("Compétences connues")]
    public List<SkillData> knownSkills = new List<SkillData>();

    [Header("IA / récompenses (ennemis uniquement)")]
    public bool isEnemy = false;
    public int expReward = 0;
    public int goldReward = 0;
}
