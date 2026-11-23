using UnityEngine;

/// <summary>
/// The graduation toga that appears on the player the moment they clear every
/// station and walk through the gate. It is built once, parented to the avatar
/// root and switched off, so the reveal is a SetActive instead of a rig rebuild
/// mid-frame: no re-instantiation, no lost animation references, no hitch.
///
/// Everything hangs off one root, including the bell sleeves. That works because
/// the gown is only ever seen while the graduation pose holds the arms still, so
/// a sleeve does not need to follow the shoulder pivot it is drawn over.
/// </summary>
public sealed class GraduationGown : MonoBehaviour
{
    // Academic black rather than pure black: pure black clips against the sky and
    // loses every fold at the distances the third-person camera sits at.
    private static readonly Color Robe = new Color(0.07f, 0.07f, 0.09f);
    private static readonly Color RobeEdge = new Color(0.11f, 0.11f, 0.14f);
    private static readonly Color Trim = new Color(0.85f, 0.70f, 0.24f);
    private static readonly Color Cord = new Color(0.92f, 0.80f, 0.45f);

    private Transform capRoot;

    /// <summary>Builds the gown on the avatar and leaves it hidden.</summary>
    public static GraduationGown Attach(StudentBody body)
    {
        if (body == null || body.Root == null)
            return null;

        var host = new GameObject("Graduation Toga");
        host.transform.SetParent(body.Root, false);

        var gown = host.AddComponent<GraduationGown>();
        gown.Build(body);

        // The mortarboard hangs off the head bone, not off the robe root, so it
        // has to be switched off on its own. Without this the cap is the only
        // piece still rendering: the uniform body with a graduation hat on top.
        gown.SetVisible(false);
        return gown;
    }

    public void Wear()
    {
        SetVisible(true);
    }

    public void Remove()
    {
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
        if (capRoot != null)
            capRoot.gameObject.SetActive(visible);
    }

    // ------------------------------------------------------------------
    // Construction
    // ------------------------------------------------------------------

    private void Build(StudentBody body)
    {
        // Robe: overlapping slabs from the shoulders to the ankles, each a little
        // wider than the one above it. The bottom sits at y 0.05 so the shoes show
        // under the hem instead of the robe stopping in mid-air.
        Cube("Robe Yoke", transform, new Vector3(0f, 1.325f, 0f),
            new Vector3(0.62f, 0.09f, 0.36f), RobeEdge);
        Cube("Robe Neckline", transform, new Vector3(0f, 1.278f, 0f),
            new Vector3(0.645f, 0.022f, 0.375f), Trim);
        Cube("Robe Chest", transform, new Vector3(0f, 1.160f, 0f),
            new Vector3(0.64f, 0.25f, 0.37f), Robe);
        Cube("Robe Waist", transform, new Vector3(0f, 0.920f, 0f),
            new Vector3(0.67f, 0.27f, 0.38f), Robe);
        Cube("Robe Skirt", transform, new Vector3(0f, 0.640f, 0f),
            new Vector3(0.71f, 0.28f, 0.41f), Robe);
        Cube("Robe Flare", transform, new Vector3(0f, 0.360f, 0f),
            new Vector3(0.76f, 0.28f, 0.45f), Robe);
        Cube("Robe Hem", transform, new Vector3(0f, 0.135f, 0f),
            new Vector3(0.80f, 0.17f, 0.49f), RobeEdge);

        // Bell sleeves over the resting arms, cut at the elbow so the bare forearm
        // and hand still show the way an academic gown leaves them out.
        for (float side = -1f; side <= 1f; side += 2f)
        {
            Cube(side < 0f ? "Sleeve Left" : "Sleeve Right", transform,
                new Vector3(0.405f * side, 1.140f, 0f),
                new Vector3(0.31f, 0.42f, 0.35f), Robe);
            Cube(side < 0f ? "Sleeve Trim Left" : "Sleeve Trim Right", transform,
                new Vector3(0.405f * side, 0.945f, 0f),
                new Vector3(0.33f, 0.034f, 0.37f), Trim);
        }

        // Mortarboard: skull cap, board, button, then a cord running to the front
        // right corner and a tassel hanging off it. It hangs on its own root under
        // the head bone, because it has to turn with the look yet switch off with
        // the robe -- children of the head would stay visible while the uniform is
        // still on.
        var cap = new GameObject("Mortarboard");
        cap.transform.SetParent(body.Head, false);
        capRoot = cap.transform;

        Cube("Cap", capRoot, new Vector3(0f, 0.235f, 0f),
            new Vector3(0.36f, 0.09f, 0.36f), Robe);
        Cube("Cap Board", capRoot, new Vector3(0f, 0.305f, 0f),
            new Vector3(0.54f, 0.022f, 0.54f), RobeEdge);
        Cube("Cap Button", capRoot, new Vector3(0f, 0.324f, 0f),
            new Vector3(0.05f, 0.026f, 0.05f), Trim);

        Cube("Tassel Cord", capRoot, new Vector3(0.105f, 0.316f, 0.055f),
            new Vector3(0.24f, 0.018f, 0.018f), Trim, new Vector3(0f, -28f, 0f));
        Cube("Tassel Drop", capRoot, new Vector3(0.205f, 0.240f, 0.100f),
            new Vector3(0.018f, 0.17f, 0.018f), Trim);
        Cube("Tassel Head", capRoot, new Vector3(0.205f, 0.150f, 0.100f),
            new Vector3(0.056f, 0.062f, 0.056f), Trim);
        Cube("Tassel Skirt", capRoot, new Vector3(0.205f, 0.098f, 0.100f),
            new Vector3(0.046f, 0.072f, 0.046f), Cord);
    }

    // ------------------------------------------------------------------
    // Primitives
    // ------------------------------------------------------------------

    /// <summary>
    /// Same contract as the rig primitives: local position under the parent, real
    /// world size, and the collider removed so the gown can never push the player.
    /// </summary>
    private static void Cube(string name, Transform parent, Vector3 localPosition,
        Vector3 size, Color color, Vector3 eulerAngles = default(Vector3))
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPosition;
        cube.transform.localRotation = Quaternion.Euler(eulerAngles);
        cube.transform.localScale = size;
        Object.Destroy(cube.GetComponent<Collider>());

        var renderer = cube.GetComponent<Renderer>();
        if (renderer == null)
            return;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.color = color;
        renderer.sharedMaterial = material;
    }
}
