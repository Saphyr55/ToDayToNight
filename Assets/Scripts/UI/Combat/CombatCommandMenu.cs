using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal enum CombatCommand
{
    Attack,
    Skill,
    Defend,
    Escape
}

/// <summary>
/// Handles command selection, input feedback and placement below the active hero.
/// </summary>
internal sealed class CombatCommandMenu
{

    private const float RowHeight = 30f;
    private const float ButtonWidth = 194f;
    private const float ButtonHeight = RowHeight - 1f;
    private const float InactiveIndent = 9f;
    private const float MenuWidth = 204f;
    private const float ScreenMargin = 12f;
    private const float PlateGap = 16f;
    private static readonly Color SelectedTop = new Color32(45, 83, 139, 245);
    private static readonly Color SelectedBottom = new Color32(6, 12, 25, 250);
    private static readonly Color InactiveTop = new Color32(25, 33, 45, 128);

    private readonly HudCanvas _canvas;
    private readonly RectTransform _panel;
    private readonly Text _cost;
    private readonly Button[] _buttons;
    private readonly HudGradient[] _gradients;
    private readonly Action<CombatCommand> _onChosen;
    private int _selectedIndex;

    internal bool IsOpen => _panel.gameObject.activeSelf;

    internal CombatCommandMenu(HudCanvas canvas, Action<CombatCommand> onChosen)
    {
        _canvas = canvas;
        _onChosen = onChosen;
        int count = Enum.GetValues(typeof(CombatCommand)).Length;
        _buttons = new Button[count];
        _gradients = new HudGradient[count];
        _panel = HudCanvas.CreateRect(canvas.Root, "Commandes", 0, 0, MenuWidth, count * RowHeight);

        CreateButton(CombatCommand.Attack, "Attaquer");
        CreateButton(CombatCommand.Skill, "Frappe");
        CreateButton(CombatCommand.Defend, "Défendre");
        CreateButton(CombatCommand.Escape, "Fuir");

        var skillButton = _buttons[(int)CombatCommand.Skill];
        _cost = canvas.CreateLabel(skillButton.transform, "PM", 134, 0, 56, ButtonHeight, 14);
    }

    internal void Open(SkillData skill, int currentMana)
    {
        _panel.gameObject.SetActive(true);

        bool canUseSkill = skill && currentMana >= skill.mpCost;
        
        _buttons[(int)CombatCommand.Skill].interactable = canUseSkill;
        _cost.text = skill ? $"{skill.mpCost} PM" : "—";
        _cost.color = canUseSkill ? Color.white : Color.gray;

        int initialIndex = (int)CombatCommand.Attack;

        _buttons[initialIndex].Select();
        
        Highlight(initialIndex);
    }

    internal void Close() => _panel.gameObject.SetActive(false);

    internal bool UpdateSelection()
    {
        if (!IsOpen || !EventSystem.current)
            return false;

        var selected = EventSystem.current.currentSelectedGameObject;

        if (!selected)
        {
            _buttons[_selectedIndex].Select();
            return false;
        }

        for (int index = 0; index < _buttons.Length; index++)
        {
            if (_buttons[index].gameObject != selected || index == _selectedIndex)
                continue;

            Highlight(index);
            return true;
        }

        return false;
    }

    internal void PositionBelow(RectTransform activePlate, CombatStatusView[] heroes)
    {
        Rect screen = _canvas.Root.rect;
        Vector2 anchor = activePlate.anchoredPosition;
        float centeredLeft = anchor.x + (activePlate.rect.width - MenuWidth) / 2f;
        float left = Mathf.Clamp(centeredLeft, ScreenMargin, screen.width - MenuWidth - ScreenMargin);
        float top = anchor.y - activePlate.rect.height - PlateGap;

        // Only plates that overlap the menu horizontally can push it down.
        foreach (var hero in heroes)
        {
            RectTransform plate = hero.Plate;
            Vector2 position = plate.anchoredPosition;
            
            if (position.x >= left + MenuWidth || position.x + plate.rect.width <= left) 
                continue;

            top = Mathf.Min(top, position.y - plate.rect.height - PlateGap);
        }

        float bottomLimit = _panel.rect.height + ScreenMargin - screen.height;
        _panel.anchoredPosition = new Vector2(left, Mathf.Max(top, bottomLimit));
    }

    private void CreateButton(CombatCommand command, string caption)
    {
        int index = (int)command;
        var panel = HudCanvas.CreatePanel(_panel, caption, 0, index * RowHeight, ButtonWidth, ButtonHeight, HudCanvas.PanelColor);

        panel.raycastTarget = true;
        _gradients[index] = panel.gameObject.AddComponent<HudGradient>();

        HudCanvas.CreatePanel(panel.transform, "Filet", 0, 0, ButtonWidth, 1, HudCanvas.DividerColor);

        var button = panel.gameObject.AddComponent<Button>();
        _buttons[index] = button;
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Vertical,
            wrapAround = true
        };

        button.targetGraphic = panel;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() =>
        {
            if (IsOpen && button.interactable) _onChosen(command);
        });

        EnableHoverSelection(button);

        _canvas.CreateLabel(panel.transform, caption, 11, 0, 119, ButtonHeight, 16);
    }

    private void EnableHoverSelection(Button button)
    {
        var trigger = button.gameObject.AddComponent<EventTrigger>();
        
        var enter = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerEnter
        };

        enter.callback.AddListener(_ =>
        {
            if (IsOpen && button.interactable) button.Select();
        });

        trigger.triggers.Add(enter);
    }

    private void Highlight(int selectedIndex)
    {
        _selectedIndex = selectedIndex;

        for (int index = 0; index < _buttons.Length; index++)
        {
            bool isSelected = index == selectedIndex;

            var image = _buttons[index].image;
            _gradients[index].BottomColor = isSelected ? SelectedBottom : HudCanvas.PanelColor;
            image.color = isSelected ? SelectedTop : InactiveTop;

            float indent = isSelected ? 0f : InactiveIndent;
            image.rectTransform.anchoredPosition = new Vector2(indent, -RowHeight * index);
        }
    }
    
}
