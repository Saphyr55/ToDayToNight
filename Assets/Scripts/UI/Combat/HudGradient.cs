using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Blends the panel's original top color into a second color at its lower edge.
/// </summary>
public sealed class HudGradient : BaseMeshEffect
{
    private const float VerticalMidpoint = 0.5f;

    [Header("Panel gradient")]
    [UnityEngine.Serialization.FormerlySerializedAs("bottom")]
    [SerializeField, Tooltip("Tint applied to the bottom vertices of the panel.")]
    private Color _bottomColor;

    internal Color BottomColor
    {
        set
        {
            if (_bottomColor == value)
                return;

            _bottomColor = value;

            if (graphic)
                graphic.SetVerticesDirty();
        }
    }

    /// <summary>
    /// Colors the lower vertices before the canvas interpolates their tint.
    /// </summary>
    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive())
            return;

        var vertex = new UIVertex();

        for (int index = 0; index < mesh.currentVertCount; index++)
        {
            mesh.PopulateUIVertex(ref vertex, index);

            if (vertex.uv0.y >= VerticalMidpoint)
                continue;

            vertex.color = _bottomColor;
            mesh.SetUIVertex(vertex, index);
        }
    }
    
}
