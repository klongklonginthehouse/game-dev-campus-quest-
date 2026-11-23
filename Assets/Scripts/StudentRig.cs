using UnityEngine;

/// <summary>What a student's hair does at the back and the fringe.</summary>
public enum Haircut
{
    ShortFringe,
    SidePart,
    Curtains,
    Bun
}

/// <summary>Eye block proportions. Cheap, but they change the whole face read.</summary>
public enum EyeShape
{
    Wide,
    Narrow,
    Almond
}

/// <summary>Mouth block arrangement.</summary>
public enum MouthShape
{
    Neutral,
    Smile,
    Open
}

/// <summary>
/// Everything that differs between two students. The uniform cut is deliberately
/// not in here: every student in the game wears the identical SNSU polo, so the
/// only knobs are skin, hair, eyes and mouth. The shirt colours are the one
/// exception, and they default to the shared white, so nothing changes unless a
/// caller asks for a different one.
/// </summary>
public struct StudentLook
{
    public Color Skin;
    public Color SkinShade;
    public Color Hair;
    public Haircut Haircut;
    public EyeShape Eyes;
    public MouthShape Mouth;
    public bool Glasses;

    /// <summary>
    /// Optional shirt overrides. Alpha 0 means "keep the standard SNSU white",
    /// so every student and the player share the same polo by default and only a
    /// caller that deliberately dresses someone differently touches these.
    /// </summary>
    public Color Shirt;
    public Color ShirtShade;

    /// <summary>Draws a necktie over the placket. Faculty only.</summary>
    public bool Tie;

    /// <summary>
    /// Optional flared skirt. Alpha 0 keeps the standard black trousers; any
    /// other colour swaps the trousers for a skirt, bare legs and ankle socks.
    /// </summary>
    public Color Skirt;

    /// <summary>The player's own look, unchanged from the original build.</summary>
    public static StudentLook Player
    {
        get
        {
            return new StudentLook
            {
                Skin = new Color(0.82f, 0.63f, 0.48f),
                SkinShade = new Color(0.71f, 0.53f, 0.40f),
                Hair = new Color(0.07f, 0.07f, 0.08f),
                Haircut = Haircut.ShortFringe,
                Eyes = EyeShape.Wide,
                Mouth = MouthShape.Neutral,
                Glasses = false
            };
        }
    }
}

/// <summary>
/// The joints of one blocky student. Everything below the root is a child of an
/// unscaled anchor, so the numbers in StudentRig are real world sizes.
/// </summary>
public sealed class StudentBody
{
    public Transform Root;
    public Transform Torso;
    public Transform Head;
    public Transform LeftArm;
    public Transform RightArm;
    public Transform LeftElbow;
    public Transform RightElbow;
    public Transform LeftLeg;
    public Transform RightLeg;
}

/// <summary>
/// Builds the SNSU student out of primitives: white polo with collar, placket,
/// buttons, chest pocket, seal, lanyard and student ID, black trousers, black
/// shoes. Proportions follow R15 (legs 0.70, torso 0.66, head 0.42, total about
/// 1.81 m). The root sits at the feet, the body faces +Z.
///
/// The uniform is written once here so the player and every NPC wear the exact
/// same clothes; only StudentLook varies.
/// </summary>
public static class StudentRig
{
    // Resting A-pose lean: arms hang slightly away from the torso.
    public const float ArmRestAngle = 6f;

