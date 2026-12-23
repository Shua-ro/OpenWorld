using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Enter your name" above the dialogue box. DialogueSystem opens it and calls Tick every frame.
/// Letters come from the keyboard, Backspace deletes, Enter or a click on OK confirms;
/// every other key in the game is off meanwhile (GameInput.StartTyping).
/// Built by Tools > OpenWorld > Build Dialogue UI.
/// </summary>
public class NameEntry : MonoBehaviour
{
    [Header("Set by the builder")]
    public TMP_Text letters, note, okText, keyText;
    public Image okEdge, okFill, keyEdge;
    public Image[] places = new Image[0]; // the line under each letter

    [Header("Colours")]
    public Color placeEmpty, placeFilled, placeNext, okOn, okHover, okEmpty, textOn, textOff;

    const float Settle = 0.25f;                       // the key that skipped her line must not type or confirm
    const float RepeatAfter = 0.4f, RepeatEvery = 0.06f; // Backspace held down
    const float NoteTime = 1.5f;

    string typed = "";
    float openedAt, eraseAgainAt, noteAt;
    bool ready;

    public bool IsOpen => gameObject.activeSelf;

    public void Open(string start)
    {
        typed = HeroName.Clean(start);
        openedAt = Time.unscaledTime;
        ready = false;
        note.text = "";
        gameObject.SetActive(true);
        GameInput.StartTyping(Add);
        Draw(false);
    }

    public void Close()
    {
        if (!IsOpen) return;
        GameInput.StopTyping();
        gameObject.SetActive(false);
    }

    void OnDestroy() => GameInput.StopTyping(); // the game goes back to the title: the keys must work again

    /// <summary>The name, in the frame it is confirmed. Otherwise null.</summary>
    public string Tick()
    {
        bool over = RectTransformUtility.RectangleContainsScreenPoint(okEdge.rectTransform, GameInput.PointerPosition, null);
        if (!ready) ready = Time.unscaledTime - openedAt > Settle && !GameInput.AdvanceHeld;
        else
        {
            Erase();
            if (GameInput.TypeConfirmPressed || (over && GameInput.ClickPressed))
            {
                if (typed != "") return typed;
                Refuse("");
            }
        }
        Draw(over);
        return null;
    }

    void Add(char c)
    {
        if (!ready || char.IsControl(c)) return;
        if (!HeroName.CanUse(c)) { Refuse("Letters only"); return; }
        if (typed.Length >= HeroName.MaxLength) { Refuse(HeroName.MaxLength + " at most"); return; }
        typed += c;
        note.text = "";
        Sfx.Play(Sound.MenuMove);
    }

    void Erase()
    {
        bool first = GameInput.ErasePressed;
        if (!first && (!GameInput.EraseHeld || Time.unscaledTime < eraseAgainAt)) return;
        eraseAgainAt = Time.unscaledTime + (first ? RepeatAfter : RepeatEvery);
        note.text = "";
        if (typed == "") return;
        typed = typed.Substring(0, typed.Length - 1);
        Sfx.Play(Sound.MenuMove);
    }

    void Refuse(string why)
    {
        note.text = why;
        noteAt = Time.unscaledTime;
        Sfx.Play(Sound.Refused);
    }

    void Draw(bool over)
    {
        if (Time.unscaledTime - noteAt > NoteTime) note.text = "";
        letters.text = "<mspace=12>" + typed; // one letter above each line
        bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;
        for (int i = 0; i < places.Length; i++)
        {
            bool next = i == typed.Length && blink;
            places[i].color = i < typed.Length ? placeFilled : next ? placeNext : placeEmpty;
            places[i].rectTransform.sizeDelta = new Vector2(9f, next ? 3f : 1f); // the cursor is the thick one
        }
        bool can = typed != "";
        okFill.color = !can ? okEmpty : over ? okHover : okOn;
        okText.color = keyText.color = can ? textOn : textOff;
        okEdge.color = keyEdge.color = can ? placeFilled : textOff;
    }
}
