using System.Collections.Generic;
using UnityEngine;

public abstract class BattleAction
{
    
    public BattleUnit Caster;
    public List<BattleUnit> Targets;

    public abstract string Execute();
    
}