    // ---------------- SHARED PALETTE ----------------
    private static readonly Color DefaultShirt = new Color(0.96f, 0.96f, 0.97f);
    private static readonly Color DefaultShirtShade = new Color(0.80f, 0.82f, 0.85f);
    private static readonly Color Button = new Color(0.56f, 0.58f, 0.62f);
    private static readonly Color Trouser = new Color(0.10f, 0.10f, 0.12f);
    private static readonly Color Leather = new Color(0.06f, 0.06f, 0.07f);
    private static readonly Color Sole = new Color(0.03f, 0.03f, 0.04f);
    private static readonly Color Ink = new Color(0.09f, 0.09f, 0.11f);
    private static readonly Color Card = new Color(0.94f, 0.95f, 0.96f);
    private static readonly Color LanyardGreen = new Color(0.08f, 0.42f, 0.20f);
    private static readonly Color LanyardBlack = new Color(0.10f, 0.12f, 0.11f);
    private static readonly Color SealGreen = new Color(0.10f, 0.45f, 0.22f);
    private static readonly Color SealGold = new Color(0.95f, 0.78f, 0.16f);
    private static readonly Color GlassFrame = new Color(0.13f, 0.13f, 0.15f);
    private static readonly Color TieBody = new Color(0.38f, 0.09f, 0.13f);
    private static readonly Color TieBar = new Color(0.85f, 0.70f, 0.24f);
    private static readonly Color Sock = new Color(0.94f, 0.94f, 0.95f);

    public static StudentBody Build(Transform parent, string name, StudentLook look)
    {
        var body = new StudentBody();

        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        body.Root = root.transform;

        var torso = Pivot("Torso", root.transform, new Vector3(0f, 1.03f, 0f));
        body.Torso = torso;

        Uniform(torso, look);
        Lanyard(torso);

        var head = Pivot("Head", root.transform, new Vector3(0f, 1.60f, 0f));
        body.Head = head;
        Cube("Head Mesh", head, Vector3.zero, new Vector3(0.42f, 0.42f, 0.42f), look.Skin);
        Face(head, look);
        Hair(head, look);

        body.LeftArm = BuildArm(root.transform, -1f, look, out body.LeftElbow);
        body.RightArm = BuildArm(root.transform, 1f, look, out body.RightElbow);
        body.LeftLeg = BuildLeg(root.transform, -1f, look);
        body.RightLeg = BuildLeg(root.transform, 1f, look);

        if (look.Skirt.a > 0f)
            SkirtMesh(root.transform, look);

        return body;
    }

    // ------------------------------------------------------------------
    // Uniform
    // ------------------------------------------------------------------

    private static void Uniform(Transform torso, StudentLook look)
    {
        Color shirt = ShirtOf(look);
        Color shade = ShirtShadeOf(look);

        Cube("Torso Mesh", torso, Vector3.zero, new Vector3(0.56f, 0.66f, 0.30f), shirt);
        Cube("Neck", torso, new Vector3(0f, 0.33f, 0f), new Vector3(0.17f, 0.09f, 0.17f), look.Skin);

        // Collar: shoulder yoke plus two folded points at the throat.
        Cube("Collar Yoke", torso, new Vector3(0f, 0.30f, 0.01f),
            new Vector3(0.32f, 0.06f, 0.28f), shirt);
        Cube("Collar Left", torso, new Vector3(-0.085f, 0.252f, 0.147f),
            new Vector3(0.115f, 0.125f, 0.012f), shirt, new Vector3(0f, 0f, 20f));
        Cube("Collar Right", torso, new Vector3(0.085f, 0.252f, 0.147f),
            new Vector3(0.115f, 0.125f, 0.012f), shirt, new Vector3(0f, 0f, -20f));

        // Button placket down the centre with three buttons.
        Cube("Placket", torso, new Vector3(0f, 0.06f, 0.151f),
            new Vector3(0.05f, 0.50f, 0.010f), shade);
        Cube("Button 1", torso, new Vector3(0f, 0.215f, 0.158f),
            new Vector3(0.032f, 0.032f, 0.010f), Button);
        Cube("Button 2", torso, new Vector3(0f, 0.055f, 0.158f),
            new Vector3(0.032f, 0.032f, 0.010f), Button);
        Cube("Button 3", torso, new Vector3(0f, -0.105f, 0.158f),
            new Vector3(0.032f, 0.032f, 0.010f), Button);

        // Chest pocket on the wearer's left (-X, because the body faces +Z).
        Cube("Pocket", torso, new Vector3(-0.155f, 0.105f, 0.151f),
            new Vector3(0.16f, 0.17f, 0.010f), shirt);
        Cube("Pocket Seam", torso, new Vector3(-0.155f, 0.188f, 0.156f),
            new Vector3(0.16f, 0.012f, 0.006f), shade);

        // SNSU seal: green disc, gold ring, green core.
        Disc("Seal Rim", torso, new Vector3(-0.155f, 0.100f, 0.156f), 0.135f, 0.012f, SealGreen);
        Disc("Seal Ring", torso, new Vector3(-0.155f, 0.100f, 0.160f), 0.104f, 0.012f, SealGold);
        Disc("Seal Core", torso, new Vector3(-0.155f, 0.100f, 0.164f), 0.056f, 0.012f, SealGreen);

        if (look.Tie)
            Necktie(torso);
    }

