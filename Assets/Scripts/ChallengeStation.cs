using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One learning station. Owns its question data, solved state and pulsing
/// in-world marker so the player can find it without a minimap.
/// </summary>
public sealed class ChallengeStation : MonoBehaviour
{
    public string Title { get; private set; }
    public string Subject { get; private set; }
    public string Prompt { get; private set; }
    public string[] Options { get; private set; }
    public string Explanation { get; private set; }
    public int CorrectIndex { get; private set; }
    public bool IsSolved { get; private set; }

    /// <summary>
    /// Questions a station asks before it counts as cleared. Every tier uses the
    /// same number; difficulty changes the pool and the clock, never the count.
    /// </summary>
    public const int QuestionsPerStation = 3;

    /// <summary>1-based position of the question currently on the card.</summary>
    public int QuestionNumber { get; private set; } = 1;

    /// <summary>How many questions this visit has already answered correctly.</summary>
    public int AnsweredCount { get; private set; }

    public float InteractionRadius => 3.8f;

    private Transform beacon;
    private Renderer[] beaconRenderers;
    private Color[] beaconBase;
    private Color[] beaconGlow;
    private BeaconGlow glowFx;
    private Color accent;
    private ChallengeQuestion[] pool;

    // The three questions this visit will ask, drawn without repeats so a single
    // station never shows the same card twice in one run.
    private readonly List<ChallengeQuestion> queue = new();
    private int queueIndex;

    // Motion of the floating marker. The plain sphere keeps the original strong
    // pulse and quick spin; the Computer Lab model turns slowly, breathes a
    // little and bobs, so the laptop and tools stay readable while they move.
    private float beaconScale = 1f;
    private float pulseAmount = 0.14f;
    private float spinSpeed = 70f;
    private float bobAmount;
    private float beaconBaseY = 1.9f;

    // How far MarkSolved fades each part toward grey. The sphere goes fully
    // grey as before; the model keeps a little of its own colour so it still
    // reads as a laptop and tools once it is spent.
    private float solvedBlend = 1f;

    private static Texture2D screenTexture;
    private static Texture2D keyboardTexture;

    public static ChallengeStation Create(Transform parent, Vector3 position, string title,
        string subject, ChallengeQuestion[] pool, Color accent)
    {
        var root = new GameObject("Station " + title);
        root.transform.SetParent(parent);
        root.transform.position = position;

        var station = root.AddComponent<ChallengeStation>();
        station.Title = title;
        station.Subject = subject;
        station.pool = pool;
        station.accent = accent;
        station.SelectQuestion();

        var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "Pedestal";
        pedestal.transform.SetParent(root.transform);
        pedestal.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        pedestal.transform.localScale = new Vector3(1.1f, 0.45f, 1.1f);
        var pedestalRenderer = pedestal.GetComponent<Renderer>();
        pedestalRenderer.material.color = new Color(0.16f, 0.18f, 0.22f);

        // The Computer Lab marks itself with a laptop and crossed tools instead
        // of the plain glowing sphere the other four stations use.
        if (title == "Computer Lab")
        {
            BuildComputerBeacon(root, station, accent);
            return station;
        }

        // The History Hall marks itself with an open book.
        if (title == "History Hall")
        {
            BuildBookBeacon(root, station, accent);
            return station;
        }

        // The Library marks itself with a calculator and a ruler.
        if (title == "Library")
        {
            BuildMathBeacon(root, station, accent);
            return station;
        }

        // The Science Lab marks itself with a microscope and flasks of glowing reagent.
        if (title == "Science Lab")
        {
            BuildScienceBeacon(root, station, accent);
            return station;
        }

        // The Eco Garden marks itself with a glowing green leaf growing from a planter.
        if (title == "Eco Garden")
        {
            BuildEcoBeacon(root, station, accent);
            return station;
        }

        var beaconObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        beaconObject.name = "Beacon";
        beaconObject.transform.SetParent(root.transform);
        beaconObject.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        Object.Destroy(beaconObject.GetComponent<Collider>());
        station.beacon = beaconObject.transform;
        station.beaconRenderers = new[] { beaconObject.GetComponent<Renderer>() };
        station.beaconRenderers[0].material.color = accent;
        station.beaconBase = new[] { accent };
        station.beaconGlow = new[] { Color.black };

        return station;
    }

    // ------------------------------------------------------------------
    // Computer Lab beacon: a laptop with a wrench and screwdriver crossed beside
    // it, floating over a glowing holo-plate. Everything is built from primitives
    // plus two tiny generated textures (keyboard and screen), so there is nothing
    // to import.
    // ------------------------------------------------------------------

    private static void BuildComputerBeacon(GameObject root, ChallengeStation station, Color accent)
    {
        const float height = 1.75f;
        const float size = 0.85f;

        var beaconRoot = new GameObject("Beacon");
        beaconRoot.transform.SetParent(root.transform, false);
        beaconRoot.transform.localPosition = new Vector3(0f, height, 0f);
        beaconRoot.transform.localScale = Vector3.one * size;

        var parts = new List<Renderer>();
        var glow = new List<Color>();

        // The model is laid out symmetrically around the beacon's origin, so the
        // slow turntable spin swings both halves around the plate evenly.
        BuildHoloPlate(beaconRoot.transform, accent, -0.47f, 1.80f, 1.62f, parts, glow);
        BuildLaptop(beaconRoot.transform, new Vector3(-0.44f, -0.27f, -0.12f), parts, glow);
        BuildCrossedTools(beaconRoot.transform, new Vector3(0.51f, 0f, 0f), parts, glow);

        station.beacon = beaconRoot.transform;
        station.beaconRenderers = parts.ToArray();
        station.beaconGlow = glow.ToArray();
        station.beaconBase = new Color[parts.Count];
        for (int i = 0; i < parts.Count; i++)
            station.beaconBase[i] = parts[i].sharedMaterial.color;

        station.beaconScale = size;
        station.pulseAmount = 0.03f;
        station.spinSpeed = 30f;
        station.bobAmount = 0.05f;
        station.beaconBaseY = height;
        station.solvedBlend = 0.8f;

        // Halo and drifting sparkles in a cool blue-white, to go with the glowing screen.
        station.glowFx = BeaconGlow.Create(root.transform, beaconRoot.transform,
            Color.Lerp(accent, Color.white, 0.15f), 0.9f);
    }

    // ------------------------------------------------------------------
    // History Hall beacon: an open leather book with glowing pages, a page
    // mid-turn and a golden sun on the back cover (the sun from the Philippine
    // flag), floating over a holo-plate with a warm halo and rising sparkles.
    // ------------------------------------------------------------------

    private static Texture2D pageTextureLeft;
    private static Texture2D pageTextureRight;

    private static void BuildBookBeacon(GameObject root, ChallengeStation station, Color accent)
    {
        const float height = 1.75f;

        var beaconRoot = new GameObject("Beacon");
        beaconRoot.transform.SetParent(root.transform, false);
        beaconRoot.transform.localPosition = new Vector3(0f, height, 0f);

        var parts = new List<Renderer>();
        var glow = new List<Color>();

        BuildHoloPlate(beaconRoot.transform, accent, -0.60f, 1.50f, 1.36f, parts, glow);
        BuildBook(beaconRoot.transform, parts, glow);

        station.beacon = beaconRoot.transform;
        station.beaconRenderers = parts.ToArray();
        station.beaconGlow = glow.ToArray();
        station.beaconBase = new Color[parts.Count];
        for (int i = 0; i < parts.Count; i++)
            station.beaconBase[i] = parts[i].sharedMaterial.color;

        station.beaconScale = 1f;
        station.pulseAmount = 0.03f;
        station.spinSpeed = 28f;
        station.bobAmount = 0.05f;
        station.beaconBaseY = height;
        station.solvedBlend = 0.8f;

        // Warm gold-coral glow: the station's accent pulled toward candlelight.
        station.glowFx = BeaconGlow.Create(root.transform, beaconRoot.transform,
            Color.Lerp(accent, new Color(1f, 0.82f, 0.40f), 0.5f), 0.75f);
    }

    /// <summary>
    /// The book stands upright facing -Z and leans back 12 degrees. Each half is a
    /// leather cover with a page block and a textured page, turned 8 degrees toward
    /// the viewer so the spread forms a shallow V like a real open book.
    /// </summary>
    private static void BuildBook(Transform parent, List<Renderer> parts, List<Color> glow)
    {
        var leather = new Color(0.42f, 0.12f, 0.10f);
        var leatherDark = new Color(0.27f, 0.08f, 0.07f);
        var gold = new Color(0.96f, 0.76f, 0.25f);
        var paper = new Color(0.90f, 0.85f, 0.72f);

        var book = new GameObject("Open Book").transform;
        book.SetParent(parent, false);
        book.localPosition = Vector3.zero;
        book.localRotation = Quaternion.Euler(12f, 0f, 0f);
        book.localScale = Vector3.one * 1.15f;

        BuildBookHalf(book, 1f, PageTexture(false), leather, gold, paper, parts, glow);
        BuildBookHalf(book, -1f, PageTexture(true), leather, gold, paper, parts, glow);

        AddPart(PrimitiveType.Cube, "Book Spine", book,
            new Vector3(0f, 0f, 0.002f), new Vector3(0.04f, 0.67f, 0.02f), Vector3.zero,
            BeaconMaterial(leatherDark, 0f, 0.35f), parts, glow);

        // A page caught mid-turn, hinged at the spine and lifted off the right-hand page.
        var pivot = new GameObject("Turning Page Pivot").transform;
        pivot.SetParent(book, false);
        pivot.localPosition = new Vector3(0.004f, 0f, -0.076f);
        pivot.localRotation = Quaternion.Euler(0f, 22f, 0f);

        var pageGlow = new Color(0.42f, 0.38f, 0.28f);
        AddPart(PrimitiveType.Cube, "Turning Page", pivot,
            new Vector3(0.2f, 0f, 0f), new Vector3(0.40f, 0.575f, 0.004f), Vector3.zero,
            EmissiveMaterial(paper, pageGlow, 0f, 0.2f), parts, glow, pageGlow);

        // Red ribbon bookmark hanging out of the bottom of the pages.
        AddPart(PrimitiveType.Cube, "Bookmark Ribbon", book,
            new Vector3(0.055f, -0.33f, -0.0795f), new Vector3(0.03f, 0.17f, 0.004f), new Vector3(0f, 0f, 3f),
            BeaconMaterial(new Color(0.75f, 0.12f, 0.15f), 0f, 0.4f), parts, glow);

        // Golden sun on the back cover: a disc with four lines crossing it, which
        // makes eight rays. It glows, so it still shows when the back is in shade.
        var sunGlow = new Color(0.55f, 0.40f, 0.08f);
        AddPart(PrimitiveType.Cylinder, "Sun Disc", book,
            new Vector3(0f, 0f, 0.0145f), new Vector3(0.15f, 0.0012f, 0.15f), new Vector3(90f, 0f, 0f),
            EmissiveMaterial(gold, sunGlow, 0.6f, 0.6f), parts, glow, sunGlow);

        for (int i = 0; i < 4; i++)
        {
            AddPart(PrimitiveType.Cube, "Sun Ray " + i, book,
                new Vector3(0f, 0f, 0.0135f), new Vector3(0.24f, 0.012f, 0.003f), new Vector3(0f, 0f, i * 45f),
                EmissiveMaterial(gold, sunGlow, 0.6f, 0.6f), parts, glow, sunGlow);
        }
    }

