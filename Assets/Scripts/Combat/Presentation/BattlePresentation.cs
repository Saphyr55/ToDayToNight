using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the scene bindings for one encounter, independently of unit statistics.
/// </summary>
internal sealed class BattlePresentation
{
    private const float FrontOffset = 1.6f;
    private readonly Dictionary<BattleUnit, BattleMotion> _motions = new Dictionary<BattleUnit, BattleMotion>();
    private readonly Dictionary<BattleUnit, SpriteRenderer> _sprites = new Dictionary<BattleUnit, SpriteRenderer>();

    internal void Bind(BattleUnit unit, Transform root)
    {
        if (!root) 
            return;
        
        _sprites[unit] = root.GetComponentInChildren<SpriteRenderer>();
        var motion = root.GetComponentInChildren<BattleMotion>();
        if (!motion) 
            return;
        
        _motions[unit] = motion;
        motion.Bind(unit);
    }

    internal BattleMotion MotionFor(BattleUnit unit) => _motions.TryGetValue(unit, out var motion) ? motion : null;

    internal SpriteRenderer SpriteFor(BattleUnit unit) => _sprites.TryGetValue(unit, out var sprite) ? sprite : null;

    internal Vector3 FrontPosition()
    {
        float left = float.PositiveInfinity;
        float depth = 0f;
        int count = 0;
        
        foreach (var pair in _sprites)
        {
            if (!pair.Key.IsPlayerControlled || !pair.Value) continue;
            Vector3 position = pair.Value.transform.position;
            left = Mathf.Min(left, position.x);
            depth += position.z;
            count++;
        }

        return count == 0 ? Vector3.zero : new Vector3(left - FrontOffset, 0f, depth / count);
    }

    internal void Clear()
    {
        foreach (var motion in _motions.Values)
        {
            if (motion) 
                motion.ResetPose();            
        }
        
        _motions.Clear();
        _sprites.Clear();
    }
}
