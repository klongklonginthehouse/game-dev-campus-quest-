using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the campus from primitives at true walking scale. Every building is
/// a landmark on the critical path; the gate is the single goal at the far end.
/// </summary>
public sealed class CampusWorld
{
    public static readonly Vector3 SpawnPoint = new Vector3(0f, 0.05f, -2f);

    // The flagpole is the shared focal point of the anthem ceremony: when the
    // player holds the salute or plays the anthem, every student turns to it.
    public static readonly Vector3 FlagPolePoint = new Vector3(-7f, 0f, 9f);

    // Dead centre of the main walk, and wide enough to fill it: the lower step is
    // 4.2 m across a 6 m slab. Anything routing bodies across the quad needs this,
    // or the walk reads as a straight line through the stone.
    public static readonly Vector3 FountainCentre = new Vector3(0f, 0f, 6f);

    public Vector3 GatePosition { get; }

    private static readonly Color Grass = new Color(0.29f, 0.52f, 0.30f);
    private static readonly Color Path = new Color(0.62f, 0.60f, 0.55f);
    private static readonly Color Wall = new Color(0.86f, 0.84f, 0.78f);
    private static readonly Color Roof = new Color(0.36f, 0.18f, 0.16f);
    private static readonly Color Wood = new Color(0.36f, 0.24f, 0.14f);
    private static readonly Color Glass = new Color(0.35f, 0.62f, 0.76f);

    // Philippine flag palette, sampled from the official #0038A8 / #CE1126 /
    // #FCD116 specification.
    private static readonly Color FlagBlue = new Color(0f, 0.22f, 0.66f);
    private static readonly Color FlagRed = new Color(0.81f, 0.07f, 0.15f);
    private static readonly Color FlagWhite = new Color(0.97f, 0.97f, 0.97f);
    private static readonly Color FlagGold = new Color(0.99f, 0.82f, 0.09f);
    private static readonly Color Steel = new Color(0.82f, 0.84f, 0.86f);
     private static readonly Color GateGold = new Color(0.85f, 0.68f, 0.26f);
     private static readonly Color GateGreen = new Color(0.05f, 0.28f, 0.14f);

    private CampusWorld(Vector3 gatePosition)
    {
        GatePosition = gatePosition;
    }

    public static CampusWorld Build(Transform parent)
    {
        var world = new GameObject("Campus World");
        world.transform.SetParent(parent);

        Primitive(PrimitiveType.Plane, "Ground", new Vector3(0f, 0f, 0f),
            new Vector3(9f, 1f, 9f), Grass, world.transform);

        var groundObject = world.transform.Find("Ground");
        var lawn = GrassGround.LawnMaterial();
        if (groundObject != null && lawn != null)
            groundObject.GetComponent<Renderer>().sharedMaterial = lawn;

        Primitive(PrimitiveType.Cube, "Main Walk", new Vector3(0f, 0.02f, 0f),
            new Vector3(6f, 0.04f, 52f), Path, world.transform, false);
        Primitive(PrimitiveType.Cube, "Cross Walk", new Vector3(0f, 0.025f, 4f),
            new Vector3(52f, 0.05f, 6f), Path, world.transform, false);
        Primitive(PrimitiveType.Cube, "Front Walk", new Vector3(0f, 0.025f, -18f),
            new Vector3(46f, 0.05f, 5f), Path, world.transform, false);

        Building(world.transform, "Library", new Vector3(-20f, 0f, -13f),
            new Color(0.78f, 0.63f, 0.42f));
        Building(world.transform, "Science Lab", new Vector3(20f, 0f, -13f),
            new Color(0.55f, 0.70f, 0.78f));
        Building(world.transform, "History Hall", new Vector3(-20f, 0f, 15f),
            new Color(0.74f, 0.56f, 0.50f));
        Building(world.transform, "Computer Lab", new Vector3(20f, 0f, 15f),
            new Color(0.52f, 0.62f, 0.76f));

        Garden(world.transform);
        Fountain(world.transform);
        Gate(world.transform, new Vector3(0f, 0f, -25f));
        Fence(world.transform);
        TreesAndLamps(world.transform);
        FlagPole(world.transform, FlagPolePoint);

        GrassGround.ScatterTufts(world.transform);

        Atmosphere();
        return new CampusWorld(new Vector3(0f, 0f, -25f));
    }

    /// <summary>
    /// Distance haze. Without it the fence, the far buildings and the gate all sit
    /// at the same apparent depth and the campus looks like a flat diorama; a
    /// light blue fog matching the sky pushes the far quadrants back and makes the
    /// plaza read as an outdoor space. Linear, because exponential fog on a 100 m
    /// campus either does nothing up close or swallows the gate.
    /// </summary>
    private static void Atmosphere()
    {
        // Ambient lighting is the half of the exposure that shadows sit in. With the
        // stock skybox probe the lawn's shadowed half went near-black, so the ground
        // read as dark patches rather than grass in shade. Trilight gives a bright sky
        // term (up-facing surfaces: the ground), a neutral equator and a warm ground
        // bounce, which lifts shadows without washing out the sun.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.74f, 0.82f, 0.90f);
        RenderSettings.ambientEquatorColor = new Color(0.70f, 0.74f, 0.72f);
        RenderSettings.ambientGroundColor = new Color(0.54f, 0.58f, 0.46f);
        RenderSettings.ambientIntensity = 1.15f;

        // Keep the sun's shadows readable but no longer bone-deep; grass in shade keeps
        // its colour instead of dropping to a dark silhouette.
        var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (var l in lights)
        {
            if (l == null || l.type != LightType.Directional)
                continue;
            l.shadowStrength = 0.68f;
            l.shadowBias = 0.05f;
            l.shadowNormalBias = 0.4f;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.76f, 0.85f, 0.94f);
        // The campus spans roughly 60 m from the plaza to the far fence, so the
        // ramp has to start inside that or nothing is ever hazed.
        RenderSettings.fogStartDistance = 55f;
        RenderSettings.fogEndDistance = 175f;
    }

    private static void Building(Transform parent, string name, Vector3 origin, Color accent)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = origin;

        // The body is a hollow shell rather than one solid cube: separate walls, floor,
        // roof, and a front wall split around two window openings. Without the openings
        // there is nothing to see through, and the classroom inside stays sealed in stone.
        const float W = 12f, H = 4.4f, D = 9f;
        const float wt = 0.16f, zf = D * 0.5f;

        Primitive(PrimitiveType.Cube, name + " Floor", origin + new Vector3(0f, 0.05f, 0f),
            new Vector3(W, 0.1f, D), new Color(0.76f, 0.74f, 0.70f), root.transform, false);
        Primitive(PrimitiveType.Cube, name + " Back Wall", origin + new Vector3(0f, H * 0.5f, -zf),
            new Vector3(W, H, wt), Wall, root.transform);
        Primitive(PrimitiveType.Cube, name + " Left Wall", origin + new Vector3(-W * 0.5f, H * 0.5f, 0f),
            new Vector3(wt, H, D), Wall, root.transform);
        Primitive(PrimitiveType.Cube, name + " Right Wall", origin + new Vector3(W * 0.5f, H * 0.5f, 0f),
            new Vector3(wt, H, D), Wall, root.transform);
        Primitive(PrimitiveType.Cube, name + " Roof", origin + new Vector3(0f, H + 0.25f, 0f),
            new Vector3(W + 0.8f, 0.5f, D + 0.8f), Roof, root.transform, false);
        Primitive(PrimitiveType.Cube, name + " Door", origin + new Vector3(0f, 1.25f, zf + 0.06f),
            new Vector3(2.2f, 2.5f, 0.12f), Wood, root.transform, false);

        // Front wall split into piers and bands around the two openings.
        // Openings: |x| 2.4 .. 5.0, y 1.1 .. 3.3. Piers at x = 0 and x = +-5.5.
        const float openMid = 2.4f, openOuter = 5.0f;
        const float openLow = 1.1f, openHigh = 3.3f;

        Primitive(PrimitiveType.Cube, name + " Front Bottom", origin + new Vector3(0f, openLow * 0.5f, zf),
            new Vector3(W, openLow, wt), Wall, root.transform);
        Primitive(PrimitiveType.Cube, name + " Front Top", origin + new Vector3(0f, openHigh + (H - openHigh) * 0.5f, zf),
            new Vector3(W, H - openHigh, wt), Wall, root.transform);
        Primitive(PrimitiveType.Cube, name + " Front Center", origin + new Vector3(0f, (openLow + openHigh) * 0.5f, zf),
            new Vector3(openMid * 2f, openHigh - openLow, wt), Wall, root.transform);
        for (int side = -1; side <= 1; side += 2)
        {
            float pierCentre = side * (W * 0.5f + openOuter) * 0.5f;
            Primitive(PrimitiveType.Cube, name + " Front Pier", origin + new Vector3(pierCentre, (openLow + openHigh) * 0.5f, zf),
                new Vector3(W * 0.5f - openOuter, openHigh - openLow, wt), Wall, root.transform);

            float windowX = side * (openMid + openOuter) * 0.5f;
            ClassroomWindow(root.transform, name + " Window",
                origin + new Vector3(windowX, (openLow + openHigh) * 0.5f, zf),
                openOuter - openMid, openHigh - openLow);
        }

        BuildClassroom(root.transform, origin, name, accent);

        // TextMesh's readable face is its local -Z. The door is on +Z, so flip
        // the sign 180 degrees to put that face toward the player at the door.
        Sign(name.ToUpperInvariant() + " quest", origin + new Vector3(0f, 3.6f, 4.7f),
            root.transform, 0.075f, accent, new Vector3(0f, 180f, 0f));

