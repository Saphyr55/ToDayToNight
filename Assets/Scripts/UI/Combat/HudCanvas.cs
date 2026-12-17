using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the combat overlay using reference pixels measured from the top left.
/// </summary>
internal sealed class HudCanvas
{
    private const int SortOrder = 5;
    private const float BarBorder = 1f;
    private static readonly Vector2 ReferenceSize = new(1280, 720);
    private static readonly Color OutlineColor = new Color32(0, 4, 10, 218);
    internal static readonly Color PanelColor = new Color32(8, 15, 25, 150);
    internal static readonly Color DividerColor = new Color32(220, 236, 255, 195);

    private readonly Font _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    internal RectTransform Root { get; }

    internal HudCanvas(Transform parent)
    {
        Root = CreateRect(parent, "Combat HUD", 0, 0, ReferenceSize.x, ReferenceSize.y);
        var canvas = Root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortOrder;

        var scaler = Root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Root.gameObject.AddComponent<GraphicRaycaster>();
    }

    internal Vector2 WorldToHud(Camera camera, Vector3 position)
    {
        Vector3 viewport = camera.WorldToViewportPoint(position);
        return new Vector2(viewport.x * Root.rect.width, (viewport.y - 1f) * Root.rect.height);
    }

    internal static RectTransform CreateRect(Transform parent, string name, float x, float y, float width, float height, float anchorX = 0f)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;

        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(anchorX, 1f);
        rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);

        return rect;
    }

    internal static Image CreatePanel(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var rect = CreateRect(parent, name, x, y, width, height);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal Text CreateLabel(Transform parent, string caption, float x, float y, float width, float height, int fontSize, bool isCentered = false)
    {
        var rect = CreateRect(parent, caption, x, y, width, height);

        var label = rect.gameObject.AddComponent<Text>();
        label.font = _font;
        label.fontSize = fontSize;
        label.alignment = isCentered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        label.raycastTarget = false;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = caption;

        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectDistance = new Vector2(1f, -1f);
        outline.effectColor = OutlineColor;

        return label;
    }

    internal static RectTransform CreateBar(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var track = CreatePanel(parent, name, x - BarBorder, y - BarBorder,
            width + 2 * BarBorder, height + 2 * BarBorder, PanelColor);
        return CreatePanel(track.transform, "Fill", BarBorder, BarBorder, width, height, color).rectTransform;
    }
    
}