    private static void BuildBookHalf(Transform book, float side, Texture2D pageTexture, Color leather,
        Color gold, Color paper, List<Renderer> parts, List<Color> glow)
    {
        var half = new GameObject(side > 0f ? "Book Right" : "Book Left").transform;
        half.SetParent(book, false);
        half.localRotation = Quaternion.Euler(0f, side * 8f, 0f);

        AddPart(PrimitiveType.Cube, "Book Cover", half,
            new Vector3(side * 0.235f, 0f, 0f), new Vector3(0.47f, 0.66f, 0.016f), Vector3.zero,
            BeaconMaterial(leather, 0f, 0.35f), parts, glow);
        AddPart(PrimitiveType.Cube, "Book Gold Edge", half,
            new Vector3(side * 0.47f, 0f, 0f), new Vector3(0.014f, 0.68f, 0.022f), Vector3.zero,
            BeaconMaterial(gold, 0.8f, 0.6f), parts, glow);
        AddPart(PrimitiveType.Cube, "Book Pages", half,
            new Vector3(side * 0.215f, 0f, -0.038f), new Vector3(0.42f, 0.60f, 0.060f), Vector3.zero,
            BeaconMaterial(paper, 0f, 0.2f), parts, glow);

        // The printed page lights itself softly, so the open spread glows like a lantern.
        var pageGlow = new Color(0.55f, 0.50f, 0.38f);
        AddPart(PrimitiveType.Quad, "Book Page Face", half,
            new Vector3(side * 0.215f, 0f, -0.0692f), new Vector3(0.40f, 0.575f, 1f), Vector3.zero,
            ScreenMaterial(pageTexture, pageGlow), parts, glow, pageGlow);
    }

    // ------------------------------------------------------------------
    // Library beacon: a pocket calculator showing pi next to a yellow school
    // ruler, floating over a holo-plate with a warm halo and rising sparkles.
    // ------------------------------------------------------------------

    private static Texture2D calculatorDisplayTexture;
    private static Texture2D calculatorKeysTexture;
    private static Texture2D rulerTexture;

    private static void BuildMathBeacon(GameObject root, ChallengeStation station, Color accent)
    {
        const float height = 1.75f;

        var beaconRoot = new GameObject("Beacon");
        beaconRoot.transform.SetParent(root.transform, false);
        beaconRoot.transform.localPosition = new Vector3(0f, height, 0f);

        var parts = new List<Renderer>();
        var glow = new List<Color>();

        // Laid out around the beacon's origin so the turntable spin stays balanced.
        BuildHoloPlate(beaconRoot.transform, accent, -0.55f, 1.50f, 1.36f, parts, glow);
        BuildCalculator(beaconRoot.transform, new Vector3(-0.345f, 0f, 0f), parts, glow);
        BuildRuler(beaconRoot.transform, new Vector3(0.335f, 0.02f, 0f), parts, glow);

        station.beacon = beaconRoot.transform;
        station.beaconRenderers = parts.ToArray();
        station.beaconGlow = glow.ToArray();
        station.beaconBase = new Color[parts.Count];
        for (int i = 0; i < parts.Count; i++)
            station.beaconBase[i] = parts[i].sharedMaterial.color;

        station.beaconScale = 1f;
        station.pulseAmount = 0.03f;
        station.spinSpeed = 30f;
        station.bobAmount = 0.05f;
        station.beaconBaseY = height;
        station.solvedBlend = 0.8f;

        // Golden halo, a touch toward white so it reads as light rather than paint.
        station.glowFx = BeaconGlow.Create(root.transform, beaconRoot.transform,
            Color.Lerp(accent, Color.white, 0.2f), 0.8f);
    }

    /// <summary>
    /// Upright calculator leaning back 12 degrees: charcoal body with gold side trim,
    /// a solar cell, a glowing LCD showing 3.14159 and a full keypad.
    /// </summary>
    private static void BuildCalculator(Transform parent, Vector3 offset, List<Renderer> parts, List<Color> glow)
    {
        var calc = new GameObject("Calculator").transform;
        calc.SetParent(parent, false);
        calc.localPosition = offset;
        calc.localRotation = Quaternion.Euler(12f, 0f, 0f);

        var charcoal = new Color(0.14f, 0.15f, 0.19f);
        var gold = new Color(0.96f, 0.76f, 0.25f);

        AddPart(PrimitiveType.Cube, "Calculator Body", calc,
            Vector3.zero, new Vector3(0.46f, 0.72f, 0.07f), Vector3.zero,
            BeaconMaterial(charcoal, 0.2f, 0.5f), parts, glow);

        for (int side = -1; side <= 1; side += 2)
        {
            AddPart(PrimitiveType.Cube, "Calculator Trim", calc,
                new Vector3(side * 0.23f, 0f, 0f), new Vector3(0.008f, 0.72f, 0.074f), Vector3.zero,
                BeaconMaterial(gold, 0.8f, 0.6f), parts, glow);
        }

        AddPart(PrimitiveType.Cube, "Calculator Bezel", calc,
            new Vector3(0f, 0f, -0.0352f), new Vector3(0.43f, 0.69f, 0.004f), Vector3.zero,
            BeaconMaterial(new Color(0.07f, 0.08f, 0.10f), 0f, 0.4f), parts, glow);

        // Everything printed on the face sits just in front of the bezel.
        const float faceZ = -0.0378f;

        AddPart(PrimitiveType.Quad, "Calculator Solar Cell", calc,
            new Vector3(0.10f, 0.315f, faceZ), new Vector3(0.14f, 0.028f, 1f), Vector3.zero,
            BeaconMaterial(new Color(0.12f, 0.17f, 0.32f), 0.3f, 0.7f), parts, glow);

        var displayGlow = new Color(0.90f, 0.90f, 0.90f);
        AddPart(PrimitiveType.Quad, "Calculator Display", calc,
            new Vector3(0f, 0.215f, faceZ), new Vector3(0.40f, 0.14f, 1f), Vector3.zero,
            ScreenMaterial(CalculatorDisplayTexture(), displayGlow), parts, glow, displayGlow);

        var keyGlow = new Color(0.18f, 0.18f, 0.18f);
        AddPart(PrimitiveType.Quad, "Calculator Keys", calc,
            new Vector3(0f, -0.12f, faceZ), new Vector3(0.40f, 0.42f, 1f), Vector3.zero,
            ScreenMaterial(CalculatorKeysTexture(), keyGlow), parts, glow, keyGlow);
    }

    /// <summary>
    /// A 30 cm school ruler standing beside the calculator, tipped 22 degrees. The
    /// centimetre and millimetre marks and the numbers come from a generated texture.
    /// </summary>
    private static void BuildRuler(Transform parent, Vector3 offset, List<Renderer> parts, List<Color> glow)
    {
        var ruler = new GameObject("Ruler").transform;
        ruler.SetParent(parent, false);
        ruler.localPosition = offset;
        ruler.localRotation = Quaternion.Euler(0f, 0f, -22f);

        var yellow = new Color(0.98f, 0.82f, 0.32f);

        AddPart(PrimitiveType.Cube, "Ruler Body", ruler,
            Vector3.zero, new Vector3(0.12f, 0.95f, 0.02f), Vector3.zero,
            BeaconMaterial(yellow, 0f, 0.4f), parts, glow);

        // The texture runs along its X axis, so the quad is turned 90 degrees to put
        // 0 cm at the bottom and 30 cm at the top.
        var markGlow = new Color(0.22f, 0.20f, 0.14f);
        AddPart(PrimitiveType.Quad, "Ruler Markings", ruler,
            new Vector3(0f, 0f, -0.0105f), new Vector3(0.95f, 0.12f, 1f), new Vector3(0f, 0f, 90f),
            ScreenMaterial(RulerTexture(), markGlow), parts, glow, markGlow);
    }

    // ------------------------------------------------------------------
    // Science Lab beacon: a microscope beside an Erlenmeyer flask, a round-bottom
    // flask and two test tubes, each holding a glowing chemical reagent. The
    // glassware is built by revolving a profile curve into a mesh, so the flasks
    // have proper curved shapes instead of stacked cylinders. The glass is a
    // see-through shell with baked-in highlights; the reagent inside is solid and
    // self-lit, which is what makes it glow.
    // ------------------------------------------------------------------

    private static Texture2D glassTexture;

    private static void BuildScienceBeacon(GameObject root, ChallengeStation station, Color accent)
    {
        const float height = 1.75f;

        var beaconRoot = new GameObject("Beacon");
        beaconRoot.transform.SetParent(root.transform, false);
        beaconRoot.transform.localPosition = new Vector3(0f, height, 0f);

        var parts = new List<Renderer>();
        var glow = new List<Color>();

        // Everything is laid out around the beacon's origin so the slow spin stays balanced.
        BuildHoloPlate(beaconRoot.transform, accent, -0.58f, 1.80f, 1.62f, parts, glow);
        BuildMicroscope(beaconRoot.transform, new Vector3(-0.52f, -0.05f, 0f), 1.1f, accent, parts, glow);
        BuildErlenmeyerFlask(beaconRoot.transform, new Vector3(0.06f, -0.44f, 0f), 1.25f, parts, glow);
        BuildRoundFlask(beaconRoot.transform, new Vector3(0.54f, -0.44f, -0.06f), 1.25f, parts, glow);
        BuildTubeRack(beaconRoot.transform, new Vector3(0.30f, -0.44f, 0.34f), 1.25f, parts, glow);

        station.beacon = beaconRoot.transform;
        station.beaconRenderers = parts.ToArray();
        station.beaconGlow = glow.ToArray();
        station.beaconBase = new Color[parts.Count];
        for (int i = 0; i < parts.Count; i++)
            station.beaconBase[i] = parts[i].sharedMaterial.color;

        station.beaconScale = 1f;
        station.pulseAmount = 0.03f;
        station.spinSpeed = 28f;
        station.bobAmount = 0.05f;
        station.beaconBaseY = height;
        station.solvedBlend = 0.8f;

        station.glowFx = BeaconGlow.Create(root.transform, beaconRoot.transform,
            Color.Lerp(accent, Color.white, 0.15f), 0.9f);
    }

