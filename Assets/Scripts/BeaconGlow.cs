using UnityEngine;

/// <summary>
/// Glow for a station's floating marker: two soft halos that face the camera and
/// breathe, plus a handful of sparkles that drift up and twinkle around the model.
///
/// It is built from plain quads with a generated radial-gradient texture and the
/// always-included Sprites/Default shader, so there are no lights, particle
/// systems or imported assets involved. That keeps it cheap on a modest GPU: a
/// whole effect is eleven small transparent quads.
/// </summary>
public sealed class BeaconGlow : MonoBehaviour
{
    private const int SparkleCount = 9;

    private static Texture2D softTexture;
    private static Texture2D starTexture;

    private Transform target;
    private Camera cam;
    private float radius;
    private Color tint;

    private Transform haloOuter;
    private Transform haloInner;
    private Material outerMaterial;
    private Material innerMaterial;
    private Transform[] sparkles;
    private Material[] sparkleMaterials;
    private float[] seeds;

    /// <summary>
    /// Creates the effect under <paramref name="parent"/> and makes it follow
    /// <paramref name="target"/>. <paramref name="radius"/> is roughly the model's
    /// half-size in metres. Returns null if the sprite shader is unavailable, in
    /// which case the station simply has no halo.
    /// </summary>
    public static BeaconGlow Create(Transform parent, Transform target, Color tint, float radius)
    {
        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return null;

        var go = new GameObject("Beacon Glow");
        go.transform.SetParent(parent, false);

        var glow = go.AddComponent<BeaconGlow>();
        glow.target = target;
        glow.radius = radius;
        glow.tint = tint;
        glow.Build(shader);
        return glow;
    }

    /// <summary>Hides the whole effect when the station is solved, shows it again on reset.</summary>
    public void SetLit(bool lit)
    {
        gameObject.SetActive(lit);
    }

    private void Build(Shader shader)
    {
        var soft = SoftTexture();
        var star = StarTexture();

        haloOuter = MakeQuad("Halo Outer", shader, soft, 3000, out outerMaterial);
        haloInner = MakeQuad("Halo Inner", shader, soft, 3001, out innerMaterial);

        sparkles = new Transform[SparkleCount];
        sparkleMaterials = new Material[SparkleCount];
        seeds = new float[SparkleCount];

        for (int i = 0; i < SparkleCount; i++)
        {
            sparkles[i] = MakeQuad("Sparkle " + i, shader, star, 3002, out sparkleMaterials[i]);
            seeds[i] = Hash01(i * 13 + 7);
        }
    }

    private Transform MakeQuad(string name, Shader shader, Texture2D texture, int queue, out Material material)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(transform, false);

        var meshRenderer = quad.GetComponent<MeshRenderer>();
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;

        material = new Material(shader) { mainTexture = texture, color = Color.clear };
        material.renderQueue = queue;
        meshRenderer.sharedMaterial = material;
        return quad.transform;
    }

    // LateUpdate so the glow reads the model's final position for the frame, and
    // the camera's final rotation, before drawing.
    private void LateUpdate()
    {
        if (target == null)
            return;

        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null)
                return;
        }

        var camTransform = cam.transform;
        Quaternion facing = camTransform.rotation;
        Vector3 away = camTransform.forward;
        Vector3 centre = target.position;
        float t = Time.time;
        float breathe = 0.5f + 0.5f * Mathf.Sin(t * 2.2f);

        // Halos sit a little behind the model, so the model stays crisp in front
        // of its own glow instead of being veiled by it.
        Place(haloOuter, outerMaterial, centre + away * (radius * 0.6f), facing,
            radius * (3.0f + 0.25f * breathe), WithAlpha(tint, 0.34f + 0.14f * breathe));

        Place(haloInner, innerMaterial, centre + away * (radius * 0.35f), facing,
            radius * (1.8f + 0.12f * breathe),
            WithAlpha(Color.Lerp(tint, Color.white, 0.45f), 0.40f + 0.16f * breathe));

        var sparkleColour = Color.Lerp(tint, Color.white, 0.6f);
        for (int i = 0; i < SparkleCount; i++)
        {
            float s = seeds[i];

            // Each sparkle rises from below the model to above it, fading in and
            // out, while slowly orbiting at its own radius.
            float life = Mathf.Repeat(t * (0.16f + 0.08f * s) + s * 5.3f, 1f);
            float angle = s * 6.2832f + t * (i % 2 == 0 ? 0.55f : -0.40f);
            float ring = radius * (0.55f + 0.50f * Hash01(i * 31 + 3));

            var position = centre + new Vector3(
                Mathf.Cos(angle) * ring,
                Mathf.Lerp(-radius * 0.5f, radius * 0.85f, life),
                Mathf.Sin(angle) * ring);

            float fade = Mathf.Sin(life * Mathf.PI);
            float twinkle = 0.7f + 0.3f * Mathf.Sin(t * 8f + s * 20f);
            float size = radius * (0.16f + 0.14f * s) * (0.5f + 0.5f * fade);

            Place(sparkles[i], sparkleMaterials[i], position, facing, size,
                WithAlpha(sparkleColour, fade * twinkle));
        }
    }

    private static void Place(Transform quad, Material material, Vector3 position, Quaternion rotation,
        float size, Color colour)
    {
        quad.position = position;
        quad.rotation = rotation;
        quad.localScale = Vector3.one * size;
        material.color = colour;
    }

    private static Color WithAlpha(Color colour, float alpha)
    {
        return new Color(colour.r, colour.g, colour.b, Mathf.Clamp01(alpha));
    }

    // ------------------------------------------------------------------
    // Generated textures
    // ------------------------------------------------------------------

    /// <summary>Round soft-edged blob: opaque in the middle, fading smoothly to nothing at the rim.</summary>
    private static Texture2D SoftTexture()
    {
        if (softTexture != null)
            return softTexture;

        const int size = 128;
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float dy = (y + 0.5f) / size * 2f - 1f;

            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = r >= 1f ? 0f : Mathf.Clamp01(Mathf.Pow(1f - r, 2.2f) * 1.15f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }

        softTexture = Bake(pixels, size, "Beacon Glow Soft");
        return softTexture;
    }

    /// <summary>Four-point twinkle: a bright core with a long horizontal and vertical streak.</summary>
    private static Texture2D StarTexture()
    {
        if (starTexture != null)
            return starTexture;

        const int size = 64;
        var pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float dy = (y + 0.5f) / size * 2f - 1f;

            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float ax = Mathf.Abs(dx);
                float ay = Mathf.Abs(dy);
                float r = Mathf.Sqrt(dx * dx + dy * dy);

                float core = Mathf.Exp(-r * 7f) * 0.9f;
                float horizontal = Mathf.Exp(-(ax * 22f + ay * 3.5f)) * 0.85f;
                float vertical = Mathf.Exp(-(ay * 22f + ax * 3.5f)) * 0.85f;

                float a = Mathf.Clamp01(core + horizontal + vertical);
                a *= Mathf.Clamp01(1f - r * r * r * r);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }

        starTexture = Bake(pixels, size, "Beacon Glow Star");
        return starTexture;
    }

    private static Texture2D Bake(Color[] pixels, int size, string name)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels(pixels);
        texture.Apply(false);
        return texture;
    }

    /// <summary>Deterministic 0..1 hash so the sparkles are laid out the same every run.</summary>
    private static float Hash01(int n)
    {
        unchecked
        {
            int h = n * 374761393 + 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0x7fffffff) / 2147483647f;
        }
    }
}
