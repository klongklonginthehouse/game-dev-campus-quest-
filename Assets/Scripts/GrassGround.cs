using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A lawn that looks like grass instead of a flat, glossy green plane.
///
/// Two things were making the ground look wrong. It had no texture at all, just one
/// flat colour, and its material was a default glossy one, so it mirrored the sun, the
/// sky and bright signs like wet plastic. This class fixes both:
///
///   LawnMaterial()  a matte material with a generated, tileable grass texture, a
///                   matching normal map for small-scale bumps, and a faint large-scale
///                   brightness variation so the tiling does not show.
///   ScatterTufts()  a few thousand small clumps of real 3D blades scattered over the
///                   lawn, so the ground has depth and a ragged, natural look.
///
/// Everything is generated in code. There are no assets to import.
/// </summary>
public static class GrassGround
{
    private const int LawnSize = 512;           // pixels per side of the lawn texture
    private const float LawnTileMetres = 6f;    // how much ground one copy of the texture covers
    private const float GroundMetres = 90f;     // the ground plane is 10 x 9 = 90 m across
    private const int TuftCount = 2000;
    private const int BladesPerTuft = 5;

    // The blade palette below is authored dark on purpose: a dark root against a bright
    // tip is what makes seventy thousand blades read as texture instead of noise. The
    // whole sheet is lifted once, here, so the lawn sits in daylight without flattening
    // that contrast. Raise this if the ground still looks like shadow.
    private const float LawnBrightness = 1.34f;

