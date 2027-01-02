using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>What the hero wears: every picture of him has its version in boots, cut the same, and the story flag alone decides.</summary>
public class HeroOutfitTests
{
    static HeroOutfits List => Resources.Load<HeroOutfits>("HeroOutfits");

    // Pictures with his feet that belong to the time before the boots, so they have only the one with socks.
    static readonly string[] OnlyInSocks = { "Hero_WakeUp", "Shock_Body", "Hero_Asleep" };

    [TearDown]
    public void Forget() => StoryFlags.Load(null);

    [Test]
    public void EverySheetInUseHasItsBootsVersionCutTheSame()
    {
        // Everything his animations show, and the drinking.
        var shown = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/_Project/Animations/Player" }).Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<AnimationClip>)
            .SelectMany(c => AnimationUtility.GetObjectReferenceCurveBindings(c).Where(b => b.type == typeof(SpriteRenderer) && b.path == "").SelectMany(b => AnimationUtility.GetObjectReferenceCurve(c, b)))
            .Select(k => k.value as Sprite).Where(s => s != null).Append(HeroArtBuilder.Picture())
            .Concat(HeroOutfitBuilder.Sheets.SelectMany(s => HeroOutfitBuilder.Cut(s.plain))).Distinct().ToList();
        Assert.Greater(shown.Count, 60);
        CollectionAssert.IsSubsetOf(shown, List.plain);

        foreach (var outfit in List.outfits)
        {
            Assert.AreEqual(List.plain.Length, outfit.pictures.Length, outfit.name);
            for (int i = 0; i < List.plain.Length; i++)
            {
                Sprite a = List.plain[i], b = outfit.pictures[i];
                Assert.IsNotNull(b, a.name);
                Assert.AreNotEqual(a.texture, b.texture, a.name);
                Assert.AreEqual(a.name.Substring(a.name.LastIndexOf('_')), b.name.Substring(b.name.LastIndexOf('_')), "HeldSword reads the number");
                Assert.AreEqual(new Vector2(a.texture.width, a.texture.height), new Vector2(b.texture.width, b.texture.height), a.name);
                Assert.AreEqual(a.rect, b.rect, a.name);
                Assert.Less(Vector2.Distance(a.pivot, b.pivot), 0.001f, a.name);
                Assert.AreEqual(a.pixelsPerUnit, b.pixelsPerUnit, a.name);
                Assert.AreEqual(a.texture.filterMode, b.texture.filterMode, a.name);
            }
        }
    }

    [Test]
    public void ANewSheetOfHimIsNotForgotten()
    {
        var known = HeroOutfitBuilder.Sheets.Select(s => s.plain).ToHashSet();
        var forgotten = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Art" }).Select(AssetDatabase.GUIDToAssetPath).Where(p =>
        {
            string n = Path.GetFileNameWithoutExtension(p);
            bool his = n.StartsWith("Hero_") || n.StartsWith("Shock_Body") || n.StartsWith("Body") || n.StartsWith("Swordsman_");
            return his && !n.StartsWith("Swordsman_lvl3_") && !p.Contains("/Portraits/") && !known.Contains(p) && !OnlyInSocks.Contains(n)
                   && !List.outfits.Any(o => n.EndsWith("_" + o.name));
        }).ToList();
        CollectionAssert.IsEmpty(forgotten);
    }

    [Test]
    public void SocksBeforeTheBootsAndBootsAfter()
    {
        Sprite plain = List.plain[0], boots = List.outfits.First(o => o.name == "Boots").pictures[0], armour = List.outfits.First(o => o.name == "Armour").pictures[0];
        foreach (var part in Story.Parts)
        {
            StoryFlags.Load(StoryStart.SaveBefore(part).flags);
            Assert.AreEqual(StoryFlags.Has(ArmourPromiseScene.Dressed) ? armour : StoryFlags.Has(BootsScene.BootsOn) ? boots : plain, HeroOutfits.Dress(plain), "before " + part.id);
        }
        StoryFlags.Load(null);
        Assert.AreEqual(plain, HeroOutfits.Dress(plain));
        StoryFlags.Set(BootsScene.BootsOn);
        Assert.AreEqual(boots, HeroOutfits.Dress(plain));
        Assert.AreEqual(boots, HeroOutfits.Dress(boots));
        StoryFlags.Load(new List<string>()); // a new game
        Assert.AreEqual(plain, HeroOutfits.Dress(boots), "back in socks");
    }
}
