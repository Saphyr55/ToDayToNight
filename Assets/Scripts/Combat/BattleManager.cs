using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;


/// <summary>Coordinates turn phases, commands, animation timing and battle notifications.</summary>
public class BattleManager : MonoBehaviour
{
    private const float StartDelay = 0.5f;
    private const float VictoryDelay = 1.1f;
    private const float RecoveryDelay = 0.42f;
    private const float UnanimatedDelay = 1f;

    [Header("Standalone battle teams")]
    public List<CharacterData> playerCharacters;
    public List<CharacterData> enemyCharacters;

    private List<BattleUnit> _playerParty = new List<BattleUnit>();
    private List<BattleUnit> _enemyParty = new List<BattleUnit>();

    internal BattlePresentation Presentation { get; } = new();

    public BattleState State { get; private set; }
    public IReadOnlyList<BattleUnit> Heroes => _playerParty;
    public IReadOnlyList<BattleUnit> Enemies => _enemyParty;
    public IReadOnlyList<BattleUnit> TurnOrder { get; private set; }
    public int Round { get; private set; }
    public BattleUnit Current { get; private set; }

    public event Action<BattleUnit> OnUnitTurnStarted;
    public event Action<string> OnActionResolved;
    public event Action OnVictory;
    public event Action OnDefeat;
    public event Action OnEscape;
    public event Action BattleStarted;
    public event Action<BattleAction> ActionStarted;
    public event Action DamageApplied;
    private Coroutine runningBattle;

    private BattleAction pendingPlayerAction;

    void Start()
    {
        if (playerCharacters.Count > 0 && enemyCharacters.Count > 0)
            StartBattle(playerCharacters, enemyCharacters);
    }

    /// <summary>Starts a new encounter with fresh unit state.</summary>
    public void StartBattle(List<CharacterData> playerChars, List<CharacterData> enemyChars)
    {
        Presentation.Clear();
        _playerParty.Clear();
        _enemyParty.Clear();

        foreach (var data in playerChars)
            _playerParty.Add(new BattleUnit(data, true));

        foreach (var data in enemyChars)
            _enemyParty.Add(new BattleUnit(data, false));

        BattleStarted?.Invoke();
        runningBattle = StartCoroutine(RunBattle());
    }

    IEnumerator RunBattle()
    {
        State = BattleState.Start;
        Round = 0;

        yield return new WaitForSeconds(StartDelay);

        while (true)
        {
            Round++;
            TurnOrder = BattleRules.TurnOrder(_playerParty, _enemyParty);

            foreach (var unit in TurnOrder)
            {
                if (!unit.IsAlive) 
                    continue;

                Current = unit;
                unit.Guarding = false;
                pendingPlayerAction = null;

                var motion = Presentation.MotionFor(unit);
                if (unit.IsPlayerControlled && motion)
                    yield return motion.StepForward(Presentation.FrontPosition());

                State = unit.IsPlayerControlled ? BattleState.SelectAction : BattleState.ExecuteTurn;
                OnUnitTurnStarted?.Invoke(unit);
                BattleAction action;

                if (unit.IsPlayerControlled)
                {
                    yield return new WaitUntil(() => pendingPlayerAction != null);
                    action = pendingPlayerAction;
                }
                else
                {
                    action = ChooseEnemyAction(unit);
                }

                State = BattleState.ExecuteTurn;
                ActionStarted?.Invoke(action);
                
                if (motion) 
                    yield return motion.Prepare(action);
                
                ResolveAction(action);
                
                if (motion) 
                    yield return motion.Recover(action);
                
                yield return new WaitForSeconds(motion ? RecoveryDelay : UnanimatedDelay);

                State = BattleRules.Outcome(_playerParty, _enemyParty);
                if (State != BattleState.ExecuteTurn)
                {

                    if (State == BattleState.Victory)
                    {
                        foreach (var hero in _playerParty)
                        {
                            var heroMotion = Presentation.MotionFor(hero);
                            if (hero.IsAlive && heroMotion) 
                                heroMotion.Celebrate();
                        }
                        
                        yield return new WaitForSeconds(VictoryDelay);
                        OnVictory?.Invoke();
                    }
                    else
                    {
                        OnDefeat?.Invoke();
                    }

                    yield break;
                }
            }
        }
    }

    /// <summary>
    /// Queues one command for the active hero.
    /// </summary>
    public void SubmitPlayerAction(BattleAction action)
    {
        if (State == BattleState.SelectAction && pendingPlayerAction == null && action?.Caster == Current)
            pendingPlayerAction = action;
    }

    /// <summary>
    /// Cancels a pending turn while the player is choosing a command.
    /// </summary>
    public void Escape()
    {
        if (State != BattleState.SelectAction || pendingPlayerAction != null) 
            return;

        StopCoroutine(runningBattle);
        State = BattleState.Escaped;
        OnEscape?.Invoke();
    }

    private BattleAction ChooseEnemyAction(BattleUnit enemy)
    {
        var aliveTargets = _playerParty.Where(u => u.IsAlive).ToList();
        var target = aliveTargets[UnityEngine.Random.Range(0, aliveTargets.Count)];
        return new AttackAction
        {
            Caster = enemy,
            Targets = new List<BattleUnit>
            {
                target
            }
        };
    }

    private void ResolveAction(BattleAction action)
    {
        var targets = action.Targets;
        var before = targets?.Select(target => target.CurrentHP).ToArray() ?? Array.Empty<int>();
        
        string log = action.Execute();

        bool hasDamage = false;

        for (int i = 0; i < before.Length; i++)
        {
            if (targets[i].CurrentHP >= before[i])
                continue;

            hasDamage = true;

            var motion = Presentation.MotionFor(targets[i]);
            if (motion) 
                motion.React();

        }
        
        if (hasDamage) 
            DamageApplied?.Invoke();
        
        OnActionResolved?.Invoke(log);
    }

}
