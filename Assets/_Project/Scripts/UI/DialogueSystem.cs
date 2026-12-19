using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The NPC dialogue box. PlayerInteractor opens it when you press F next to an NPC.
/// (This used to be "DialougeSystem".)
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }

    public GameObject DialogueSys;
    public Image npcSprite;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (DialogueSys != null)
            DialogueSys.SetActive(false);
    }

    public void EnterDialogue(Collider2D npc)
    {
        if (DialogueSys != null)
            DialogueSys.SetActive(true);
        GamePause.Request(this);

        SpriteRenderer npcRenderer = npc.GetComponentInParent<SpriteRenderer>();
        if (npcSprite != null && npcRenderer != null)
            npcSprite.sprite = npcRenderer.sprite;
    }

    // Wired to the dialogue's quit button in the UI scene: keep this name.
    public void QuitDialogue()
    {
        if (DialogueSys != null)
            DialogueSys.SetActive(false);
        GamePause.Release(this);
    }
}
