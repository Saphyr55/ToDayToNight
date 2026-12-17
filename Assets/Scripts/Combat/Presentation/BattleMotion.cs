using System.Collections;
using UnityEngine;


[RequireComponent(typeof(SpriteRenderer))]
public sealed class BattleMotion : MonoBehaviour
{

    private const float StepSpeed = 10f;
    private const float MinimumStepDuration = 0.35f;
    private const float MaximumStepDuration = 0.52f;
    private const float RunCycleDuration = 0.42f;

    [Header("Locomotion")]
    [SerializeField, Tooltip("Side walk cycle facing the enemy.")]
    private Sprite[] _walkFrames;

    [SerializeField, Tooltip("Side run cycle mirrored during escape.")]
    private Sprite[] _runFrames;
    private bool _isEscaping;
    private bool _initialFlipX;

    [Header("Battle poses")]
    [SerializeField] Sprite[] idle, attack, strike, guard, hurt, victory;
    [SerializeField] Sprite knockedOut;
    SpriteRenderer visual;
    Vector3 home, turnOffset;
    Color tint;
    float baseline, phase;
    BattleUnit unit;
    bool performing;
    Sprite neutral;

    public void Bind(BattleUnit actor)
    {
        unit = actor;
        visual = GetComponent<SpriteRenderer>();
        _initialFlipX = visual.flipX;
        _isEscaping = false;
        home = transform.localPosition;
        turnOffset = Vector3.zero;
        tint = visual.color;
        neutral = actor.IsPlayerControlled ? visual.sprite : null;
        baseline = visual.sprite.bounds.min.y;
        phase = transform.GetSiblingIndex() * 0.19f;
        performing = false;
    }

    public void ResetPose()
    {
        if (unit == null)
            return;

        StopAllCoroutines();

        transform.localPosition = home;
        visual.color = tint;
        visual.flipX = _initialFlipX;

        if (neutral)
            visual.sprite = neutral;

        unit = null;
    }

    void OnDisable() => ResetPose();

    void Pose(Sprite frame, Vector3 displacement)
    {
        if (frame)
        {
            visual.sprite = frame;
            displacement.y += (baseline - frame.bounds.min.y) * transform.lossyScale.y;
        }

        transform.position = transform.parent.TransformPoint(home) + displacement;
    }

    static Sprite Frame(Sprite[] frames, float progress)
    {
        if (frames == null || frames.Length == 0)
            return null;

        return frames[Mathf.Clamp((int)(progress * frames.Length), 0, frames.Length - 1)];
    }

    void Update()
    {
        if (unit == null || performing || !unit.IsAlive || !neutral) 
            return;
        
        if (_isEscaping)
        {
            float progress = Mathf.Repeat((Time.time + phase) / RunCycleDuration, 1f);
            Pose(Frame(_runFrames, progress), turnOffset);
            return;
        }

        var frames = unit.Guarding ? guard : idle;
        Pose(Frame(frames, Mathf.Repeat(Time.time + phase, 1f)), turnOffset);
    }

    /// <summary>
    /// Faces away from the enemy and runs at the current turn position.
    /// </summary>
    public void RunInPlace()
    {
        if (unit == null || !unit.IsPlayerControlled || !unit.IsAlive)
            return;

        _isEscaping = true;

        visual.flipX = !_initialFlipX;
    }

    public IEnumerator StepForward(Vector3 mark)
    {
        turnOffset = mark - transform.parent.TransformPoint(home);
        turnOffset.y = 0;

        yield return MoveTo(turnOffset);
    }

    IEnumerator MoveTo(Vector3 destination)
    {
        performing = true;

        var start = transform.position - transform.parent.TransformPoint(home);
        start.y = 0;

        float duration = Mathf.Clamp(Vector3.Distance(start, destination) / StepSpeed, MinimumStepDuration, MaximumStepDuration);
        bool isReturning = destination == Vector3.zero;
        for (float t = 0; t < 1; t += Time.deltaTime / duration)
        {
            var offset = Vector3.Lerp(start, destination, Mathf.SmoothStep(0, 1, t));
            Pose(Frame(_walkFrames, isReturning ? 1f - t : t), offset);
            yield return null;
        }

        Pose(unit.Guarding ? Frame(guard, 1) : neutral, destination);
        performing = false;
    }

    public IEnumerator Prepare(BattleAction action)
    {
        performing = true;
        if (!unit.IsPlayerControlled)
        {
            // Let the boss Animator run in place while the attack winds up.
            yield return new WaitForSeconds(0.41f);
            yield break;
        }

        bool defend = action is DefendAction;
        bool strong = action is SkillAction;
        var frames = defend ? guard : strong ? strike : attack;
        float duration = defend ? 0.22f : strong ? 0.58f : 0.41f;

        for (float t = 0; t < 1; t += Time.deltaTime / duration)
        {
            Pose(Frame(frames, t * 0.66f), turnOffset);
            yield return null;
        }
        
        Pose(Frame(frames, 0.67f), turnOffset);
    }

    public IEnumerator Recover(BattleAction action)
    {
        if (!unit.IsPlayerControlled)
        {
            performing = false;
            yield break;
        }

        var frames = action is DefendAction ? guard : action is SkillAction ? strike : attack;
        for (float t = 0; t < 1; t += Time.deltaTime / 0.28f)
        {
            Pose(Frame(frames, 0.67f + t * 0.33f), turnOffset);
            yield return null;
        }
        
        turnOffset = Vector3.zero;
        yield return MoveTo(turnOffset);
    }

    public void React() => StartCoroutine(Recoil());

    IEnumerator Recoil()
    {
        performing = true;
        var frames = unit.Guarding ? guard : hurt;
        
        for (float t = 0; t < 1; t += Time.deltaTime / 0.36f)
        {
            float push = Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)) * (unit.Guarding ? 0.08f : 0.32f);
            visual.color = Color.Lerp(new Color(1, 0.38f, 0.34f, tint.a), tint, Mathf.Min(1, t * 3));
            
            if (unit.IsPlayerControlled) 
                Pose(Frame(frames, t), Vector3.right * push);
            
            yield return null;
        }
        
        visual.color = tint;
        
        if (unit.IsPlayerControlled) 
            Pose(unit.IsAlive ? neutral : knockedOut, Vector3.zero);
        
        performing = false;
    }

    public void Celebrate() => StartCoroutine(Cheer());

    IEnumerator Cheer()
    {
        performing = true;
        for (float t = 0; t < 1; t += Time.deltaTime / 0.94f)
        {
            float jump = Mathf.Clamp01((t - 0.13f - phase * 0.25f) * 2.8f);
            
            Pose(Frame(victory, t), Vector3.up * (1.15f * jump * (1 - jump)));

            yield return null;
        }
        
        Pose(Frame(victory, 1), Vector3.zero);
    }
    
}
