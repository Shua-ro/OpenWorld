using UnityEngine;
using UnityEngine.UI;

public class DialougeSystem : MonoBehaviour
{
    public GameObject DialogueSys;
    public Image npcSprite;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (DialogueSys != null)
        {
            DialogueSys.SetActive(false);

        }
    }
    public void EnterDialouge(Collider2D other)
    {
        if (DialogueSys != null)
        {
            DialogueSys.SetActive(true);
            Debug.Log(DialogueSys);
            Time.timeScale = 0f;
        }
        SpriteRenderer npcRenderer = other.GetComponentInParent<SpriteRenderer>();
        if (npcSprite != null)
        {
            npcSprite.sprite = npcRenderer.sprite;
        }

    }
    public void QuitDialogue()
    {
        DialogueSys.SetActive(false);
        Time.timeScale = 1f;
    }
}
