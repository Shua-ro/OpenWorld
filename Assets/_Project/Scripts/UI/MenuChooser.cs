using System;
using UnityEngine;

/// <summary>Which box of a menu is chosen, by keys or mouse. The title, the pause menu and the settings each use one.</summary>
public class MenuChooser
{
    public int Selected;
    Vector2 lastPointer;

    /// <summary>A menu opens (or comes back) with this box chosen.</summary>
    public void Begin(int selected)
    {
        Selected = selected;
        lastPointer = GameInput.PointerPosition;
    }

    public static bool Over(RectTransform box) => RectTransformUtility.RectangleContainsScreenPoint(box, GameInput.PointerPosition, null);

    /// <summary>
    /// Moves the choice: W S (sideways: A D), arrows or mouse. Calls <paramref name="draw"/> when it changed. True = confirmed.
    /// </summary>
    public bool Choose(RectTransform[] boxes, Action draw, bool sideways = false)
    {
        int before = Selected;
        if (sideways ? GameInput.MenuRightPressed : GameInput.MenuDownPressed) Selected = (Selected + 1) % boxes.Length;
        if (sideways ? GameInput.MenuLeftPressed : GameInput.MenuUpPressed) Selected = (Selected + boxes.Length - 1) % boxes.Length;

        // The mouse only chooses when it moves or clicks, so it doesn't fight the keys.
        bool clicked = GameInput.ClickPressed, confirmed = GameInput.AdvancePressed;
        if (clicked || GameInput.PointerPosition != lastPointer)
        {
            lastPointer = GameInput.PointerPosition;
            for (int i = 0; i < boxes.Length; i++)
                if (Over(boxes[i])) { Selected = i; confirmed |= clicked; }
        }
        if (Selected != before) { draw(); if (!confirmed) Sfx.Play(Sound.MenuMove); }
        return confirmed;
    }
}