    private static Color ShirtOf(StudentLook look)
    {
        return look.Shirt.a > 0f ? look.Shirt : DefaultShirt;
    }

    private static Color ShirtShadeOf(StudentLook look)
    {
        return look.ShirtShade.a > 0f ? look.ShirtShade : DefaultShirtShade;
    }

    /// <summary>
    /// Faculty necktie: knot under the collar, three tapering segments down over
    /// the placket, a diamond point and a gold bar. Every piece sits just proud
    /// of the shirt so it never z-fights the placket it covers.
    /// </summary>
    private static void Necktie(Transform torso)
    {
        Cube("Tie Knot", torso, new Vector3(0f, 0.245f, 0.160f),
            new Vector3(0.062f, 0.058f, 0.016f), TieBody);
        Cube("Tie Upper", torso, new Vector3(0f, 0.168f, 0.158f),
            new Vector3(0.058f, 0.095f, 0.014f), TieBody);
        Cube("Tie Mid", torso, new Vector3(0f, 0.070f, 0.158f),
            new Vector3(0.080f, 0.095f, 0.014f), TieBody);
        Cube("Tie Lower", torso, new Vector3(0f, -0.020f, 0.158f),
            new Vector3(0.098f, 0.090f, 0.014f), TieBody);
        Cube("Tie Tip", torso, new Vector3(0f, -0.082f, 0.158f),
            new Vector3(0.070f, 0.070f, 0.014f), TieBody, new Vector3(0f, 0f, 45f));
        Cube("Tie Bar", torso, new Vector3(0f, 0.118f, 0.163f),
            new Vector3(0.090f, 0.014f, 0.008f), TieBar);
    }

    private static void Lanyard(Transform torso)
    {
        Cube("Lanyard Shoulder Left", torso, new Vector3(-0.10f, 0.345f, 0.02f),
            new Vector3(0.042f, 0.05f, 0.28f), LanyardGreen);
        Cube("Lanyard Shoulder Right", torso, new Vector3(0.10f, 0.345f, 0.02f),
            new Vector3(0.042f, 0.05f, 0.28f), LanyardGreen);
        Cube("Lanyard Nape", torso, new Vector3(0f, 0.315f, -0.135f),
            new Vector3(0.22f, 0.045f, 0.05f), LanyardGreen);

        Cube("Strap Left", torso, new Vector3(-0.075f, 0.14f, 0.152f),
            new Vector3(0.036f, 0.36f, 0.012f), LanyardGreen, new Vector3(0f, 0f, 6f));
        Cube("Strap Right", torso, new Vector3(0.075f, 0.14f, 0.152f),
            new Vector3(0.036f, 0.36f, 0.012f), LanyardGreen, new Vector3(0f, 0f, -6f));
        Cube("Strap Tick Left", torso, new Vector3(-0.0844f, 0.2295f, 0.156f),
            new Vector3(0.038f, 0.18f, 0.012f), LanyardBlack, new Vector3(0f, 0f, 6f));
        Cube("Strap Tick Right", torso, new Vector3(0.0844f, 0.2295f, 0.156f),
            new Vector3(0.038f, 0.18f, 0.012f), LanyardBlack, new Vector3(0f, 0f, -6f));

        var badge = Pivot("Student ID", torso, new Vector3(0f, -0.115f, 0.158f));
        Cube("ID Card", badge, Vector3.zero, new Vector3(0.15f, 0.19f, 0.010f), Card);
        Cube("ID Clip", badge, new Vector3(0f, 0.105f, 0.002f),
            new Vector3(0.05f, 0.03f, 0.008f), Button);
        Cube("ID Header", badge, new Vector3(0f, 0.062f, 0.002f),
            new Vector3(0.13f, 0.028f, 0.006f), SealGreen);
        Cube("ID Photo", badge, new Vector3(-0.032f, 0.005f, 0.002f),
            new Vector3(0.055f, 0.07f, 0.006f), new Color(0.72f, 0.54f, 0.41f));
        Cube("ID Line 1", badge, new Vector3(0.032f, 0.012f, 0.002f),
            new Vector3(0.055f, 0.013f, 0.005f), Ink);
        Cube("ID Line 2", badge, new Vector3(0.032f, -0.012f, 0.002f),
            new Vector3(0.050f, 0.011f, 0.005f), Ink);
        Cube("ID Line 3", badge, new Vector3(0.018f, -0.050f, 0.002f),
            new Vector3(0.075f, 0.010f, 0.005f), Ink);
    }