    private static Material lawnMaterial;
    private static Material[] tuftMaterials;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        lawnMaterial = null;
        tuftMaterials = null;
    }

    // ------------------------------------------------------------------
    // Lawn material
    // ------------------------------------------------------------------

    /// <summary>The textured, matte ground material. Returns null if no usable shader is found.</summary>
    public static Material LawnMaterial()
    {
        if (lawnMaterial != null)
            return lawnMaterial;

        var shader = FindShader();
        if (shader == null)
            return null;

        BuildLawnTextures(out Texture2D albedo, out Texture2D normal, out Texture2D detail);

        var material = new Material(shader) { name = "Lawn" };
        material.color = Color.white;
        material.mainTexture = albedo;

        float tiles = GroundMetres / LawnTileMetres;
        material.mainTextureScale = new Vector2(tiles, tiles);

        if (material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            // A full-strength bump map on a 6 m tile turns every blade into a facet that
            // shades dark whenever the sun grazes it. Keep the relief subtle; the
            // painted blade contrast is what should read, not the normal map.
            material.SetFloat("_BumpScale", 0.28f);
            material.EnableKeyword("_NORMALMAP");
        }

        // A slow, low-contrast brightness wobble laid over the texture. Its tiling is
        // deliberately unrelated to the main texture's, so the 6 m repeat is hard to spot.
        if (material.HasProperty("_DetailAlbedoMap"))
        {
            material.SetTexture("_DetailAlbedoMap", detail);
            material.SetTextureScale("_DetailAlbedoMap", new Vector2(0.27f, 0.27f));
            material.SetFloat("_DetailAlbedoMapScale", 1f);
            material.EnableKeyword("_DETAIL_MULX2");
        }

        MakeMatte(material);
        lawnMaterial = material;
        return material;
    }

    /// <summary>
    /// Removes every kind of shine from a material: no gloss, no sun highlight and no
    /// sky or sign reflections. Grass is a rough, diffuse surface.
    /// </summary>
    private static void MakeMatte(Material material)
    {
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);

        if (material.HasProperty("_SpecularHighlights"))
        {
            material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        }

        if (material.HasProperty("_EnvironmentReflections"))
        {
            material.SetFloat("_EnvironmentReflections", 0f);
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }
    }

    private static Shader FindShader()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        return shader != null ? shader : Shader.Find("Standard");
    }

    // ------------------------------------------------------------------
    // Lawn textures
    // ------------------------------------------------------------------

    /// <summary>
    /// Paints tens of thousands of short curved blades onto a soil-green background, as
    /// seen from above, wrapping at the edges so the result tiles seamlessly. Each blade
    /// is dark at its root and bright at its tip, which gives the dense, layered look of
    /// a real lawn. The blade heights are kept and turned into a normal map.
    /// </summary>
    private static void BuildLawnTextures(out Texture2D albedo, out Texture2D normal, out Texture2D detail)
    {
        const int n = LawnSize;
        var colours = new Color[n * n];
        var height = new float[n * n];

        // Background: dark earthy green, lusher in some patches than others.
        var soilDark = new Color(0.14f, 0.28f, 0.10f);
        var soilLight = new Color(0.26f, 0.46f, 0.16f);
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
                colours[y * n + x] = Color.Lerp(soilDark, soilLight, Patch(x / (float)n, y / (float)n));
        }

        var baseGreen = new Color(0.15f, 0.32f, 0.09f);
        var freshTip = new Color(0.54f, 0.80f, 0.28f);
        var coolTip = new Color(0.34f, 0.68f, 0.28f);
        var dryTip = new Color(0.76f, 0.78f, 0.34f);

        var rng = new System.Random(20260);
        for (int i = 0; i < 70000; i++)
        {
            float x = (float)rng.NextDouble() * n;
            float y = (float)rng.NextDouble() * n;
            float patch = Patch(x / n, y / n);

            float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
            float curve = ((float)rng.NextDouble() - 0.5f) * 0.2f;
            int length = 5 + rng.Next(0, 7);

            // Mostly fresh green, some cooler blue-green, a few dry yellow ones; the
            // less lush patches lean yellow.
            float pick = (float)rng.NextDouble();
            Color tip = pick < 0.10f ? dryTip : pick < 0.32f ? coolTip : freshTip;
            tip = Color.Lerp(tip, dryTip, (1f - patch) * 0.30f);
            float bright = 0.80f + 0.35f * (float)rng.NextDouble();

            for (int s = 0; s < length; s++)
            {
                float t = s / (float)length;
                angle += curve;
                x += Mathf.Sin(angle);
                y += Mathf.Cos(angle);

                int px = Wrap(Mathf.FloorToInt(x), n);
                int py = Wrap(Mathf.FloorToInt(y), n);
                var colour = Scale(Color.Lerp(baseGreen, tip, t * 0.6f + t * t * 0.4f), bright);
                float h = 0.2f + 0.8f * t;

                Paint(colours, height, n, px, py, colour, h);
                if (t < 0.7f)
                    Paint(colours, height, n, Wrap(px + 1, n), py, Scale(colour, 0.92f), h * 0.8f);
            }
        }

        // Normal map from the blade heights, wrapping at the edges like the albedo.
        var normals = new Color[n * n];
        const float strength = 1.6f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float left = height[y * n + Wrap(x - 1, n)];
                float right = height[y * n + Wrap(x + 1, n)];
                float down = height[Wrap(y - 1, n) * n + x];
                float up = height[Wrap(y + 1, n) * n + x];

                var nv = new Vector3((left - right) * strength, (down - up) * strength, 1f).normalized;
                normals[y * n + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1f);
            }
        }

        // Large-scale brightness wobble, centred on mid grey so it only modulates.
        const int d = 128;
        const float tau = Mathf.PI * 2f;
        var wobble = new Color[d * d];
        for (int y = 0; y < d; y++)
        {
            float v = y / (float)d;
            for (int x = 0; x < d; x++)
            {
                float u = x / (float)d;
                float value = 0.5f
                    + 0.05f * Mathf.Sin(tau * (u * 3f + 0.4f * Mathf.Sin(tau * v * 2f)))
                    + 0.04f * Mathf.Sin(tau * (v * 4f + 0.3f * Mathf.Sin(tau * u * 3f + 2f)));
                wobble[y * d + x] = new Color(value, value, value, 1f);
            }
        }

        // One global lift so the lawn reads as daylight grass instead of shade.
        for (int i = 0; i < colours.Length; i++)
            colours[i] = Scale(colours[i], LawnBrightness);

        albedo = MakeTexture(colours, n, true, 8, "Lawn Albedo");
        normal = MakeTexture(normals, n, false, 8, "Lawn Normal");
        detail = MakeTexture(wobble, d, true, 1, "Lawn Detail");
    }

    /// <summary>
    /// A smooth 0..1 field that repeats exactly across the texture. Built from sine waves
    /// with whole-number frequencies, so it tiles with no seam.
    /// </summary>
    private static float Patch(float u, float v)
    {
        const float tau = Mathf.PI * 2f;
        float a = Mathf.Sin(tau * (2f * u + 0.35f * Mathf.Sin(tau * v)));
        float b = Mathf.Sin(tau * (3f * v + 0.30f * Mathf.Sin(tau * 2f * u + 1f)));
        float c = Mathf.Sin(tau * (5f * u + 4f * v + 0.2f));
        return Mathf.Clamp01(0.5f + 0.22f * a + 0.18f * b + 0.08f * c);
    }

    private static void Paint(Color[] colours, float[] height, int n, int x, int y, Color colour, float h)
    {
        int index = y * n + x;
        colours[index] = colour;
        if (h > height[index])
            height[index] = h;
    }

    private static Color Scale(Color colour, float factor)
    {
        return new Color(Mathf.Min(colour.r * factor, 1f), Mathf.Min(colour.g * factor, 1f),
            Mathf.Min(colour.b * factor, 1f), 1f);
    }

    private static int Wrap(int value, int n)
    {
        value %= n;
        return value < 0 ? value + n : value;
    }

    private static Texture2D MakeTexture(Color[] pixels, int size, bool srgb, int aniso, string name)
    {
        // Normal maps must be stored linearly, colour maps as sRGB.
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, !srgb)
        {
            name = name,
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Trilinear,
            anisoLevel = aniso
        };
        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    // ------------------------------------------------------------------
    // Grass tufts
    // ------------------------------------------------------------------

    /// <summary>
    /// Scatters about two thousand clumps of 3D grass blades over the lawn, skipping the
    /// walkways, buildings, fountain, garden, gate and stations. Three colour variants
    /// share three meshes, so it costs three draw calls in total.
    /// </summary>
    public static void ScatterTufts(Transform parent)
    {
        var shader = FindShader();
        if (shader == null)
            return;

        EnsureTuftMaterials(shader);

        var builders = new[] { new TuftMesh(), new TuftMesh(), new TuftMesh() };
        var rng = new System.Random(77);

        int placed = 0;
        int attempts = 0;
        while (placed < TuftCount && attempts < TuftCount * 20)
        {
            attempts++;
            float x = Mathf.Lerp(-38f, 38f, (float)rng.NextDouble());
            float z = Mathf.Lerp(-38f, 38f, (float)rng.NextDouble());
            if (IsOccupied(x, z))
                continue;

            AddTuft(builders[placed % builders.Length], rng, x, z);
            placed++;
        }

        for (int i = 0; i < builders.Length; i++)
        {
            var go = new GameObject("Grass Tufts " + i);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = builders[i].ToMesh("Grass Tufts " + i);

            var meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = tuftMaterials[i];
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = true;
        }
    }

    /// <summary>
    /// True where a tuft would land on something that is not lawn. These rectangles and
    /// circles mirror the campus layout (main walk, cross walk, front walk, the four
    /// buildings, fountain, garden, gate, flag pole and station pedestals) plus a margin.
    /// If you move any of those, adjust the matching line here.
    /// </summary>
    private static bool IsOccupied(float x, float z)
    {
        // Walkways.
        if (Mathf.Abs(x) < 3.8f && Mathf.Abs(z) < 26.8f) return true;
        if (Mathf.Abs(x) < 26.8f && z > 0.4f && z < 7.6f) return true;
        if (Mathf.Abs(x) < 23.8f && z > -21f && z < -15f) return true;

        // Buildings, with their steps and roof overhang.
        if (Mathf.Abs(Mathf.Abs(x) - 20f) < 7f && Mathf.Abs(z + 13f) < 5.6f) return true;
        if (Mathf.Abs(Mathf.Abs(x) - 20f) < 7f && Mathf.Abs(z - 15f) < 5.6f) return true;

        // Gate, fountain, garden bed, flag pole.
        if (Mathf.Abs(x) < 9f && Mathf.Abs(z + 25f) < 4f) return true;
        if (Within(x, z, 0f, 6f, 6.5f)) return true;
        if (Within(x, z, 0f, 25f, 4.6f)) return true;
        if (Within(x, z, -7f, 9f, 1.2f)) return true;

        // Station pedestals.
        if (Within(x, z, -20f, -7.4f, 1.6f)) return true;
        if (Within(x, z, 20f, -7.4f, 1.6f)) return true;
        if (Within(x, z, -20f, 20.6f, 1.6f)) return true;
        if (Within(x, z, 20f, 20.6f, 1.6f)) return true;

        return false;
    }

    private static bool Within(float x, float z, float cx, float cz, float radius)
    {
        float dx = x - cx;
        float dz = z - cz;
        return dx * dx + dz * dz < radius * radius;
    }

    private static void AddTuft(TuftMesh mesh, System.Random rng, float x, float z)
    {
        for (int i = 0; i < BladesPerTuft; i++)
        {
            float around = (float)rng.NextDouble() * Mathf.PI * 2f;
            float radius = (float)rng.NextDouble() * 0.10f;
            var root = new Vector3(x + Mathf.Cos(around) * radius, -0.005f, z + Mathf.Sin(around) * radius);

            // Mostly short lawn blades, with the odd tall one.
            float height = rng.NextDouble() < 0.12 ? 0.32f + (float)rng.NextDouble() * 0.14f
                                                   : 0.12f + (float)rng.NextDouble() * 0.18f;
            float width = 0.035f + (float)rng.NextDouble() * 0.025f;
            float lean = 0.04f + (float)rng.NextDouble() * 0.08f;
            float yaw = around + ((float)rng.NextDouble() - 0.5f) * 1.6f;

            mesh.AddBlade(root, yaw, height, width, lean);
        }
    }

    private static void EnsureTuftMaterials(Shader shader)
    {
        if (tuftMaterials != null && tuftMaterials[0] != null)
            return;

        var tips = new[]
        {
            new Color(0.60f, 0.85f, 0.30f),
            new Color(0.48f, 0.76f, 0.24f),
            new Color(0.70f, 0.86f, 0.34f)
        };

        tuftMaterials = new Material[tips.Length];
        for (int i = 0; i < tips.Length; i++)
        {
            var material = new Material(shader) { name = "Grass Tuft " + i };
            material.color = Color.white;
            material.mainTexture = BladeGradient(tips[i]);
            MakeMatte(material);
            tuftMaterials[i] = material;
        }
    }

    /// <summary>A tiny vertical gradient: dark at the root of the blade, bright at the tip.</summary>
    private static Texture2D BladeGradient(Color tip)
    {
        const int w = 8;
        const int h = 32;
        var root = new Color(0.13f, 0.28f, 0.08f);
        var pixels = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            var colour = Color.Lerp(root, tip, Mathf.Pow(y / (float)(h - 1), 0.8f));
            colour.a = 1f;
            for (int x = 0; x < w; x++)
                pixels[y * w + x] = colour;
        }

        var texture = new Texture2D(w, h, TextureFormat.RGBA32, true)
        {
            name = "Blade Gradient",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    /// <summary>
    /// Accumulates blades into one mesh. Each blade is a tapering strip (wide root, narrow
    /// middle, pointed tip) leaning in one direction, drawn from both sides. All normals
    /// point up, so a blade is lit like the ground under it and never goes black.
    /// </summary>
    private sealed class TuftMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();

        public void AddBlade(Vector3 root, float yaw, float height, float width, float lean)
        {
            var direction = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            var side = new Vector3(direction.z, 0f, -direction.x);

            var middle = root + direction * (lean * 0.35f) + Vector3.up * (height * 0.55f);
            var tip = root + direction * lean + Vector3.up * height;

            int i = vertices.Count;
            Add(root - side * (width * 0.5f), new Vector2(0f, 0f));
            Add(root + side * (width * 0.5f), new Vector2(1f, 0f));
            Add(middle - side * (width * 0.3f), new Vector2(0f, 0.55f));
            Add(middle + side * (width * 0.3f), new Vector2(1f, 0.55f));
            Add(tip, new Vector2(0.5f, 1f));

            // Front faces, then the same triangles reversed for the back.
            Triangle(i, i + 1, i + 2);
            Triangle(i + 1, i + 3, i + 2);
            Triangle(i + 2, i + 3, i + 4);
            Triangle(i, i + 2, i + 1);
            Triangle(i + 1, i + 2, i + 3);
            Triangle(i + 2, i + 4, i + 3);
        }

        private void Add(Vector3 position, Vector2 uv)
        {
            vertices.Add(position);
            normals.Add(Vector3.up);
            uvs.Add(uv);
        }

        private void Triangle(int a, int b, int c)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
