using UnityEngine;


[DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(PlayerController))]
public sealed class FootstepAudio : MonoBehaviour
{
    private const int StepsPerCycle = 2;
    private const float MinimumStepSpeed = 0.1f;
    private static readonly int WalkState = Animator.StringToHash("Walk");
    private static readonly int RunState = Animator.StringToHash("Run");

    [Header("Footsteps")]
    [SerializeField, Range(0f, 1f), Tooltip("Volume of individual walking and running steps.")]
    private float _footstepVolume = 0.45f;

    private AudioSource _footstepSource;
    private FootstepBank _walkSteps;
    private FootstepBank _runSteps;
    private Vector3 _previousPosition;
    private int _lastStep = -1;
    private int _lastGait;

    private Animator _animator;
    private PlayerController _player;

    private void Awake()
    {
        _player = GetComponent<PlayerController>();
        _animator = GetComponent<Animator>();
        _walkSteps = new FootstepBank(Resources.LoadAll<AudioClip>("Audio/Footsteps/Walk"));
        _runSteps = new FootstepBank(Resources.LoadAll<AudioClip>("Audio/Footsteps/Run"));
        _footstepSource = gameObject.AddComponent<AudioSource>();
        _footstepSource.playOnAwake = false;
    }

    private void OnEnable()
    {
        _previousPosition = transform.position;
        _lastStep = -1;
    }

    private void LateUpdate()
    {
        Vector3 delta = transform.position - _previousPosition;
        _previousPosition = transform.position;
        
        delta.y = 0f;
        
        if (!_player.isActiveAndEnabled || !_player.IsMoving)
        {
            if (!_player.isActiveAndEnabled && _lastStep >= 0)
                _footstepSource.Stop();
            
            _lastStep = -1;
            return;
        }

        float minimumDistance = MinimumStepSpeed * Time.deltaTime;
        if (delta.sqrMagnitude <= minimumDistance * minimumDistance) 
            return;

        // Sample after animation evaluation so direction blends share one step clock.
        var state = _animator.GetCurrentAnimatorStateInfo(0);
        int gait = state.shortNameHash;
        
        if (gait != WalkState && gait != RunState) 
            return;
        
        int step = Mathf.FloorToInt(state.normalizedTime * StepsPerCycle);
        if (_lastGait == gait && _lastStep == step) 
            return;

        _lastGait = gait;
        _lastStep = step;
        
        var clip = (gait == RunState ? _runSteps : _walkSteps).Next();
        
        if (clip) 
            _footstepSource.PlayOneShot(clip, _footstepVolume);
    }

    private void OnDisable()
    {
        if (_footstepSource) 
            _footstepSource.Stop();
    }

    private void OnDestroy()
    {
        if (_footstepSource) 
            Destroy(_footstepSource);
    }
    
}
