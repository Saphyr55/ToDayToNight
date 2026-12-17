using UnityEngine;

/// <summary>
/// Tracks a combatant's health, resources and guard state for one battle.
/// </summary>
public class BattleUnit
{
    public CharacterData Data { get; private set; }
    public int CurrentHP { get; private set; }
    public int CurrentMP { get; private set; }
    public bool IsPlayerControlled { get; private set; }

    public bool IsAlive => CurrentHP > 0;

    public BattleUnit(CharacterData data, bool isPlayerControlled)
    {
        Data = data;
        IsPlayerControlled = isPlayerControlled;
        CurrentHP = data.maxHP;
        CurrentMP = data.maxMP;
    }

    public bool Guarding { get; set; }

    public int TakeDamage(int amount)
    {
        int damage = Mathf.Clamp(Guarding ? (amount + 1) / 2 : amount, 0, CurrentHP);
        CurrentHP -= damage;
        return damage;
    }

    public void Heal(int amount)
    {
        CurrentHP = Mathf.Min(Data.maxHP, CurrentHP + amount);
    }

    public bool SpendMP(int amount)
    {
        if (CurrentMP < amount) return false;
        CurrentMP -= amount;
        return true;
    }
    
}
