using NUnit.Framework;
using UnityEditor;

/// <summary>Elda's close-ups are for the talk boxes only (Tools/Redesign/Elda_Portraits/BRIEF.md).</summary>
public class CloseFaceTests
{
    /// <summary>The shop window and the Bonds page are built from AllFaces, so it keeps the old pictures.</summary>
    [Test]
    public void AllFacesKeepsHerOldPicture() =>
        StringAssert.DoesNotEndWith("Elda_Close_Faces.png", AssetDatabase.GetAssetPath(EldaArtBuilder.AllFaces()["Elda_polite_smile"]));
}
