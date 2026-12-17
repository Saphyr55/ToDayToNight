using UnityEngine;
using UnityEngine.Rendering;


[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class VillageOcclusion : MonoBehaviour
{
    private const float RestoreMargin = 0.2f;
    private const float PlayerClearance = 1.15f;

    [Header("Exploration")]
    [SerializeField, Tooltip("Output camera driven by Cinemachine.")]
    private Camera _camera;
    
    [SerializeField, Tooltip("World player disabled during battle.")]
    private PlayerController _player;

    private MeshRenderer[] _houses;
    private ShadowCastingMode[] _originalModes;
    private bool[] _isHidden;

    private void Awake()
    {
        _houses = GetComponentsInChildren<MeshRenderer>(true);
        _originalModes = new ShadowCastingMode[_houses.Length];
        _isHidden = new bool[_houses.Length];

        for (int i = 0; i < _houses.Length; i++)
            _originalModes[i] = _houses[i].shadowCastingMode;
    }

    private void LateUpdate()
    {
        if (!_camera || !_player || !_player.isActiveAndEnabled)
        {
            RestoreHouses();
            return;
        }

        Vector3 cameraPosition = _camera.transform.position;
        Vector3 toPlayer = _player.transform.position - cameraPosition;
        float distance = toPlayer.magnitude;
        if (distance <= PlayerClearance) 
            return;

        // Stop short of the player so standing under a front eave keeps the facade visible.
        Vector3 end = cameraPosition + toPlayer * (1f - PlayerClearance / distance);
        for (int i = 0; i < _houses.Length; i++)
        {
            var house = _houses[i];
            if (!house) 
                continue;
            
            float margin = _isHidden[i] ? RestoreMargin : 0f;
            SetHidden(i, BlocksView(house, cameraPosition, end, _camera.nearClipPlane, margin));
        }
    }

    private void OnDisable() => RestoreHouses();

    private static bool BlocksView(Renderer house, Vector3 start, Vector3 end, float nearClip, float margin)
    {
        // Test in house space to avoid hiding rotated houses at empty corners.
        Matrix4x4 worldToLocal = house.worldToLocalMatrix;
        Vector3 origin = worldToLocal.MultiplyPoint3x4(start);
        Vector3 segment = worldToLocal.MultiplyVector(end - start);

        Bounds bounds = house.localBounds;
        bounds.Expand(2f * margin);

        if (bounds.IntersectRay(new Ray(origin, segment), out float hit) && hit <= segment.magnitude)
            return true;

        // A ray starting inside a building can miss its entrance surface.
        return bounds.SqrDistance(origin) <= nearClip * nearClip;
    }

    private void SetHidden(int index, bool isHidden)
    {
        if (_isHidden[index] == isHidden || !_houses[index]) 
            return;

        _houses[index].shadowCastingMode = isHidden ? ShadowCastingMode.ShadowsOnly : _originalModes[index];
        _isHidden[index] = isHidden;
    }

    private void RestoreHouses()
    {
        if (_houses == null) 
            return;

        for (int i = 0; i < _houses.Length; i++) 
            SetHidden(i, false);
    }
}
