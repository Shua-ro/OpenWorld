using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Starts the game (title screen, saved or new game) and moves the hero between zones. Each zone (the forest road, the village, a
/// dungeon) is its own scene and only one is loaded at a time. This scene (Bootstrap) and the UI
/// scene stay loaded, so the hero, camera, items, level and skills carry over by themselves.
///
///   Zones.Travel("Village", "Waypoint_ToRoad")   // arrive on that waypoint
///   Zones.Travel("DGrade")                       // arrive on the zone's SpawnPoint
///   Zones.Travel("Village", "Door_EldaShop")     // step out of that Door
///
/// A zone holds its own ground, props, enemies, a Global Light 2D and a SpawnPoint (tag RespawnPoint).
/// It has no player or camera. New zones must be in the build's scene list.
/// </summary>
public class Zones : MonoBehaviour
{
    public const string Home = "Bootstrap", UI = "UI";

    public static Zones Instance { get; private set; }
    /// <summary>The loaded zone's scene name, or null in between.</summary>
    public static string Current { get; private set; }
    /// <summary>True while the screen is black between two zones.</summary>
    public static bool Travelling { get; private set; }
    /// <summary>Where the last trip went or is going.</summary>
    public static string Heading { get; private set; }

    public string startZone = "WorldMap";

    const float SafeTime = 1.5f; // nothing can hurt you right after loading a game

    /// <summary>The dungeon to grind. Its visit also ends when he dies in there after Old Gulper.</summary>
    public const string Dungeon = "DGrade";

    /// <summary>The Rusty Sword, his first one: see <see cref="ForgetEndedVisits"/>.</summary>
    public const string FirstSword = "Sword Level 1";

    // Dropped items per zone, of the visits that are not over (see VisitGoesOn) and the zone's own while the game is saved and closed.
    static readonly Dictionary<string, List<SaveData.Drop>> leftBehind = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() { Instance = null; Current = Heading = null; Travelling = false; leftBehind.Clear(); }

    void Awake()
    {
        Instance = this;
        if (!TryGetComponent(out SaveGame _)) gameObject.AddComponent<SaveGame>();
        if (!TryGetComponent(out DayClock _)) gameObject.AddComponent<DayClock>();
        if (!TryGetComponent(out TownPortal _)) gameObject.AddComponent<TownPortal>();
    }

    IEnumerator Start()
    {
        string testZone = "";
#if UNITY_EDITOR
        testZone = UnityEditor.SessionState.GetString("PlayZone", ""); // see PlayFromZone
#endif
        Travelling = true;
        GamePause.ReleaseAll(); // coming back to the title: the old scene can't give its pause back
        GamePause.Request(this);
        ScreenFade.Set(1f);
        yield return SceneManager.LoadSceneAsync(UI, LoadSceneMode.Additive);
        yield return null; // the UI has started too

        if (CanTravelTo(testZone)) { yield return Enter(testZone, null, null); yield break; } // no title, nothing saved

        yield return GameMenu.Instance.Title();
        SaveData save = GameMenu.Instance.PickedSave;
        Hero hero = save != null ? (Hero)save.hero : GameMenu.Instance.PickedHero;
        PlayerSkills.Instance.SetHero(hero); // before Restore: the saved skills hang on his start
        if (save != null)
        {
            try { SaveGame.Instance.Restore(save); }
            catch (Exception e) { Debug.LogException(e); Restart(); yield break; } // half a hero must never be saved
        }
        else yield return Prologue.Play(); // before Begin: quitting halfway leaves the slot empty, and it plays again
        SaveGame.Instance.Begin(GameMenu.Instance.PickedSlot, save != null ? save.seconds : 0f, hero);

        bool known = save != null && CanTravelTo(save.zone);
        yield return Enter(known ? save.zone : startZone, null, null, known ? save.position : (Vector2?)null);
        if (save != null) Player.Instance.Health.MakeInvulnerable(SafeTime);
    }

    /// <summary>Save, then start over from the title screen with everything rebuilt.</summary>
    public static void BackToTitle()
    {
        if (Travelling) return;
        SaveGame.Instance.Save();
        Restart();
    }

    static void Restart()
    {
        SaveGame.Instance.Stop(); // first: what follows must not end up in the save
        ScreenFade.Set(1f);
        Travelling = true;
        Current = null;
        // Statics outlive the scenes.
        StoryFlags.Load(null);
        HeroName.Set(null);
        Money.Set(0);
        TownPortal.Load(null);
        GuildGates.Load(null);
        leftBehind.Clear();
        GamePause.ReleaseAll();
        GamePause.Request(Instance); // until the new scene is there
        SceneManager.LoadScene(Home);
    }

    /// <summary>What the player calls a zone (the save slots show it).</summary>
    public static string NameOf(string zone) => WorldPlaces.NameOf(zone);

    /// <summary>What the hero's steps sound like.</summary>
    public static Sound StepSound => WorldPlaces.Find(Current)?.stoneFloor == true ? Sound.StepStone : Sound.StepGrass;

    public static bool CanTravelTo(string zone) => !string.IsNullOrEmpty(zone) && Application.CanStreamedLevelBeLoaded(zone);

    /// <summary>
    /// Leave this zone for another. arriveAt = the name of a waypoint or door there (empty = its SpawnPoint).
    /// hiddenHero = parts of the hero the caller switched off; they come back on arrival.
    /// at = an exact spot instead, if it is free (the town portal).
    /// </summary>
    public static bool Travel(string zone, string arriveAt = null, List<SpriteRenderer> hiddenHero = null, Vector2? at = null)
    {
        if (Instance == null || Travelling || !CanTravelTo(zone))
        {
            if (!Travelling) Debug.LogError($"[Zones] Can't travel to '{zone}'. Is it in the build's scene list, and was the game started from Bootstrap?");
            return false;
        }
        Travelling = true;
        Heading = zone;
        TownPortal.Leaving(zone);
        GuildGates.Leaving(zone, TownPortal.Trip != null);
        // Anything open closes and gives back its own pause; what's left belongs to the zone we leave.
        if (InventoryManager.Instance != null && InventoryManager.Instance.IsOpen) InventoryManager.Instance.CloseInventory();
        if (TradeWindow.Instance != null) TradeWindow.Instance.Close();
        if (SkillTreeScreen.Instance != null) SkillTreeScreen.Instance.Close();
        if (WorldMapScreen.Instance != null) WorldMapScreen.Instance.Close();
        if (GuildMapScreen.Instance != null) GuildMapScreen.Instance.Close();
        if (DialogueSystem.Instance != null) DialogueSystem.Instance.CloseNow();
        GamePause.Request(Instance);
        Instance.StartCoroutine(Instance.Go(zone, arriveAt, hiddenHero, at));
        return true;
    }

    IEnumerator Go(string zone, string arriveAt, List<SpriteRenderer> hiddenHero, Vector2? at)
    {
        yield return ScreenFade.To(1f, 0.15f);

        Scene old = SceneManager.GetSceneByName(Current);
        foreach (var drop in OnTheGround(old)) AddDrop(drop);
        ForgetEndedVisits(zone);
        Current = null;
        SceneManager.SetActiveScene(gameObject.scene);
        if (old.isLoaded) yield return SceneManager.UnloadSceneAsync(old);
        yield return Resources.UnloadUnusedAssets(); // the old zone's pictures
        // A pause asked for by something in the old zone can never be given back.
        GamePause.ReleaseAll();
        GamePause.Request(this);

        yield return Enter(zone, arriveAt, hiddenHero, at);
    }

    IEnumerator Enter(string zone, string arriveAt, List<SpriteRenderer> hiddenHero, Vector2? at = null)
    {
        yield return SceneManager.LoadSceneAsync(zone, LoadSceneMode.Additive);
        Scene scene = SceneManager.GetSceneByName(zone);
        SceneManager.SetActiveScene(scene); // drops and effects belong to the zone and go when it goes
        Current = zone;
        WorldPlaces.MarkFound(zone);
        TownPortal.Loaded(scene); // before anything has moved
        GuildGateLook.Dress(scene);
        PutDropsBack(zone);

        Waypoint waypoint = string.IsNullOrEmpty(arriveAt) ? null
            : scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Waypoint>()).FirstOrDefault(w => w.name == arriveAt);
        Door door = waypoint != null || string.IsNullOrEmpty(arriveAt) ? null : FindObjectsByType<Door>().FirstOrDefault(d => d.name == arriveAt);
        if (waypoint == null && door == null && !string.IsNullOrEmpty(arriveAt)) Debug.LogWarning($"[Zones] No waypoint or door '{arriveAt}' in {zone}: arriving at its SpawnPoint.");
        GameObject spawn = GameObject.FindWithTag("RespawnPoint");
        if (waypoint == null && spawn == null) Debug.LogWarning($"[Zones] {zone} has no SpawnPoint (tag RespawnPoint).");

        if (Player.Instance.Movement != null) Player.Instance.Movement.Halt(true);
        Vector3 place = waypoint != null ? waypoint.transform.position : door != null ? (Vector3)door.arriveSpot : spawn != null ? spawn.transform.position : Vector3.zero;
        if (at.HasValue && IsFree(at.Value + HeroBody())) place = at.Value;
        Waypoint.MovePlayer(place);
        if (door != null) Player.Instance.Movement.Face(-door.way);
        SaveGame.Instance.Arrived(place);
        yield return null; // everything in the zone has started, and the camera has drawn it
        yield return null; // a second one, or the long loading frame would swallow the fade

        Travelling = false;
        if (waypoint != null) waypoint.ArriveHere(hiddenHero); // plays its beam, lifts the black, holds its own pause
        else
        {
            Waypoint.Show(hiddenHero);
            StartCoroutine(ScreenFade.To(0f, 0.25f));
        }
        GamePause.Release(this);
    }

    // The middle of his collider, from his root. That is what has to fit, not his waist.
    static Vector2 HeroBody() => Player.Instance.TryGetComponent(out CapsuleCollider2D body) ? body.offset * (Vector2)body.transform.localScale : Vector2.zero;

    /// <summary>Not inside a wall or tree: the zone may have been painted over since the game was saved.</summary>
    public static bool IsFree(Vector2 at)
    {
        if (ZoneLimits.Current != null && !ZoneLimits.Current.area.Contains(at)) return false;
        if (DungeonMap.Current != null && !DungeonMap.Current.IsFloor(at)) return false;
        foreach (var map in FindObjectsByType<TilemapCollider2D>(FindObjectsSortMode.None))
            if (!map.isTrigger && map.TryGetComponent(out Tilemap tiles) && tiles.HasTile(tiles.WorldToCell(at))) return false;
        Physics2D.SyncTransforms();
        foreach (var solid in Physics2D.OverlapCircleAll(at, 0.2f))
            if (IsSolid(solid)) return false;
        return true;
    }

    /// <summary>Something that stays in the way: not the hero, an enemy or a trigger.</summary>
    public static bool IsSolid(Collider2D c) => !c.isTrigger && !c.CompareTag("Enemy") && c.GetComponentInParent<Player>() == null;

    // ------------------------------------------------------------ dropped items

    /// <summary>
    /// Does <paramref name="zone"/>'s loot wait for him while he goes to <paramref name="heading"/>? Leaving an area ends the visit. It goes on
    /// only where his town portal leads back to, and between Ashford's square and its rooms, which are all Ashford.
    /// </summary>
    public static bool VisitGoesOn(string zone, string heading, string portalZone) =>
        zone == portalZone || TownPortal.IsTown(zone) && TownPortal.IsTown(heading);

    // What lay in the other areas is gone, also what he put down himself. One thing is never lost: with no weapon at all, his first sword.
    static void ForgetEndedVisits(string heading)
    {
        bool unarmed = !HasAWeapon();
        foreach (string zone in leftBehind.Keys.Where(z => !VisitGoesOn(z, heading, TownPortal.Trip?.zone)).ToList())
        {
            int sword = unarmed ? leftBehind[zone].FindIndex(d => d.item == FirstSword) : -1;
            if (sword < 0) { leftBehind.Remove(zone); continue; }
            leftBehind[zone] = new List<SaveData.Drop> { leftBehind[zone][sword] };
            unarmed = false;
        }
    }

    static bool HasAWeapon()
    {
        if (PlayerCombatStats.Instance != null && PlayerCombatStats.Instance.HasWeapon) return true;
        var bag = InventoryManager.Instance != null ? InventoryManager.Instance.Slots : null;
        if (bag != null)
            for (int i = 0; i < bag.Count; i++)
                if (!bag.IsEmpty(i) && bag.GetItem(i).equipSlot == EquipSlot.Weapon) return true;
        return false;
    }

    /// <summary>Everything lying around in every zone, for the save file.</summary>
    public static List<SaveData.Drop> AllDrops()
    {
        var all = leftBehind.SelectMany(z => z.Value).ToList();
        all.AddRange(OnTheGround(SceneManager.GetSceneByName(Current)));
        return all;
    }

    public static void LoadDrops(List<SaveData.Drop> drops)
    {
        leftBehind.Clear();
        foreach (var drop in drops) AddDrop(drop);
    }

    static void AddDrop(SaveData.Drop drop)
    {
        if (!leftBehind.TryGetValue(drop.zone, out var list)) leftBehind[drop.zone] = list = new List<SaveData.Drop>();
        list.Add(drop);
    }

    static List<SaveData.Drop> OnTheGround(Scene zone)
    {
        var drops = new List<SaveData.Drop>();
        if (!zone.isLoaded) return drops;
        foreach (var root in zone.GetRootGameObjects())
            if (root.name.EndsWith("(Clone)") && root.TryGetComponent(out ItemPickup drop) && drop.item != null && !drop.IsTaken) // not the ones placed in the scene
                drops.Add(new SaveData.Drop { zone = zone.name, item = drop.item.itemName, at = drop.Home, count = drop.count, roll = SaveData.Roll.Of(drop.item), putDown = drop.PutDown });
        return drops;
    }

    static void PutDropsBack(string zone)
    {
        if (!leftBehind.TryGetValue(zone, out var drops)) return;
        // The place was rebuilt since: what would lie inside a wall moves to where he passes.
        var edges = ZoneLimits.Current;
        var plan = DungeonMap.Current;
        int lost = 0;
        if (edges != null || plan != null)
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                if (edges != null ? IsFree(d.at) : plan.IsFloor(d.at)) continue;
                d.at = (edges != null ? edges.lostThings : plan.lostThings) + new Vector2(lost % 5 - 2, -0.6f * (lost / 5));
                drops[i] = d;
                lost++;
            }
        // Unknown items stay on the list.
        drops.RemoveAll(d =>
        {
            ItemPickup pickup = ItemLookup.FindItem(d.item) != null ? ItemDropper.Spawn(ItemLookup.Make(d.item, d.roll), d.at, d.count) : null;
            if (pickup != null) pickup.PutDown = d.putDown;
            return pickup != null;
        });
    }
}