    /// <summary>
    /// A compound microscope drawn in profile: base, curved arm, slanted body tube
    /// with an eyepiece, a turret with two objectives, a stage holding a slide, a
    /// condenser and two focus knobs. The arm is on the +X side.
    /// </summary>
    private static void BuildMicroscope(Transform parent, Vector3 position, float scale, Color accent,
        List<Renderer> parts, List<Color> glow)
    {
        var scope = new GameObject("Microscope").transform;
        scope.SetParent(parent, false);
        scope.localPosition = position;
        scope.localScale = Vector3.one * scale;

        var enamel = new Color(0.90f, 0.92f, 0.95f);
        var black = new Color(0.09f, 0.10f, 0.12f);
        var chrome = new Color(0.82f, 0.85f, 0.90f);

        // Base with a glowing accent strip along its front edge.
        AddPart(PrimitiveType.Cube, "Scope Base", scope,
            new Vector3(0f, -0.33f, 0f), new Vector3(0.34f, 0.05f, 0.22f), Vector3.zero,
            BeaconMaterial(black, 0.3f, 0.5f), parts, glow);

        var strip = accent * 1.3f;
        strip.a = 1f;
        AddPart(PrimitiveType.Cube, "Scope Light Strip", scope,
            new Vector3(0f, -0.3025f, -0.112f), new Vector3(0.30f, 0.006f, 0.006f), Vector3.zero,
            EmissiveMaterial(accent, strip, 0f, 0.5f), parts, glow, strip);

        // Pillar and curved arm.
        AddPart(PrimitiveType.Cube, "Scope Pillar", scope,
            new Vector3(0.12f, -0.13f, 0f), new Vector3(0.07f, 0.36f, 0.10f), Vector3.zero,
            BeaconMaterial(enamel, 0.1f, 0.6f), parts, glow);
        AddPart(PrimitiveType.Cube, "Scope Arm", scope,
            new Vector3(0.06f, 0.12f, 0f), new Vector3(0.07f, 0.20f, 0.10f), new Vector3(0f, 0f, 35f),
            BeaconMaterial(enamel, 0.1f, 0.6f), parts, glow);
        AddPart(PrimitiveType.Cube, "Scope Stage Support", scope,
            new Vector3(0.04f, -0.17f, 0f), new Vector3(0.14f, 0.03f, 0.07f), Vector3.zero,
            BeaconMaterial(enamel, 0.1f, 0.6f), parts, glow);

        // Stage, a glass slide on it with a glowing specimen, and the condenser below.
        AddPart(PrimitiveType.Cube, "Scope Stage", scope,
            new Vector3(-0.02f, -0.16f, 0f), new Vector3(0.22f, 0.016f, 0.18f), Vector3.zero,
            BeaconMaterial(black, 0.3f, 0.5f), parts, glow);
        AddPart(PrimitiveType.Cube, "Scope Slide", scope,
            new Vector3(-0.02f, -0.1435f, 0f), new Vector3(0.12f, 0.005f, 0.04f), Vector3.zero,
            BeaconMaterial(new Color(0.78f, 0.92f, 0.98f), 0f, 0.9f), parts, glow);

        var specimen = new Color(0.30f, 1.00f, 0.70f);
        AddPart(PrimitiveType.Sphere, "Scope Specimen", scope,
            new Vector3(-0.02f, -0.139f, 0f), new Vector3(0.02f, 0.008f, 0.02f), Vector3.zero,
            EmissiveMaterial(specimen * 0.6f, specimen * 1.5f, 0f, 0.6f), parts, glow, specimen * 1.5f);
        AddPart(PrimitiveType.Cylinder, "Scope Condenser", scope,
            new Vector3(-0.02f, -0.205f, 0f), new Vector3(0.05f, 0.035f, 0.05f), Vector3.zero,
            BeaconMaterial(chrome, 0.9f, 0.8f), parts, glow);

        // Slanted body tube, tipped 25 degrees toward the viewer's side, with eyepiece.
        var axis = new Vector3(-Mathf.Sin(25f * Mathf.Deg2Rad), Mathf.Cos(25f * Mathf.Deg2Rad), 0f);
        var tubeCentre = new Vector3(-0.04f, 0.17f, 0f);
        var tubeTop = tubeCentre + axis * 0.17f;
        var tubeBottom = tubeCentre - axis * 0.17f;

        AddPart(PrimitiveType.Cylinder, "Scope Tube", scope,
            tubeCentre, new Vector3(0.09f, 0.17f, 0.09f), new Vector3(0f, 0f, 25f),
            BeaconMaterial(enamel, 0.1f, 0.6f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Scope Tube Band", scope,
            tubeCentre, new Vector3(0.10f, 0.02f, 0.10f), new Vector3(0f, 0f, 25f),
            BeaconMaterial(black, 0.3f, 0.5f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Scope Eyepiece", scope,
            tubeTop + axis * 0.06f, new Vector3(0.062f, 0.06f, 0.062f), new Vector3(0f, 0f, 25f),
            BeaconMaterial(black, 0.3f, 0.5f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Scope Eyepiece Ring", scope,
            tubeTop + axis * 0.125f, new Vector3(0.07f, 0.006f, 0.07f), new Vector3(0f, 0f, 25f),
            BeaconMaterial(chrome, 0.9f, 0.8f), parts, glow);

        // Turret under the tube and the two objective lenses pointing at the slide.
        var nose = new Vector3(tubeBottom.x, 0f, 0f);
        AddPart(PrimitiveType.Cylinder, "Scope Turret", scope,
            nose, new Vector3(0.10f, 0.014f, 0.10f), Vector3.zero,
            BeaconMaterial(black, 0.3f, 0.5f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Scope Objective", scope,
            new Vector3(nose.x - 0.04f, -0.055f, 0f), new Vector3(0.04f, 0.045f, 0.04f), Vector3.zero,
            BeaconMaterial(black, 0.3f, 0.5f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Scope Objective Tip", scope,
            new Vector3(nose.x - 0.04f, -0.108f, 0f), new Vector3(0.03f, 0.008f, 0.03f), Vector3.zero,
            BeaconMaterial(chrome, 0.9f, 0.8f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Scope Objective Short", scope,
            new Vector3(nose.x + 0.03f, -0.04f, 0f), new Vector3(0.03f, 0.03f, 0.03f), Vector3.zero,
            BeaconMaterial(chrome, 0.9f, 0.8f), parts, glow);

        // Coarse and fine focus knobs on the pillar, axis along Z.
        AddPart(PrimitiveType.Cylinder, "Scope Coarse Knob", scope,
            new Vector3(0.12f, -0.06f, 0f), new Vector3(0.09f, 0.07f, 0.09f), new Vector3(90f, 0f, 0f),
            BeaconMaterial(black, 0.3f, 0.5f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Scope Fine Knob", scope,
            new Vector3(0.12f, -0.06f, 0f), new Vector3(0.05f, 0.085f, 0.05f), new Vector3(90f, 0f, 0f),
            BeaconMaterial(chrome, 0.9f, 0.8f), parts, glow);
    }

    /// <summary>Conical Erlenmeyer flask, a third full of glowing green reagent with a few bubbles.</summary>
    private static void BuildErlenmeyerFlask(Transform parent, Vector3 position, float scale,
        List<Renderer> parts, List<Color> glow)
    {
        var flask = new GameObject("Erlenmeyer Flask").transform;
        flask.SetParent(parent, false);
        flask.localPosition = position;
        flask.localScale = Vector3.one * scale;

        var shell = new List<Vector2>
        {
            new Vector2(0f, 0f), new Vector2(0.185f, 0f), new Vector2(0.20f, 0.02f),
            new Vector2(0.185f, 0.05f), new Vector2(0.07f, 0.30f), new Vector2(0.055f, 0.32f),
            new Vector2(0.055f, 0.40f), new Vector2(0.072f, 0.425f)
        };
        var liquid = new List<Vector2>
        {
            new Vector2(0f, 0.01f), new Vector2(0.172f, 0.01f), new Vector2(0.178f, 0.025f),
            new Vector2(0.172f, 0.05f), new Vector2(0.120f, 0.17f), new Vector2(0f, 0.17f)
        };

        AddReagent(flask, "Flask Reagent", Lathe("Erlenmeyer Reagent", liquid, 24),
            new Color(0.15f, 0.95f, 0.60f), parts, glow);
        AddGlass("Flask Glass", flask, Lathe("Erlenmeyer Glass", shell, 24), Vector3.zero, parts, glow);

        AddBubble(flask, new Vector3(-0.04f, 0.07f, 0.03f), 0.035f, parts, glow);
        AddBubble(flask, new Vector3(0.05f, 0.11f, -0.04f), 0.028f, parts, glow);
        AddBubble(flask, new Vector3(0.0f, 0.14f, 0.05f), 0.022f, parts, glow);
    }

    /// <summary>Round-bottom flask with a long neck and a cork, filled with glowing magenta reagent.</summary>
    private static void BuildRoundFlask(Transform parent, Vector3 position, float scale,
        List<Renderer> parts, List<Color> glow)
    {
        var flask = new GameObject("Round-Bottom Flask").transform;
        flask.SetParent(parent, false);
        flask.localPosition = position;
        flask.localScale = Vector3.one * scale;

        var shell = new List<Vector2>();
        Arc(shell, 0.15f, 0.15f, -90f, 65f, 9);
        shell.Add(new Vector2(0.042f, 0.31f));
        shell.Add(new Vector2(0.040f, 0.40f));
        shell.Add(new Vector2(0.058f, 0.425f));

        var liquid = new List<Vector2>();
        Arc(liquid, 0.14f, 0.15f, -90f, 21f, 7);
        liquid.Add(new Vector2(0f, 0.15f + 0.14f * Mathf.Sin(21f * Mathf.Deg2Rad)));

        AddReagent(flask, "Flask Reagent", Lathe("Round Flask Reagent", liquid, 24),
            new Color(1.00f, 0.25f, 0.80f), parts, glow);
        AddGlass("Flask Glass", flask, Lathe("Round Flask Glass", shell, 24), Vector3.zero, parts, glow);

        AddPart(PrimitiveType.Cylinder, "Flask Cork", flask,
            new Vector3(0f, 0.425f, 0f), new Vector3(0.085f, 0.028f, 0.085f), Vector3.zero,
            BeaconMaterial(new Color(0.65f, 0.47f, 0.30f), 0f, 0.2f), parts, glow);

        AddBubble(flask, new Vector3(-0.03f, 0.10f, 0.02f), 0.030f, parts, glow);
        AddBubble(flask, new Vector3(0.04f, 0.15f, -0.03f), 0.024f, parts, glow);
    }

    /// <summary>A small rack holding two test tubes, one orange and one blue-violet.</summary>
    private static void BuildTubeRack(Transform parent, Vector3 position, float scale,
        List<Renderer> parts, List<Color> glow)
    {
        var rack = new GameObject("Test Tube Rack").transform;
        rack.SetParent(parent, false);
        rack.localPosition = position;
        rack.localScale = Vector3.one * scale;

        var frame = new Color(0.12f, 0.13f, 0.16f);
        AddPart(PrimitiveType.Cube, "Rack Base", rack,
            new Vector3(0f, 0.01f, 0f), new Vector3(0.20f, 0.02f, 0.07f), Vector3.zero,
            BeaconMaterial(frame, 0.2f, 0.5f), parts, glow);
        for (int side = -1; side <= 1; side += 2)
        {
            AddPart(PrimitiveType.Cube, "Rack Post", rack,
                new Vector3(side * 0.094f, 0.08f, 0f), new Vector3(0.012f, 0.12f, 0.07f), Vector3.zero,
                BeaconMaterial(frame, 0.2f, 0.5f), parts, glow);
        }
        AddPart(PrimitiveType.Cube, "Rack Bar", rack,
            new Vector3(0f, 0.138f, 0f), new Vector3(0.20f, 0.012f, 0.07f), Vector3.zero,
            BeaconMaterial(frame, 0.2f, 0.5f), parts, glow);

        var shell = new List<Vector2>();
        Arc(shell, 0.042f, 0.042f, -90f, 0f, 4);
        shell.Add(new Vector2(0.042f, 0.36f));
        shell.Add(new Vector2(0.048f, 0.368f));

        var liquid = new List<Vector2>();
        Arc(liquid, 0.033f, 0.045f, -90f, 0f, 4);
        liquid.Add(new Vector2(0.033f, 0.20f));
        liquid.Add(new Vector2(0f, 0.20f));

        var shellMesh = Lathe("Test Tube Glass", shell, 16);
        var liquidMesh = Lathe("Test Tube Reagent", liquid, 16);
        var colours = new[] { new Color(1.00f, 0.55f, 0.10f), new Color(0.35f, 0.45f, 1.00f) };

        for (int i = 0; i < 2; i++)
        {
            var tube = new GameObject("Test Tube").transform;
            tube.SetParent(rack, false);
            tube.localPosition = new Vector3(i == 0 ? -0.045f : 0.045f, 0.02f, 0f);

            AddReagent(tube, "Tube Reagent", liquidMesh, colours[i], parts, glow);
            AddGlass("Tube Glass", tube, shellMesh, Vector3.zero, parts, glow);
        }
    }

    // ------------------------------------------------------------------
    // Glassware helpers
    // ------------------------------------------------------------------

    /// <summary>Solid, glossy, self-lit liquid. Its base colour is darker than its emission so it glows rather than washes out.</summary>
    private static void AddReagent(Transform parent, string name, Mesh mesh, Color colour,
        List<Renderer> parts, List<Color> glow)
    {
        var emission = colour * 1.4f;
        emission.a = 1f;
        AddMeshPart(name, parent, mesh, Vector3.zero, Vector3.one, Vector3.zero,
            EmissiveMaterial(colour * 0.55f, emission, 0f, 0.85f), parts, glow, emission);
    }

    private static void AddBubble(Transform parent, Vector3 position, float size, List<Renderer> parts,
        List<Color> glow)
    {
        var emission = new Color(0.9f, 1f, 0.95f);
        AddPart(PrimitiveType.Sphere, "Bubble", parent, position, Vector3.one * size, Vector3.zero,
            EmissiveMaterial(new Color(0.85f, 1f, 0.95f), emission, 0f, 0.9f), parts, glow, emission);
    }

    private static void AddGlass(string name, Transform parent, Mesh mesh, Vector3 position,
        List<Renderer> parts, List<Color> glow)
    {
        var material = GlassMaterial();
        if (material == null)
            return;

        AddMeshPart(name, parent, mesh, position, Vector3.one, Vector3.zero, material, parts, glow);
    }

    private static Renderer AddMeshPart(string name, Transform parent, Mesh mesh, Vector3 position,
        Vector3 scale, Vector3 euler, Material material, List<Renderer> parts, List<Color> glow,
        Color glowColor = default(Color))
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        parts.Add(renderer);
        glow.Add(glowColor);
        return renderer;
    }

    /// <summary>
    /// See-through glass using the always-included sprite shader: unlit, alpha blended,
    /// double sided and not writing depth, so the reagent inside always shows through.
    /// Highlights are baked into the texture. Returns null if the shader is missing,
    /// in which case the vessels are simply drawn without a glass shell.
    /// </summary>
    private static Material GlassMaterial()
    {
        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return null;

        var material = new Material(shader) { mainTexture = GlassTexture(), color = Color.white };
        material.renderQueue = 3003;
        return material;
    }

    private static Texture2D GlassTexture()
    {
        if (glassTexture != null)
            return glassTexture;

        const int w = 64;
        const int h = 128;
        var px = new Color[w * h];
        var tint = new Color(0.80f, 0.95f, 1.00f);

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);

                // A faint veil of glass, vertical highlight streaks, and thicker
                // glass at the rim and the base.
                float streaks = Streak(u, 0.12f, 0.025f) * 0.55f
                    + Streak(u, 0.20f, 0.010f) * 0.35f
                    + Streak(u, 0.66f, 0.020f) * 0.25f
                    + Streak(u, 0.88f, 0.012f) * 0.18f;

                float a = 0.18f + streaks;
                if (v > 0.965f) a = Mathf.Max(a, 0.55f);
                if (v < 0.05f) a = Mathf.Max(a, 0.35f);

                var colour = Color.Lerp(tint, Color.white, Mathf.Clamp01(streaks * 1.5f));
                px[y * w + x] = new Color(colour.r, colour.g, colour.b, Mathf.Clamp01(a));
            }
        }

        glassTexture = Bake(px, w, h, "Glass");
        return glassTexture;
    }

    private static float Streak(float u, float centre, float halfWidth)
    {
        return Mathf.Clamp01(1f - Mathf.Abs(u - centre) / halfWidth);
    }

    /// <summary>Appends points of an arc (radius, centre height, angles in degrees) to a lathe profile.</summary>
    private static void Arc(List<Vector2> profile, float radius, float centreY, float fromDegrees,
        float toDegrees, int steps)
    {
        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(fromDegrees, toDegrees, i / (float)steps) * Mathf.Deg2Rad;
            profile.Add(new Vector2(Mathf.Max(0f, radius * Mathf.Cos(angle)), centreY + radius * Mathf.Sin(angle)));
        }
    }

    /// <summary>
    /// Revolves a profile of (radius, height) points, listed bottom to top, around the
    /// Y axis. Normals come from the profile's slope, so the surface is smooth with no
    /// visible seam, and each triangle is wound to agree with them.
    /// </summary>
    private static Mesh Lathe(string name, List<Vector2> profile, int segments)
    {
        int rings = profile.Count;
        int stride = segments + 1;

        var vertices = new Vector3[rings * stride];
        var normals = new Vector3[rings * stride];
        var uvs = new Vector2[rings * stride];
        var colours = new Color[rings * stride];

        var along = new float[rings];
        for (int k = 1; k < rings; k++)
            along[k] = along[k - 1] + (profile[k] - profile[k - 1]).magnitude;
        float total = Mathf.Max(along[rings - 1], 0.0001f);

        for (int k = 0; k < rings; k++)
        {
            // Outward normal in the (radius, height) plane: the segment's direction turned a quarter.
            var normal = Vector2.zero;
            if (k > 0)
            {
                var d = profile[k] - profile[k - 1];
                normal += new Vector2(d.y, -d.x).normalized;
            }
            if (k < rings - 1)
            {
                var d = profile[k + 1] - profile[k];
                normal += new Vector2(d.y, -d.x).normalized;
            }
            normal = normal.sqrMagnitude > 0f ? normal.normalized : Vector2.right;

            for (int i = 0; i <= segments; i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                int index = k * stride + i;

                vertices[index] = new Vector3(profile[k].x * cos, profile[k].y, profile[k].x * sin);
                normals[index] = new Vector3(normal.x * cos, normal.y, normal.x * sin);
                uvs[index] = new Vector2(i / (float)segments, along[k] / total);
                colours[index] = Color.white;
            }
        }

        var triangles = new List<int>();
        for (int k = 0; k < rings - 1; k++)
        {
            for (int i = 0; i < segments; i++)
            {
                int a = k * stride + i;
                int b = a + 1;
                int c = a + stride;
                int d = c + 1;
                AddLatheTriangle(triangles, vertices, normals, a, c, b);
                AddLatheTriangle(triangles, vertices, normals, b, c, d);
            }
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetColors(colours);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddLatheTriangle(List<int> triangles, Vector3[] vertices, Vector3[] normals,
        int a, int b, int c)
    {
        var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
        if (cross.sqrMagnitude < 1e-12f)
            return;

        if (Vector3.Dot(cross, normals[a] + normals[b] + normals[c]) < 0f)
        {
            int swap = b;
            b = c;
            c = swap;
        }

        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }

    // ------------------------------------------------------------------
    // Eco Garden beacon: one large glowing green leaf on a stem, growing out of a
    // round terracotta planter with a glowing green band, set on a wooden plinth.
    // The leaf is a real sculpted mesh (pointed tip, cupped blade, swept tip, wavy
    // edge) with veins drawn into its texture, so it reads as a leaf from every
    // side as the model turns.
    // ------------------------------------------------------------------

    private static Texture2D leafTexture;

    private static void BuildEcoBeacon(GameObject root, ChallengeStation station, Color accent)
    {
        const float height = 1.75f;

        var beaconRoot = new GameObject("Beacon");
        beaconRoot.transform.SetParent(root.transform, false);
        beaconRoot.transform.localPosition = new Vector3(0f, height, 0f);

        var parts = new List<Renderer>();
        var glow = new List<Color>();

        BuildHoloPlate(beaconRoot.transform, accent, -0.60f, 1.40f, 1.26f, parts, glow);
        BuildEcoPlant(beaconRoot.transform, new Vector3(0f, -0.50f, 0f), parts, glow);

        station.beacon = beaconRoot.transform;
        station.beaconRenderers = parts.ToArray();
        station.beaconGlow = glow.ToArray();
        station.beaconBase = new Color[parts.Count];
        for (int i = 0; i < parts.Count; i++)
            station.beaconBase[i] = parts[i].sharedMaterial.color;

        station.beaconScale = 1f;
        station.pulseAmount = 0.03f;
        station.spinSpeed = 28f;
        station.bobAmount = 0.05f;
        station.beaconBaseY = height;
        station.solvedBlend = 0.8f;

        station.glowFx = BeaconGlow.Create(root.transform, beaconRoot.transform,
            Color.Lerp(accent, Color.white, 0.1f), 0.8f);
    }

    /// <summary>
    /// The planter and everything growing from it. Positions are relative to the
    /// planter's bottom centre: bowl 0 to 0.24, soil at 0.2, stem to 0.48, leaf above that.
    /// </summary>
    private static void BuildEcoPlant(Transform parent, Vector3 position, List<Renderer> parts, List<Color> glow)
    {
        var plant = new GameObject("Eco Plant").transform;
        plant.SetParent(parent, false);
        plant.localPosition = position;

        var wood = new Color(0.38f, 0.27f, 0.17f);
        var terracotta = new Color(0.62f, 0.38f, 0.24f);
        var soil = new Color(0.22f, 0.14f, 0.09f);
        var green = new Color(0.25f, 0.78f, 0.30f);

        // Wooden plinth under the planter.
        AddPart(PrimitiveType.Cylinder, "Plinth", plant,
            new Vector3(0f, -0.015f, 0f), new Vector3(0.92f, 0.015f, 0.92f), Vector3.zero,
            BeaconMaterial(wood, 0f, 0.3f), parts, glow);

        // Bowl: out over the rim and back down the inside, so it is a hollow planter.
        var bowl = new List<Vector2>
        {
            new Vector2(0f, 0f), new Vector2(0.26f, 0f), new Vector2(0.31f, 0.025f),
            new Vector2(0.355f, 0.14f), new Vector2(0.385f, 0.205f), new Vector2(0.40f, 0.225f),
            new Vector2(0.385f, 0.24f), new Vector2(0.36f, 0.235f), new Vector2(0.345f, 0.205f),
            new Vector2(0.34f, 0.19f)
        };
        AddMeshPart("Planter", plant, Lathe("Eco Planter", bowl, 36), Vector3.zero, Vector3.one, Vector3.zero,
            BeaconMaterial(terracotta, 0f, 0.35f), parts, glow);

        // Glowing green band wrapped around the outside of the bowl.
        var band = new List<Vector2> { new Vector2(0.338f, 0.09f), new Vector2(0.359f, 0.14f) };
        var bandGlow = green * 1.3f;
        bandGlow.a = 1f;
        AddMeshPart("Planter Band", plant, Lathe("Eco Planter Band", band, 36), Vector3.zero, Vector3.one,
            Vector3.zero, EmissiveMaterial(green * 0.6f, bandGlow, 0f, 0.5f), parts, glow, bandGlow);

        // Soil, a low mound in the middle, moss patches and a few pebbles.
        AddPart(PrimitiveType.Cylinder, "Soil", plant,
            new Vector3(0f, 0.196f, 0f), new Vector3(0.68f, 0.008f, 0.68f), Vector3.zero,
            BeaconMaterial(soil, 0f, 0.2f), parts, glow);
        AddPart(PrimitiveType.Sphere, "Soil Mound", plant,
            new Vector3(0f, 0.20f, 0f), new Vector3(0.40f, 0.10f, 0.40f), Vector3.zero,
            BeaconMaterial(soil, 0f, 0.2f), parts, glow);

        for (int i = 0; i < 6; i++)
        {
            float angle = (i * 60f + 20f) * Mathf.Deg2Rad;
            float radius = 0.20f + 0.05f * (i % 2);
            float size = 0.8f + 0.1f * (i % 3);
            var moss = i % 2 == 0 ? new Color(0.30f, 0.62f, 0.28f) : new Color(0.40f, 0.70f, 0.30f);

            AddPart(PrimitiveType.Sphere, "Moss", plant,
                new Vector3(Mathf.Cos(angle) * radius, 0.215f, Mathf.Sin(angle) * radius),
                new Vector3(0.12f * size, 0.06f, 0.12f * size), Vector3.zero,
                BeaconMaterial(moss, 0f, 0.1f), parts, glow);
        }

        var pebbles = new[]
        {
            new Vector3(0.12f, 0.215f, -0.18f), new Vector3(-0.20f, 0.215f, 0.10f), new Vector3(0.22f, 0.215f, 0.12f)
        };
        foreach (var pebble in pebbles)
        {
            AddPart(PrimitiveType.Sphere, "Pebble", plant, pebble, new Vector3(0.05f, 0.035f, 0.05f),
                Vector3.zero, BeaconMaterial(new Color(0.75f, 0.75f, 0.72f), 0f, 0.3f), parts, glow);
        }

        // Tapered stem, leaning 3 degrees so the plant is not perfectly stiff.
        var stem = new List<Vector2>
        {
            new Vector2(0f, 0f), new Vector2(0.030f, 0f), new Vector2(0.022f, 0.14f),
            new Vector2(0.017f, 0.28f), new Vector2(0f, 0.28f)
        };
        AddMeshPart("Stem", plant, Lathe("Eco Stem", stem, 12), new Vector3(0f, 0.20f, 0f), Vector3.one,
            new Vector3(0f, 0f, -3f), BeaconMaterial(new Color(0.22f, 0.52f, 0.20f), 0f, 0.4f), parts, glow);

        // The big leaf, lit softly from within so its veins glow.
        const float leafLength = 0.72f;
        const float leafHalfWidth = 0.27f;
        var leafGlow = new Color(0.45f, 0.62f, 0.38f);

        var leaf = AddMeshPart("Eco Leaf", plant,
            BuildLeafMesh("Eco Leaf", leafLength, leafHalfWidth, 0.012f),
            new Vector3(0.015f, 0.478f, 0f), Vector3.one, new Vector3(-6f, 0f, 4f),
            ScreenMaterial(LeafTexture(), leafGlow), parts, glow, leafGlow);

        // Dew drops resting on the blade.
        var dew = new Color(0.75f, 1f, 0.85f);
        var dewSpots = new[] { new Vector2(0.42f, -0.25f), new Vector2(0.62f, 0.30f), new Vector2(0.28f, 0.35f) };
        foreach (var spot in dewSpots)
        {
            var point = LeafPoint(spot.x, spot.y, leafLength, leafHalfWidth);
            point.z -= 0.014f;
            AddPart(PrimitiveType.Sphere, "Dew Drop", leaf.transform, point, Vector3.one * 0.032f,
                Vector3.zero, EmissiveMaterial(dew, dew * 1.2f, 0f, 0.95f), parts, glow, dew * 1.2f);
        }

        // Two small sprouts at the foot of the stem, each leaning outward and facing the way it leans.
        var sproutMesh = BuildLeafMesh("Eco Sprout", 0.30f, 0.11f, 0.008f);
        var sproutYaws = new[] { 70f, -120f };
        foreach (float yaw in sproutYaws)
        {
            float rad = yaw * Mathf.Deg2Rad;
            var rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-35f, 0f, 0f);

            AddMeshPart("Sprout Leaf", plant, sproutMesh,
                new Vector3(-Mathf.Sin(rad) * 0.09f, 0.20f, -Mathf.Cos(rad) * 0.09f), Vector3.one,
                rotation.eulerAngles, ScreenMaterial(LeafTexture(), leafGlow * 0.8f), parts, glow, leafGlow * 0.8f);
        }
    }

    /// <summary>Half-width of the blade, as a 0..1 fraction of its maximum, at position t along its length.</summary>
    private static float LeafShape(float t)
    {
        return Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.8f))), 0.85f);
    }

    /// <summary>
    /// A point on the blade's centre surface. t runs from base (0) to tip (1) and s from the
    /// left edge (-1) to the right edge (1). The blade lies in the XY plane facing -Z, then is
    /// cupped (edges toward the viewer), swept sideways toward the tip, arched backward and
    /// given a slight ripple along its edges.
    /// </summary>
    private static Vector3 LeafPoint(float t, float s, float length, float halfWidth)
    {
        float w = halfWidth * LeafShape(t);
        float edge = Mathf.Abs(s);

        float x = s * w + 0.16f * length * t * t;
        float y = length * t * (1f - 0.10f * t);
        float z = 0.10f * length * t * t
            - 0.35f * w * edge * edge
            + 0.012f * Mathf.Sin(t * 16f + s * 3f) * edge;

        return new Vector3(x, y, z);
    }

    /// <summary>
    /// The blade as two thin sheets (front and back) so it is solid from both sides. Length
    /// runs along +Y from the base, and the front faces -Z.
    /// </summary>
    private static Mesh BuildLeafMesh(string name, float length, float halfWidth, float thickness)
    {
        const int rows = 26;
        const int cols = 13;
        int perSide = (rows + 1) * (cols + 1);

        var vertices = new Vector3[perSide * 2];
        var uvs = new Vector2[perSide * 2];

        for (int side = 0; side < 2; side++)
        {
            float offset = side == 0 ? -thickness * 0.5f : thickness * 0.5f;

            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows;

                for (int c = 0; c <= cols; c++)
                {
                    float s = c / (float)cols * 2f - 1f;
                    var point = LeafPoint(t, s, length, halfWidth);
                    point.z += offset;

                    int index = side * perSide + r * (cols + 1) + c;
                    vertices[index] = point;
                    uvs[index] = new Vector2(c / (float)cols, t);
                }
            }
        }

        var triangles = new List<int>();
        for (int side = 0; side < 2; side++)
        {
            var facing = side == 0 ? new Vector3(0f, 0f, -1f) : new Vector3(0f, 0f, 1f);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = side * perSide + r * (cols + 1) + c;
                    int b = a + 1;
                    int d = a + cols + 1;
                    int e = d + 1;

                    AddFacingTriangle(triangles, vertices, a, d, b, facing);
                    AddFacingTriangle(triangles, vertices, b, d, e, facing);
                }
            }
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>Adds a triangle wound so its normal points the same general way as <paramref name="facing"/>; skips zero-area ones.</summary>
    private static void AddFacingTriangle(List<int> triangles, Vector3[] vertices, int a, int b, int c,
        Vector3 facing)
    {
        var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
        if (cross.sqrMagnitude < 1e-12f)
            return;

        if (Vector3.Dot(cross, facing) < 0f)
        {
            int swap = b;
            b = c;
            c = swap;
        }

        triangles.Add(a);
        triangles.Add(b);
        triangles.Add(c);
    }

    /// <summary>
    /// Leaf skin: deep green at the edges and base fading to fresh green at the centre and
    /// tip, lightly mottled, with a pale midrib and nine pairs of curving side veins.
    /// </summary>
    private static Texture2D LeafTexture()
    {
        if (leafTexture != null)
            return leafTexture;

        const int w = 128;
        const int h = 256;
        var px = new Color[w * h];

        var centreBase = new Color(0.20f, 0.62f, 0.20f);
        var centreTip = new Color(0.42f, 0.82f, 0.32f);
        var rimBase = new Color(0.07f, 0.32f, 0.12f);
        var rimTip = new Color(0.16f, 0.50f, 0.20f);

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)(h - 1);

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1);
                float edge = Mathf.Abs(u - 0.5f) * 2f;
                float mottle = 0.94f + 0.12f * Hash01(x * 131 + y * 17);

                var colour = Color.Lerp(Color.Lerp(centreBase, centreTip, v), Color.Lerp(rimBase, rimTip, v), edge * edge);
                px[y * w + x] = new Color(colour.r * mottle, colour.g * mottle, colour.b * mottle, 1f);
            }
        }

        int cx = w / 2;

        // Midrib: thick at the base, thinning toward the tip.
        var rib = new Color(0.82f, 0.97f, 0.55f);
        for (int y = 0; y < h - 10; y++)
        {
            int half = Mathf.RoundToInt(Mathf.Lerp(3.2f, 0.8f, y / (float)h));
            Fill(px, w, h, cx - half, y, cx + half + 1, y + 1, rib);
        }

        // Side veins: each leaves the midrib and curves up toward the edge.
        var vein = new Color(0.62f, 0.92f, 0.46f);
        const int pairs = 9;
        for (int i = 1; i <= pairs; i++)
        {
            float t = i / (float)(pairs + 1) * 0.92f + 0.03f;
            int y0 = Mathf.RoundToInt(t * (h - 1));
            int reach = Mathf.RoundToInt(w * 0.5f * 0.88f);

            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 2; k <= reach; k++)
                {
                    int x = cx + side * k;
                    int y = y0 + Mathf.RoundToInt(k * 0.8f + k * k * 0.004f);
                    Fill(px, w, h, x, y, x + 1, y + 2, vein);
                }
            }
        }

        leafTexture = Bake(px, w, h, "Eco Leaf");
        return leafTexture;
    }

    /// <summary>Two stacked discs under the model: a dark rim and a bright glowing face, easy to spot from across the campus.</summary>
    private static void BuildHoloPlate(Transform parent, Color accent, float y, float rimSize, float faceSize,
        List<Renderer> parts, List<Color> glow)
    {
        AddPart(PrimitiveType.Cylinder, "Holo Rim", parent,
            new Vector3(0f, y, 0f), new Vector3(rimSize, 0.010f, rimSize), Vector3.zero,
            BeaconMaterial(Color.Lerp(accent, Color.black, 0.45f), 0.3f, 0.5f), parts, glow);

        var face = accent * 1.2f;
        face.a = 1f;
        AddPart(PrimitiveType.Cylinder, "Holo Face", parent,
            new Vector3(0f, y + 0.015f, 0f), new Vector3(faceSize, 0.012f, faceSize), Vector3.zero,
            EmissiveMaterial(accent * 0.55f, face, 0f, 0.3f), parts, glow, face);
    }

    private static void BuildLaptop(Transform parent, Vector3 offset, List<Renderer> parts, List<Color> glow)
    {
        var lap = new GameObject("Laptop").transform;
        lap.SetParent(parent, false);
        lap.localPosition = offset;

        var silver = new Color(0.74f, 0.77f, 0.82f);
        var dark = new Color(0.06f, 0.07f, 0.09f);

        // Chassis: aluminium deck with a darker underside strip for depth.
        AddPart(PrimitiveType.Cube, "Laptop Base", lap,
            new Vector3(0f, 0f, 0f), new Vector3(0.80f, 0.04f, 0.55f), Vector3.zero,
            BeaconMaterial(silver, 0.55f, 0.55f), parts, glow);
        AddPart(PrimitiveType.Cube, "Laptop Underside", lap,
            new Vector3(0f, -0.024f, 0f), new Vector3(0.76f, 0.012f, 0.50f), Vector3.zero,
            BeaconMaterial(dark, 0f, 0.3f), parts, glow);

        // Keyboard: a dark recessed tray with a generated key layout on top.
        AddPart(PrimitiveType.Cube, "Keyboard Tray", lap,
            new Vector3(0f, 0.0225f, 0.085f), new Vector3(0.73f, 0.005f, 0.295f), Vector3.zero,
            BeaconMaterial(dark, 0f, 0.3f), parts, glow);
        AddPart(PrimitiveType.Quad, "Keyboard Keys", lap,
            new Vector3(0f, 0.0256f, 0.085f), new Vector3(0.70f, 0.27f, 1f), new Vector3(90f, 0f, 0f),
            TexturedMaterial(KeyboardTexture()), parts, glow);

        // Trackpad: a light pad inside a dark edge, centred on the front lip.
        AddPart(PrimitiveType.Quad, "Trackpad Edge", lap,
            new Vector3(0f, 0.0204f, -0.185f), new Vector3(0.275f, 0.155f, 1f), new Vector3(90f, 0f, 0f),
            BeaconMaterial(new Color(0.10f, 0.11f, 0.14f), 0f, 0.4f), parts, glow);
        AddPart(PrimitiveType.Quad, "Trackpad", lap,
            new Vector3(0f, 0.0208f, -0.185f), new Vector3(0.26f, 0.14f, 1f), new Vector3(90f, 0f, 0f),
            BeaconMaterial(new Color(0.62f, 0.65f, 0.71f), 0.2f, 0.6f), parts, glow);

        // Hinge barrel along the back edge.
        AddPart(PrimitiveType.Cylinder, "Laptop Hinge", lap,
            new Vector3(0f, 0.035f, 0.26f), new Vector3(0.024f, 0.37f, 0.024f), new Vector3(0f, 0f, 90f),
            BeaconMaterial(dark, 0.2f, 0.4f), parts, glow);

        // Lid, hinged at the back and tipped 18 degrees past vertical.
        var lid = new GameObject("Laptop Lid").transform;
        lid.SetParent(lap, false);
        lid.localPosition = new Vector3(0f, 0.035f, 0.26f);
        lid.localRotation = Quaternion.Euler(18f, 0f, 0f);

        AddPart(PrimitiveType.Cube, "Lid Back", lid,
            new Vector3(0f, 0.26f, 0f), new Vector3(0.80f, 0.52f, 0.022f), Vector3.zero,
            BeaconMaterial(silver, 0.55f, 0.55f), parts, glow);
        AddPart(PrimitiveType.Cube, "Lid Bezel", lid,
            new Vector3(0f, 0.26f, -0.0125f), new Vector3(0.78f, 0.50f, 0.004f), Vector3.zero,
            BeaconMaterial(dark, 0f, 0.4f), parts, glow);

        // The display glows by itself, so it stays bright even in the building's shade.
        var screenGlow = new Color(1.10f, 1.10f, 1.10f);
        AddPart(PrimitiveType.Quad, "Laptop Screen", lid,
            new Vector3(0f, 0.262f, -0.0150f), new Vector3(0.72f, 0.45f, 1f), Vector3.zero,
            ScreenMaterial(ScreenTexture(), screenGlow), parts, glow, screenGlow);

        AddPart(PrimitiveType.Cube, "Webcam", lid,
            new Vector3(0f, 0.505f, -0.0150f), new Vector3(0.014f, 0.014f, 0.003f), Vector3.zero,
            BeaconMaterial(new Color(0.15f, 0.17f, 0.22f), 0.3f, 0.7f), parts, glow);

        // Small glowing badge on the back of the lid.
        var badge = new Color(0.62f, 0.70f, 1f);
        AddPart(PrimitiveType.Cylinder, "Lid Badge", lid,
            new Vector3(0f, 0.26f, 0.0124f), new Vector3(0.075f, 0.0008f, 0.075f), new Vector3(90f, 0f, 0f),
            EmissiveMaterial(badge, badge * 0.6f, 0f, 0.5f), parts, glow, badge * 0.6f);
    }

    private static void BuildCrossedTools(Transform parent, Vector3 offset, List<Renderer> parts, List<Color> glow)
    {
        var tools = new GameObject("Crossed Tools").transform;
        tools.SetParent(parent, false);
        tools.localPosition = offset;

        // The two tools sit a few centimetres apart in depth, so they cross like
        // real tools laid on a bench instead of passing through each other.
        var wrench = new GameObject("Wrench").transform;
        wrench.SetParent(tools, false);
        wrench.localPosition = new Vector3(0f, 0f, 0.03f);
        wrench.localRotation = Quaternion.Euler(0f, 0f, -40f);
        BuildWrench(wrench, parts, glow);

        var driver = new GameObject("Screwdriver").transform;
        driver.SetParent(tools, false);
        driver.localPosition = new Vector3(0f, 0f, -0.03f);
        driver.localRotation = Quaternion.Euler(0f, 0f, 40f);
        BuildScrewdriver(driver, parts, glow);
    }

    /// <summary>Combination wrench: an open jaw at the top, a ring end at the bottom, all along local +Y.</summary>
    private static void BuildWrench(Transform wrench, List<Renderer> parts, List<Color> glow)
    {
        var steel = new Color(0.80f, 0.83f, 0.88f);
        var hole = new Color(0.05f, 0.06f, 0.08f);

        AddPart(PrimitiveType.Cube, "Wrench Handle", wrench,
            new Vector3(0f, 0f, 0f), new Vector3(0.050f, 0.50f, 0.026f), Vector3.zero,
            BeaconMaterial(steel, 0.75f, 0.7f), parts, glow);

        // Ring end, with a dark socket that pokes slightly out of both faces.
        AddPart(PrimitiveType.Cylinder, "Wrench Ring", wrench,
            new Vector3(0f, -0.29f, 0f), new Vector3(0.15f, 0.013f, 0.15f), new Vector3(90f, 0f, 0f),
            BeaconMaterial(steel, 0.75f, 0.7f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Wrench Socket", wrench,
            new Vector3(0f, -0.29f, 0f), new Vector3(0.062f, 0.0145f, 0.062f), new Vector3(90f, 0f, 0f),
            BeaconMaterial(hole, 0f, 0.3f), parts, glow);

        // Open jaw, tilted 15 degrees off the handle like a real open-end spanner.
        var head = new GameObject("Wrench Head").transform;
        head.SetParent(wrench, false);
        head.localPosition = new Vector3(0f, 0.27f, 0f);
        head.localRotation = Quaternion.Euler(0f, 0f, 15f);

        AddPart(PrimitiveType.Cube, "Wrench Jaw Base", head,
            new Vector3(0f, 0.03f, 0f), new Vector3(0.17f, 0.08f, 0.026f), Vector3.zero,
            BeaconMaterial(steel, 0.75f, 0.7f), parts, glow);
        AddPart(PrimitiveType.Cube, "Wrench Jaw Left", head,
            new Vector3(-0.0575f, 0.115f, 0f), new Vector3(0.055f, 0.11f, 0.026f), Vector3.zero,
            BeaconMaterial(steel, 0.75f, 0.7f), parts, glow);
        AddPart(PrimitiveType.Cube, "Wrench Jaw Right", head,
            new Vector3(0.0575f, 0.115f, 0f), new Vector3(0.055f, 0.11f, 0.026f), Vector3.zero,
            BeaconMaterial(steel, 0.75f, 0.7f), parts, glow);
    }

    /// <summary>Phillips screwdriver: orange grip with grooves, steel shaft, cross-shaped tip, all along local +Y.</summary>
    private static void BuildScrewdriver(Transform driver, List<Renderer> parts, List<Color> glow)
    {
        var orange = new Color(0.97f, 0.48f, 0.12f);
        var groove = new Color(0.14f, 0.08f, 0.05f);
        var steel = new Color(0.80f, 0.83f, 0.88f);
        var tipSteel = new Color(0.55f, 0.57f, 0.62f);

        AddPart(PrimitiveType.Capsule, "Screwdriver Handle", driver,
            new Vector3(0f, -0.27f, 0f), new Vector3(0.115f, 0.14f, 0.115f), Vector3.zero,
            BeaconMaterial(orange, 0f, 0.5f), parts, glow);

        for (int i = 0; i < 3; i++)
        {
            AddPart(PrimitiveType.Cylinder, "Screwdriver Grip " + i, driver,
                new Vector3(0f, -0.33f + i * 0.06f, 0f), new Vector3(0.124f, 0.007f, 0.124f), Vector3.zero,
                BeaconMaterial(groove, 0f, 0.4f), parts, glow);
        }

        AddPart(PrimitiveType.Cylinder, "Screwdriver Ferrule", driver,
            new Vector3(0f, -0.105f, 0f), new Vector3(0.07f, 0.022f, 0.07f), Vector3.zero,
            BeaconMaterial(tipSteel, 0.8f, 0.6f), parts, glow);
        AddPart(PrimitiveType.Cylinder, "Screwdriver Shaft", driver,
            new Vector3(0f, 0.10f, 0f), new Vector3(0.024f, 0.20f, 0.024f), Vector3.zero,
            BeaconMaterial(steel, 0.8f, 0.75f), parts, glow);

        // Two thin blades at right angles make the Phillips cross.
        AddPart(PrimitiveType.Cube, "Screwdriver Tip A", driver,
            new Vector3(0f, 0.325f, 0f), new Vector3(0.034f, 0.05f, 0.008f), Vector3.zero,
            BeaconMaterial(tipSteel, 0.8f, 0.6f), parts, glow);
        AddPart(PrimitiveType.Cube, "Screwdriver Tip B", driver,
            new Vector3(0f, 0.325f, 0f), new Vector3(0.008f, 0.05f, 0.034f), Vector3.zero,
            BeaconMaterial(tipSteel, 0.8f, 0.6f), parts, glow);
    }

    // ------------------------------------------------------------------
    // Model plumbing
    // ------------------------------------------------------------------

    private static Renderer AddPart(PrimitiveType type, string name, Transform parent, Vector3 position,
        Vector3 scale, Vector3 euler, Material material, List<Renderer> parts, List<Color> glow,
        Color glowColor = default(Color))
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        Object.Destroy(go.GetComponent<Collider>());

        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        // Tiny floating parts: skipping shadow work keeps the model cheap.
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        parts.Add(renderer);
        glow.Add(glowColor);
        return renderer;
    }

    private static Material BeaconMaterial(Color color, float metallic, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var material = new Material(shader) { color = color };
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", smoothness);
        return material;
    }

    private static Material EmissiveMaterial(Color color, Color emission, float metallic, float smoothness)
    {
        var material = BeaconMaterial(color, metallic, smoothness);
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        return material;
    }

    private static Material TexturedMaterial(Texture2D texture)
    {
        var material = BeaconMaterial(Color.white, 0f, 0.35f);
        material.mainTexture = texture;
        return material;
    }

    private static Material ScreenMaterial(Texture2D texture, Color emission)
    {
        var material = TexturedMaterial(texture);
        if (material.HasProperty("_EmissionMap") && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", texture);
            material.SetColor("_EmissionColor", emission);
        }
        return material;
    }

    // ------------------------------------------------------------------
    // Generated textures
    // ------------------------------------------------------------------

    private static Texture2D ScreenTexture()
    {
        if (screenTexture != null)
            return screenTexture;

        const int w = 256;
        const int h = 160;
        var px = new Color[w * h];

        // Deep blue to indigo wallpaper.
        var top = new Color(0.08f, 0.15f, 0.38f);
        var bottom = new Color(0.30f, 0.20f, 0.58f);
        for (int y = 0; y < h; y++)
        {
            var row = Color.Lerp(bottom, top, y / (float)(h - 1));
            for (int x = 0; x < w; x++)
                px[y * w + x] = row;
        }

        // Code editor window with a title bar and traffic-light dots.
        Fill(px, w, h, 18, 34, 168, 140, new Color(0.45f, 0.58f, 0.90f));
        Fill(px, w, h, 19, 35, 167, 139, new Color(0.06f, 0.08f, 0.14f));
        Fill(px, w, h, 19, 124, 167, 139, new Color(0.15f, 0.19f, 0.31f));
        FillDisc(px, w, h, 28, 131, 3, new Color(0.95f, 0.38f, 0.36f));
        FillDisc(px, w, h, 37, 131, 3, new Color(0.98f, 0.80f, 0.30f));
        FillDisc(px, w, h, 46, 131, 3, new Color(0.40f, 0.85f, 0.45f));

        // Lines of syntax-coloured "code": a short keyword, then a longer token.
        var palette = new[]
        {
            new Color(0.45f, 0.70f, 1.00f),
            new Color(1.00f, 0.65f, 0.35f),
            new Color(0.55f, 0.90f, 0.60f),
            new Color(0.95f, 0.55f, 0.80f),
            new Color(0.75f, 0.80f, 0.90f)
        };
        var indent = new[] { 0, 1, 1, 2, 2, 1, 0, 1, 0, 0 };
        var first = new[] { 16, 12, 20, 14, 18, 12, 10, 16, 22, 8 };
        var second = new[] { 44, 60, 36, 52, 28, 48, 70, 34, 40, 20 };
        for (int i = 0; i < indent.Length; i++)
        {
            int y = 114 - i * 8;
            int x = 28 + indent[i] * 10;
            Fill(px, w, h, x, y, x + first[i], y + 3, palette[i % palette.Length]);
            int x2 = x + first[i] + 4;
            Fill(px, w, h, x2, y, x2 + second[i], y + 3, palette[(i * 2 + 1) % palette.Length]);
        }

        // CPU chip icon with pins on all four sides.
        int cx = 212;
        int cy = 100;
        var pin = new Color(0.75f, 0.80f, 0.90f);
        for (int i = 0; i < 5; i++)
        {
            int o = -16 + i * 8;
            Fill(px, w, h, cx + o - 1, cy + 20, cx + o + 1, cy + 27, pin);
            Fill(px, w, h, cx + o - 1, cy - 27, cx + o + 1, cy - 20, pin);
            Fill(px, w, h, cx - 27, cy + o - 1, cx - 20, cy + o + 1, pin);
            Fill(px, w, h, cx + 20, cy + o - 1, cx + 27, cy + o + 1, pin);
        }
        Fill(px, w, h, cx - 20, cy - 20, cx + 20, cy + 20, new Color(0.55f, 0.70f, 1.00f));
        Fill(px, w, h, cx - 18, cy - 18, cx + 18, cy + 18, new Color(0.14f, 0.20f, 0.40f));
        Fill(px, w, h, cx - 9, cy - 9, cx + 9, cy + 9, new Color(0.40f, 0.62f, 1.00f));
        Fill(px, w, h, cx - 5, cy - 5, cx + 5, cy + 5, new Color(0.10f, 0.16f, 0.32f));

        // Taskbar along the bottom.
        Fill(px, w, h, 0, 0, w, 14, new Color(0.04f, 0.05f, 0.09f));
        for (int i = 0; i < 6; i++)
            Fill(px, w, h, 10 + i * 16, 3, 19 + i * 16, 12, palette[i % palette.Length]);
        Fill(px, w, h, w - 34, 5, w - 8, 9, new Color(0.60f, 0.65f, 0.75f));

        screenTexture = Bake(px, w, h, "Laptop Screen");
        return screenTexture;
    }

    /// <summary>
    /// One printed page of the history book. The left page is a chapter heading,
    /// a drop cap and body text; the right page is a framed illustration of a sun
    /// over two islands with a caption and more text. Both are shaded darker toward
    /// the gutter, like real pages curving into the spine.
    /// </summary>
    private static Texture2D PageTexture(bool left)
    {
        if (left && pageTextureLeft != null)
            return pageTextureLeft;
        if (!left && pageTextureRight != null)
            return pageTextureRight;

        const int w = 128;
        const int h = 184;
        var px = new Color[w * h];

        var paper = new Color(0.96f, 0.91f, 0.78f);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float gutter = left ? x / (float)(w - 1) : 1f - x / (float)(w - 1);
                float shade = 1f - 0.20f * gutter * gutter * gutter;
                px[y * w + x] = new Color(paper.r * shade, paper.g * shade, paper.b * shade, 1f);
            }
        }

        var ink = new Color(0.30f, 0.21f, 0.15f);
        int x0 = left ? 12 : 16;
        int x1 = left ? w - 16 : w - 12;

        if (left)
        {
            // Chapter heading with a rule under it, then a red drop cap.
            Fill(px, w, h, x0, 164, x0 + 70, 169, ink);
            Fill(px, w, h, x0, 158, x1, 159, ink);
            Fill(px, w, h, x0, 138, x0 + 16, 154, new Color(0.62f, 0.20f, 0.16f));
            DrawTextLines(px, w, h, x0 + 20, x1, 152, 3, ink, 1);
            DrawTextLines(px, w, h, x0, x1, 132, 14, ink, 2);
        }
        else
        {
            // Framed picture: sky, sea, a gold sun and two islands.
            Fill(px, w, h, x0, 104, x1, 168, ink);
            Fill(px, w, h, x0 + 2, 106, x1 - 2, 166, new Color(0.84f, 0.76f, 0.58f));
            Fill(px, w, h, x0 + 2, 106, x1 - 2, 126, new Color(0.45f, 0.58f, 0.62f));
            FillDisc(px, w, h, x1 - 26, 148, 9, new Color(0.95f, 0.72f, 0.22f));
            FillTriangleUp(px, w, h, x0 + 30, 126, 22, 22, new Color(0.35f, 0.27f, 0.18f));
            FillTriangleUp(px, w, h, x0 + 62, 126, 16, 14, new Color(0.40f, 0.32f, 0.22f));

            // Caption under the picture, then the body text.
            Fill(px, w, h, x0 + 10, 96, x1 - 10, 98, ink);
            DrawTextLines(px, w, h, x0, x1, 88, 10, ink, 5);
        }

        // Page number at the foot.
        Fill(px, w, h, w / 2 - 6, 8, w / 2 + 6, 11, ink);

        var texture = Bake(px, w, h, left ? "History Page Left" : "History Page Right");
        if (left)
            pageTextureLeft = texture;
        else
            pageTextureRight = texture;
        return texture;
    }

    /// <summary>Rows of "text": thin bars of varying length, with a short last line like a paragraph end.</summary>
    private static void DrawTextLines(Color[] px, int w, int h, int x0, int x1, int yTop, int count,
        Color ink, int seed)
    {
        for (int i = 0; i < count; i++)
        {
            int y = yTop - i * 8;
            float length = 0.72f + 0.28f * Hash01((i + seed * 5) * 7 + 3);
            if (i == count - 1)
                length *= 0.55f;

            int end = x0 + Mathf.RoundToInt((x1 - x0) * length);
            Fill(px, w, h, x0, y, end, y + 3, ink);
        }
    }

    private static void FillTriangleUp(Color[] px, int w, int h, int cx, int baseY, int halfWidth,
        int height, Color colour)
    {
        for (int dy = 0; dy < height; dy++)
        {
            int half = Mathf.RoundToInt(halfWidth * (1f - dy / (float)height));
            Fill(px, w, h, cx - half, baseY + dy, cx + half, baseY + dy + 1, colour);
        }
    }

    private static float Hash01(int n)
    {
        unchecked
        {
            int v = n * 374761393 + 668265263;
            v = (v ^ (v >> 13)) * 1274126177;
            v ^= v >> 16;
            return (v & 0x7fffffff) / 2147483647f;
        }
    }

    // Seven-segment masks for the digits 0-9, bit 0 = top, then clockwise from the
    // top right (b, c, d, e, f), bit 6 = middle bar.
    private static readonly int[] SevenSegment = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

    /// <summary>Draws the segments in <paramref name="mask"/> inside the box with bottom-left corner (x, y).</summary>
    private static void DrawSegments(Color[] px, int w, int h, int x, int y, int sw, int sh, int t,
        int mask, Color colour)
    {
        int mid = y + sh / 2;

        if ((mask & 0x01) != 0) Fill(px, w, h, x + t, y + sh - t, x + sw - t, y + sh, colour);   // a: top
        if ((mask & 0x02) != 0) Fill(px, w, h, x + sw - t, mid, x + sw, y + sh, colour);         // b: upper right
        if ((mask & 0x04) != 0) Fill(px, w, h, x + sw - t, y, x + sw, mid, colour);              // c: lower right
        if ((mask & 0x08) != 0) Fill(px, w, h, x + t, y, x + sw - t, y + t, colour);             // d: bottom
        if ((mask & 0x10) != 0) Fill(px, w, h, x, y, x + t, mid, colour);                        // e: lower left
        if ((mask & 0x20) != 0) Fill(px, w, h, x, mid, x + t, y + sh, colour);                   // f: upper left
        if ((mask & 0x40) != 0) Fill(px, w, h, x + t, mid - t / 2, x + sw - t, mid - t / 2 + t, colour); // g: middle
    }

    /// <summary>The glowing LCD: faint "unlit" segments behind dark digits reading 3.14159.</summary>
    private static Texture2D CalculatorDisplayTexture()
    {
        if (calculatorDisplayTexture != null)
            return calculatorDisplayTexture;

        const int w = 200;
        const int h = 70;
        var px = new Color[w * h];

        Fill(px, w, h, 0, 0, w, h, new Color(0.20f, 0.26f, 0.20f));

        var lcd = new Color(0.62f, 0.74f, 0.57f);
        for (int y = 3; y < h - 3; y++)
        {
            float shade = 0.92f + 0.08f * (y / (float)h);
            Fill(px, w, h, 3, y, w - 3, y + 1, new Color(lcd.r * shade, lcd.g * shade, lcd.b * shade, 1f));
        }

        var ghost = new Color(0.55f, 0.67f, 0.51f);
        var ink = new Color(0.09f, 0.13f, 0.09f);

        var xs = new[] { 36, 66, 90, 114, 138, 162 };
        var digits = new[] { 3, 1, 4, 1, 5, 9 };

        for (int i = 0; i < xs.Length; i++)
            DrawSegments(px, w, h, xs[i], 14, 18, 40, 5, 0x7F, ghost);

        Fill(px, w, h, 14, 32, 26, 36, ghost);

        for (int i = 0; i < xs.Length; i++)
            DrawSegments(px, w, h, xs[i], 14, 18, 40, 5, SevenSegment[digits[i]], ink);

        // Decimal point after the 3.
        Fill(px, w, h, 57, 14, 62, 19, ink);

        calculatorDisplayTexture = Bake(px, w, h, "Calculator Display");
        return calculatorDisplayTexture;
    }

    /// <summary>The keypad: C, four operators, digits 0-9, a point and a tall equals key.</summary>
    private static Texture2D CalculatorKeysTexture()
    {
        if (calculatorKeysTexture != null)
            return calculatorKeysTexture;

        const int w = 192;
        const int h = 200;
        var px = new Color[w * h];

        Fill(px, w, h, 0, 0, w, h, new Color(0.08f, 0.09f, 0.12f));

        var number = new Color(0.86f, 0.87f, 0.91f);
        var op = new Color(0.99f, 0.72f, 0.22f);
        var equals = new Color(0.95f, 0.45f, 0.18f);
        var clear = new Color(0.85f, 0.25f, 0.22f);
        var dark = new Color(0.14f, 0.15f, 0.19f);
        var white = new Color(0.98f, 0.98f, 0.98f);

        DrawKey(px, w, h, 0, 0, 1, 1, clear, white, 'C');
        DrawKey(px, w, h, 1, 0, 1, 1, op, dark, '/');
        DrawKey(px, w, h, 2, 0, 1, 1, op, dark, 'x');
        DrawKey(px, w, h, 3, 0, 1, 1, op, dark, '-');

        DrawKey(px, w, h, 0, 1, 1, 1, number, dark, '7');
        DrawKey(px, w, h, 1, 1, 1, 1, number, dark, '8');
        DrawKey(px, w, h, 2, 1, 1, 1, number, dark, '9');
        DrawKey(px, w, h, 3, 1, 1, 2, op, dark, '+');

        DrawKey(px, w, h, 0, 2, 1, 1, number, dark, '4');
        DrawKey(px, w, h, 1, 2, 1, 1, number, dark, '5');
        DrawKey(px, w, h, 2, 2, 1, 1, number, dark, '6');

        DrawKey(px, w, h, 0, 3, 1, 1, number, dark, '1');
        DrawKey(px, w, h, 1, 3, 1, 1, number, dark, '2');
        DrawKey(px, w, h, 2, 3, 1, 1, number, dark, '3');
        DrawKey(px, w, h, 3, 3, 1, 2, equals, white, '=');

        DrawKey(px, w, h, 0, 4, 2, 1, number, dark, '0');
        DrawKey(px, w, h, 2, 4, 1, 1, number, dark, '.');

        calculatorKeysTexture = Bake(px, w, h, "Calculator Keys");
        return calculatorKeysTexture;
    }

    /// <summary>One key on a 4 x 5 grid of 48 x 40 pixel cells, row 0 at the top, with a darker lower edge.</summary>
    private static void DrawKey(Color[] px, int w, int h, int col, int row, int colSpan, int rowSpan,
        Color keyColour, Color ink, char glyph)
    {
        int x0 = col * 48 + 3;
        int x1 = (col + colSpan) * 48 - 3;
        int yTop = h - row * 40 - 3;
        int y0 = h - (row + rowSpan) * 40 + 3;

        Fill(px, w, h, x0, y0, x1, yTop, keyColour);
        Fill(px, w, h, x0, y0, x1, y0 + 3, new Color(keyColour.r * 0.7f, keyColour.g * 0.7f, keyColour.b * 0.7f, 1f));

        DrawGlyph(px, w, h, (x0 + x1) / 2, (y0 + yTop) / 2 + 1, glyph, ink);
    }

    private static void DrawGlyph(Color[] px, int w, int h, int cx, int cy, char glyph, Color ink)
    {
        if (glyph >= '0' && glyph <= '9')
        {
            DrawSegments(px, w, h, cx - 7, cy - 11, 14, 22, 4, SevenSegment[glyph - '0'], ink);
            return;
        }

        switch (glyph)
        {
            case 'C':
                DrawSegments(px, w, h, cx - 7, cy - 11, 14, 22, 4, 0x39, ink);
                break;
            case '.':
                Fill(px, w, h, cx - 3, cy - 10, cx + 3, cy - 4, ink);
                break;
            case '+':
                Fill(px, w, h, cx - 9, cy - 2, cx + 9, cy + 2, ink);
                Fill(px, w, h, cx - 2, cy - 9, cx + 2, cy + 9, ink);
                break;
            case '-':
                Fill(px, w, h, cx - 9, cy - 2, cx + 9, cy + 2, ink);
                break;
            case '=':
                Fill(px, w, h, cx - 9, cy + 3, cx + 9, cy + 7, ink);
                Fill(px, w, h, cx - 9, cy - 7, cx + 9, cy - 3, ink);
                break;
            case 'x':
                for (int i = -8; i <= 8; i++)
                {
                    Fill(px, w, h, cx + i - 1, cy + i - 1, cx + i + 2, cy + i + 2, ink);
                    Fill(px, w, h, cx + i - 1, cy - i - 1, cx + i + 2, cy - i + 2, ink);
                }
                break;
            case '/':
                Fill(px, w, h, cx - 9, cy - 2, cx + 9, cy + 2, ink);
                FillDisc(px, w, h, cx, cy + 8, 3, ink);
                FillDisc(px, w, h, cx, cy - 8, 3, ink);
                break;
        }
    }

    /// <summary>
    /// A 30 cm ruler laid along the texture's X axis: millimetre, half-centimetre and
    /// centimetre ticks along the bottom edge, a number at every centimetre, a bevel on
    /// each long edge and a hanging hole at the 0 end.
    /// </summary>
    private static Texture2D RulerTexture()
    {
        if (rulerTexture != null)
            return rulerTexture;

        const int w = 1024;
        const int h = 128;
        var px = new Color[w * h];

        Fill(px, w, h, 0, 0, w, h, new Color(0.98f, 0.82f, 0.32f));
        Fill(px, w, h, 0, h - 5, w, h, new Color(1.00f, 0.92f, 0.55f));
        Fill(px, w, h, 0, 0, w, 5, new Color(0.82f, 0.65f, 0.20f));

        var ink = new Color(0.14f, 0.10f, 0.05f);
        const float left = 28f;
        const float perMm = 3.2f;

        for (int mm = 0; mm <= 300; mm++)
        {
            int x = Mathf.RoundToInt(left + mm * perMm);
            int tickHeight = mm % 10 == 0 ? 40 : mm % 5 == 0 ? 28 : 16;
            int tickWidth = mm % 10 == 0 ? 3 : 2;
            Fill(px, w, h, x - tickWidth / 2, 8, x - tickWidth / 2 + tickWidth, 8 + tickHeight, ink);
        }

        // Numbers sit above the centimetre ticks; two-digit ones use narrower digits
        // so neighbouring labels never touch.
        for (int cm = 0; cm <= 30; cm++)
        {
            int cx = Mathf.RoundToInt(left + cm * 10 * perMm);

            if (cm < 10)
            {
                DrawSegments(px, w, h, cx - 7, 56, 14, 26, 4, SevenSegment[cm], ink);
            }
            else
            {
                DrawSegments(px, w, h, cx - 14, 56, 12, 26, 3, SevenSegment[cm / 10], ink);
                DrawSegments(px, w, h, cx + 2, 56, 12, 26, 3, SevenSegment[cm % 10], ink);
            }
        }

        FillDisc(px, w, h, 12, 64, 6, new Color(0.30f, 0.22f, 0.10f));

        rulerTexture = Bake(px, w, h, "Ruler");
        return rulerTexture;
    }

    private static Texture2D KeyboardTexture()
    {
        if (keyboardTexture != null)
            return keyboardTexture;

        const int w = 256;
        const int h = 100;
        const int margin = 5;
        const int rowHeight = 13;
        const int rowGap = 3;

        var px = new Color[w * h];
        Fill(px, w, h, 0, 0, w, h, new Color(0.06f, 0.07f, 0.09f));

        var key = new Color(0.82f, 0.84f, 0.88f);
        var functionKey = new Color(0.62f, 0.66f, 0.74f);
        var edge = new Color(0.50f, 0.53f, 0.60f);

        // Relative key widths, top row first: function row, number row, three
        // letter rows, then the space bar row.
        var rows = new[]
        {
            new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f },
            new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.6f },
            new[] { 1.5f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.1f },
            new[] { 1.8f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 2.2f },
            new[] { 2.3f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 2.7f },
            new[] { 1.3f, 1.3f, 1.3f, 6.2f, 1.3f, 1.3f, 1.3f }
        };

        int top = h - 2;
        for (int r = 0; r < rows.Length; r++)
        {
            float total = 0f;
            for (int k = 0; k < rows[r].Length; k++)
                total += rows[r][k];

            float unit = (w - margin * 2) / total;
            float cursor = margin;
            int yTop = top - r * (rowHeight + rowGap);
            int y0 = yTop - rowHeight;
            var colour = r == 0 ? functionKey : key;

            for (int k = 0; k < rows[r].Length; k++)
            {
                int x0 = Mathf.RoundToInt(cursor) + 1;
                cursor += rows[r][k] * unit;
                int x1 = Mathf.RoundToInt(cursor) - 1;
                Fill(px, w, h, x0, y0, x1, yTop, colour);
                Fill(px, w, h, x0, y0, x1, y0 + 2, edge);
            }
        }

        keyboardTexture = Bake(px, w, h, "Laptop Keyboard");
        return keyboardTexture;
    }

    private static Texture2D Bake(Color[] pixels, int width, int height, string name)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            anisoLevel = 4
        };
        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    /// <summary>Fills the pixel rectangle [x0, x1) x [y0, y1), clamped to the texture. Row 0 is the bottom.</summary>
    private static void Fill(Color[] px, int w, int h, int x0, int y0, int x1, int y1, Color colour)
    {
        x0 = Mathf.Clamp(x0, 0, w);
        x1 = Mathf.Clamp(x1, 0, w);
        y0 = Mathf.Clamp(y0, 0, h);
        y1 = Mathf.Clamp(y1, 0, h);

        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
                px[y * w + x] = colour;
    }

    private static void FillDisc(Color[] px, int w, int h, int cx, int cy, int radius, Color colour)
    {
        for (int y = cy - radius; y <= cy + radius; y++)
        {
            for (int x = cx - radius; x <= cx + radius; x++)
            {
                if (x < 0 || x >= w || y < 0 || y >= h)
                    continue;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius)
                    px[y * w + x] = colour;
            }
        }
    }

    public bool IsCorrect(int choice) => choice == CorrectIndex;

    /// <summary>
    /// Swaps the tier the station draws from. Called when a difficulty is chosen,
    /// before the run resets, so the first card a player sees already matches the
    /// tier they picked.
    /// </summary>
    public void SetPool(ChallengeQuestion[] source)
    {
        if (source == null || source.Length == 0)
            return;

        pool = source;
        SelectQuestion();
    }

    /// <summary>
    /// Draws a fresh set of three distinct questions for this visit and shows the
    /// first one. Called on every new run, and whenever the tier changes.
    /// </summary>
    public void SelectQuestion()
    {
        BuildQueue();
        LoadQuestion(0);
    }

    private void BuildQueue()
    {
        queue.Clear();
        queueIndex = 0;
        QuestionNumber = 1;
        AnsweredCount = 0;

        if (pool == null || pool.Length == 0)
            return;

        // Partial Fisher-Yates over the pool indices, then take the first three.
        // Drawing distinct indices is what stops a station repeating a question
        // inside a single visit; the shuffle keeps the order fresh between runs.
        var indices = new List<int>(pool.Length);
        for (int i = 0; i < pool.Length; i++)
            indices.Add(i);

        int draws = Mathf.Min(QuestionsPerStation, indices.Count);
        for (int i = 0; i < draws; i++)
        {
            int pick = Random.Range(i, indices.Count);
            int swap = indices[i];
            indices[i] = indices[pick];
            indices[pick] = swap;
            queue.Add(pool[indices[i]]);
        }
    }

    /// <summary>
    /// Puts one queued question on the card and shuffles its options so the
    /// correct answer is not always in the same slot.
    /// </summary>
    private void LoadQuestion(int index)
    {
        if (queue.Count == 0)
            return;

        queueIndex = Mathf.Clamp(index, 0, queue.Count - 1);
        QuestionNumber = queueIndex + 1;

        var question = queue[queueIndex];
        Prompt = question.Prompt;
        Explanation = question.Explanation;

        int count = question.Options.Length;
        var order = new int[count];
        for (int i = 0; i < count; i++)
            order[i] = i;

        // Fisher-Yates shuffle of the index order.
        for (int i = count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int swap = order[i];
            order[i] = order[j];
            order[j] = swap;
        }

        var shuffled = new string[count];
        for (int i = 0; i < count; i++)
            shuffled[i] = question.Options[order[i]];

        Options = shuffled;
        CorrectIndex = System.Array.IndexOf(order, question.CorrectIndex);
    }

    /// <summary>
    /// Records a correct answer. Returns true when that was the last question and
    /// the station is now cleared; false when another question is waiting.
    /// </summary>
    public bool AnswerCorrect()
    {
        AnsweredCount = Mathf.Min(AnsweredCount + 1, queue.Count);

        if (AnsweredCount >= queue.Count && queue.Count > 0)
        {
            MarkSolved();
            return true;
        }

        return false;
    }

    /// <summary>Moves the card on to the next queued question.</summary>
    public void NextQuestion()
    {
        LoadQuestion(queueIndex + 1);
    }

    public void MarkSolved()
    {
        IsSolved = true;
        ApplyBeaconColors(true);
    }

    public void ResetStation()
    {
        IsSolved = false;
        QuestionNumber = 1;
        AnsweredCount = 0;
        ApplyBeaconColors(false);
    }

    /// <summary>
    /// Greys the marker out when solved and restores it on reset. Every part keeps
    /// its own base colour, so the multi-part Computer Lab model comes back as a
    /// laptop and tools rather than one flat colour; the sphere has a single part
    /// whose base colour is the station accent, exactly as before.
    /// </summary>
    private void ApplyBeaconColors(bool solved)
    {
        // The halo and sparkles belong to the unsolved marker only.
        if (glowFx != null)
            glowFx.SetLit(!solved);

        if (beaconRenderers == null)
            return;

        var grey = new Color(0.35f, 0.40f, 0.38f);

        for (int i = 0; i < beaconRenderers.Length; i++)
        {
            var renderer = beaconRenderers[i];
            if (renderer == null)
                continue;

            var material = renderer.sharedMaterial;
            if (material == null)
                continue;

            var baseColor = beaconBase != null && i < beaconBase.Length ? beaconBase[i] : accent;
            var shown = solved ? Color.Lerp(baseColor, grey, solvedBlend) : baseColor;

            // Keep each part's own transparency (the glass is see-through) when greying out.
            shown.a = baseColor.a;
            material.color = shown;

            // Glowing parts (screen, holo plate, badge) go dark when solved.
            if (beaconGlow != null && i < beaconGlow.Length
                && beaconGlow[i].maxColorComponent > 0f && material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", solved ? Color.black : beaconGlow[i]);
            }
        }
    }

    private void Update()
    {
        if (IsSolved || beacon == null)
            return;

        float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * pulseAmount;
        beacon.localScale = Vector3.one * (beaconScale * pulse);
        beacon.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

        if (bobAmount > 0f)
        {
            var position = beacon.localPosition;
            position.y = beaconBaseY + Mathf.Sin(Time.time * 1.7f) * bobAmount;
            beacon.localPosition = position;
        }
    }
}

/// <summary>
/// One immutable question in a station's pool. Options are stored in their
/// authored order; the station shuffles them per run before display.
/// </summary>
public sealed class ChallengeQuestion
{
    public readonly string Prompt;
    public readonly string[] Options;
    public readonly int CorrectIndex;
    public readonly string Explanation;

    public ChallengeQuestion(string prompt, string[] options, int correctIndex, string explanation)
    {
        Prompt = prompt;
        Options = options;
        CorrectIndex = correctIndex;
        Explanation = explanation;
    }
}