    // ------------------------------------------------------------------
    // Face
    // ------------------------------------------------------------------

    private static void Face(Transform head, StudentLook look)
    {
        float eyeWidth;
        float eyeHeight;

        if (look.Eyes == EyeShape.Narrow)
        {
            eyeWidth = 0.088f;
            eyeHeight = 0.052f;
        }
        else if (look.Eyes == EyeShape.Almond)
        {
            eyeWidth = 0.064f;
            eyeHeight = 0.082f;
        }
        else
        {
            eyeWidth = 0.075f;
            eyeHeight = 0.075f;
        }

        for (int side = -1; side <= 1; side += 2)
        {
            float x = 0.095f * side;

            Cube("Eye", head, new Vector3(x, 0.048f, 0.213f),
                new Vector3(eyeWidth, eyeHeight, 0.012f), Ink);

            // Brow angle is the whole expression: inner ends low reads stern,
            // outer ends low reads soft.
            float browTilt = look.Mouth == MouthShape.Smile ? 4f * side : -3f * side;
            Cube("Brow", head, new Vector3(x, 0.048f + eyeHeight * 0.5f + 0.042f, 0.213f),
                new Vector3(eyeWidth + 0.022f, 0.016f, 0.012f), look.Hair,
                new Vector3(0f, 0f, browTilt));
        }

        if (look.Glasses)
            Glasses(head, eyeWidth, eyeHeight);

        if (look.Mouth == MouthShape.Smile)
        {
            Cube("Mouth", head, new Vector3(0f, -0.088f, 0.213f),
                new Vector3(0.098f, 0.020f, 0.012f), Ink);
            Cube("Mouth Corner Left", head, new Vector3(-0.058f, -0.068f, 0.213f),
                new Vector3(0.028f, 0.026f, 0.012f), Ink);
            Cube("Mouth Corner Right", head, new Vector3(0.058f, -0.068f, 0.213f),
                new Vector3(0.028f, 0.026f, 0.012f), Ink);
        }
        else if (look.Mouth == MouthShape.Open)
        {
            Cube("Mouth", head, new Vector3(0f, -0.080f, 0.213f),
                new Vector3(0.072f, 0.048f, 0.012f), Ink);
        }
        else
        {
            Cube("Mouth", head, new Vector3(0f, -0.075f, 0.213f),
                new Vector3(0.130f, 0.024f, 0.012f), Ink);
        }
    }

