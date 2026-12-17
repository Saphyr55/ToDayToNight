using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tracks a combatant's floating health plate and optional party row.
/// </summary>
internal sealed class CombatStatusView
{
    private const float PlateWidth = 86f;
    private const float PlateHeight = 24f;
    private const float PlateMargin = 4f;
    private const float FeetGap = 3f;
    private const float RowWidth = 238f;
    private const float RowHeight = 68f;
    private const float RowSpacing = 76f;
    private const float RowTop = 12f;
    private const float RowLeft = -276f;
    private const float ActiveShift = 20f;
    private const float BarHeight = 5f;
    private static readonly Color PlateColor = new Color32(163, 247, 215, 255);
    private static readonly Color HealthColor = new Color32(92, 170, 104, 255);
    private static readonly Color ManaColor = new Color32(95, 160, 185, 255);
    private static readonly Color KnockoutColor = new Color32(255, 155, 150, 255);

    private readonly HudCanvas _canvas;
    private readonly Text _plateText;
    private readonly RectTransform _plateFill;
    private readonly RectTransform _row;
    private readonly GameObject _highlight;
    private readonly Text _name;
    private readonly Text _healthText;
    private readonly Text _manaText;
    private readonly RectTransform _healthFill;
    private readonly RectTransform _manaFill;
    private int _previousHealth;

    internal RectTransform Plate { get; }
    internal SpriteRenderer Sprite { get; private set; }

    internal CombatStatusView(HudCanvas canvas, int? partyIndex = null)
    {
        _canvas = canvas;
        
        Plate = HudCanvas.CreateRect(canvas.Root, "Vie en combat", 0, 0, PlateWidth, PlateHeight);
        _plateText = canvas.CreateLabel(Plate, "PV", 0, 0, PlateWidth, 18, 14, isCentered: true);
        _plateFill = HudCanvas.CreateBar(Plate, "Santé", 0, 20, PlateWidth, 3, PlateColor);
        
        if (!partyIndex.HasValue) 
            return;

        int index = partyIndex.Value;
        _row = HudCanvas.CreateRect(canvas.Root, $"Statut {index + 1}", RowLeft,
            RowTop + index * RowSpacing, RowWidth, RowHeight, anchorX: 1f);
        _highlight = CreateHighlight(_row);
        _name = canvas.CreateLabel(_row, "Nom", 10, 2, 210, 20, 17);

        canvas.CreateLabel(_row, "PV", 23, 22, 25, 15, 11);
        _healthText = canvas.CreateLabel(_row, "Vie", 47, 18, 140, 20, 16);
        _healthFill = HudCanvas.CreateBar(_row, "Santé", 23, 38, 199, BarHeight, HealthColor);

        canvas.CreateLabel(_row, "PM", 32, 44, 25, 15, 11);
        _manaText = canvas.CreateLabel(_row, "Magie", 56, 40, 140, 20, 16);
        _manaFill = HudCanvas.CreateBar(_row, "Mana", 32, 60, 190, BarHeight, ManaColor);
    }

    internal void Bind(BattleUnit unit, SpriteRenderer sprite, bool isActive)
    {
        Sprite = sprite;
        Plate.gameObject.SetActive(true);
        
        if (_row) 
            _row.gameObject.SetActive(true);
        
        Refresh(unit, isActive);
    }

    internal int Refresh(BattleUnit unit, bool isActive)
    {
        int damage = Mathf.Max(0, _previousHealth - unit.CurrentHP);
        
        _previousHealth = unit.CurrentHP;
        _plateText.text = $"{unit.CurrentHP} / {unit.Data.maxHP}";
        SetFill(_plateFill, unit.CurrentHP, unit.Data.maxHP);
        
        if (_row) 
            RefreshPartyRow(unit, isActive);
        
        return damage;
    }

    internal void PositionPlate(Camera camera)
    {
        if (!Sprite) 
            return;

        Bounds bounds = Sprite.bounds;
        var feet = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

        Vector2 position = _canvas.WorldToHud(camera, feet);
        float rightLimit = _canvas.Root.rect.width - PlateWidth - PlateMargin;
        float left = Mathf.Clamp(position.x - PlateWidth / 2f, PlateMargin, rightLimit);

        Plate.anchoredPosition = new Vector2(left, position.y - FeetGap);
    }

    private static GameObject CreateHighlight(Transform row)
    {
        var panel = HudCanvas.CreatePanel(row, "Tour actif", 0, 0, RowWidth, RowHeight, new Color32(5, 15, 32, 175));
        panel.gameObject.AddComponent<HudGradient>().BottomColor = new Color32(8, 21, 50, 82);

        HudCanvas.CreatePanel(panel.transform, "Top", 0, 0, RowWidth, 1, HudCanvas.DividerColor);
        HudCanvas.CreatePanel(panel.transform, "Bottom", 0, RowHeight - 1, RowWidth, 1, HudCanvas.DividerColor);

        return panel.gameObject;
    }

    private void RefreshPartyRow(BattleUnit unit, bool isActive)
    {
        _highlight.SetActive(isActive);
        float left = isActive ? RowLeft - ActiveShift : RowLeft;
        _row.anchoredPosition = new Vector2(left, _row.anchoredPosition.y);

        string suffix = unit.Guarding ? "   Garde" : string.Empty;
        if (!unit.IsAlive) 
            suffix = "   K.O.";

        _name.text = unit.Data.characterName + suffix;
        _name.color = unit.IsAlive ? Color.white : KnockoutColor;
        _healthText.text = _plateText.text;
        _manaText.text = $"{unit.CurrentMP} / {unit.Data.maxMP}";

        SetFill(_healthFill, unit.CurrentHP, unit.Data.maxHP);
        SetFill(_manaFill, unit.CurrentMP, unit.Data.maxMP);
    }

    private static void SetFill(RectTransform fill, int current, int maximum)
    {
        float fraction = current / (float)Mathf.Max(1, maximum);
        fill.localScale = new Vector3(fraction, 1f, 1f);
    }

}
