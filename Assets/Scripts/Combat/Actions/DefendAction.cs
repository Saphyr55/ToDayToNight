using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class DefendAction : BattleAction
{
    
    public override string Execute()
    {
        Caster.Guarding = true;
        return $"{Caster.Data.characterName} se met en garde.";
    }

}
