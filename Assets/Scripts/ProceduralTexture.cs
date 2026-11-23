using UnityEngine;

/// <summary>
/// Procedural surface textures for the organic props. Everything is generated
/// from a seeded value-noise function at load, so the trees get bark grain and
/// mottled leaf clumps without shipping a single image file.
///
/// Textures and materials are built once and cached: six trees draw from the same
/// two bark materials and three foliage variants, so the whole grove costs a few
/// hundred kilobytes instead of thirty duplicate materials.
/// </summary>
public static class ProceduralTexture
{
    private const int BarkSize = 128;
    private const int LeafSize = 128;

    private static Texture2D bark;
    private static Texture2D[] foliage;
    private static Material[] barkMaterials;
    private static Material[] foliageMaterials;

    // ------------------------------------------------------------------
    // Public entry points
    // ------------------------------------------------------------------

    /// <summary>Two bark variants so adjacent trunks do not look cloned.</summary>
    public static Material BarkMaterial(int variant)
    {
        if (barkMaterials == null)
            barkMaterials = new Material[2];

        int index = Mathf.Abs(variant) % barkMaterials.Length;
        if (barkMaterials[index] == null)
        {
            if (bark == null)
                bark = BuildBark();

            var material = Textured(bark, new Color(0.92f, 0.88f, 0.83f), new Vector2(2f, 3f));
            SetRoughness(material, 0.10f);
            barkMaterials[index] = material;
        }

        return barkMaterials[index];
    }

    /// <summary>Three foliage tints: deep shade, mid green, and sunlit crown.</summary>
    public static Material FoliageMaterial(int variant)
    {
        if (foliageMaterials == null)
            foliageMaterials = new Material[3];

        int index = Mathf.Abs(variant) % foliageMaterials.Length;
        if (foliageMaterials[index] == null)
        {
            if (foliage == null)
                foliage = new[] { BuildFoliage(0), BuildFoliage(1), BuildFoliage(2) };

            var tint = index == 0
                ? new Color(0.72f, 0.78f, 0.68f)
                : index == 1
                    ? new Color(0.90f, 0.94f, 0.86f)
                    : new Color(1f, 1f, 0.92f);

            var material = Textured(foliage[index], tint, Vector2.one);
            SetRoughness(material, 0.06f);
            foliageMaterials[index] = material;
        }

        return foliageMaterials[index];
    }

    /// <summary>
    /// A per-mesh copy with its own UV scale, so a small crown blob does not
    /// stretch the leaf pattern into wallpaper.
    /// </summary>
    public static Material FoliageMaterialScaled(int variant, Vector2 tiling)
    {
        var material = new Material(FoliageMaterial(variant));
        material.mainTextureScale = tiling;
        return material;
    }

    // ------------------------------------------------------------------
    // Material plumbing
    // ------------------------------------------------------------------

