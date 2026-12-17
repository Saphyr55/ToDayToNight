using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{

    private const string SprintActionName = "Sprint";
    private static readonly int IsRunning = Animator.StringToHash("IsRunning");
    private static readonly int IsWalking = Animator.StringToHash("IsWalking");
    private static readonly int InputY = Animator.StringToHash("InputY");
    private static readonly int InputX = Animator.StringToHash("InputX");
    private static readonly int LastInputX = Animator.StringToHash("LastInputX");
    private static readonly int LastInputY = Animator.StringToHash("LastInputY");

    private const float GroundDistance = 0.2f;

    [Header("Exploration")]
    [SerializeField, Tooltip("Movement input from the map containing Sprint.")]
    private InputActionReference moveAction;

    [SerializeField, Tooltip("Walking speed in world units per second.")]
    private float speed = 1.0f;

    [SerializeField, Min(1f), Tooltip("Speed multiplier while holding Sprint.")]
    private float _runMultiplier = 1.75f;

    public LayerMask terrainLayer;

    private Rigidbody _rigidbody;
    private Animator _animator;
    private SpriteRenderer _spriteRenderer;

    private Vector2 _moveDirection;
    private InputAction _sprintAction;
    private bool _isRunning;

    /// <summary>
    /// Indicates whether the player is requesting movement.
    /// </summary>
    public bool IsMoving => _moveDirection != Vector2.zero;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (moveAction == null || moveAction.action == null)
        {
            Debug.LogError("Missing movement action.", this);
            enabled = false;
            return;
        }
        _sprintAction = moveAction.action.actionMap?.FindAction(SprintActionName);
    }

    private void OnEnable()
    {
        moveAction.action.Enable();
        _sprintAction?.Enable();
    }

    private void OnDisable()
    {
        if (moveAction != null)
            moveAction.action?.Disable();

        _sprintAction?.Disable();
        StopMovementAnimation();
    }

    private void Update()
    {
        AnimateOnMove();
    }

    private void FixedUpdate()
    {
        float currentSpeed = _isRunning ? speed * _runMultiplier : speed;
        Vector3 velocity = new Vector3(_moveDirection.x, 0f, _moveDirection.y).normalized * currentSpeed;

        // Let the physics solver handle slopes and contacts when no ground mask is configured.
        if (!_rigidbody.isKinematic && terrainLayer.value == 0)
        {
            velocity.y = _rigidbody.linearVelocity.y;
            _rigidbody.linearVelocity = velocity;
            return;
        }

        Vector3 targetPosition = _rigidbody.position + velocity * Time.fixedDeltaTime;
        targetPosition.y = GetGroundHeight(targetPosition);

        _rigidbody.MovePosition(targetPosition);

    }

    private void AnimateOnMove()
    {
        _moveDirection = moveAction.action.ReadValue<Vector2>();

        bool isMoving = IsMoving;
        _isRunning = isMoving && _sprintAction != null && _sprintAction.IsPressed();
        _animator.SetBool(IsRunning, _isRunning);
        _animator.SetBool(IsWalking, isMoving);

        if (!isMoving)
            return;

        FlipSprite();
        SetMoveValuesAnimator();
    }

    private void FlipSprite()
    {
        if (_moveDirection.x > 0)
        {
            _spriteRenderer.flipX = true;
        }
        else if (_moveDirection.x < 0)
        {
            _spriteRenderer.flipX = false;
        }
    }

    private float GetGroundHeight(Vector3 fromPosition)
    {
        Vector3 castOrigin = fromPosition + Vector3.up;

        if (Physics.Raycast(castOrigin, Vector3.down, out RaycastHit hit, Mathf.Infinity, terrainLayer))
            return hit.point.y + GroundDistance;

        return fromPosition.y;
    }

    /// <summary>
    /// Clears locomotion before handing control to combat.
    /// </summary>
    public void StopMovementAnimation()
    {
        _moveDirection = Vector2.zero;
        _isRunning = false;

        if (_rigidbody && !_rigidbody.isKinematic && gameObject.activeInHierarchy)
            _rigidbody.linearVelocity = Vector3.up * _rigidbody.linearVelocity.y;

        if (!_animator)
            return;

        _animator.SetBool(IsRunning, false);
        _animator.SetBool(IsWalking, false);

        SetMoveValuesAnimator();
    }

    private void SetMoveValuesAnimator()
    {
        _animator.SetFloat(InputX, _moveDirection.x);
        _animator.SetFloat(InputY, _moveDirection.y);

        _animator.SetFloat(LastInputX, _moveDirection.x);
        _animator.SetFloat(LastInputY, _moveDirection.y);
    }

    private void OnTriggerEnter(Collider collider)
    {
        if (collider.gameObject.CompareTag("Boss"))
        {
            CombatSystem.Instance.StartCombat(collider.gameObject);
        }
    }

}
