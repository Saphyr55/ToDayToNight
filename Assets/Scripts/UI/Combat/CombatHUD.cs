using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Connects battle events to the combat overlay and submits the player's commands.
/// </summary>
[RequireComponent(typeof(BattleManager))]
public sealed class CombatHUD : MonoBehaviour
{
    private const float ResultDuration = 1.4f;
    private const float BannerWidth = 564f;
    private const float BannerHeight = 42f;
    private const float DamageWidth = 120f;
    private const float DamageStartHeight = 30f;
    private const float DamageRise = 48f;
    private const float DamageSpeed = 1.35f;
    private const float FadeStart = 0.6f;

    private BattleManager _battle;
    private Camera _camera;
    private HudCanvas _canvas;
    private CombatCommandMenu _menu;
    private CombatStatusView[] _heroes;
    private CombatStatusView _boss;
    private CombatStatusView _activeHero;
    private RectTransform _banner;
    private Text _message;
    private SkillData _skill;
    private Coroutine _closing;

    /// <summary>
    /// Raised when the player moves to another command.
    /// </summary>
    public event Action SelectionChanged;

    /// <summary>
    /// Raised when the player accepts an available command.
    /// </summary>
    public event Action CommandConfirmed;

    private void Awake()
    {
        _battle = GetComponent<BattleManager>();
        _camera = Camera.main;
    }

    private void OnEnable()
    {
        _battle.OnUnitTurnStarted += ShowTurn;
        _battle.OnActionResolved += ShowResolution;
        _battle.OnVictory += ShowVictory;
        _battle.OnDefeat += ShowDefeat;
        _battle.OnEscape += Hide;
    }

    private void OnDisable()
    {
        _battle.OnUnitTurnStarted -= ShowTurn;
        _battle.OnActionResolved -= ShowResolution;
        _battle.OnVictory -= ShowVictory;
        _battle.OnDefeat -= ShowDefeat;
        _battle.OnEscape -= Hide;
        Hide();
    }

    private void Update()
    {
        if (_menu != null && _menu.UpdateSelection())
            SelectionChanged?.Invoke();
    }

    private void LateUpdate()
    {
        if (_canvas == null || !_canvas.Root.gameObject.activeSelf || _closing != null)
            return;

        if (!_camera)
            return;

        _boss.PositionPlate(_camera);

        foreach (var hero in _heroes)
            hero.PositionPlate(_camera);

        if (_menu.IsOpen && _activeHero != null)
            _menu.PositionBelow(_activeHero.Plate, _heroes);
    }

    private void Build()
    {
        _canvas = new HudCanvas(transform);
        _boss = new CombatStatusView(_canvas);
        _heroes = new CombatStatusView[_battle.Heroes.Count];

        for (int index = 0; index < _heroes.Length; index++)
            _heroes[index] = new CombatStatusView(_canvas, index);

        _menu = new CombatCommandMenu(_canvas, ChooseCommand);

        _banner = HudCanvas.CreateRect(_canvas.Root, "Résolution", -BannerWidth / 2f, 34,
            BannerWidth, BannerHeight, anchorX: 0.5f);

        _message = _canvas.CreateLabel(_banner, "Action", 0, 0,
            BannerWidth, BannerHeight, 21, isCentered: true);
    }

    private void ShowTurn(BattleUnit unit)
    {
        if (_canvas == null)
            Build();

        CancelClosing();

        _camera = Camera.main;
        _canvas.Root.gameObject.SetActive(true);
        _banner.gameObject.SetActive(false);

        BindCombatants(unit);

        if (!unit.IsPlayerControlled)
        {
            _menu.Close();
            return;
        }

        _skill = unit.Data.knownSkills.FirstOrDefault(skill =>
        {
            return skill && skill.targetType == TargetType.SingleEnemy;
        });

        _menu.Open(_skill, unit.CurrentMP);
    }

    private void BindCombatants(BattleUnit current)
    {
        _activeHero = null;
        for (int index = 0; index < _heroes.Length; index++)
        {
            BattleUnit hero = _battle.Heroes[index];
            _heroes[index].Bind(hero, _battle.Presentation.SpriteFor(hero), hero == current);
            
            if (hero == current) 
                _activeHero = _heroes[index];
        }

        BattleUnit boss = _battle.Enemies[0];
        _boss.Bind(boss, _battle.Presentation.SpriteFor(boss), boss == current);
    }

    private void ChooseCommand(CombatCommand command)
    {
        CommandConfirmed?.Invoke();
        _menu.Close();

        if (command == CombatCommand.Escape)
        {
            _battle.Escape();
            return;
        }

        BattleAction action = command switch
        {
            CombatCommand.Attack => new AttackAction(),
            CombatCommand.Skill => new SkillAction { Skill = _skill },
            CombatCommand.Defend => new DefendAction(),
            _ => throw new ArgumentOutOfRangeException(nameof(command))
        };

        action.Caster = _battle.Current;
        BattleUnit target = command == CombatCommand.Defend
            ? action.Caster
            : _battle.Enemies.First(enemy => enemy.IsAlive);

        action.Targets = new List<BattleUnit> { target };
        _battle.SubmitPlayerAction(action);
    }

    private void ShowResolution(string text)
    {
        for (int index = 0; index < _heroes.Length; index++)
            RefreshAfterAction(_heroes[index], _battle.Heroes[index]);

        RefreshAfterAction(_boss, _battle.Enemies[0]);

        _message.text = text;
        _banner.gameObject.SetActive(true);
    }

    private void RefreshAfterAction(CombatStatusView view, BattleUnit unit)
    {
        int damage = view.Refresh(unit, unit == _battle.Current);

        if (damage > 0 && view.Sprite && _camera)
            StartCoroutine(FloatDamage(view.Sprite.bounds, damage));
    }

    private IEnumerator FloatDamage(Bounds bounds, int amount)
    {
        var head = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

        Vector2 start = _canvas.WorldToHud(_camera, head);

        var label = _canvas.CreateLabel(_canvas.Root, amount.ToString(), 0, 0, DamageWidth, 56, 36, isCentered: true);

        for (float progress = 0; progress < 1f; progress += Time.deltaTime * DamageSpeed)
        {
            float height = DamageStartHeight + DamageRise * progress;
            label.rectTransform.anchoredPosition = start + new Vector2(-DamageWidth / 2f, height);

            float fade = Mathf.InverseLerp(FadeStart, 1f, progress);
            label.canvasRenderer.SetAlpha(1f - Mathf.SmoothStep(0f, 1f, fade));

            yield return null;
        }

        Destroy(label.gameObject);
    }

    private void ShowVictory() => _closing = StartCoroutine(ShowResult("Victoire"));
    private void ShowDefeat() => _closing = StartCoroutine(ShowResult("Défaite"));

    private IEnumerator ShowResult(string title)
    {
        _menu.Close();

        foreach (Transform child in _canvas.Root)
            child.gameObject.SetActive(child == _banner);

        _message.text = title;

        yield return new WaitForSecondsRealtime(ResultDuration);

        _canvas.Root.gameObject.SetActive(false);
        _closing = null;
    }

    private void CancelClosing()
    {
        if (_closing == null)
            return;

        StopCoroutine(_closing);
        _closing = null;
    }

    private void Hide()
    {
        CancelClosing();
        if (_canvas == null || !_canvas.Root)
            return;

        _menu.Close();
        _canvas.Root.gameObject.SetActive(false);
    }

}