    /// <summary>
    /// Rectangular frames around each eye plus a bridge. Nine thin cubes is
    /// cheaper than a lens mesh and reads correctly at gameplay distance.
    /// </summary>
    private static void Glasses(Transform head, float eyeWidth, float eyeHeight)
    {
        float halfWidth = eyeWidth * 0.5f + 0.016f;
        float halfHeight = eyeHeight * 0.5f + 0.014f;
        const float bar = 0.012f;
        const float z = 0.222f;

        for (int side = -1; side <= 1; side += 2)
        {
            float x = 0.095f * side;
            Cube("Glasses Top", head, new Vector3(x, 0.048f + halfHeight, z),
                new Vector3(halfWidth * 2f, bar, 0.010f), GlassFrame);
            Cube("Glasses Bottom", head, new Vector3(x, 0.048f - halfHeight, z),
                new Vector3(halfWidth * 2f, bar, 0.010f), GlassFrame);
            Cube("Glasses Outer", head, new Vector3(x + halfWidth * side, 0.048f, z),
                new Vector3(bar, halfHeight * 2f, 0.010f), GlassFrame);
        }

        Cube("Glasses Bridge", head, new Vector3(0f, 0.048f + halfHeight * 0.35f, z),
            new Vector3(0.095f, bar, 0.010f), GlassFrame);
        Cube("Glasses Temple", head, new Vector3(0f, 0.048f + halfHeight, 0.196f),
            new Vector3(0.42f, bar * 0.8f, 0.030f), GlassFrame);
    }

    // ------------------------------------------------------------------
    // Hair
    // ------------------------------------------------------------------

    private static void Hair(Transform head, StudentLook look)
    {
        Color hair = look.Hair;

        Cube("Hair Cap", head, new Vector3(0f, 0.225f, -0.005f),
            new Vector3(0.44f, 0.09f, 0.44f), hair);
        Cube("Hair Back", head, new Vector3(0f, 0.03f, -0.215f),
            new Vector3(0.44f, 0.34f, 0.09f), hair);

        if (look.Haircut == Haircut.Curtains)
        {
            // Shoulder-length: back panel drops past the jaw and both sides
            // widen so the silhouette reads clearly from behind.
            Cube("Hair Back Long", head, new Vector3(0f, -0.16f, -0.205f),
                new Vector3(0.42f, 0.38f, 0.11f), hair);
            Cube("Hair Side Left", head, new Vector3(-0.215f, 0.02f, 0f),
                new Vector3(0.095f, 0.44f, 0.40f), hair);
            Cube("Hair Side Right", head, new Vector3(0.215f, 0.02f, 0f),
                new Vector3(0.095f, 0.44f, 0.40f), hair);
            Cube("Hair Fringe Left", head, new Vector3(-0.105f, 0.155f, 0.205f),
                new Vector3(0.225f, 0.145f, 0.095f), hair, new Vector3(0f, 0f, -7f));
            Cube("Hair Fringe Right", head, new Vector3(0.105f, 0.150f, 0.205f),
                new Vector3(0.225f, 0.135f, 0.095f), hair, new Vector3(0f, 0f, 6f));
        }
        else if (look.Haircut == Haircut.Bun)
        {
            Cube("Hair Side Left", head, new Vector3(-0.215f, 0.06f, 0f),
                new Vector3(0.085f, 0.28f, 0.41f), hair);
            Cube("Hair Side Right", head, new Vector3(0.215f, 0.06f, 0f),
                new Vector3(0.085f, 0.28f, 0.41f), hair);
            Cube("Hair Fringe", head, new Vector3(0f, 0.168f, 0.205f),
                new Vector3(0.44f, 0.125f, 0.09f), hair, new Vector3(-4f, 0f, 0f));
            Cube("Hair Bun", head, new Vector3(0f, 0.235f, -0.235f),
                new Vector3(0.20f, 0.20f, 0.18f), hair);
            Cube("Hair Bun Tie", head, new Vector3(0f, 0.235f, -0.165f),
                new Vector3(0.10f, 0.10f, 0.04f), LanyardBlack);
        }
        else if (look.Haircut == Haircut.SidePart)
        {
            Cube("Hair Side Left", head, new Vector3(-0.215f, 0.06f, 0f),
                new Vector3(0.085f, 0.30f, 0.42f), hair);
            Cube("Hair Side Right", head, new Vector3(0.215f, 0.06f, 0f),
                new Vector3(0.085f, 0.30f, 0.42f), hair);
            // Deep part on the wearer's right, sweep falls to the left.
            Cube("Hair Sweep", head, new Vector3(-0.09f, 0.165f, 0.208f),
                new Vector3(0.26f, 0.135f, 0.09f), hair, new Vector3(0f, 0f, -12f));
            Cube("Hair Part", head, new Vector3(0.135f, 0.155f, 0.208f),
                new Vector3(0.115f, 0.115f, 0.09f), hair, new Vector3(0f, 0f, 9f));
            Cube("Hair Tuft", head, new Vector3(0.055f, 0.275f, 0.05f),
                new Vector3(0.14f, 0.065f, 0.16f), hair, new Vector3(0f, -22f, -6f));
        }
        else
        {
            Cube("Hair Side Left", head, new Vector3(-0.215f, 0.06f, 0f),
                new Vector3(0.09f, 0.30f, 0.42f), hair);
            Cube("Hair Side Right", head, new Vector3(0.215f, 0.06f, 0f),
                new Vector3(0.09f, 0.30f, 0.42f), hair);
            Cube("Hair Fringe", head, new Vector3(0f, 0.16f, 0.205f),
                new Vector3(0.44f, 0.14f, 0.09f), hair);
            Cube("Hair Tuft A", head, new Vector3(-0.09f, 0.275f, 0.02f),
                new Vector3(0.13f, 0.075f, 0.15f), hair, new Vector3(0f, 18f, 8f));
            Cube("Hair Tuft B", head, new Vector3(0.085f, 0.27f, -0.06f),
                new Vector3(0.14f, 0.07f, 0.13f), hair, new Vector3(0f, -14f, -9f));
            Cube("Hair Tuft C", head, new Vector3(0.005f, 0.265f, 0.12f),
                new Vector3(0.11f, 0.065f, 0.11f), hair, new Vector3(0f, 32f, 5f));
        }
    }

