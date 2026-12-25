using System.Linq;
using UnityEngine;

/// <summary>
/// What people could call him. A title is earned with a story flag and always works from then on; all of them add up.
/// The newest one stands in the bag window. New title: add a row here.
/// </summary>
public static class Titles
{
    public class Title
    {
        public string flag;
        public string name;
        public string words;     // what it does
        public float moveSpeed;  // 0.05 = 5% faster
    }

    // Later rows are the better ones: the last one he has is shown.
    public static readonly Title[] All =
    {
        new Title { flag = "Boss_OldGulper_FirstTry", name = "The Hero in Socks", words = "+5% move speed", moveSpeed = 0.05f },
    };

    public static Title Shown => All.LastOrDefault(t => StoryFlags.Has(t.flag));

    public static float MoveSpeed
    {
        get
        {
            float sum = 0f;
            foreach (var t in All) if (StoryFlags.Has(t.flag)) sum += t.moveSpeed;
            return sum;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin() => StoryFlags.Changed += flag =>
    {
        if (!StoryFlags.Has(flag)) return;
        foreach (var t in All) if (t.flag == flag) GainBox.Title(t);
    };
}
