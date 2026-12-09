#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Builds the campus into the open scene at edit time so the Hierarchy can be
/// inspected without entering Play mode. This is a convenience only: the objects
/// are marked DontSave, so they never land in the scene file, and Play still
/// builds the real game from scratch exactly as before. The RenderSettings the
/// world tweaks are captured before the build and put back by Clear Preview.
/// </summary>
public static class CampusPreviewMenu
{
    private const string PreviewRootName = "Campus Preview (Editor)";

    private const string BuildPath = "Tools/Virtual Campus Quest/Build Scene Preview";
    private const string ClearPath = "Tools/Virtual Campus Quest/Clear Scene Preview";

    private struct LightingSnapshot
    {
        public bool valid;
        public AmbientMode ambientMode;
        public Color ambientSky;
        public Color ambientEquator;
        public Color ambientGround;
        public float ambientIntensity;
        public bool fog;
        public FogMode fogMode;
        public Color fogColor;
        public float fogStart;
        public float fogEnd;
    }

    private static LightingSnapshot saved;

    /// <summary>
    /// The preview is view-only, so it must not survive into a run. Clearing it as
    /// Play mode is entered keeps the Hierarchy honest: anything seen while playing
    /// was built by the bootstrap, not by the editor menu.
    /// </summary>
    [InitializeOnLoadMethod]
    private static void HookPlayMode()
    {
        EditorApplication.playModeStateChanged += change =>
        {
            if (change == PlayModeStateChange.ExitingEditMode)
                ClearPreview(silent: true);
        };
    }

    [MenuItem(BuildPath, false, 0)]
    private static void BuildPreview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Campus Preview",
                "Stop Play mode first. Play already builds the real campus.", "OK");
            return;
        }

        ClearPreview(silent: true);
        CaptureLighting();

        var root = new GameObject(PreviewRootName);
        root.hideFlags = HideFlags.DontSave;

        CampusWorld.Build(root.transform);

        foreach (var station in ChallengeSystem.BuildStations(root.transform))
        {
            // Enumerated only to run the builder; the station adds itself.
        }

        CampusNpc.BuildAll(root.transform);
        InstructorNpc.Build(root.transform);

        // Children inherit nothing, so the flag is set on every generated object.
        // Without it the preview would be serialised into SampleScene on the next
        // save, and the project would carry a stale duplicate of the world.
        var all = new List<GameObject> { root };
        var transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length; i++)
            all.Add(transforms[i].gameObject);

        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null)
                all[i].hideFlags = HideFlags.DontSave;
        }

        Selection.activeGameObject = root;
        FrameSceneView(root);
        SceneView.RepaintAll();

        Debug.Log("[Campus Preview] Built " + all.Count
            + " objects. Play mode still builds the game from scratch; this is view-only.");
    }

    [MenuItem(ClearPath, false, 1)]
    private static void ClearPreview()
    {
        ClearPreview(silent: false);
    }

    private static void ClearPreview(bool silent)
    {
        var existing = GameObject.Find(PreviewRootName);
        if (existing != null)
        {
            // Find() only sees active scene objects, which is exactly the scope the
            // preview lives in, so nothing from another scene is touched.
            Object.DestroyImmediate(existing);

            if (!silent)
                Debug.Log("[Campus Preview] Cleared.");

            RestoreLighting();
            SceneView.RepaintAll();
        }
        else if (!silent)
        {
            Debug.Log("[Campus Preview] Nothing to clear.");
        }
    }

    private static void CaptureLighting()
    {
        saved = new LightingSnapshot
        {
            valid = true,
            ambientMode = RenderSettings.ambientMode,
            ambientSky = RenderSettings.ambientSkyColor,
            ambientEquator = RenderSettings.ambientEquatorColor,
            ambientGround = RenderSettings.ambientGroundColor,
            ambientIntensity = RenderSettings.ambientIntensity,
            fog = RenderSettings.fog,
            fogMode = RenderSettings.fogMode,
            fogColor = RenderSettings.fogColor,
            fogStart = RenderSettings.fogStartDistance,
            fogEnd = RenderSettings.fogEndDistance,
        };
    }

    private static void RestoreLighting()
    {
        if (!saved.valid)
            return;

        RenderSettings.ambientMode = saved.ambientMode;
        RenderSettings.ambientSkyColor = saved.ambientSky;
        RenderSettings.ambientEquatorColor = saved.ambientEquator;
        RenderSettings.ambientGroundColor = saved.ambientGround;
        RenderSettings.ambientIntensity = saved.ambientIntensity;
        RenderSettings.fog = saved.fog;
        RenderSettings.fogMode = saved.fogMode;
        RenderSettings.fogColor = saved.fogColor;
        RenderSettings.fogStartDistance = saved.fogStart;
        RenderSettings.fogEndDistance = saved.fogEnd;

        saved.valid = false;
    }

    private static void FrameSceneView(GameObject root)
    {
        var view = SceneView.lastActiveSceneView;
        if (view == null)
            return;

        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return;

        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        view.Frame(bounds, false);
        view.Repaint();
    }
}
#endif
