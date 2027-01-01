using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The names of the items on the ground, like a loot filter: names close together form one tidy list, equal things one line
/// ("3x F Rank Mana Stone"), each with the plate colour of its kind (<see cref="RarityLook.Plate"/>). It builds the piles,
/// draws the plates and says which line is under the pointer. Shadow and light rays are <see cref="GroundLook"/>.
/// </summary>
[DefaultExecutionOrder(100)] // after the camera has moved
public class LootNames : MonoBehaviour
{
    const int PPU = 32;
    const float Px = 1f / PPU;
    const float PlateHeight = 13 * Px, Step = 14 * Px, Side = 5 * Px, KeySize = 9 * Px, KeySpace = 13 * Px;
    const float Near = 5.5f, Gone = 6f, WidestPile = 5f, HighestPile = 4f, Calm = 0.6f, EnemyNear = 5f, BottomRoom = 1.1f;
    const int MostLines = 10;
    static readonly Color32 KeyColor = new(245, 236, 226, 255), KeyInk = new(38, 40, 52, 255), Light = new(245, 236, 226, 255);

    // ------------------------------------------------------------ piles and lines (plain functions, tested without Play)

    /// <summary>One line of a list: which of the given items it stands for, and how many they are together.</summary>
    public class Line
    {
        public Item item;
        public int count, order;
        public readonly List<int> members = new();
        public string Words => count > 1 ? $"{count}x {item.Label}" : item.Label;
    }

