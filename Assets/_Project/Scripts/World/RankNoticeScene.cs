using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Rank Unconfirmed", the morning after the inn: a new notice hangs in Elda's shop. F or a click opens it large; closed again, they talk
/// (Talks/RankUnconfirmed/RankUnconfirmed_1) and he accepts. While it waits for him she doesn't trade, so that F has one meaning.
/// </summary>
public class RankNoticeScene : StoryScene, IClickable
{
    public SpriteRenderer notice;
    [Tooltip("Where his feet are when he can read it.")]
    public Rect reach;
    public GameObject elda;
    [Tooltip("The notice itself, shown 1 to 1 on the 1920x1080 screen.")]
    public Sprite large;

    const float Fade = 0.15f;
    bool playing, tip;
    TownMerchant trade;

    static bool Due => Story.IsDue("RankUnconfirmed_Notice");
    Vector2 HisFeet => Hero.transform.position + Vector3.down * (0.4375f * Hero.transform.localScale.y);
    bool InReach => Hero != null && reach.Contains(HisFeet);
    bool Offers => Due && !Running;

    void Awake()
    {
        notice.enabled = Due;
        if (Due) Talks.Prepare("RankUnconfirmed_1");
    }

    IEnumerator Read()
    {
        Running = playing = true;
        Tip(false);
        Hero.Movement.Lead(Vector2.zero);
        Hero.Movement.Face(Vector2.up);
        StoryFlags.Set(RankStory.Read);
        yield return Careful(Large());
        yield return Say("RankUnconfirmed_1_Notice");
        playing = false;
        GiveControl();
        notice.enabled = Due;
        SaveGame.Instance.Soon();
    }

    IEnumerator Large()
    {
        var canvas = new GameObject("LargeNotice", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup)).GetComponent<Canvas>();
        canvas.transform.SetParent(transform, false); // gone with the scene, whatever happens
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;
        var scale = canvas.GetComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1920f, 1080f);
        var group = canvas.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        var dark = Picture(canvas.transform, "Dark", null, new Color(0f, 0f, 0f, 0.62f)).rectTransform;
        dark.anchorMin = Vector2.zero;
        dark.anchorMax = Vector2.one;
        dark.offsetMin = dark.offsetMax = Vector2.zero;
        var paper = Picture(canvas.transform, "Notice", large, Color.white).rectTransform;
        paper.sizeDelta = large.rect.size;
        paper.anchoredPosition = new Vector2(0f, 20f);
        Sfx.Play(Sound.Page);

        yield return Show(group, 1f);
        while (GamePause.IsPaused || GamePause.JustEnded || !(GameInput.InteractPressed || GameInput.ClickPressed)) yield return null;
        yield return Show(group, 0f);
        Destroy(canvas.gameObject);
        yield return null; // the press that closed it
    }

    static IEnumerator Show(CanvasGroup group, float to)
    {
        float from = group.alpha;
        for (float t = 0f; t < Fade; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / Fade);
            yield return null;
        }
        group.alpha = to;
    }

    static Image Picture(Transform parent, string name, Sprite sprite, Color color)
    {
        var image = new GameObject(name).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    void OnEnable() => Clickables.Add(this);
    bool IClickable.CanClick => Offers && Player.Instance != null;
    bool IClickable.IsUnder(Vector2 point) => new Rect(reach.x, reach.y, reach.width, reach.height + 2f).Contains(point);
    Vector2 IClickable.Spot => Clickables.OverFeet(reach.center);
    bool IClickable.InReach => InReach;
    void IClickable.Use() => StartCoroutine(Read());

    void Update()
    {
        if (trade == null) trade = elda.GetComponent<TownMerchant>();
        if (trade != null) trade.enabled = !Due;
        bool show = Offers && NothingElse && InReach;
        Tip(show);
        if (show && !GamePause.JustEnded && GameInput.InteractPressed && PlayerInteractor.KeyTarget == null
            && DialogueSystem.Instance.ClosedFrame != Time.frameCount) StartCoroutine(Read());
    }

    void Tip(bool on)
    {
        if (on) TipBox.Show(GameInput.LessonKeys, "Read");
        else if (tip) TipBox.Hide();
        tip = on;
    }

    void LateUpdate() { if (playing) HideHud(); }

    void OnDisable()
    {
        Clickables.Remove(this);
        Tip(false);
    }

    void OnDestroy()
    {
        if (!playing) return;
        playing = false;
        GiveControl();
    }
}