    private static Material Textured(Texture2D texture, Color tint, Vector2 tiling)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var material = new Material(shader);
        // Material.mainTexture / mainTextureScale resolve through the shader's
        // [MainTexture] property, so this works for both URP Lit and Standard.
        material.mainTexture = texture;
        material.mainTextureScale = tiling;
        material.color = tint;
        SetRoughness(material, 0.1f);
        return material;
    }

    private static void SetRoughness(Material material, float smoothness)
    {
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", smoothness);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0f);
    }

    // ------------------------------------------------------------------
    // Bark
    // ------------------------------------------------------------------

    /// <summary>
    /// Vertical fibrous grain: noise stretched hard along the trunk axis gives
    /// ridges, a second lower-frequency field gives the broad colour banding, and
    /// a fine grain pass breaks up the edges. Lichen is a faint grey wash that
    /// only appears where the two noise fields happen to agree.
    /// </summary>
    private static Texture2D BuildBark()
    {
        var texture = NewTexture(BarkSize, BarkSize);

        var dark = new Color(0.16f, 0.10f, 0.06f);
        var mid = new Color(0.34f, 0.21f, 0.12f);
        var light = new Color(0.52f, 0.35f, 0.21f);
        var lichen = new Color(0.42f, 0.44f, 0.37f);

        var pixels = new Color[BarkSize * BarkSize];

        for (int y = 0; y < BarkSize; y++)
        {
            float v = y / (float)BarkSize;

            for (int x = 0; x < BarkSize; x++)
            {
                float u = x / (float)BarkSize;

                // Stretched 24:3 along the grain, then a ridge field that folds
                // the value around 0.5 so it forms grooves rather than blotches.
                float fibre = Fbm(u * 24f, v * 3f, 3, 11);
                float ridge = 1f - Mathf.Abs(Fbm(u * 9f, v * 2f, 2, 23) - 0.5f) * 2f;
                float grain = ValueNoise(u * 96f, v * 64f, 37);

                float shade = fibre * 0.5f + ridge * 0.38f + grain * 0.12f;
                Color colour = shade < 0.5f
                    ? Color.Lerp(dark, mid, shade * 2f)
                    : Color.Lerp(mid, light, (shade - 0.5f) * 2f);

                // Faint lichen in the flat parts of the grain.
                float patch = Fbm(u * 5f, v * 5f, 3, 71);
                if (patch > 0.62f && ridge > 0.55f)
                    colour = Color.Lerp(colour, lichen, (patch - 0.62f) * 1.1f);

                // Crevices read as a dark line, which is what gives bark depth at
                // gameplay distance when the light is flat.
                if (ridge < 0.18f)
                    colour *= 0.6f;

                pixels[y * BarkSize + x] = colour;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    // ------------------------------------------------------------------
    // Foliage
    // ------------------------------------------------------------------

    /// <summary>
    /// Mottled leaf clumps. Three noise scales: broad clumps for the light and
    /// shade masses, mid clumps for leaf groups, and a hard per-pixel speckle that
    /// breaks each leaf edge. The highlight sits on top of the speckle so the
    /// crown reads as many small surfaces instead of a painted ball.
    /// </summary>
    private static Texture2D BuildFoliage(int variant)
    {
        var texture = NewTexture(LeafSize, LeafSize);

        var deep = new Color(0.07f, 0.19f, 0.06f);
        var mid = new Color(0.17f, 0.34f, 0.11f);
        var bright = new Color(0.31f, 0.52f, 0.18f);
        var tip = new Color(0.47f, 0.68f, 0.26f);

        var pixels = new Color[LeafSize * LeafSize];
        int seed = 101 + variant * 37;

        for (int y = 0; y < LeafSize; y++)
        {
            float v = y / (float)LeafSize;

            for (int x = 0; x < LeafSize; x++)
            {
                float u = x / (float)LeafSize;

                float clump = Fbm(u * 5f, v * 5f, 4, seed);
                float group = Fbm(u * 14f, v * 14f, 3, seed + 5);
                float speck = Hash(x * 3, y * 3, seed + 17);

                float shade = clump * 0.46f + group * 0.30f + speck * 0.24f;

                Color colour = shade < 0.42f
                    ? Color.Lerp(deep, mid, shade / 0.42f)
                    : shade < 0.72f
                        ? Color.Lerp(mid, bright, (shade - 0.42f) / 0.30f)
                        : Color.Lerp(bright, tip, (shade - 0.72f) / 0.28f);

                // Leaf edges catch light on one side and fall into shadow on the
                // other; the asymmetry is what stops the crown looking like felt.
                if (speck > 0.90f && group > 0.48f)
                    colour = Color.Lerp(colour, tip, 0.55f);
                else if (speck < 0.06f && clump < 0.55f)
                    colour *= 0.72f;

                pixels[y * LeafSize + x] = colour;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    // ------------------------------------------------------------------
    // Noise
    // ------------------------------------------------------------------

    private static Texture2D NewTexture(int width, int height)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Trilinear;
        texture.anisoLevel = 4;
        texture.name = "Procedural Surface";
        return texture;
    }

    /// <summary>Sum of value-noise octaves, normalised to 0..1.</summary>
    private static float Fbm(float x, float y, int octaves, int seed)
    {
        float sum = 0f;
        float amplitude = 1f;
        float total = 0f;

        for (int i = 0; i < octaves; i++)
        {
            sum += ValueNoise(x, y, seed + i * 13) * amplitude;
            total += amplitude;
            x *= 2.03f;
            y *= 1.97f;
            amplitude *= 0.5f;
        }

        return sum / total;
    }

    private static float ValueNoise(float x, float y, int seed)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        float fx = x - x0;
        float fy = y - y0;

        // Smoothstep the cell weights so cell borders do not show as a grid.
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        float a = Hash(x0, y0, seed);
        float b = Hash(x0 + 1, y0, seed);
        float c = Hash(x0, y0 + 1, seed);
        float d = Hash(x0 + 1, y0 + 1, seed);

        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Integer hash to a stable 0..1 float. Deterministic across runs.</summary>
    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / 2147483647f;
        }
    }
}
