using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Plays a few pictures once in the world, holds the last one, fades out and removes itself: a skeleton's pile of bones, the mage's fire.</summary>
public class SkeletonFx : MonoBehaviour
{
    SpriteRenderer picture;
    Sprite[] frames;
    float frameTime, stays, fade, age;

    /// <summary>like: whose material and place in the drawing order it takes. feet: how far the ground is under the spot.</summary>
    public static void Show(string name, Transform parent, SpriteRenderer like, Sprite[] frames, Vector2 at, float frameTime, float stays, float fade, float feet, bool flip = false)
    {
        var fx = new GameObject(name).AddComponent<SkeletonFx>();
        fx.transform.SetParent(parent, false);
        fx.transform.position = new Vector3(at.x, at.y, -feet); // see SortAtFeet
        fx.picture = Picture(fx.gameObject, like);
        fx.picture.flipX = flip;
        (fx.frames, fx.frameTime, fx.stays, fx.fade) = (frames, frameTime, stays, Mathf.Max(0.01f, fade));
        fx.picture.sprite = frames[0];
    }

    internal static SpriteRenderer Picture(GameObject go, SpriteRenderer like)
    {
        var picture = go.AddComponent<SpriteRenderer>();
        picture.sharedMaterial = like.sharedMaterial;
        (picture.sortingLayerID, picture.sortingOrder) = (like.sortingLayerID, like.sortingOrder);
        var group = go.AddComponent<SortingGroup>(); // so the root counts, not the middle of the picture
        if (like.TryGetComponent(out SortingGroup its)) (group.sortingLayerID, group.sortingOrder) = (its.sortingLayerID, its.sortingOrder);
        return picture;
    }

    void Update()
    {
        age += Time.deltaTime;
        picture.sprite = frames[Mathf.Min(frames.Length - 1, (int)(age / frameTime))];
        float over = age - frames.Length * frameTime - stays;
        if (over >= fade) Destroy(gameObject);
        else if (over > 0f) picture.color = new Color(1f, 1f, 1f, 1f - over / fade);
    }
}