    // ------------------------------------------------------------------
    // Limbs
    // ------------------------------------------------------------------

    /// <summary>
    /// Short-sleeved polo arm: shirt-coloured sleeve to just below the shoulder,
    /// bare forearm and hand below it. The elbow sits at the sleeve hem so the
    /// forearm can fold against the chest for the anthem stance, and it rests at
    /// identity so the limb looks exactly like a single rigid block.
    /// </summary>
    private static Transform BuildArm(Transform root, float side, StudentLook look, out Transform elbow)
    {
        var shoulder = Pivot(side < 0f ? "Left Arm Pivot" : "Right Arm Pivot", root,
            new Vector3(0.39f * side, 1.33f, 0f));
        shoulder.localRotation = Quaternion.Euler(0f, 0f, ArmRestAngle * side);

        Cube("Sleeve", shoulder, new Vector3(0f, -0.135f, 0f),
            new Vector3(0.235f, 0.28f, 0.255f), ShirtOf(look));
        Cube("Sleeve Hem", shoulder, new Vector3(0f, -0.272f, 0f),
            new Vector3(0.245f, 0.028f, 0.265f), ShirtShadeOf(look));

        elbow = Pivot("Elbow", shoulder, new Vector3(0f, -0.286f, 0f));
        Cube("Forearm", elbow, new Vector3(0f, -0.144f, 0f),
            new Vector3(0.20f, 0.34f, 0.22f), look.Skin);
        Cube("Hand", elbow, new Vector3(0f, -0.349f, 0f),
            new Vector3(0.205f, 0.10f, 0.225f), look.Skin);

        return shoulder;
    }

