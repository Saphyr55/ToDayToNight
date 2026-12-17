using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Coordinates exploration and battle transitions.
/// </summary>
public class CombatSystem : MonoBehaviour
{
    public static CombatSystem Instance { get; private set; }
    
    /// <summary>
    /// Raised after exploration controls and camera have been restored.
    /// </summary>
    public event Action ExplorationResumed;

    [SerializeField]
    private PlayerController player;

    [SerializeField]
    private GameObject explorationCamera;

    [SerializeField]
    private BattleManager battleManager;

    [Header("Player party")]
    [SerializeField]
    private List<CharacterData> playerParty;

    [SerializeField] 
    private GameObject battleParty;
    
    [Header("Escape")]
    [SerializeField, Min(0f), Tooltip("Seconds to run in place before fading to black.")]
    private float _escapeRunDuration = 1f;

    private GameObject currentBoss;
    private Vector3 bossWorldPosition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;

        if (battleManager != null)
        {
            battleManager.OnVictory += HandleBattleEnd;
            battleManager.OnDefeat += HandleBattleEnd;
            battleManager.OnEscape += HandleEscape;
        }
    }

    private void OnDestroy()
    {
        if (Instance != this) 
            return;
        
        Instance = null;
        if (!battleManager)
            return;
        
        battleManager.OnVictory -= HandleBattleEnd;
        battleManager.OnDefeat -= HandleBattleEnd;
        battleManager.OnEscape -= HandleEscape;
    }

    public void StartCombat(GameObject boss)
    {
        if (currentBoss != null) return;

        var encounter = boss.GetComponent<BossEncounter>();

        if (encounter == null || encounter.combatZone == null)
        {
            Debug.LogWarning($"{boss.name} has no combat zone.", boss);
            return;
        }

        if (player == null || battleParty == null || battleManager == null ||
            encounter.bossData == null || ScreenFader.Instance == null ||
            encounter.combatZone.playerSpawnPoint == null || encounter.combatZone.bossSpawnPoint == null)
        {
            Debug.LogError("Incomplete battle configuration.", this);
            return;
        }

        player.enabled = false;

        currentBoss = boss;
        bossWorldPosition = boss.transform.position;
        CombatZone zone = encounter.combatZone;

        StartCoroutine(ScreenFader.Instance.FadeTransition(() =>
        {
            player.gameObject.SetActive(false);
            battleParty.transform.position = zone.playerSpawnPoint.position;
            battleParty.SetActive(true);
            boss.transform.position = zone.bossSpawnPoint.position + Vector3.up * bossWorldPosition.y;

            if (explorationCamera != null) 
                explorationCamera.SetActive(false);

            if (zone.battleCamera != null) 
                zone.battleCamera.SetActive(true);

            battleManager.StartBattle(playerParty, new List<CharacterData> { encounter.bossData });

            for (int i = 0; i < battleManager.Heroes.Count && i < battleParty.transform.childCount; i++)
                battleManager.Presentation.Bind(battleManager.Heroes[i], battleParty.transform.GetChild(i));

            battleManager.Presentation.Bind(battleManager.Enemies[0], boss.transform);
        }));
    }

    private void HandleEscape() => StartCoroutine(EscapeToWorld());

    private IEnumerator EscapeToWorld()
    {
        foreach (BattleUnit hero in battleManager.Heroes)
        {
            BattleMotion  motion = battleManager.Presentation.MotionFor(hero);
            if (motion) 
                motion.RunInPlace();
        }

        yield return new WaitForSeconds(_escapeRunDuration);
        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeTransition(EndCombat);
        else
            EndCombat();
    }

    private void HandleBattleEnd() => EndCombat();

    public void EndCombat()
    {
        battleParty.SetActive(false);
        battleManager.Presentation.Clear();

        if (currentBoss != null)
        {
            currentBoss.transform.position = bossWorldPosition;

            // Resume outside the trigger to avoid an immediate rematch.
            Vector3 away = Vector3.ProjectOnPlane(player.transform.position - bossWorldPosition, Vector3.up);
            if (away.sqrMagnitude < 0.0001f) 
                away = Vector3.right;

            player.transform.position = new Vector3(bossWorldPosition.x, player.transform.position.y, bossWorldPosition.z) + away.normalized * 1.5f;

            var zone = currentBoss.GetComponent<BossEncounter>()?.combatZone;
            if (zone != null && zone.battleCamera != null)
                zone.battleCamera.SetActive(false);
        }

        player.gameObject.SetActive(true);
        player.enabled = true;
        
        if (explorationCamera != null) 
            explorationCamera.SetActive(true);

        currentBoss = null;
        ExplorationResumed?.Invoke();
    }

}
