using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Achievement Unlocked", a card in the corner like the message of a game platform. It is for the player at the desk, not for the hero:
/// smooth letters and plain grey, nothing of the game's own look. yield return AchievementBox.Show("Name"); goes on when it is gone, or
/// start it as a coroutine beside something else. It only shows: nothing is counted or saved.
/// The look was chosen by the user (Tools/Redesign/Part_11/BRIEF.md); the card with his face is Resources/Achievements/Card.
/// </summary>
public static class AchievementBox
{
    // For a screen 1080 high.
    const float Wide = 420f, High = 104f, Edge = 24f, WordsAt = 110f;
    const float Slide = 0.3f, Stays = 4f;
    static readonly Color32 Small = new(0xB0, 0xB3, 0xBA, 255);

    public static IEnumerator Show(string name)
    {
        var root = new GameObject("AchievementBox");
        Object.DontDestroyOnLoad(root);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600; // over everything but the black of ScreenFade
        var scaler = root.AddComponent<CanvasScaler>();

        var card = PixelUI.Picture("Card", root.transform, 0f, 0f, Wide, High, Resources.Load<Sprite>("Achievements/Card")).rectTransform;
        card.anchorMin = card.anchorMax = card.pivot = new Vector2(1f, 0f);
        Write(card, "Achievement Unlocked", 20f, High / 2f - 6f, Small);
        Write(card, name, 27f, High / 2f + 26f, Color.white);

        Sfx.Play(Sound.Achievement);
        for (float t = 0f; t < Slide + Stays + Slide && root != null; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            scaler.scaleFactor = Screen.height / 1080f;
            float there = Mathf.SmoothStep(0f, 1f, Mathf.Min(t, Slide + Stays + Slide - t) / Slide);
            card.anchoredPosition = new Vector2(-Edge, Mathf.Lerp(-High - 4f, Edge, there));
            yield return null;
        }
        if (root != null) Object.Destroy(root);
    }

    // foot: where the letters stand, from the top of the card.
    static void Write(Transform card, string words, float size, float foot, Color color)
    {
        var t = PixelUI.Text(card, words, 0f, 0f, 0f, color, TextAlignmentOptions.BaselineLeft);
        t.font = TMP_Settings.defaultFontAsset; // Liberation Sans: smooth, unlike the letters of the game
        t.fontSize = size;
        PixelUI.Place(t.rectTransform, WordsAt, foot, Wide - WordsAt - 12f, 0f);
    }
}