    /// <summary>Equal plain things share a line; coloured gear never does. Best first, then by name.</summary>
    public static List<Line> Lines(IReadOnlyList<(Item item, int count)> pile)
    {
        var lines = new List<Line>();
        for (int i = 0; i < pile.Count; i++)
        {
            var (item, count) = pile[i];
            Line line = lines.Find(l => SameLine(l.item, item));
            if (line == null) lines.Add(line = new Line { item = item, order = RarityLook.Plate(item).order });
            line.count += count;
            line.members.Add(i);
        }
        lines.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : string.CompareOrdinal(a.item.Label, b.item.Label));
        return lines;
    }

    static bool SameLine(Item a, Item b) => a.itemName == b.itemName && a.Rarity == Rarity.Common && b.Rarity == Rarity.Common
        && string.IsNullOrEmpty(a.Title) && string.IsNullOrEmpty(b.Title) && a.Element == b.Element;

    /// <summary>
    /// Which items are in one pile: those whose names at their own places (<paramref name="names"/>) touch, also through others.
    /// A pile never gets wider than 5 tiles or higher than 4, measured between where the items lie.
    /// </summary>
    public static List<List<int>> Piles(IReadOnlyList<Vector2> homes, IReadOnlyList<Rect> names)
    {
        int n = homes.Count;
        var links = new List<(float far, int a, int b)>();
        for (int a = 0; a < n; a++)
            for (int b = a + 1; b < n; b++)
                if (Grown(names[a]).Overlaps(Grown(names[b]))) links.Add(((homes[a] - homes[b]).sqrMagnitude, a, b));
        links.Sort((x, y) => x.far.CompareTo(y.far));

        var of = new int[n];
        var min = new Vector2[n];
        var max = new Vector2[n];
        for (int i = 0; i < n; i++) (of[i], min[i], max[i]) = (i, homes[i], homes[i]);
        foreach (var (_, a, b) in links)
        {
            int one = of[a], two = of[b];
            if (one == two) continue;
            Vector2 low = Vector2.Min(min[one], min[two]), high = Vector2.Max(max[one], max[two]);
            if (high.x - low.x > WidestPile || high.y - low.y > HighestPile) continue;
            (min[one], max[one]) = (low, high);
            for (int i = 0; i < n; i++) if (of[i] == two) of[i] = one;
        }

        var piles = new List<List<int>>();
        for (int root = 0; root < n; root++)
        {
            var pile = new List<int>();
            for (int i = 0; i < n; i++) if (of[i] == root) pile.Add(i);
            if (pile.Count > 0) piles.Add(pile);
        }
        return piles;
    }

    static Rect Grown(Rect r) => new(r.x - 2 * Px, r.y - 2 * Px, r.width + 4 * Px, r.height + 4 * Px);

    // ------------------------------------------------------------ what is there now

    class Pile
    {
        public readonly List<GroundLook> looks = new();
        public readonly List<Line> lines = new();
        public readonly List<List<ItemPickup>> items = new(); // of each line
        public float x, top, highest;                        // kept until the piles are built again
        public bool near, above;
        public int made = -1;                                // what the lines were made from

        // for this frame
        public readonly List<int> shown = new();
        public readonly List<string> words = new();
        public readonly List<float> widths = new();
        public int more, best, keyLine;
        public string moreText;
        public int moreCounted;
        public float wide, far, atX, firstY;
        public bool up;
        public Rect box;
    }

    class Plate
    {
        public GameObject root;
        public SpriteRenderer plate, frame, key;
        public TextMeshPro words, keyWords;
        public string shown;
    }

    /// <summary>A line as drawn, for the pointer.</summary>
    class Drawn
    {
        public Rect rect;
        public readonly List<ItemPickup> items = new();
    }

    static LootNames instance;
    static readonly List<Pile> piles = new();
    static readonly Dictionary<GroundLook, Pile> pileOf = new();
    static readonly List<Drawn> drawn = new();
    static readonly List<Plate> plates = new();
    static readonly List<SpriteRenderer> edges = new();
    static readonly Dictionary<string, float> textWidths = new();
    static readonly List<Pile> visible = new();
    static readonly List<Rect> taken = new();
    static readonly List<ItemPickup> hovered = new();
    static int drawnCount, plateCount, edgeCount, lastAlive, askedFrame = -1, keyVersion = -1;
    static float rebuildAt = float.MaxValue, keyWide = KeySize;
    static bool takesClick;
    static TMP_FontAsset font;
    static TextMeshPro ruler, keyRuler;
    static Sprite plateSprite, frameSprite;
    static Material silhouette;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        instance = null;
        piles.Clear(); pileOf.Clear(); drawn.Clear(); plates.Clear(); edges.Clear(); textWidths.Clear(); hovered.Clear();
        drawnCount = lastAlive = 0;
        askedFrame = keyVersion = -1;
        rebuildAt = float.MaxValue;
        takesClick = false;
        font = null; ruler = keyRuler = null; plateSprite = frameSprite = null; silhouette = null;
    }

    public static void Ensure()
    {
        if (instance != null) return;
        instance = new GameObject("LootNames").AddComponent<LootNames>();
        DontDestroyOnLoad(instance.gameObject);
    }

    // ------------------------------------------------------------ the pointer

    /// <summary>A click now belongs to the name under the pointer. Worked out once a frame, so the same click can't also strike.</summary>
    public static bool TakesClick
    {
        get
        {
            if (askedFrame == Time.frameCount) return takesClick;
            askedFrame = Time.frameCount;
            hovered.Clear();
            takesClick = false;
            if (GamePause.IsPaused || RespawnManager.IsDying || StoryScene.Running || StoryScene.HandsOff || WaveLesson.Coming || WaveLesson.Frozen
                || Zones.Travelling || GameMenu.IsOpen || Player.Instance == null || Camera.main == null || GameInput.PointerOnUI) return false;
            var dialogue = DialogueSystem.Instance;
            if (dialogue != null && dialogue.IsOpen) return false;
            Drawn line = LineAt(Camera.main.ScreenToWorldPoint(GameInput.PointerPosition));
            if (line == null || !GameSettings.MouseMode && EnemyClose()) return false;
            foreach (var item in line.items) if (Lies(item)) hovered.Add(item);
            return takesClick = true;
        }
    }

    static bool EnemyClose()
    {
        foreach (var found in Physics2D.OverlapCircleAll(Player.Instance.transform.position, EnemyNear))
            if (PlayerSkills.EnemyBody(found) is { IsDead: false }) return true;
        return false;
    }

    static bool Lies(ItemPickup item) => item != null && item.Landed && !item.IsTaken;

    static Drawn LineAt(Vector2 point)
    {
        for (int i = 0; i < drawnCount; i++)
            if (drawn[i].rect.Contains(point) && drawn[i].items.Exists(Lies)) return drawn[i];
        return null;
    }

    /// <summary>The item of the line at this point that is nearest to the hero, or null.</summary>
    public static ItemPickup ItemAt(Vector2 point)
    {
        Drawn line = LineAt(point);
        if (line == null) return null;
        Vector2 hero = Player.Instance != null ? (Vector2)Player.Instance.transform.position : point;
        ItemPickup best = null;
        float nearest = float.MaxValue;
        foreach (var item in line.items)
        {
            if (!Lies(item)) continue;
            float far = ((Vector2)item.Home - hero).sqrMagnitude;
            if (far < nearest) (best, nearest) = (item, far);
        }
        return best;
    }

    /// <summary>Everything on the same line as this item, itself included. A list of its own: it stays when the line is gone.</summary>
    public static List<ItemPickup> LineOf(ItemPickup item)
    {
        foreach (var pile in piles)
            foreach (var line in pile.items)
                if (line.Contains(item)) return line.FindAll(Lies);
        return new List<ItemPickup> { item };
    }

    // ------------------------------------------------------------ every frame

    void LateUpdate()
    {
        bool lit = TakesClick; // before the lines of the last frame are gone
        plateCount = drawnCount = edgeCount = 0;
        Arrange();
        if (Player.Instance != null && Camera.main != null && !GamePause.IsPaused && !RespawnManager.IsDying) Draw(lit);
        for (int i = plateCount; i < plates.Count; i++) if (plates[i].root.activeSelf) plates[i].root.SetActive(false);
        for (int i = edgeCount; i < edges.Count; i++) edges[i].enabled = false;
    }

    // Builds the piles at once when something new lies there, and a moment after something was taken.
    static void Arrange()
    {
        int alive = 0;
        bool fresh = false;
        foreach (var look in GroundLook.All)
        {
            if (!Lies(look.Pickup)) continue;
            if (pileOf.ContainsKey(look)) alive++;
            else fresh = true;
        }
        if (alive < lastAlive) rebuildAt = Time.time + Calm;
        lastAlive = alive;
        if (!fresh && Time.time < rebuildAt) return;

        var looks = new List<GroundLook>();
        var homes = new List<Vector2>();
        var names = new List<Rect>();
        var wereNear = new HashSet<GroundLook>();
        foreach (var pile in piles) if (pile.near) wereNear.UnionWith(pile.looks);
        foreach (var look in GroundLook.All)
        {
            var p = look.Pickup;
            if (!Lies(p)) continue;
            float width = PlateWidth(p.count > 1 ? $"{p.count}x {p.item.Label}" : p.item.Label);
            looks.Add(look);
            homes.Add(p.Home);
            names.Add(new Rect(p.Home.x - width / 2f, p.Home.y - look.Below - PlateHeight / 2f, width, PlateHeight));
        }

        piles.Clear();
        pileOf.Clear();
        foreach (var members in Piles(homes, names))
        {
            var pile = new Pile();
            float left = float.MaxValue, right = float.MinValue;
            pile.top = float.MaxValue;
            pile.highest = float.MinValue;
            foreach (int i in members)
            {
                pile.looks.Add(looks[i]);
                pileOf[looks[i]] = pile;
                pile.near |= wereNear.Contains(looks[i]);
                left = Mathf.Min(left, homes[i].x);
                right = Mathf.Max(right, homes[i].x);
                pile.top = Mathf.Min(pile.top, homes[i].y - looks[i].Below);
                pile.highest = Mathf.Max(pile.highest, homes[i].y);
            }
            pile.x = (left + right) / 2f;
            piles.Add(pile);
        }
        lastAlive = looks.Count;
        rebuildAt = float.MaxValue;
    }

    static void Remake(Pile pile)
    {
        int made = 17;
        foreach (var look in pile.looks) made = made * 31 + (look != null && Lies(look.Pickup) ? look.Pickup.count : 0);
        if (made == pile.made) return;
        pile.made = made;

        var there = new List<ItemPickup>();
        var things = new List<(Item, int)>();
        foreach (var look in pile.looks)
        {
            if (look == null || !Lies(look.Pickup)) continue;
            there.Add(look.Pickup);
            things.Add((look.Pickup.item, look.Pickup.count));
        }
        pile.lines.Clear();
        pile.items.Clear();
        pile.words.Clear();
        pile.widths.Clear();
        foreach (var line in Lines(things))
        {
            pile.lines.Add(line);
            pile.items.Add(line.members.ConvertAll(i => there[i]));
        }
        foreach (var line in pile.lines)
        {
            pile.words.Add(line.Words);
            pile.widths.Add(PlateWidth(line.Words));
        }
    }

    static void Draw(bool lit)
    {
        if (keyVersion != KeyBinds.Version)
        {
            keyVersion = KeyBinds.Version;
            keyWide = Mathf.Max(KeySize, Mathf.Ceil((KeyRuler.GetPreferredValues(GameInput.ShortName(GameKey.Use)).x + 4 * Px) * PPU / 2f) * 2f * Px);
            foreach (var plate in plates) plate.shown = null;
        }
        var cam = Camera.main;
        float halfHigh = cam.orthographicSize, halfWide = halfHigh * cam.aspect;
        float camLeft = cam.transform.position.x - halfWide, camRight = cam.transform.position.x + halfWide, camBottom = cam.transform.position.y - halfHigh;
        Vector2 hero = Player.Instance.transform.position;
        ItemPickup withF = PlayerInteractor.KeyTarget;

        visible.Clear();
        foreach (var pile in piles)
        {
            Remake(pile);
            float nearest = float.MaxValue;
            foreach (var line in pile.items)
                foreach (var item in line) if (Lies(item)) nearest = Mathf.Min(nearest, ((Vector2)item.Home - hero).magnitude);
            pile.far = nearest;
            pile.near = nearest < Near || pile.near && nearest < Gone;

            pile.shown.Clear();
            for (int i = 0; i < pile.lines.Count; i++)
                if (pile.near || Colored(pile.lines[i].item)) pile.shown.Add(i);
            if (pile.shown.Count == 0) continue;
            pile.more = 0;
            if (pile.shown.Count > MostLines)
            {
                pile.more = pile.shown.Count - (MostLines - 1);
                pile.shown.RemoveRange(MostLines - 1, pile.more);
                if (pile.moreCounted != pile.more) (pile.moreCounted, pile.moreText) = (pile.more, $"+{pile.more} more");
            }
            Place(pile, withF, camLeft, camRight, camBottom);
            visible.Add(pile);
        }

        // Lists never cover each other: the better one stays, then the nearer.
        visible.Sort((a, b) => a.best != b.best ? a.best.CompareTo(b.best) : a.far.CompareTo(b.far));
        taken.Clear();
        foreach (var pile in visible)
        {
            for (int i = 0; i < taken.Count; i++)
            {
                if (!taken[i].Overlaps(pile.box)) continue;
                float move = pile.up ? taken[i].yMax + Px - pile.box.yMin : taken[i].yMin - Px - pile.box.yMax;
                pile.box.y += move;
                pile.firstY += move;
                i = -1; // look at all of them again
            }
            taken.Add(pile.box);
        }

        foreach (var pile in visible) Write(pile, lit);
    }

    static bool Colored(Item item) => item.Rarity > Rarity.Common || ManaStones.GradeOf(item) >= Grade.D;

    static void Place(Pile pile, ItemPickup withF, float camLeft, float camRight, float camBottom)
    {
        int count = pile.shown.Count + (pile.more > 0 ? 1 : 0);
        pile.best = pile.lines[pile.shown[0]].order;
        pile.keyLine = -1;
        pile.wide = 0f;
        for (int i = 0; i < pile.shown.Count; i++)
        {
            bool key = withF != null && pile.items[pile.shown[i]].Contains(withF);
            if (key) pile.keyLine = i;
            pile.wide = Mathf.Max(pile.wide, pile.widths[pile.shown[i]] + (key ? KeySpace + keyWide - KeySize : 0f));
        }
        if (pile.more > 0) pile.wide = Mathf.Max(pile.wide, PlateWidth(pile.moreText));

        float height = (count - 1) * Step;
        pile.up = false;
        GroundLook alone = pile.looks.Count == 1 ? pile.looks[0] : null;
        if (alone != null && alone.Pickup != null)
        {
            // Under the item; above it when the hero stands on it.
            pile.up = pile.keyLine >= 0;
            pile.atX = alone.Pickup.Home.x;
            pile.firstY = alone.Pickup.Home.y + (pile.up ? 1f : -alone.Below);
        }
        else
        {
            pile.atX = pile.x;
            float lastUnder = pile.top - height;
            pile.above = pile.above ? lastUnder < camBottom + BottomRoom + 1f : lastUnder < camBottom + BottomRoom;
            pile.up = pile.above;
            pile.firstY = pile.above ? pile.highest + 1f + height : pile.top;
        }
        // Pushed into the picture, if the items are in it.
        if (pile.atX > camLeft && pile.atX < camRight)
            pile.atX = Mathf.Clamp(pile.atX, camLeft + 4 * Px + pile.wide / 2f, camRight - 4 * Px - pile.wide / 2f);

        pile.atX = Mathf.Round(pile.atX * PPU) * Px;
        pile.firstY = (Mathf.Round(pile.firstY * PPU) + 0.5f) * Px;
        pile.box = new Rect(pile.atX - pile.wide / 2f, pile.firstY - height - PlateHeight / 2f, pile.wide, height + PlateHeight);
    }

    static void Write(Pile pile, bool lit)
    {
        float y = pile.firstY;
        for (int i = 0; i < pile.shown.Count; i++, y -= Step)
        {
            int at = pile.shown[i];
            Line line = pile.lines[at];
            List<ItemPickup> items = pile.items[at];
            bool over = lit && hovered.Count > 0 && items.Contains(hovered[0]);
            var look = RarityLook.Plate(line.item);
            if (over)
            {
                look.plate = new Color32(Brighter(look.plate.r), Brighter(look.plate.g), Brighter(look.plate.b), look.plate.a);
                look.edge = Light;
                foreach (var item in items) if (Lies(item)) Outline(item);
            }
            float width = PlateAt(new Vector2(pile.atX, y), pile.words[at], pile.widths[at], look.plate, look.words, look.edge, i == pile.keyLine);
            if (drawnCount == drawn.Count) drawn.Add(new Drawn());
            var record = drawn[drawnCount++];
            record.rect = new Rect(pile.atX - width / 2f, y - PlateHeight / 2f, width, PlateHeight);
            record.items.Clear();
            record.items.AddRange(items);
        }
        if (pile.more == 0) return;
        var plain = RarityLook.PlainPlate;
        PlateAt(new Vector2(pile.atX, y), pile.moreText, PlateWidth(pile.moreText), plain.plate, plain.words, plain.edge, false);
    }

    static byte Brighter(byte c) => (byte)Mathf.Min(255, c + 34);

    // ------------------------------------------------------------ plates and parts, drawn here

    static float PlateAt(Vector2 at, string text, float width, Color32 fill, Color32 ink, Color32 edge, bool f)
    {
        if (plateCount == plates.Count) plates.Add(NewPlate());
        var p = plates[plateCount++];
        if (f) width += KeySpace + keyWide - KeySize;
        p.root.transform.position = at;
        if (!p.root.activeSelf) p.root.SetActive(true);
        p.plate.color = fill;
        p.words.color = ink;
        p.frame.color = edge;
        p.frame.enabled = edge.a > 0;
        p.key.enabled = p.keyWords.enabled = f;
        float space = f ? KeySpace + keyWide - KeySize : 0f;
        p.words.transform.localPosition = new Vector3(space / 2f, 0f);
        p.plate.size = p.frame.size = new Vector2(width, PlateHeight);
        if (f) p.key.transform.localPosition = p.keyWords.transform.localPosition = new Vector3(-width / 2f + 2 * Px + keyWide / 2f, 0f);
        if (p.shown != text)
        {
            p.shown = text;
            p.words.text = text;
            p.keyWords.text = GameInput.ShortName(GameKey.Use);
            p.key.size = new Vector2(keyWide, KeySize);
        }
        return width;
    }

    static Plate NewPlate()
    {
        var p = new Plate { root = new GameObject("Name") };
        p.root.transform.SetParent(instance.transform, false);
        p.plate = Sliced("Plate", PlateSprite(), 203, p.root.transform);
        p.frame = Sliced("Frame", FrameSprite(), 204, p.root.transform);
        p.key = Sliced("Key", PlateSprite(), 204, p.root.transform);
        p.key.color = KeyColor;
        p.words = Words("Text", p.root.transform);
        p.keyWords = Words("KeyText", p.root.transform);
        p.keyWords.color = KeyInk;
        return p;
    }

    static SpriteRenderer Sliced(string name, Sprite sprite, int order, Transform parent)
    {
        var r = GroundLook.Part(name, sprite, order, parent);
        r.drawMode = SpriteDrawMode.Sliced;
        return r;
    }

    static TextMeshPro Words(string name, Transform parent)
    {
        if (font == null) font = Resources.Load<FloatingText>("FloatingText").text.font;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshPro>();
        text.font = font;
        text.fontSize = 5f; // the font's own pixels
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(8f, 0.5625f);
        text.sortingLayerID = SortingLayer.NameToID("Players");
        text.sortingOrder = 205;
        return text;
    }

    static TextMeshPro Ruler => ruler != null ? ruler : ruler = Hidden("Ruler");
    static TextMeshPro KeyRuler => keyRuler != null ? keyRuler : keyRuler = Hidden("KeyRuler");

    static TextMeshPro Hidden(string name)
    {
        var text = Words(name, instance.transform);
        text.GetComponent<MeshRenderer>().enabled = false;
        return text;
    }

    // Words + 5 px on each side, rounded up to even.
    static float PlateWidth(string text)
    {
        if (!textWidths.TryGetValue(text, out float width))
            textWidths[text] = width = Mathf.Ceil((Ruler.GetPreferredValues(text).x + 2f * Side) * PPU / 2f) * 2f * Px;
        return width;
    }

    // A light edge round the item itself: four copies of its picture behind it, one pixel to each side.
    static void Outline(ItemPickup item)
    {
        var picture = item.GetComponentInChildren<SpriteRenderer>();
        if (picture == null || !picture.enabled) return;
        if (silhouette == null)
        {
            Shader shader = Shader.Find("OpenWorld/Silhouette");
            if (shader == null) return;
            silhouette = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        for (int side = 0; side < 4; side++)
        {
            if (edgeCount == edges.Count)
            {
                var made = new GameObject("Edge").AddComponent<SpriteRenderer>();
                made.transform.SetParent(instance.transform, false);
                made.sharedMaterial = silhouette;
                edges.Add(made);
            }
            var r = edges[edgeCount++];
            var from = picture.transform;
            r.enabled = true;
            r.sprite = picture.sprite;
            r.flipX = picture.flipX;
            r.flipY = picture.flipY;
            r.color = Light;
            r.sortingLayerID = picture.sortingLayerID;
            r.sortingOrder = picture.sortingOrder - 1;
            r.transform.SetPositionAndRotation(from.position + (Vector3)(Sides[side] * Px), from.rotation);
            r.transform.localScale = from.lossyScale;
        }
    }

    static readonly Vector2[] Sides = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };

    static Sprite PlateSprite() => plateSprite != null ? plateSprite : plateSprite = GroundLook.Draw(3, 3, Vector2.one / 2f, 1, (x, y) => Color.white);
    static Sprite FrameSprite() => frameSprite != null ? frameSprite : frameSprite = GroundLook.Draw(3, 3, Vector2.one / 2f, 1, (x, y) => x == 1 && y == 1 ? Color.clear : Color.white);
}