    /// <summary>
    /// One leg. Trousers by default; a student wearing a skirt gets the same
    /// limb in skin with a white ankle sock, because the skirt covers the thigh
    /// and black trousers under it would read as a mistake.
    /// </summary>
    private static Transform BuildLeg(Transform root, float side, StudentLook look)
    {
        var hip = Pivot(side < 0f ? "Left Leg Pivot" : "Right Leg Pivot", root,
            new Vector3(0.135f * side, 0.70f, 0f));

        bool bare = look.Skirt.a > 0f;

        // A skirted student's leg stops just above the hem: nothing above it
        // exists, so the thigh cannot swing forward through the skirt on the walk
        // cycle. What shows below the hem is skin all the way to the sock.
        Cube(bare ? "Leg" : "Trouser", hip,
            new Vector3(0f, bare ? -0.425f : -0.305f, 0f),
            new Vector3(0.24f, bare ? 0.37f : 0.61f, 0.26f),
            bare ? look.Skin : Trouser);

        if (bare)
        {
            Cube("Sock", hip, new Vector3(0f, -0.575f, 0f),
                new Vector3(0.245f, 0.10f, 0.265f), Sock);
        }

        Cube("Shoe", hip, new Vector3(0f, -0.655f, 0.045f),
            new Vector3(0.26f, 0.09f, 0.34f), Leather);
        Cube("Sole", hip, new Vector3(0f, -0.690f, 0.045f),
            new Vector3(0.265f, 0.02f, 0.345f), Sole);

        return hip;
    }

    /// <summary>
    /// Pleated skirt as four stacked slabs, each a little wider than the one
    /// above, so the silhouette flares from the waist to the hem. Parented to the
    /// root rather than to the hips on purpose: legs swing inside it, the skirt
    /// itself stays put, which is how a stiff uniform skirt actually moves. The
    /// hem slab carries a darker band so the pleats read at a distance.
    /// </summary>
    private static void SkirtMesh(Transform root, StudentLook look)
    {
        Color cloth = look.Skirt;
        Color hem = new Color(cloth.r * 0.78f, cloth.g * 0.78f, cloth.b * 0.78f, 1f);

        Cube("Skirt Waist", root, new Vector3(0f, 0.755f, 0f),
            new Vector3(0.46f, 0.11f, 0.30f), cloth);
        Cube("Skirt Panel", root, new Vector3(0f, 0.655f, 0f),
            new Vector3(0.50f, 0.10f, 0.32f), cloth);
        Cube("Skirt Flare", root, new Vector3(0f, 0.560f, 0f),
            new Vector3(0.54f, 0.10f, 0.34f), cloth);
        Cube("Skirt Hem", root, new Vector3(0f, 0.470f, 0f),
            new Vector3(0.58f, 0.09f, 0.36f), hem);
    }

    // ------------------------------------------------------------------
    // Primitives
    // ------------------------------------------------------------------

    private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
    {
        var pivot = new GameObject(name);
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = localPosition;
        return pivot.transform;
    }

    private static GameObject Cube(string name, Transform parent, Vector3 localPosition,
        Vector3 size, Color color, Vector3 eulerAngles = default(Vector3))
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, false);
        cube.transform.localPosition = localPosition;
        cube.transform.localRotation = Quaternion.Euler(eulerAngles);
        cube.transform.localScale = size;
        Object.Destroy(cube.GetComponent<Collider>());
        SetColor(cube, color);
        return cube;
    }

    /// <summary>
    /// Flat primitive disc facing +Z, used for the circular SNSU seal. Unity's
    /// cylinder is 2 units tall and 1 unit across, so the Y scale is halved to
    /// get the wanted thickness and X/Z scale equal the diameter.
    /// </summary>
    private static GameObject Disc(string name, Transform parent, Vector3 localPosition,
        float diameter, float thickness, Color color)
    {
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = name;
        disc.transform.SetParent(parent, false);
        disc.transform.localPosition = localPosition;
        disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        disc.transform.localScale = new Vector3(diameter, thickness * 0.5f, diameter);
        Object.Destroy(disc.GetComponent<Collider>());
        SetColor(disc, color);
        return disc;
    }

    private static void SetColor(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (renderer == null)
            return;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        var material = new Material(shader);
        material.color = color;

        // sharedMaterial skips the per-renderer clone that .material allocates;
        // every cube owns its own material anyway, so nothing is shared by mistake.
        renderer.sharedMaterial = material;
    }
}
