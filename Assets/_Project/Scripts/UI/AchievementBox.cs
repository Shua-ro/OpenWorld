using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Achievement Unlocked", in the corner like the message of a game platform. It is for the player at the desk, not for the hero: smooth
/// letters and plain grey, nothing of the game's own look. yield return AchievementBox.Show("Name"); goes on when it is gone, or
/// start it as a coroutine beside something else. It only shows: nothing is counted or saved.
/// </summary>
public static class AchievementBox
{
    const float Wide = 430f, High = 108f, Edge = 28f, Slide = 0.35f, Stays = 4.2f; // for a screen 1080 high
    static readonly Color32 Plate = new(23, 26, 33, 250), Rim = new(61, 68, 80, 255), Window = new(42, 48, 60, 255), Small = new(160, 168, 180, 255), Name = new(255, 255, 255, 255);

    public static IEnumerator Show(string name)
    {
        var root = new GameObject("AchievementBox");
        Object.DontDestroyOnLoad(root);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600; // over everything but the black of ScreenFade
        var scaler = root.AddComponent<CanvasScaler>();

        var box = PixelUI.Box("Rim", root.transform, 0f, 0f, Wide, High, Rim);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(1f, 0f);
        PixelUI.Box("Plate", box, 2f, 2f, Wide - 4f, High - 4f, Plate);
        PixelUI.Box("Window", box, 16f, 16f, 76f, 76f, Window);
        var cup = new GameObject("Trophy", typeof(RectTransform)).AddComponent<RawImage>();
        cup.transform.SetParent(box, false);
        cup.texture = Resources.Load<Texture2D>("Achievements/Trophy");
        cup.raycastTarget = false;
        PixelUI.Place(cup.rectTransform, 22f, 22f, 64f, 64f);
        Write(box, "Achievement Unlocked:", 20f, 22f, Small);
        Write(box, name, 28f, 51f, Name).fontStyle = FontStyles.Bold;

        Sfx.Play(Sound.Learn);
        for (float t = 0f; t < Slide + Stays + Slide && root != null; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            scaler.scaleFactor = Screen.height / 1080f;
            float there = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, Slide + Stays + Slide - t) / Slide);
            box.anchoredPosition = new Vector2(-Edge, Mathf.Lerp(-High - 4f, Edge, there));
            yield return null;
        }
        if (root != null) Object.Destroy(root);
    }

    static TMP_Text Write(Transform box, string words, float size, float y, Color color)
    {
        var t = PixelUI.Text(box, words, 110f, y, Wide - 126f, color);
        t.font = TMP_Settings.defaultFontAsset; // smooth, unlike the letters of the game
        t.fontSize = size;
        PixelUI.Place(t.rectTransform, 110f, y, Wide - 126f, size * 1.25f);
        return t;
    }
}