        // Hidden side quest: a paper note tucked on the back wall, in the shadow
        // of the building. Not listed anywhere in HOW TO PLAY.
        var note = Primitive(PrimitiveType.Cube, name + " Hidden Note",
            origin + new Vector3(0f, 1.35f, -4.63f),
            new Vector3(0.55f, 0.75f, 0.06f), new Color(0.92f, 0.88f, 0.78f),
            root.transform, true);
        if (note != null)
        {
            var col = note.GetComponent<Collider>();
            if (col != null)
                col.isTrigger = true;
            note.AddComponent<SideQuestScroll>();
        }
    }

    // ------------------------------------------------------------------
    // Photo gallery panels
    // ------------------------------------------------------------------

    // Square mounting board in each building's front wall, where the glass
    // window used to be. The frame is a real box, the inner mat is a thin proud
    // slab, and the photos are one mesh of nine quads, each mapped to its own
    // cell of the collage.
    private const float GalleryFrame = 2.30f;
    private const float GalleryMat = 2.18f;
    private const float GalleryGap = 0.05f;

    private static Texture2D galleryTexture;
    private static Material galleryMaterial;

    private static void GalleryPanel(Transform parent, string name, Vector3 centre)
    {
        Primitive(PrimitiveType.Cube, name + " Frame", centre,
            new Vector3(GalleryFrame, GalleryFrame, 0.14f), new Color(0.11f, 0.10f, 0.10f),
            parent, false);

        Primitive(PrimitiveType.Cube, name + " Mat", centre + new Vector3(0f, 0f, 0.075f),
            new Vector3(GalleryMat, GalleryMat, 0.02f), new Color(0.84f, 0.83f, 0.80f),
            parent, false);

        PhotoGrid(parent, name + " Photos", centre + new Vector3(0f, 0f, 0.095f),
            GalleryMat - 0.16f, 3, 3);
    }

    /// <summary>
    /// Nine photographic tiles on one mesh. The collage is a 3x3 contact sheet,
    /// so the source cell for each tile is a UV rect rather than a second image.
    /// </summary>
    private static void PhotoGrid(Transform parent, string name, Vector3 centre,
        float area, int columns, int rows)
    {
        var texture = GalleryTexture();
        if (texture == null)
        {
            // No collage imported: fall back to a blue plate so the wall still
            // reads as a window instead of a hole in the building.
            Primitive(PrimitiveType.Cube, name, centre, new Vector3(area, area, 0.02f),
                Glass, parent, false);
            return;
        }

        float tile = (area - GalleryGap * (columns - 1)) / columns;
        float step = tile + GalleryGap;
        float half = area * 0.5f;

        // Half a texel of inset per edge: without it bilinear filtering bleeds
        // the neighbouring photo's border pixel into every seam.
        const float inset = 0.002f;

        var vertices = new List<Vector3>(columns * rows * 4);
        var normals = new List<Vector3>(columns * rows * 4);
        var uvs = new List<Vector2>(columns * rows * 4);
        var triangles = new List<int>(columns * rows * 6);

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                float x = -half + tile * 0.5f + column * step;
                float y = half - tile * 0.5f - row * step;
                int start = vertices.Count;

                vertices.Add(new Vector3(x - tile * 0.5f, y - tile * 0.5f, 0f));
                vertices.Add(new Vector3(x + tile * 0.5f, y - tile * 0.5f, 0f));
                vertices.Add(new Vector3(x + tile * 0.5f, y + tile * 0.5f, 0f));
                vertices.Add(new Vector3(x - tile * 0.5f, y + tile * 0.5f, 0f));

                for (int k = 0; k < 4; k++)
                    normals.Add(Vector3.forward);

                // Image rows run top to bottom, texture V runs bottom to top.
                float u0 = (column + inset) / columns;
                float u1 = (column + 1 - inset) / columns;
                float v0 = (rows - row - 1 + inset) / rows;
                float v1 = (rows - row - inset) / rows;

                uvs.Add(new Vector2(u0, v0));
                uvs.Add(new Vector2(u1, v0));
                uvs.Add(new Vector2(u1, v1));
                uvs.Add(new Vector2(u0, v1));

                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = centre;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = GalleryMaterial();
    }

    private static Material GalleryMaterial()
    {
        if (galleryMaterial != null)
            return galleryMaterial;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        galleryMaterial = new Material(shader) { color = Color.white };
        galleryMaterial.mainTexture = GalleryTexture();

        if (galleryMaterial.HasProperty("_Smoothness"))
            galleryMaterial.SetFloat("_Smoothness", 0.08f);
        if (galleryMaterial.HasProperty("_Glossiness"))
            galleryMaterial.SetFloat("_Glossiness", 0.08f);
        if (galleryMaterial.HasProperty("_Metallic"))
            galleryMaterial.SetFloat("_Metallic", 0f);

        // The panels face the plaza under a high sun, so the wall itself sits in
        // shade. A small emission keeps the photos readable instead of muddy.
        if (galleryMaterial.HasProperty("_EmissionColor"))
        {
            galleryMaterial.EnableKeyword("_EMISSION");
            galleryMaterial.SetColor("_EmissionColor", new Color(0.16f, 0.16f, 0.16f));
        }

        return galleryMaterial;
    }

    private static Texture2D GalleryTexture()
    {
        if (galleryTexture == null)
        {
            galleryTexture = Resources.Load<Texture2D>("CampusGallery");
            if (galleryTexture != null)
            {
                // Clamped so the half-texel inset never wraps to the far edge.
                galleryTexture.wrapMode = TextureWrapMode.Clamp;
                galleryTexture.anisoLevel = 4;
            }
            else
            {
                Debug.LogWarning("CampusWorld: missing Resources/CampusGallery.jpg");
            }
        }

        return galleryTexture;
    }

    // ------------------------------------------------------------------
    // Eco garden
    // ------------------------------------------------------------------

    private const float GardenCentre = 25f;

    // Top of the soil. Every crop is placed from this height, so nothing is
    // planted in mid-air and nothing is buried.
    private const float GardenSoil = 0.37f;

    // Crops sit in four tilled rows; the furrows run between them.
    private static readonly float[] GardenRows = { 23.3f, 24.4f, 25.5f, 26.6f };

    private static Material gardenLeaf;
    private static Material gardenLeafPale;
    private static Material gardenStem;
    private static Material gardenFruit;
    private static Material gardenBloom;
    private static Material gardenSeed;

    // Crop materials added with the leaf-rosette plants. The five above are left
    // alone because the sunflower still uses them.
    private static Material gardenLettuce;
    private static Material gardenLettuceHeart;
    private static Material gardenCabbage;
    private static Material gardenCropLeaf;
    private static Material gardenFruitGreen;
    private static Material gardenStake;
    private static Material gardenMound;

    private static void GardenMaterials()
    {
        if (gardenLeaf != null)
            return;

        // Same procedural leaf pattern as the trees, tiled tighter because a
        // lettuce head is a fraction of a crown.
        gardenLeaf = ProceduralTexture.FoliageMaterialScaled(0, new Vector2(2.6f, 2.6f));
        gardenLeafPale = ProceduralTexture.FoliageMaterialScaled(2, new Vector2(3.4f, 3.4f));
        gardenStem = MakeMaterial(new Color(0.26f, 0.44f, 0.18f));
        gardenFruit = MakeMaterial(new Color(0.80f, 0.15f, 0.11f));
        gardenBloom = MakeMaterial(new Color(0.97f, 0.80f, 0.20f));
        gardenSeed = MakeMaterial(new Color(0.31f, 0.19f, 0.10f));

        gardenLettuce = Tint(ProceduralTexture.FoliageMaterialScaled(2, new Vector2(2f, 1.5f)),
            1.15f, 1.22f, 0.85f);
        gardenLettuceHeart = Tint(ProceduralTexture.FoliageMaterialScaled(2, new Vector2(1.5f, 1f)),
            1.30f, 1.30f, 0.95f);
        gardenCabbage = Tint(ProceduralTexture.FoliageMaterialScaled(1, new Vector2(2f, 1.5f)),
            0.85f, 1.05f, 1.00f);
        gardenCropLeaf = Tint(ProceduralTexture.FoliageMaterialScaled(0, new Vector2(1.5f, 1.5f)),
            1.10f, 1.25f, 0.90f);
        gardenFruitGreen = MakeMaterial(new Color(0.46f, 0.64f, 0.20f));
        gardenStake = MakeMaterial(new Color(0.58f, 0.45f, 0.25f));
        gardenMound = MakeMaterial(new Color(0.21f, 0.13f, 0.08f));
    }

    private static void Garden(Transform parent)
    {
        var root = new GameObject("Eco Garden");
        root.transform.SetParent(parent);

        GardenMaterials();

        // Raised timber bed holding an actual soil surface: plants root into the
        // dirt instead of sitting on the lawn.
        Primitive(PrimitiveType.Cylinder, "Garden Rim", new Vector3(0f, 0.17f, GardenCentre),
            new Vector3(6.2f, 0.17f, 6.2f), new Color(0.44f, 0.33f, 0.21f), root.transform);
        Primitive(PrimitiveType.Cylinder, "Garden Soil", new Vector3(0f, GardenSoil - 0.02f, GardenCentre),
            new Vector3(5.7f, 0.02f, 5.7f), new Color(0.26f, 0.17f, 0.10f), root.transform, false);

        // Timber edging around the rim, so the bed has a raised lip and the soil
        // sits inside a frame instead of ending on a bare cylinder edge.
        var edging = Ring("Garden Edging", root.transform, 0.41f, 2.98f, 0.16f, 0.14f, 36,
            new Color(0.34f, 0.24f, 0.14f));
        edging.transform.localPosition = new Vector3(0f, 0.41f, GardenCentre);

        // Tilled furrows between the rows, so the soil reads as worked ground.
        for (int i = 0; i < GardenRows.Length + 1; i++)
        {
            float z = GardenCentre - 2.1f + i * 1.05f;
            Part(PrimitiveType.Cube, "Garden Furrow", root.transform,
                new Vector3(0f, GardenSoil + 0.015f, z),
                new Vector3(4.7f, 0.05f, 0.16f), new Color(0.33f, 0.22f, 0.13f));
        }

        // Five plants per row, planted on the row line.
        for (int column = 0; column < 5; column++)
        {
            float x = -2.1f + column * 1.05f;
            Lettuce(root.transform, new Vector3(x, GardenSoil, GardenRows[0]), column);
            Tomato(root.transform, new Vector3(x, GardenSoil, GardenRows[1]), column);
            Cabbage(root.transform, new Vector3(x, GardenSoil, GardenRows[2]), column);
            Chili(root.transform, new Vector3(x, GardenSoil, GardenRows[3]), column);
        }

        Sunflower(root.transform, new Vector3(-1.9f, GardenSoil, 27f));
        Sunflower(root.transform, new Vector3(1.9f, GardenSoil, 27f));

        // The two ornamental sphere bushes that used to sit here read as melons
        // floating over the lawn, so they are gone. The bed now carries only
        // planted crops.

        // The sign used to be bare text hanging at 2.6 m with nothing under it.
        // It now hangs on a board carried by two posts that stand on the lawn, so
        // the whole thing reads as planted instead of floating. It sits to the
        // side of the bed and clear of the garden station at (0, 21).
        //
        // TextMesh has no autofit: the glyph advance is roughly 3.5x characterSize,
        // so a single line of "ECO GARDEN quest" ran straight off both ends of the
        // board. It is two lines now, each measured against the board width.
        const float signX = -4.6f;
        const float signZ = 22.4f;
        const float postHeight = 2.30f;
        const float boardWidth = 3.5f;
        const float boardHeight = 0.84f;

        var boardColor = new Color(0.30f, 0.21f, 0.13f);
        var postColor = new Color(0.24f, 0.17f, 0.11f);

        for (int side = -1; side <= 1; side += 2)
        {
            Part(PrimitiveType.Cube, "Garden Sign Post", root.transform,
                new Vector3(signX + side * 1.35f, postHeight * 0.5f, signZ),
                new Vector3(0.13f, postHeight, 0.13f), postColor);
        }

        // Board bottom sits exactly on the post tops, so it is carried, not pinned.
        Part(PrimitiveType.Cube, "Garden Sign Board", root.transform,
            new Vector3(signX, postHeight + boardHeight * 0.5f, signZ),
            new Vector3(boardWidth, boardHeight, 0.10f), boardColor);

        // Approached from -Z (up the main walk), so the readable faces stay at zero.
        // 10 chars at 0.075 is ~2.7 m inside a 3.5 m board; "quest" gets a smaller
        // face so the two lines never touch.
        Sign("ECO GARDEN", new Vector3(signX, postHeight + 0.60f, signZ - 0.06f), root.transform,
            0.075f, new Color(0.42f, 0.80f, 0.46f), Vector3.zero);
        Sign("quest", new Vector3(signX, postHeight + 0.28f, signZ - 0.06f), root.transform,
            0.050f, new Color(0.42f, 0.80f, 0.46f), Vector3.zero);

        // Bees and butterflies working the bed: butterflies drift over it and settle on
        // the plants, bees hover at the sunflowers and crops.
        GardenInsects.Spawn(root.transform, new Vector3(0f, 0f, GardenCentre), GardenSoil, GardenRows);
    }

    // ------------------------------------------------------------------
    // Crops. Each plant takes the ground point it is planted in and builds
    // upward from it, so a row change never leaves anything hovering.
    // ------------------------------------------------------------------

    // ------------------------------------------------------------------
    // Leaf mesh. One shared, low-poly, pointed leaf (about 50 triangles) whose
    // base sits at the origin and whose tip points down +Z. Scaled it becomes a
    // lettuce frill, a cabbage wrapper, a tomato leaf or a chili pod, so a whole
    // plant is a handful of cheap objects instead of one big sphere.
    // ------------------------------------------------------------------

    private static Mesh leafMesh;

    private static Mesh LeafMesh()
    {
        if (leafMesh != null)
            return leafMesh;

        const int sides = 8;
        const int rings = 6;
        int stride = sides + 1;

        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();

        // Interior rings, fattest in the middle and pinched toward both ends.
        for (int k = 1; k < rings; k++)
        {
            float t = k / (float)rings;
            float r = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 0.75f) * 0.5f;

            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                verts.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, t));
                uvs.Add(new Vector2(i / (float)sides, t));
            }
        }

        for (int k = 0; k < rings - 2; k++)
        {
            for (int i = 0; i < sides; i++)
            {
                int a = k * stride + i;
                int b = a + 1;
                int c = a + stride;
                int d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        }

        int baseStart = verts.Count;
        for (int i = 0; i < sides; i++)
        {
            verts.Add(Vector3.zero);
            uvs.Add(new Vector2((i + 0.5f) / sides, 0f));
        }

        int tipStart = verts.Count;
        for (int i = 0; i < sides; i++)
        {
            verts.Add(new Vector3(0f, 0f, 1f));
            uvs.Add(new Vector2((i + 0.5f) / sides, 1f));
        }

        int lastRing = (rings - 2) * stride;
        for (int i = 0; i < sides; i++)
        {
            tris.Add(baseStart + i); tris.Add(i); tris.Add(i + 1);
            tris.Add(tipStart + i); tris.Add(lastRing + i); tris.Add(lastRing + i + 1);
        }

        // Make every face point away from the leaf's axis, whatever order the
        // loops above happened to wind it in.
        for (int i = 0; i < tris.Count; i += 3)
        {
            Vector3 p0 = verts[tris[i]];
            Vector3 p1 = verts[tris[i + 1]];
            Vector3 p2 = verts[tris[i + 2]];
            Vector3 normal = Vector3.Cross(p1 - p0, p2 - p0);
            Vector3 centre = (p0 + p1 + p2) / 3f;

            if (Vector3.Dot(normal, new Vector3(centre.x, centre.y, 0f)) < 0f)
            {
                int swap = tris[i + 1];
                tris[i + 1] = tris[i + 2];
                tris[i + 2] = swap;
            }
        }

        leafMesh = new Mesh { name = "Crop Leaf" };
        leafMesh.SetVertices(verts);
        leafMesh.SetUVs(0, uvs);
        leafMesh.SetTriangles(tris, 0);
        leafMesh.RecalculateNormals();
        leafMesh.RecalculateBounds();
        return leafMesh;
    }

    /// <summary>
    /// One leaf growing out of <paramref name="basePos"/>. <paramref name="yaw"/> picks the
    /// compass direction, <paramref name="lift"/> is how steeply it rises from flat (negative
    /// hangs it downward), and <paramref name="roll"/> twists it a little so a rosette
    /// does not look stamped.
    /// </summary>
    private static GameObject Leaf(Transform parent, string name, Vector3 basePos, float yaw,
        float lift, float length, float width, float thickness, Material material, float roll = 0f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = basePos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(-lift, 0f, roll);
        go.transform.localScale = new Vector3(width, thickness, length);
        go.AddComponent<MeshFilter>().sharedMesh = LeafMesh();
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    private static Material Tint(Material material, float r, float g, float b)
    {
        var c = material.color;
        material.color = new Color(c.r * r, c.g * g, c.b * b, 1f);
        return material;
    }

    /// <summary>Small heap of loose soil the plant stands in, so nothing sits bare on the bed.</summary>
    private static void Mound(Transform parent, Vector3 basePosition, float size)
    {
        Skin(Part(PrimitiveType.Sphere, "Crop Mound", parent,
            basePosition + new Vector3(0f, 0.01f, 0f),
            new Vector3(0.46f, 0.12f, 0.46f) * size, Color.white), gardenMound);
    }

    /// <summary>Open rosette: a ring of broad frilly leaves with a tighter ring standing up around a pale heart.</summary>
    private static void Lettuce(Transform parent, Vector3 basePosition, int variant)
    {
        float size = 0.90f + (variant % 3) * 0.06f;
        float twist = variant * 23f;

        Mound(parent, basePosition, size);
        var origin = basePosition + new Vector3(0f, 0.05f, 0f);

        const int outer = 8;
        for (int i = 0; i < outer; i++)
        {
            Leaf(parent, "Lettuce Leaf", origin, twist + i * 360f / outer,
                16f + (i % 2) * 10f, 0.38f * size, 0.28f * size, 0.035f, gardenLettuce,
                (i % 3 - 1) * 8f);
        }

        const int inner = 6;
        for (int i = 0; i < inner; i++)
        {
            Leaf(parent, "Lettuce Inner Leaf", origin + new Vector3(0f, 0.02f, 0f),
                twist + 20f + i * 360f / inner, 50f + (i % 2) * 12f,
                0.28f * size, 0.19f * size, 0.03f, gardenLettuceHeart);
        }

        Leaf(parent, "Lettuce Heart", origin + new Vector3(0f, 0.03f, 0f), 0f, 88f,
            0.20f * size, 0.14f * size, 0.14f * size, gardenLettuceHeart);
    }

    /// <summary>Bamboo-staked vine: leaf tiers up the stem with ripe and green fruit hanging below them.</summary>
    private static void Tomato(Transform parent, Vector3 basePosition, int variant)
    {
        Mound(parent, basePosition, 0.8f);

        Skin(Part(PrimitiveType.Cylinder, "Tomato Stake", parent,
            basePosition + new Vector3(0f, 0.55f, 0f),
            new Vector3(0.04f, 0.55f, 0.04f), Color.white), gardenStake);

        Skin(Part(PrimitiveType.Cylinder, "Tomato Stem", parent,
            basePosition + new Vector3(0.03f, 0.40f, 0f),
            new Vector3(0.05f, 0.40f, 0.05f), Color.white), gardenStem);

        // Three leaf tiers, each turned so no tier sits straight over another.
        for (int tier = 0; tier < 3; tier++)
        {
            float y = 0.26f + tier * 0.20f;
            float length = 0.34f - tier * 0.04f;

            for (int i = 0; i < 3; i++)
            {
                Leaf(parent, "Tomato Leaf", basePosition + new Vector3(0f, y, 0f),
                    variant * 20f + tier * 40f + i * 120f, 32f + tier * 6f,
                    length, 0.15f, 0.03f, gardenCropLeaf, (i - 1) * 10f);
            }
        }

        // Fruit hangs off the stem under the leaves, each with a green calyx cap.
        // One per plant stays green on every other plant, so the row is not uniform.
        for (int i = 0; i < 3; i++)
        {
            float rad = (i * 120f + (variant % 3) * 25f + 40f) * Mathf.Deg2Rad;
            var centre = basePosition + new Vector3(Mathf.Sin(rad) * 0.13f, 0.22f + i * 0.14f,
                Mathf.Cos(rad) * 0.13f);
            Material fruit = (i == 0 && variant % 2 == 0) ? gardenFruitGreen : gardenFruit;

            Skin(Part(PrimitiveType.Sphere, "Tomato Fruit", parent, centre,
                new Vector3(0.15f, 0.14f, 0.15f), Color.white), fruit);
            Skin(Part(PrimitiveType.Sphere, "Tomato Calyx", parent,
                centre + new Vector3(0f, 0.065f, 0f),
                new Vector3(0.08f, 0.03f, 0.08f), Color.white), gardenStem);
        }
    }

    /// <summary>Round head cupped by overlapping wrapper leaves, with broad outer leaves lying around the base.</summary>
    private static void Cabbage(Transform parent, Vector3 basePosition, int variant)
    {
        float twist = variant * 31f;

        Mound(parent, basePosition, 1.1f);
        var origin = basePosition + new Vector3(0f, 0.04f, 0f);

        // Big flat outer leaves first, so the head and wrappers sit on top of them.
        for (int i = 0; i < 5; i++)
        {
            Leaf(parent, "Cabbage Outer Leaf", origin, twist + i * 72f,
                14f + (i % 2) * 8f, 0.46f, 0.40f, 0.04f, gardenCabbage,
                i % 2 == 0 ? 6f : -6f);
        }

        Skin(Part(PrimitiveType.Sphere, "Cabbage Head", parent,
            basePosition + new Vector3(0f, 0.20f, 0f),
            new Vector3(0.32f, 0.30f, 0.32f), Color.white), gardenLettuceHeart);

        // Wrapper leaves stand up around the head and close over it.
        for (int i = 0; i < 6; i++)
        {
            Leaf(parent, "Cabbage Wrapper", origin + new Vector3(0f, 0.02f, 0f),
                twist + 30f + i * 60f, 64f + (i % 2) * 8f,
                0.36f, 0.26f, 0.035f, gardenCabbage);
        }
    }

    /// <summary>Bushy plant: tiers of small pointed leaves with slim red and green pods hanging under them.</summary>
    private static void Chili(Transform parent, Vector3 basePosition, int variant)
    {
        Mound(parent, basePosition, 0.75f);

        Skin(Part(PrimitiveType.Cylinder, "Chili Stem", parent,
            basePosition + new Vector3(0f, 0.30f, 0f),
            new Vector3(0.04f, 0.30f, 0.04f), Color.white), gardenStem);

        for (int tier = 0; tier < 2; tier++)
        {
            float y = 0.30f + tier * 0.18f;

            for (int i = 0; i < 4; i++)
            {
                Leaf(parent, "Chili Leaf", basePosition + new Vector3(0f, y, 0f),
                    variant * 25f + tier * 45f + i * 90f, 38f + tier * 10f,
                    0.27f - tier * 0.03f, 0.12f, 0.025f, gardenCropLeaf,
                    i % 2 == 0 ? 8f : -8f);
            }
        }

        // Pods hang straight down from the branches, alternating ripe and unripe.
        for (int i = 0; i < 4; i++)
        {
            float yaw = variant * 25f + 20f + i * 90f;
            float rad = yaw * Mathf.Deg2Rad;
            var top = basePosition + new Vector3(Mathf.Sin(rad) * 0.12f,
                0.48f - (i % 2) * 0.08f, Mathf.Cos(rad) * 0.12f);

            Leaf(parent, "Chili Pod", top, yaw, -80f, 0.17f, 0.045f, 0.045f,
                i % 2 == 0 ? gardenFruit : gardenFruitGreen);
        }
    }

    /// <summary>Tall stem with a petal ring facing the walk, so the head reads from the path.</summary>
    private static void Sunflower(Transform parent, Vector3 basePosition)
    {
        Skin(Part(PrimitiveType.Cylinder, "Sunflower Stem", parent,
            basePosition + new Vector3(0f, 0.90f, 0f),
            new Vector3(0.07f, 0.90f, 0.07f), Color.white), gardenStem);

        for (int side = -1; side <= 1; side += 2)
        {
            Skin(Part(PrimitiveType.Sphere, "Sunflower Leaf", parent,
                basePosition + new Vector3(side * 0.22f, 0.72f, 0f),
                new Vector3(0.36f, 0.12f, 0.24f), Color.white,
                new Vector3(0f, 0f, side * -20f)), gardenLeaf);
        }

        var head = basePosition + new Vector3(0f, 1.86f, 0f);

        // Rotation about Z by -angle maps local +Y onto (sin, cos), which is the
        // radial direction the petal has to lie along.
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            float rad = angle * Mathf.Deg2Rad;

            Skin(Part(PrimitiveType.Cube, "Sunflower Petal", parent,
                head + new Vector3(Mathf.Sin(rad) * 0.20f, Mathf.Cos(rad) * 0.20f, -0.06f),
                new Vector3(0.09f, 0.17f, 0.05f), Color.white,
                new Vector3(0f, 0f, -angle)), gardenBloom);
        }

        Skin(Part(PrimitiveType.Sphere, "Sunflower Head", parent,
            head + new Vector3(0f, 0f, -0.04f),
            new Vector3(0.26f, 0.26f, 0.14f), Color.white), gardenSeed);
    }

    private static void Fountain(Transform parent)
    {
        var root = new GameObject("Central Fountain");
        root.transform.SetParent(parent);
        root.transform.position = FountainCentre;

        var stone = new Color(0.77f, 0.76f, 0.73f);
        var stoneDark = new Color(0.60f, 0.59f, 0.57f);
        var stoneLight = new Color(0.86f, 0.85f, 0.82f);
        var water = new Color(0.30f, 0.68f, 0.88f);
        var foam = new Color(0.76f, 0.92f, 0.97f);

        // Two shallow steps so the basin reads as built rather than dropped on
        // the pavement. They keep colliders: without them the player's feet sink
        // into the stone instead of stepping up.
        // The whole fountain is sized off a 4.2 m lower step on purpose: the main
        // walk is 6 m wide, so this leaves roughly 0.9 m of clear pavement on each
        // side. Anything wider walls the walk off and forces players onto grass.
        Primitive(PrimitiveType.Cylinder, "Step Lower", root.transform.position
            + new Vector3(0f, 0.07f, 0f), new Vector3(4.2f, 0.07f, 4.2f), stoneDark, root.transform);
        Primitive(PrimitiveType.Cylinder, "Step Upper", root.transform.position
            + new Vector3(0f, 0.19f, 0f), new Vector3(3.8f, 0.05f, 3.8f), stone, root.transform);

        // The basin has to be hollow. A primitive cylinder is a solid disc, so a
        // stone cylinder wide enough to be the wall also lids over the water
        // inside it, which is exactly why the basin read as an empty stone dish
        // with no water in it. Wall, rim, bowl lip and splash rings are built as
        // rings of box segments instead, leaving the water surface exposed.
        Ring("Basin Wall", root.transform, 0.47f, 1.75f, 0.14f, 0.46f, 36, stone);
        Ring("Basin Rim", root.transform, 0.72f, 1.82f, 0.20f, 0.07f, 36, stoneLight);
        Part(PrimitiveType.Cylinder, "Basin Floor", root.transform, new Vector3(0f, 0.64f, 0f),
            new Vector3(3.5f, 0.02f, 3.5f), stoneDark);
        Part(PrimitiveType.Cylinder, "Basin Water", root.transform, new Vector3(0f, 0.67f, 0f),
            new Vector3(3.34f, 0.02f, 3.34f), water);

        // One invisible solid cylinder keeps the player out of the water. It is a
        // collider with the renderer removed, so it blocks bodies without putting
        // a lid back over the basin. Its diameter matches the outer face of the
        // wall, so the player stops at the stone instead of sinking into it.
        RingCollider(root.transform, 3.64f, 0.9f, 0.45f);

        // Pedestal: base, shaft, collar. Three stacked cylinders of shrinking
        // diameter under one bright collar is the cheapest way to get the taper
        // a single primitive cylinder cannot do.
        Part(PrimitiveType.Cylinder, "Pedestal Base", root.transform, new Vector3(0f, 0.71f, 0f),
            new Vector3(1.6f, 0.05f, 1.6f), stoneLight);
        Part(PrimitiveType.Cylinder, "Pedestal Shaft", root.transform, new Vector3(0f, 0.91f, 0f),
            new Vector3(0.95f, 0.15f, 0.95f), stone);
        Part(PrimitiveType.Cylinder, "Pedestal Collar", root.transform, new Vector3(0f, 1.10f, 0f),
            new Vector3(1.25f, 0.04f, 1.25f), stoneLight);

        // Upper bowl: underside, water, lip ring, then the nozzle the jet leaves.
        Part(PrimitiveType.Cylinder, "Bowl Underside", root.transform, new Vector3(0f, 1.20f, 0f),
            new Vector3(2.2f, 0.06f, 2.2f), stoneDark);
        Part(PrimitiveType.Cylinder, "Bowl Water", root.transform, new Vector3(0f, 1.27f, 0f),
            new Vector3(2.15f, 0.02f, 2.15f), water);
        Ring("Bowl Rim", root.transform, 1.29f, 1.20f, 0.12f, 0.06f, 28, stoneLight);
        Part(PrimitiveType.Cylinder, "Nozzle", root.transform, new Vector3(0f, 1.38f, 0f),
            new Vector3(0.30f, 0.08f, 0.30f), stoneLight);
        Part(PrimitiveType.Cylinder, "Jet", root.transform, new Vector3(0f, 1.53f, 0f),
            new Vector3(0.10f, 0.07f, 0.10f), foam);
        Part(PrimitiveType.Sphere, "Jet Crown", root.transform, new Vector3(0f, 1.66f, 0f),
            new Vector3(0.20f, 0.20f, 0.20f), foam);

        // Falling water: ten thin panels hanging off the bowl rim down to the
        // basin. Each is a flat box facing outward, so from any angle you see a
        // sheet instead of a gap. Cheaper and steadier than a transparent mesh,
        // and it does not need a shader the build might not have.
        const int Curtains = 10;
        const float CurtainRadius = 1.19f;
        const float CurtainTop = 1.28f;
        const float CurtainBottom = 0.67f;
        float span = CurtainTop - CurtainBottom;

        for (int i = 0; i < Curtains; i++)
        {
            float angle = i * Mathf.PI * 2f / Curtains;
            var local = new Vector3(Mathf.Cos(angle) * CurtainRadius,
                (CurtainTop + CurtainBottom) * 0.5f,
                Mathf.Sin(angle) * CurtainRadius);
            Part(PrimitiveType.Cube, "Water Curtain " + i, root.transform, local,
                new Vector3(0.05f, span, 0.25f), foam, new Vector3(0f, -angle * Mathf.Rad2Deg, 0f));
        }

        // Splash where the curtains hit the surface. Rings, not discs, so the
        // water they sit on stays visible through the middle of each one.
        Ring("Splash Ring Near", root.transform, 0.688f, 1.28f, 0.07f, 0.02f, 30, foam);
        Ring("Splash Ring Far", root.transform, 0.684f, 1.10f, 0.05f, 0.02f, 26,
            new Color(0.52f, 0.80f, 0.93f));
        Ring("Splash Collar", root.transform, 0.69f, 0.88f, 0.10f, 0.03f, 24, foam);

        // Animation only. The geometry above is static, so this component just
        // finds the water parts by name and moves them.
        root.AddComponent<FountainWater>();
    }

    private static void Gate(Transform parent, Vector3 origin)
    {
        var root = new GameObject("Graduation Gate");
        root.transform.SetParent(parent);
        Primitive(PrimitiveType.Cube, "Gate Left", origin + new Vector3(-2.6f, 2f, 0f),
            new Vector3(0.8f, 4f, 0.8f), GateGold, root.transform);
        Primitive(PrimitiveType.Cube, "Gate Right", origin + new Vector3(2.6f, 2f, 0f),
            new Vector3(0.8f, 4f, 0.8f), GateGold, root.transform);
        Primitive(PrimitiveType.Cube, "Gate Beam", origin + new Vector3(0f, 4.1f, 0f),
            new Vector3(6f, 0.7f, 0.7f), GateGold, root.transform, false);

        // Sits just proud of the beam's plaza face. TextMesh is flat geometry, so
        // a couple of centimetres of offset is enough to beat z-fighting without
        // reading as a separate plate.
        Sign("GRADUATION GATE", origin + new Vector3(0f, 4.1f, 0.42f), root.transform,
            0.08f, new Color(1f, 0.92f, 0.55f), new Vector3(0f, 180f, 0f));

        // SNSU running down each post, painted flat on the plaza face. One
        // TextMesh per letter: the vertical pitch is then exact, and the letters
        // stay flush instead of hanging off the pillar like a hanging sign.
        const string initials = "SNSU";
        const float topLetterY = 3.30f;
        const float letterPitch = 0.42f;

        for (int side = -1; side <= 1; side += 2)
        {
            float x = origin.x + side * 2.6f;

            for (int i = 0; i < initials.Length; i++)
            {
                Sign(initials[i].ToString(),
                    new Vector3(x, topLetterY - i * letterPitch, origin.z + 0.405f),
                    root.transform, 0.048f, GateGreen, new Vector3(0f, 180f, 0f));
            }
        }
    }

    // Perimeter fence. It used to be two bare rails hovering at 0.7 m with
    // nothing underneath, which is exactly what read as a line floating over the
    // lawn. Posts every 6 m stand on the ground and carry the rails, so the run
    // is anchored at both ends and at every span in between.
    private const float FenceHalf = 39f;
    private const float FenceSpacing = 6f;
    private const float FenceHeight = 1.7f;
    private const float PostWidth = 0.18f;

    private static void Fence(Transform parent)
    {
        var root = new GameObject("Perimeter Fence");
        root.transform.SetParent(parent);

        var postMat = MakeMaterial(new Color(0.40f, 0.37f, 0.31f));
        var railMat = MakeMaterial(new Color(0.82f, 0.81f, 0.78f));

        for (int side = -1; side <= 1; side += 2)
        {
            FenceRun(root.transform, new Vector3(0f, 0f, side * FenceHalf), true, postMat, railMat);
            FenceRun(root.transform, new Vector3(side * FenceHalf, 0f, 0f), false, postMat, railMat);
        }
    }

    /// <summary>
    /// One straight run of fence, centred on <paramref name="centre"/> and
    /// running along X or Z. The root sits at the world origin, so the local
    /// coordinates handed to Part() are already world coordinates.
    /// </summary>
    private static void FenceRun(Transform parent, Vector3 centre, bool alongX,
        Material postMat, Material railMat)
    {
        int posts = Mathf.RoundToInt(FenceHalf * 2f / FenceSpacing) + 1;

        for (int i = 0; i < posts; i++)
        {
            float along = -FenceHalf + i * FenceSpacing;
            var postCentre = centre + new Vector3(0f, FenceHeight * 0.5f, 0f)
                + (alongX ? new Vector3(along, 0f, 0f) : new Vector3(0f, 0f, along));

            Skin(Part(PrimitiveType.Cube, "Fence Post", parent, postCentre,
                new Vector3(PostWidth, FenceHeight, PostWidth), Color.white), postMat);

            // Cap sits on the post's top face, so the silhouette has a hard
            // horizontal line to read against the grass instead of a stub.
            Skin(Part(PrimitiveType.Cube, "Fence Post Cap", parent,
                postCentre + new Vector3(0f, FenceHeight * 0.5f - 0.035f, 0f),
                new Vector3(PostWidth * 2f, 0.07f, PostWidth * 2f), Color.white), railMat);
        }

        // Two rails between the posts, the top one at the caps and a mid rail
        // that keeps the run solid when seen from a low camera.
        for (int rail = 0; rail < 2; rail++)
        {
            float y = rail == 0 ? FenceHeight - 0.14f : 0.92f;
            var scale = alongX
                ? new Vector3(FenceHalf * 2f, 0.10f, 0.09f)
                : new Vector3(0.09f, 0.10f, FenceHalf * 2f);

            Skin(Part(PrimitiveType.Cube, "Fence Rail", parent,
                centre + new Vector3(0f, y, 0f), scale, Color.white), railMat);
        }

        // Invisible collision so the player cannot walk off the campus; the
        // visual pieces above carry no colliders of their own.
        var barrier = new GameObject(alongX ? "Fence Barrier X" : "Fence Barrier Z");
        barrier.transform.SetParent(parent, false);
        barrier.transform.localPosition = centre + new Vector3(0f, FenceHeight * 0.5f, 0f);
        var box = barrier.AddComponent<BoxCollider>();
        box.size = alongX
            ? new Vector3(FenceHalf * 2f, FenceHeight, 0.3f)
            : new Vector3(0.3f, FenceHeight, FenceHalf * 2f);
    }

    private static void TreesAndLamps(Transform parent)
    {
        var root = new GameObject("Campus Props");
        root.transform.SetParent(parent);

        Vector3[] trees =
        {
            new Vector3(-32f, 0f, -30f), new Vector3(32f, 0f, -30f),
            new Vector3(-32f, 0f, 30f), new Vector3(32f, 0f, 30f),
            new Vector3(-30f, 0f, 2f), new Vector3(30f, 0f, 2f)
        };

        // Set to false to bring back the old voxel oak (Tree() below is untouched).
        bool useStylizedTrees = true;

        // Mix of species so the grove does not look cloned: rain trees and broadleaf
        // on opposite diagonals of the four corners, pines on the two side trees.
        EducationSayans.TreeStyle[] styles =
        {
            EducationSayans.TreeStyle.RainTree, EducationSayans.TreeStyle.Broadleaf,
            EducationSayans.TreeStyle.Broadleaf, EducationSayans.TreeStyle.RainTree,
            EducationSayans.TreeStyle.Pine, EducationSayans.TreeStyle.Pine
        };

        for (int i = 0; i < trees.Length; i++)
        {
            if (useStylizedTrees)
                EducationSayans.StylizedTree.Create(styles[i], trees[i], i, 1.15f, root.transform);
            else
                Tree(root.transform, i, trees[i]);
        }

        for (int i = -1; i <= 1; i += 2)
        {
            Vector3 post = new Vector3(i * 5f, 0f, -6f + i * 16f);
            Primitive(PrimitiveType.Cylinder, "Lamp Post", post + new Vector3(0f, 1.8f, 0f),
                new Vector3(0.12f, 1.8f, 0.12f), new Color(0.30f, 0.32f, 0.34f), root.transform, false);
            Primitive(PrimitiveType.Sphere, "Lamp Globe", post + new Vector3(0f, 3.7f, 0f),
                new Vector3(0.6f, 0.6f, 0.6f), new Color(1f, 0.92f, 0.68f), root.transform, false);
        }
    }

    // ------------------------------------------------------------------
    // Trees
    // ------------------------------------------------------------------

    // Voxel pitch is the grid the crown is laid out on. The cubes are drawn a
    // little smaller than the cell (VoxelFill), which is what produces the seams
    // between leaf blocks in the reference — a solid block would read as one
    // green mass, the gaps are what make it read as stacked leaves.
    private const float VoxelPitch = 0.62f;
    private const float VoxelFill = 0.86f;

    // Where the bottom of the crown sits. The trunk runs from the ground to just
    // inside the crown, so it disappears into the leaves like the real thing.
    private const float CanopyBase = 2.55f;

    // Half-extent of each crown layer, bottom first. Wide slab, step in, step in,
    // then a small cap the twin top lobes sit on. This staircase is the whole
    // silhouette.
    private static readonly int[] CanopyHalves = { 5, 5, 4, 4, 3, 2 };

    /// <summary>
    /// Minecraft oak: a single-log trunk under a stacked voxel crown. Every leaf
    /// cube is real geometry merged into one mesh per foliage tint, so the crown
    /// is ~430 blocks but only a handful of draw calls.
    ///
    /// Proportions follow the reference screenshot: trunk width ÷ crown width is
    /// about 1:11, and the crown is roughly twice as wide as it is tall.
    /// </summary>
    private static void Tree(Transform parent, int index, Vector3 basePosition)
    {
        var root = new GameObject("Tree " + index);
        root.transform.SetParent(parent);
        root.transform.position = basePosition;

        var bark = ProceduralTexture.BarkMaterial(index);

        // Trunk stops at the underside of the crown: it reads as the log running
        // up into the leaves without poking through the seams between blocks.
        float trunkHeight = CanopyBase;
        var trunk = Part(PrimitiveType.Cube, "Trunk", root.transform,
            new Vector3(0f, trunkHeight * 0.5f, 0f),
            new Vector3(VoxelPitch, trunkHeight, VoxelPitch), Wood);
        Skin(trunk, bark);

        // One occupancy grid for face culling and three lists for colour. Culling
        // against the full grid means faces buried between two tint groups still
        // get dropped, while each visible face keeps its own block's tint.
        int side = GridHalf * 2 + 1;
        int height = CanopyHalves.Length + 1;
        var filled = new bool[side, height, side];

        var byTint = new List<Vector3Int>[3];
        for (int i = 0; i < byTint.Length; i++)
            byTint[i] = new List<Vector3Int>();

        for (int layer = 0; layer < CanopyHalves.Length; layer++)
        {
            int half = CanopyHalves[layer];

            for (int x = -half; x <= half; x++)
            {
                for (int z = -half; z <= half; z++)
                {
                    if (!CanopySolid(layer, x, z, index))
                        continue;

                    var cell = new Vector3Int(x, layer, z);
                    filled[x + GridHalf, layer, z + GridHalf] = true;
                    byTint[Tint(cell, index)].Add(cell);
                }
            }
        }

        // Twin top lobes with a notch between them, the two humps on the crown.
        for (int lobe = 0; lobe < 2; lobe++)
        {
            int centreX = lobe == 0 ? -2 : 2;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    var cell = new Vector3Int(centreX + x, CanopyHalves.Length, z);
                    filled[centreX + x + GridHalf, CanopyHalves.Length, z + GridHalf] = true;
                    byTint[Tint(cell, index)].Add(cell);
                }
            }
        }

        var crownOrigin = new Vector3(0f, CanopyBase, 0f);

        for (int tint = 0; tint < byTint.Length; tint++)
        {
            if (byTint[tint].Count == 0)
                continue;

            VoxelObject(root.transform, "Crown " + tint, byTint[tint], filled,
                crownOrigin, ProceduralTexture.FoliageMaterial(tint));
        }
    }

    /// <summary>Half-width of the crown grid in cells, wide enough for the base layer.</summary>
    private const int GridHalf = 5;

    /// <summary>
    /// Which leaf block exists in this cell. The diagonal cut rounds the classic
    /// oak footprint, the rim drops break up the crown edge, and the few interior
    /// gaps stop the mass reading as a solid cube.
    /// </summary>
    private static bool CanopySolid(int layer, int x, int z, int seed)
    {
        int half = CanopyHalves[layer];
        int ax = Mathf.Abs(x);
        int az = Mathf.Abs(z);

        if (ax > half || az > half)
            return false;

        if (ax + az > half + 3)
            return false;

        float noise = Hash01(x * 31 + layer * 977, z * 17 + seed * 131, 41);
        bool rim = ax == half || az == half || ax + az >= half + 1;

        if (rim && noise < 0.24f)
            return false;
        if (!rim && noise < 0.05f)
            return false;

        return true;
    }

    private static int Tint(Vector3Int cell, int seed)
    {
        int value = cell.x * 7 + cell.z * 13 + cell.y * 5 + seed;
        return Mathf.Abs(value % 3);
    }

    private static readonly Vector3Int[] FaceDirections =
    {
        new Vector3Int(1, 0, 0), new Vector3Int(-1, 0, 0),
        new Vector3Int(0, 1, 0), new Vector3Int(0, -1, 0),
        new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1)
    };

    // Corner offsets per face, wound so cross(p1-p0, p2-p0) points along the face
    // normal. Getting this wrong makes every cube invisible from outside.
    private static readonly Vector3[][] FaceCorners =
    {
        new[] { new Vector3(1f, -1f, -1f), new Vector3(1f, 1f, -1f), new Vector3(1f, 1f, 1f), new Vector3(1f, -1f, 1f) },
        new[] { new Vector3(-1f, -1f, -1f), new Vector3(-1f, -1f, 1f), new Vector3(-1f, 1f, 1f), new Vector3(-1f, 1f, -1f) },
        new[] { new Vector3(-1f, 1f, -1f), new Vector3(-1f, 1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(1f, 1f, -1f) },
        new[] { new Vector3(-1f, -1f, -1f), new Vector3(1f, -1f, -1f), new Vector3(1f, -1f, 1f), new Vector3(-1f, -1f, 1f) },
        new[] { new Vector3(-1f, -1f, 1f), new Vector3(1f, -1f, 1f), new Vector3(1f, 1f, 1f), new Vector3(-1f, 1f, 1f) },
        new[] { new Vector3(-1f, -1f, -1f), new Vector3(-1f, 1f, -1f), new Vector3(1f, 1f, -1f), new Vector3(1f, -1f, -1f) }
    };

    /// <summary>
    /// Merges a cell list into one mesh, emitting only faces that touch empty
    /// space. UVs are rotated per block so neighbouring cubes show different
    /// parts of the leaf texture instead of a visible repeating grid.
    /// </summary>
    private static void VoxelObject(Transform parent, string name, List<Vector3Int> cells,
        bool[,,] filled, Vector3 origin, Material material)
    {
        var vertices = new List<Vector3>(cells.Count * 8);
        var normals = new List<Vector3>(cells.Count * 8);
        var uvs = new List<Vector2>(cells.Count * 8);
        var triangles = new List<int>(cells.Count * 12);

        float half = VoxelPitch * VoxelFill * 0.5f;

        for (int c = 0; c < cells.Count; c++)
        {
            var cell = cells[c];
            var centre = origin + new Vector3(cell.x, cell.y, cell.z) * VoxelPitch;

            for (int face = 0; face < FaceDirections.Length; face++)
            {
                if (Occupied(filled, cell + FaceDirections[face]))
                    continue;

                int start = vertices.Count;
                var corners = FaceCorners[face];

                for (int k = 0; k < 4; k++)
                {
                    vertices.Add(centre + corners[k] * half);
                    normals.Add(new Vector3(FaceDirections[face].x,
                        FaceDirections[face].y, FaceDirections[face].z));
                }

                float u0 = 0f;
                float v0 = 0f;
                switch ((cell.x * 3 + cell.y * 5 + cell.z * 7) & 3)
                {
                    case 1: u0 = 1f; break;
                    case 2: u0 = 1f; v0 = 1f; break;
                    case 3: v0 = 1f; break;
                }

                uvs.Add(new Vector2(u0, v0));
                uvs.Add(new Vector2(1f - u0, v0));
                uvs.Add(new Vector2(1f - u0, 1f - v0));
                uvs.Add(new Vector2(u0, 1f - v0));

                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        if (vertices.Count == 0)
            return;

        var mesh = new Mesh { name = name };
        mesh.indexFormat = vertices.Count > 65000
            ? UnityEngine.Rendering.IndexFormat.UInt32
            : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    /// <summary>Bounds-safe read of the crown occupancy grid.</summary>
    private static bool Occupied(bool[,,] filled, Vector3Int cell)
    {
        int x = cell.x + GridHalf;
        int z = cell.z + GridHalf;

        if (x < 0 || x >= filled.GetLength(0))
            return false;
        if (z < 0 || z >= filled.GetLength(2))
            return false;
        if (cell.y < 0 || cell.y >= filled.GetLength(1))
            return false;

        return filled[x, cell.y, z];
    }

    /// <summary>Deterministic 0..1 hash so every tree is identical every run.</summary>
    private static float Hash01(int x, int z, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + z * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / 2147483647f;
        }
    }

    private static void Skin(GameObject go, Material material)
    {
        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = material;
    }

    // ------------------------------------------------------------------
    // Philippine flag pole
    // ------------------------------------------------------------------

    private const float PoleHeight = 8f;
    private const float ClothHeight = 1.2f;
    private const float ClothWidth = 2.4f;
    private const float ClothThickness = 0.035f;
    private const float ClothTopY = 7.85f;

    /// <summary>
    /// Standard Philippine flag on a steel pole: blue band over red, white hoist
    /// triangle with the eight-rayed sun and three stars. Cloth is 2.4 x 1.2 m
    /// (the official 1:2 ratio) hoisted to just under the finial. Emblems are
    /// built twice, once per face, because the mesh is a single-sided triangle
    /// and the player can walk around the pole.
    /// </summary>
    private static void FlagPole(Transform parent, Vector3 origin)
    {
        var root = new GameObject("Philippine Flag Pole");
        root.transform.SetParent(parent);
        root.transform.position = origin;

        // Pedestal keeps its collider so the player cannot walk through the pole.
        Primitive(PrimitiveType.Cylinder, "Flag Pedestal", origin + new Vector3(0f, 0.14f, 0f),
            new Vector3(0.8f, 0.14f, 0.8f), new Color(0.66f, 0.67f, 0.69f), root.transform);
        Part(PrimitiveType.Cylinder, "Flag Pedestal Cap", root.transform,
            new Vector3(0f, 0.30f, 0f), new Vector3(0.6f, 0.05f, 0.6f),
            new Color(0.74f, 0.75f, 0.77f));

        // Unity's cylinder mesh is 2 units tall at scale 1, so scale.y is half.
        Part(PrimitiveType.Cylinder, "Flag Pole", root.transform,
            new Vector3(0f, PoleHeight * 0.5f, 0f),
            new Vector3(0.12f, PoleHeight * 0.5f, 0.12f), Steel);
        Part(PrimitiveType.Sphere, "Flag Finial", root.transform,
            new Vector3(0f, PoleHeight + 0.08f, 0f),
            new Vector3(0.22f, 0.22f, 0.22f), FlagGold);

        var cloth = new GameObject("Flag Cloth");
        cloth.transform.SetParent(root.transform, false);
        cloth.transform.localPosition = new Vector3(0f, ClothTopY - ClothHeight * 0.5f, 0f);

        float half = ClothHeight * 0.5f;
        float width = ClothWidth - 0.10f;
        float centreX = 0.10f + width * 0.5f;

        Part(PrimitiveType.Cube, "Blue Field", cloth.transform,
            new Vector3(centreX, half * 0.5f, 0f),
            new Vector3(width, half, ClothThickness), FlagBlue);
        Part(PrimitiveType.Cube, "Red Field", cloth.transform,
            new Vector3(centreX, -half * 0.5f, 0f),
            new Vector3(width, half, ClothThickness), FlagRed);

        Emblem(cloth.transform, 1f);
        Emblem(cloth.transform, -1f);
    }

    private static void Emblem(Transform cloth, float facing)
    {
        // Sits a hair proud of the cloth so it never z-fights the field behind it.
        float z = (ClothThickness * 0.5f + 0.012f) * facing;
        Triangle("White Hoist", cloth, facing, z, FlagWhite);

        // Eight-rayed sun centred in the triangle.
        Part(PrimitiveType.Cylinder, "Sun Disc", cloth, new Vector3(0.55f, 0f, z),
            new Vector3(0.34f, 0.012f, 0.34f), FlagGold, new Vector3(90f, 0f, 0f));

        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            float rad = angle * Mathf.Deg2Rad;
            Part(PrimitiveType.Cube, "Sun Ray " + i, cloth,
                new Vector3(0.55f + Mathf.Sin(rad) * 0.19f, Mathf.Cos(rad) * 0.19f, z),
                new Vector3(0.045f, 0.075f, 0.012f), FlagGold, new Vector3(0f, 0f, -angle));
        }

        // Three five-pointed stars, one per triangle corner. Two crossed squares
        // give an eight-point silhouette that reads as a star at flag scale
        // without dragging in a custom mesh.
        Star(cloth, new Vector3(0.17f, 0.36f, z));
        Star(cloth, new Vector3(0.17f, -0.36f, z));
        Star(cloth, new Vector3(0.94f, 0f, z));
    }

    private static void Star(Transform cloth, Vector3 centre)
    {
        Vector3 size = new Vector3(0.095f, 0.095f, 0.012f);
        Part(PrimitiveType.Cube, "Star", cloth, centre, size, FlagGold);
        // Same footprint rotated 45 degrees: the union of the two squares is an
        // eight-point star, which reads correctly at flag scale.
        Part(PrimitiveType.Cube, "Star Cross", cloth, centre,
            size, FlagGold, new Vector3(0f, 0f, 45f));
    }

    private static void Triangle(string name, Transform cloth, float facing, float z, Color color)
    {
        float half = ClothHeight * 0.5f;
        float apex = ClothWidth * 0.5f;

        var top = new Vector3(0f, half, z);
        var tip = new Vector3(apex, 0f, z);
        var bottom = new Vector3(0f, -half, z);

        var mesh = new Mesh { name = name };
        // Winding decides which face survives backface culling, so the vertex
        // order flips with the side we are drawing.
        mesh.vertices = facing > 0f
            ? new[] { top, bottom, tip }
            : new[] { top, tip, bottom };
        mesh.triangles = new[] { 0, 1, 2 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(cloth, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(color);
    }

    private static GameObject Part(PrimitiveType type, string name, Transform parent,
        Vector3 localPosition, Vector3 localScale, Color color, Vector3 euler = default(Vector3))
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = localScale;

        var collider = go.GetComponent<Collider>();
        if (collider != null)
            Object.Destroy(collider);

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = MakeMaterial(color);

        return go;
    }

    /// <summary>
    /// A hollow ring of box segments, built around a circle of <paramref name="radius"/>
    /// at local height <paramref name="centerY"/>. Unity has no ring primitive and a
    /// cylinder is a solid disc, so anything that has to be open in the middle —
    /// basin walls, rims, splash ripples — is assembled from short segments here.
    /// The segments overlap slightly so the joints do not show as gaps.
    /// </summary>
    private static GameObject Ring(string name, Transform parent, float centerY,
        float radius, float thickness, float height, int segments, Color color)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = new Vector3(0f, centerY, 0f);

        float arc = 2f * Mathf.PI * radius / segments * 1.18f;

        for (int i = 0; i < segments; i++)
        {
            float angle = i * 2f * Mathf.PI / segments;
            var local = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);

            // The box is laid tangentially, so its long axis follows the curve and
            // its thin axis points at the centre of the ring.
            Part(PrimitiveType.Cube, name + " " + i, root.transform, local,
                new Vector3(thickness, height, arc), color,
                new Vector3(0f, -angle * Mathf.Rad2Deg, 0f));
        }

        return root;
    }

    /// <summary>
    /// Invisible cylinder used purely as collision. The renderer is destroyed so it
    /// blocks the player without hiding whatever is inside it.
    /// </summary>
    private static void RingCollider(Transform parent, float diameter, float height, float centerY)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Fountain Barrier";
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, centerY, 0f);
        go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            Object.Destroy(renderer);
    }

    private static Material MakeMaterial(Color color)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        return new Material(shader) { color = color };
    }

    private static GameObject Primitive(PrimitiveType type, string name, Vector3 position,
        Vector3 scale, Color color, Transform parent, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.position = position;
        go.transform.localScale = scale;

        if (!collider)
        {
            var existing = go.GetComponent<Collider>();
            if (existing != null)
                Object.Destroy(existing);
        }

        var renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = MakeMaterial(color);

        return go;
    }

    private static void Sign(string text, Vector3 position, Transform parent,
        float characterSize, Color color, Vector3 euler)
    {
        var go = new GameObject("Sign " + text);
        go.transform.SetParent(parent);
        go.transform.position = position;
        go.transform.eulerAngles = euler;

        var mesh = go.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.fontSize = 64;
        mesh.characterSize = characterSize;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = color;
    }

    /// <summary>
    /// Spawns the violet side-quest portal at the given world position. Called
    /// once, after all four hidden notes have been collected.
    /// </summary>
    public static void SpawnPortal(Vector3 position)
    {
        var root = new GameObject("Side Quest Portal");
        root.transform.position = position;

        var violet = new Color(0.62f, 0.22f, 0.92f);
        var body = Primitive(PrimitiveType.Cylinder, "Portal Body",
            position + new Vector3(0f, 1.4f, 0f),
            new Vector3(2.4f, 2.6f, 2.4f), violet, root.transform, false);
        if (body != null)
        {
            var r = body.GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null)
            {
                r.sharedMaterial.EnableKeyword("_EMISSION");
                r.sharedMaterial.SetColor("_EmissionColor", violet * 2f);
            }
        }

        var ringGo = Primitive(PrimitiveType.Cylinder, "Ring",
            position + new Vector3(0f, 1.4f, 0f),
            new Vector3(3.0f, 0.12f, 3.0f), new Color(0.85f, 0.55f, 1f), root.transform, false);
        if (ringGo != null)
            ringGo.name = "Ring";

        var lightGo = new GameObject("Portal Light");
        lightGo.transform.SetParent(root.transform);
        lightGo.transform.position = position + new Vector3(0f, 1.4f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(0.62f, 0.22f, 0.92f);
        light.intensity = 5f;
        light.range = 14f;

        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 2.2f;
        trigger.center = new Vector3(0f, 1.4f, 0f);

        root.AddComponent<PortalEffect>();
    }

    // ------------------------------------------------------------------
    // Window glass + classroom interior
    // ------------------------------------------------------------------

    /// <summary>
    /// URP Lit (or Standard) surface configured as a transparent pane: low alpha,
    /// smooth and faintly metallic so it catches a little sky without going mirror.
    /// Unity 6 neighbours: the URP transparent path needs both the _Surface float and
    /// the _SURFACE_TYPE_TRANSPARENT keyword, otherwise the shader stays opaque and
    /// the pane renders as a solid blue slab.
    /// </summary>
    private static Material GlassMaterial()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        var mat = new Material(shader) { name = "Window Glass" };
        mat.color = new Color(0.74f, 0.85f, 0.96f, 0.16f);

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.92f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.12f);

        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f); // Standard: Transparent

        if (mat.HasProperty("_SrcBlend"))
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend"))
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);

        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return mat;
    }

    private static void ClassroomWindow(Transform parent, string name, Vector3 centre,
        float width, float height)
    {
        var frameColor = new Color(0.26f, 0.28f, 0.31f);
        const float depth = 0.18f, bar = 0.10f;

        // Outer frame, sitting in the opening.
        Primitive(PrimitiveType.Cube, name + " Frame Top",
            centre + new Vector3(0f, height * 0.5f - bar * 0.5f, 0f),
            new Vector3(width, bar, depth), frameColor, parent, false);
        Primitive(PrimitiveType.Cube, name + " Frame Bottom",
            centre + new Vector3(0f, -height * 0.5f + bar * 0.5f, 0f),
            new Vector3(width, bar, depth), frameColor, parent, false);
        Primitive(PrimitiveType.Cube, name + " Frame Left",
            centre + new Vector3(-width * 0.5f + bar * 0.5f, 0f, 0f),
            new Vector3(bar, height, depth), frameColor, parent, false);
        Primitive(PrimitiveType.Cube, name + " Frame Right",
            centre + new Vector3(width * 0.5f - bar * 0.5f, 0f, 0f),
            new Vector3(bar, height, depth), frameColor, parent, false);

        // Mullions: one vertical, one horizontal, splitting the pane into four lights.
        Primitive(PrimitiveType.Cube, name + " Mullion V", centre + new Vector3(0f, 0f, 0.03f),
            new Vector3(0.06f, height - bar * 2f, 0.10f), frameColor, parent, false);
        Primitive(PrimitiveType.Cube, name + " Mullion H", centre + new Vector3(0f, 0f, 0.03f),
            new Vector3(width - bar * 2f, 0.06f, 0.10f), frameColor, parent, false);

        // The pane itself. Keeps its collider so the player can look in but not walk
        // through the window.
        var glass = Primitive(PrimitiveType.Cube, name + " Glass", centre + new Vector3(0f, 0f, 0.04f),
            new Vector3(width - bar * 1.6f, height - bar * 1.6f, 0.03f),
            new Color(0.74f, 0.85f, 0.96f), parent);
        if (glass != null)
        {
            var r = glass.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = GlassMaterial();
        }
    }

    private static void BuildClassroom(Transform parent, Vector3 origin, string name, Color accent)
    {
        var room = new GameObject(name + " Classroom");
        room.transform.SetParent(parent);
        room.transform.position = origin;

        var interiorFloor = new Color(0.80f, 0.74f, 0.60f);
        var interiorWall = new Color(0.91f, 0.90f, 0.86f);

        // Shell of the room. Sits just inside the outer walls so no surfaces fight.
        Primitive(PrimitiveType.Cube, name + " Class Floor", origin + new Vector3(0f, 0.13f, 0f),
            new Vector3(11.5f, 0.04f, 8.4f), interiorFloor, room.transform, false);
        Primitive(PrimitiveType.Cube, name + " Class Wall Back", origin + new Vector3(0f, 2.2f, -4.28f),
            new Vector3(11.5f, 4.2f, 0.08f), interiorWall, room.transform, false);
        Primitive(PrimitiveType.Cube, name + " Class Wall Left", origin + new Vector3(-5.8f, 2.2f, 0f),
            new Vector3(0.08f, 4.2f, 8.4f), interiorWall, room.transform, false);
        Primitive(PrimitiveType.Cube, name + " Class Wall Right", origin + new Vector3(5.8f, 2.2f, 0f),
            new Vector3(0.08f, 4.2f, 8.4f), interiorWall, room.transform, false);
        Primitive(PrimitiveType.Cube, name + " Class Ceiling", origin + new Vector3(0f, 4.30f, 0f),
            new Vector3(11.5f, 0.08f, 8.4f), new Color(0.95f, 0.95f, 0.93f), room.transform, false);

        // Whiteboard on the back wall, framed in the building's accent colour.
        Primitive(PrimitiveType.Cube, name + " Whiteboard Frame", origin + new Vector3(0f, 2.55f, -4.235f),
            new Vector3(6.6f, 2.1f, 0.04f), accent, room.transform, false);
        Primitive(PrimitiveType.Cube, name + " Whiteboard", origin + new Vector3(0f, 2.55f, -4.205f),
            new Vector3(6.4f, 1.9f, 0.03f), new Color(0.97f, 0.97f, 0.96f), room.transform, false);

        // Teacher's desk at the front.
        Primitive(PrimitiveType.Cube, name + " Teacher Desk Top", origin + new Vector3(0f, 0.74f, -2.9f),
            new Vector3(2.8f, 0.12f, 1.0f), new Color(0.55f, 0.38f, 0.22f), room.transform, false);
        Primitive(PrimitiveType.Cube, name + " Teacher Desk Body", origin + new Vector3(0f, 0.37f, -2.9f),
            new Vector3(2.5f, 0.74f, 0.8f), new Color(0.45f, 0.30f, 0.17f), room.transform, false);

        // Two rows of three desks and chairs, facing the board.
        for (int row = 0; row < 2; row++)
        {
            float z = 2.4f - row * 1.6f;
            for (int col = 0; col < 3; col++)
            {
                float x = (col - 1) * 3.3f;
                ClassroomDesk(room.transform, name, origin + new Vector3(x, 0f, z));
            }
        }

        // Emissive ceiling panels plus matching point lights, so the room reads from
        // outside the glass. Shadows off: these are fill, and two shadow-casting
        // lights per building times four buildings is not worth the frame budget.
        for (int i = -1; i <= 1; i += 2)
        {
            var panel = Primitive(PrimitiveType.Cube, name + " Light Panel",
                origin + new Vector3(0f, 4.24f, i * 1.7f),
                new Vector3(5.4f, 0.05f, 0.5f), new Color(1f, 0.99f, 0.94f), room.transform, false);
            if (panel != null)
            {
                var pr = panel.GetComponent<Renderer>();
                if (pr != null && pr.sharedMaterial != null)
                {
                    pr.sharedMaterial.EnableKeyword("_EMISSION");
                    pr.sharedMaterial.SetColor("_EmissionColor", new Color(1f, 0.97f, 0.88f) * 1.7f);
                }
            }

            var lightGo = new GameObject(name + " Room Light");
            lightGo.transform.SetParent(room.transform);
            lightGo.transform.position = origin + new Vector3(0f, 3.8f, i * 1.7f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.97f, 0.90f);
            light.intensity = 1.5f;
            light.range = 12f;
            light.shadows = LightShadows.None;
        }
    }

    private static void ClassroomDesk(Transform parent, string name, Vector3 at)
    {
        var wood = new Color(0.56f, 0.39f, 0.23f);
        var woodDark = new Color(0.44f, 0.30f, 0.17f);
        var metal = new Color(0.30f, 0.32f, 0.36f);

        Primitive(PrimitiveType.Cube, name + " Desk Top", at + new Vector3(0f, 0.72f, 0f),
            new Vector3(1.30f, 0.08f, 0.62f), wood, parent, false);
        Primitive(PrimitiveType.Cube, name + " Desk Body", at + new Vector3(0f, 0.34f, -0.05f),
            new Vector3(1.18f, 0.68f, 0.48f), woodDark, parent, false);

        Primitive(PrimitiveType.Cube, name + " Chair Seat", at + new Vector3(0f, 0.45f, 0.62f),
            new Vector3(0.55f, 0.07f, 0.55f), metal, parent, false);
        Primitive(PrimitiveType.Cube, name + " Chair Back", at + new Vector3(0f, 0.78f, 0.86f),
            new Vector3(0.55f, 0.55f, 0.07f), metal, parent, false);
        for (int i = -1; i <= 1; i += 2)
        {
            Primitive(PrimitiveType.Cube, name + " Chair Leg", at + new Vector3(i * 0.20f, 0.23f, 0.62f),
                new Vector3(0.06f, 0.46f, 0.06f), metal, parent, false);
        }
    }
}
