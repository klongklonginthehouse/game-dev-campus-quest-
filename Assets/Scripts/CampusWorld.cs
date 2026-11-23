using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the campus from primitives at true walking scale. Every building is
/// a landmark on the critical path; the gate is the single goal at the far end.
/// </summary>
public sealed class CampusWorld
{
    public static readonly Vector3 SpawnPoint = new Vector3(0f, 0.05f, -2f);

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
        FlagPole(world.transform, new Vector3(-7f, 0f, 9f));

        return new CampusWorld(new Vector3(0f, 0f, -25f));
    }

    private static void Building(Transform parent, string name, Vector3 origin, Color accent)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent);
        root.transform.position = origin;

        Primitive(PrimitiveType.Cube, name + " Body", origin + new Vector3(0f, 2.2f, 0f),
            new Vector3(12f, 4.4f, 9f), Wall, root.transform);
        Primitive(PrimitiveType.Cube, name + " Roof", origin + new Vector3(0f, 4.65f, 0f),
            new Vector3(12.8f, 0.5f, 9.8f), Roof, root.transform, false);
        Primitive(PrimitiveType.Cube, name + " Door", origin + new Vector3(0f, 1.25f, 4.56f),
            new Vector3(2.2f, 2.5f, 0.12f), Wood, root.transform, false);

        for (int i = -1; i <= 1; i += 2)
        {
            GalleryPanel(root.transform, name + " Gallery",
                origin + new Vector3(i * 3.7f, 2.35f, 4.56f));
        }

        // TextMesh's readable face is its local -Z. The door is on +Z, so flip
        // the sign 180 degrees to put that face toward the player at the door.
        Sign(name.ToUpperInvariant() + " quest", origin + new Vector3(0f, 3.6f, 4.7f),
            root.transform, 0.075f, accent, new Vector3(0f, 180f, 0f));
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
    }

    // ------------------------------------------------------------------
    // Crops. Each plant takes the ground point it is planted in and builds
    // upward from it, so a row change never leaves anything hovering.
    // ------------------------------------------------------------------

    /// <summary>Loose-leaf head: a wide outer ring of leaves with a pale heart.</summary>
    private static void Lettuce(Transform parent, Vector3 basePosition, int variant)
    {
        float size = 0.90f + (variant % 3) * 0.05f;

        Skin(Part(PrimitiveType.Sphere, "Lettuce", parent,
            basePosition + new Vector3(0f, 0.17f * size, 0f),
            new Vector3(0.62f, 0.40f, 0.62f) * size, Color.white), gardenLeaf);

        Skin(Part(PrimitiveType.Sphere, "Lettuce Heart", parent,
            basePosition + new Vector3(0f, 0.30f * size, 0f),
            new Vector3(0.34f, 0.26f, 0.34f) * size, Color.white), gardenLeafPale);
    }

    /// <summary>Staked vine: stem, crown, and three fruits hanging on the outside.</summary>
    private static void Tomato(Transform parent, Vector3 basePosition, int variant)
    {
        Skin(Part(PrimitiveType.Cylinder, "Tomato Stem", parent,
            basePosition + new Vector3(0f, 0.32f, 0f),
            new Vector3(0.06f, 0.32f, 0.06f), Color.white), gardenStem);

        Skin(Part(PrimitiveType.Sphere, "Tomato Crown", parent,
            basePosition + new Vector3(0f, 0.68f, 0f),
            new Vector3(0.78f, 0.70f, 0.78f), Color.white), gardenLeaf);

        for (int i = 0; i < 3; i++)
        {
            float rad = (i * 120f + (variant % 3) * 25f) * Mathf.Deg2Rad;

            // Hung at the crown's outer edge and just under it, otherwise the
            // fruit sits inside the foliage sphere and is never seen.
            Skin(Part(PrimitiveType.Sphere, "Tomato Fruit", parent,
                basePosition + new Vector3(Mathf.Sin(rad) * 0.30f, 0.40f - i * 0.06f,
                    Mathf.Cos(rad) * 0.30f),
                new Vector3(0.15f, 0.15f, 0.15f), Color.white), gardenFruit);
        }
    }

    /// <summary>Tight head wrapped in four broad outer leaves laid flat on the soil.</summary>
    private static void Cabbage(Transform parent, Vector3 basePosition, int variant)
    {
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f + (variant % 2) * 22f;
            float rad = angle * Mathf.Deg2Rad;

            Skin(Part(PrimitiveType.Sphere, "Cabbage Leaf", parent,
                basePosition + new Vector3(Mathf.Sin(rad) * 0.28f, 0.12f, Mathf.Cos(rad) * 0.28f),
                new Vector3(0.34f, 0.14f, 0.30f), Color.white,
                new Vector3(0f, -angle, -14f)), gardenLeaf);
        }

        Skin(Part(PrimitiveType.Sphere, "Cabbage Heart", parent,
            basePosition + new Vector3(0f, 0.22f, 0f),
            new Vector3(0.50f, 0.44f, 0.50f), Color.white), gardenLeafPale);
    }

    /// <summary>Bushy plant with two pods hanging under the leaves.</summary>
    private static void Chili(Transform parent, Vector3 basePosition, int variant)
    {
        Skin(Part(PrimitiveType.Cylinder, "Chili Stem", parent,
            basePosition + new Vector3(0f, 0.28f, 0f),
            new Vector3(0.05f, 0.28f, 0.05f), Color.white), gardenStem);

        Skin(Part(PrimitiveType.Sphere, "Chili Bush", parent,
            basePosition + new Vector3(0f, 0.58f, 0f),
            new Vector3(0.58f, 0.52f, 0.58f), Color.white), gardenLeaf);

        for (int side = -1; side <= 1; side += 2)
        {
            Skin(Part(PrimitiveType.Sphere, "Chili Pod", parent,
                basePosition + new Vector3(side * 0.19f, 0.42f, (variant % 2) * 0.10f - 0.05f),
                new Vector3(0.08f, 0.20f, 0.08f), Color.white,
                new Vector3(0f, 0f, side * 10f)), gardenFruit);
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
        Primitive(PrimitiveType.Cylinder, "Basin", new Vector3(0f, 0.3f, 6f),
            new Vector3(4f, 0.3f, 4f), new Color(0.70f, 0.70f, 0.72f), root.transform);
        Primitive(PrimitiveType.Cylinder, "Water", new Vector3(0f, 0.61f, 6f),
            new Vector3(3.3f, 0.02f, 3.3f), new Color(0.30f, 0.66f, 0.86f), root.transform, false);
        Primitive(PrimitiveType.Cylinder, "Pillar", new Vector3(0f, 1.1f, 6f),
            new Vector3(0.5f, 0.8f, 0.5f), new Color(0.74f, 0.74f, 0.76f), root.transform, false);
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

        for (int i = 0; i < trees.Length; i++)
            Tree(root.transform, i, trees[i]);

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
}
