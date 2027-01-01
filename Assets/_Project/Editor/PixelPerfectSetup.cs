using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Tools > OpenWorld > Add Pixel Perfect Camera
/// Adds URP's Pixel Perfect Camera to the main camera, set up for 32 pixels-per-unit art on one fixed pixel grid.
/// Undo-able (Ctrl+Z). Save the scene afterwards.
/// </summary>
public static class PixelPerfectSetup
{
    const int AssetsPPU = 32;
    const int RefWidth = 480, RefHeight = 270; // 4 screen pixels per art pixel at 1080p (card 86)

    [MenuItem("Tools/OpenWorld/Add Pixel Perfect Camera")]
    static void Add()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            EditorUtility.DisplayDialog("Add Pixel Perfect Camera",
                "No camera tagged MainCamera in the open scenes. Open the scene with the main camera first.", "OK");
            return;
        }

        Configure(cam);
        Selection.activeGameObject = cam.gameObject;
        Debug.Log($"Pixel Perfect Camera set on '{cam.name}' ({AssetsPPU} PPU, {RefWidth}x{RefHeight}). Save the scene to keep it.", cam);
    }

    /// <summary>Adds/sets up the Pixel Perfect Camera on this camera (undo-able) and marks its scene dirty.</summary>
    public static void Configure(Camera cam)
    {
        var ppc = cam.GetComponent<PixelPerfectCamera>();
        if (ppc == null)
            ppc = Undo.AddComponent<PixelPerfectCamera>(cam.gameObject);
        else
            Undo.RecordObject(ppc, "Configure Pixel Perfect Camera");

        ppc.assetsPPU = AssetsPPU;
        ppc.refResolutionX = RefWidth;
        ppc.refResolutionY = RefHeight;
        ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture; // drawn once per art pixel, then enlarged
        var hidden = new SerializedObject(ppc); // the filter has no property
        hidden.FindProperty("m_FilterMode").intValue = (int)PixelPerfectCamera.PixelPerfectFilterMode.Point;
        hidden.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
    }
}
