using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(BattleManager), typeof(CombatHUD))]
public sealed class GameAudio : MonoBehaviour
{
    private const string MusicPath = "Audio/Music/";
    private const string EffectsPath = "Audio/SFX";

    [Header("Exploration")]
    [SerializeField, Tooltip("Reports when the player returns to exploration.")]
    private CombatSystem _combat;

    [Header("Mix")]
    [SerializeField, Range(0f, 1f), Tooltip("Exploration music level.")]
    private float _musicVolume = 0.35f;
    [SerializeField, Range(0f, 1f), Tooltip("Battle music level.")]
    private float _battleMusicVolume = 0.150f;
    [SerializeField, Range(0f, 1f), Tooltip("Command and combat effects level.")]
    private float _effectsVolume = 0.50f;

    private BattleSoundLibrary _sounds;
    private BattleManager _battle;
    private CombatHUD _hud;
    private AudioSource _world;
    private AudioSource _fight;
    private AudioSource _effects;
    private Coroutine _transition;

    private void Awake()
    {
        _battle = GetComponent<BattleManager>();
        _hud = GetComponent<CombatHUD>();
        _world = CreateSource(Resources.Load<AudioClip>(MusicPath + "World"));
        _fight = CreateSource(Resources.Load<AudioClip>(MusicPath + "Battle"));
        _effects = CreateSource(null);
        _sounds = new BattleSoundLibrary(Resources.LoadAll<AudioClip>(EffectsPath));
    }

    private void OnEnable()
    {
        if (_combat) 
            _combat.ExplorationResumed += EnterWorld;

        _hud.SelectionChanged += Select;
        _hud.CommandConfirmed += Confirm;
        _battle.BattleStarted += EnterBattle;
        _battle.ActionStarted += PlayAction;
        _battle.DamageApplied += Hit;
        _battle.OnEscape += Escape;
        _battle.OnVictory += Victory;
        _battle.OnDefeat += Defeat;

        EnterWorld();
    }

    private void OnDisable()
    {
        if (_combat)
        {
            _combat.ExplorationResumed -= EnterWorld;
        }

        if (_hud)
        {
            _hud.SelectionChanged -= Select;
            _hud.CommandConfirmed -= Confirm;
        }

        if (_battle)
        {
            _battle.BattleStarted -= EnterBattle;
            _battle.ActionStarted -= PlayAction;
            _battle.DamageApplied -= Hit;
            _battle.OnEscape -= Escape;
            _battle.OnVictory -= Victory;
            _battle.OnDefeat -= Defeat;
        }

        StopAllCoroutines();
        _transition = null;
        
        if (_world) 
            _world.Stop();
        
        if (_fight) 
            _fight.Stop();
        
        if (_effects) 
            _effects.Stop();
    }

    private void OnDestroy()
    {
        if (_world) 
            Destroy(_world);
        
        if (_fight) 
            Destroy(_fight);
        
        if (_effects) 
            Destroy(_effects);
    }

    private AudioSource CreateSource(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        
        source.playOnAwake = false;
        source.loop = clip != null;
        source.clip = clip;
        source.volume = 0f;

        return source;
    }

    /// <summary>
    /// Restores exploration music when the world camera takes over.
    /// </summary>
    private void EnterWorld() => SwitchMusic(_world, _fight, _musicVolume);

    private void EnterBattle() => SwitchMusic(_fight, _world, _battleMusicVolume);

    private void SwitchMusic(AudioSource incoming, AudioSource outgoing, float volume)
    {
        if (_transition != null) 
            StopCoroutine(_transition);
        
        _transition = StartCoroutine(MusicCrossfade.Play(incoming, outgoing, volume));
    }

    private void PlayAction(BattleAction action) => PlayEffect(_sounds.FindAction(action));
    private void Select() => PlayEffect("Select");
    private void Confirm() => PlayEffect("Confirm");
    private void Hit() => PlayEffect("Hit");
    private void Escape() => PlayEffect("Escape");
    private void Victory() => PlayEffect("Victory");
    private void Defeat() => PlayEffect("Defeat");

    private void PlayEffect(string key) => PlayEffect(_sounds.Find(key));

    private void PlayEffect(AudioClip clip)
    {
        if (!clip) 
            return;
        
        _effects.volume = _effectsVolume;
        _effects.PlayOneShot(clip);
    }
}
