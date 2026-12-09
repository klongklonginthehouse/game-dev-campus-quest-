using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bees and butterflies working the eco garden.
///
/// Everything is built from primitives and a few generated textures, so there is
/// nothing to import. One manager object moves every insect, so the whole swarm costs
/// a single Update call and a few dozen tiny objects with no colliders and no shadows.
///
/// Butterflies drift in lazy, bobbing loops over the bed and now and then settle on a
/// plant with their wings held up, opening and closing slowly. Bees fly faster and
/// straighter, spend most of their time hovering in front of the sunflowers and
/// the crops with a blur of wings, then buzz off to the next flower.
/// </summary>
public sealed class GardenInsects : MonoBehaviour
{
    private const int ButterflyCount = 7;
    private const int BeeCount = 6;

    private sealed class Insect
    {
        public Transform root;
        public Transform wingRight;
        public Transform wingLeft;
        public bool isBee;
        public float seed;
        public float flapPhase;
        public float speed;
        public float rest;
        public bool targetIsFlower;
        public Vector3 target;
        public Vector3 velocity;
    }

    private struct WingStyle
    {
        public Color body, tip, border, vein, spot;

        public WingStyle(Color body, Color tip, Color border, Color vein, Color spot)
        {
            this.body = body;
            this.tip = tip;
            this.border = border;
            this.vein = vein;
            this.spot = spot;
        }
    }

    // Wing outlines in wing space: x runs out from the body (0 to 1), z runs from the
    // hind edge to the front. The forewing is the big triangular one, the hindwing the
    // rounder lobe behind it. Both the mesh and the texture are made from these, so the
    // painted border follows the real edge.
    private static readonly Vector2[] ForeWing =
    {
        new Vector2(0.00f, 0.12f), new Vector2(0.40f, 0.45f), new Vector2(0.92f, 0.46f),
        new Vector2(1.00f, 0.22f), new Vector2(0.80f, -0.02f), new Vector2(0.00f, -0.02f)
    };

    private static readonly Vector2[] HindWing =
    {
        new Vector2(0.00f, 0.00f), new Vector2(0.68f, -0.02f), new Vector2(0.80f, -0.30f),
        new Vector2(0.46f, -0.58f), new Vector2(0.14f, -0.42f), new Vector2(0.00f, -0.20f)
    };

    private static Mesh wingMeshRight;
    private static Mesh wingMeshLeft;
    private static Material[] wingMaterials;
    private static Material bodyMaterial;
    private static Material beeAbdomenMaterial;
    private static Material beeThoraxMaterial;
    private static Material beeHeadMaterial;
    private static Material beeWingMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        wingMeshRight = null;
        wingMeshLeft = null;
        wingMaterials = null;
        bodyMaterial = null;
        beeAbdomenMaterial = null;
        beeThoraxMaterial = null;
        beeHeadMaterial = null;
        beeWingMaterial = null;
    }

    private readonly List<Insect> insects = new List<Insect>();
    private readonly List<Vector3> flowers = new List<Vector3>();
    private System.Random rng;
    private Vector3 areaMin;
    private Vector3 areaMax;
    private float floor;

    /// <summary>
    /// Creates the swarm over a garden bed. <paramref name="centre"/> is the middle of the bed on
    /// the ground, <paramref name="soilHeight"/> the top of its soil and <paramref name="rowZ"/> the
    /// z of each crop row (lettuce, tomato, cabbage, chili).
    /// </summary>
    public static GardenInsects Spawn(Transform parent, Vector3 centre, float soilHeight, float[] rowZ)
    {
        var go = new GameObject("Garden Insects");
        go.transform.SetParent(parent, false);

        var manager = go.AddComponent<GardenInsects>();
        manager.Build(centre, soilHeight, rowZ);
        return manager;
    }

    private void Build(Vector3 centre, float soilHeight, float[] rowZ)
    {
        rng = new System.Random(4242);
        floor = soilHeight + 0.25f;

        // Free-flight volume: over the bed, kept clear of the station and the sign
        // that stand on its near side.
        areaMin = new Vector3(centre.x - 4.6f, 0.9f, centre.z - 2.2f);
        areaMax = new Vector3(centre.x + 4.6f, 2.7f, centre.z + 4.4f);

        // Where insects like to stop: the top of each plant, and the sunflower heads.
        var lift = new[] { 0.32f, 0.85f, 0.45f, 0.65f };
        for (int r = 0; r < rowZ.Length; r++)
        {
            for (int column = 0; column < 5; column++)
            {
                float x = centre.x - 2.1f + column * 1.05f;
                flowers.Add(new Vector3(x, soilHeight + lift[Mathf.Min(r, lift.Length - 1)], rowZ[r]));
            }
        }
        flowers.Add(new Vector3(centre.x - 1.9f, soilHeight + 1.86f, centre.z + 1.55f));
        flowers.Add(new Vector3(centre.x + 1.9f, soilHeight + 1.86f, centre.z + 1.55f));

        EnsureMaterials();

        for (int i = 0; i < ButterflyCount; i++)
            Add(CreateButterfly(i % 4));
        for (int i = 0; i < BeeCount; i++)
            Add(CreateBee());
    }

    private void Add(Insect insect)
    {
        insect.seed = Rand(0f, 100f);
        insect.flapPhase = Rand(0f, 6.28f);
        insect.speed = insect.isBee ? Rand(2.0f, 3.0f) : Rand(0.9f, 1.5f);

        insect.root.position = new Vector3(
            Rand(areaMin.x, areaMax.x), Rand(areaMin.y, areaMax.y), Rand(areaMin.z, areaMax.z));
        insect.root.rotation = Quaternion.Euler(0f, Rand(0f, 360f), 0f);

        PickTarget(insect);
        insects.Add(insect);
    }

    // ------------------------------------------------------------------
    // Flight
    // ------------------------------------------------------------------

    private void PickTarget(Insect insect)
    {
        bool flower = insect.isBee ? rng.NextDouble() < 0.85 : rng.NextDouble() < 0.45;

        if (flower && flowers.Count > 0)
        {
            var spot = flowers[rng.Next(flowers.Count)];

            // Bees hover a little in front of the bloom; butterflies settle right on it.
            insect.target = insect.isBee
                ? spot + new Vector3(Rand(-0.12f, 0.12f), Rand(0f, 0.15f), -0.25f)
                : spot + new Vector3(0f, 0.06f, 0f);
            insect.targetIsFlower = true;
        }
        else
        {
            insect.target = new Vector3(
                Rand(areaMin.x, areaMax.x), Rand(areaMin.y, areaMax.y), Rand(areaMin.z, areaMax.z));
            insect.targetIsFlower = false;
        }
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        float t = Time.time;

        for (int i = 0; i < insects.Count; i++)
            Step(insects[i], dt, t);
    }

    private void Step(Insect insect, float dt, float t)
    {
        Vector3 position = insect.root.position;

        // Resting on a plant, or hovering in front of one.
        if (insect.rest > 0f)
        {
            insect.rest -= dt;
            insect.velocity = Vector3.Lerp(insect.velocity, Vector3.zero, 1f - Mathf.Exp(-6f * dt));

            // A bee never holds perfectly still: a tiny, bounded jitter.
            if (insect.isBee)
            {
                position += new Vector3(
                    Mathf.Sin(t * 9f + insect.seed), Mathf.Sin(t * 7f + insect.seed * 2f),
                    Mathf.Cos(t * 8f + insect.seed)) * (0.10f * dt);
            }

            insect.root.position = position + insect.velocity * dt;
            Flap(insect, dt, true);

            if (insect.rest <= 0f)
                PickTarget(insect);
            return;
        }

        Vector3 toTarget = insect.target - position;
        float distance = toTarget.magnitude;

        if (distance < (insect.targetIsFlower ? 0.12f : 0.5f))
        {
            if (insect.targetIsFlower)
            {
                insect.rest = insect.isBee ? Rand(1.2f, 2.8f) : Rand(2.0f, 4.5f);
                Flap(insect, dt, true);
                return;
            }

            PickTarget(insect);
            toTarget = insect.target - position;
            distance = toTarget.magnitude;
        }

        Vector3 desired = distance > 0.001f ? toTarget / distance * insect.speed : Vector3.zero;
        if (insect.targetIsFlower && distance < 0.8f)
            desired *= Mathf.Clamp01(distance / 0.8f + 0.15f);

        insect.velocity = Vector3.Lerp(insect.velocity, desired, 1f - Mathf.Exp(-2.5f * dt));

        // Butterflies bob and sway as they go; bees only jitter.
        Vector3 wobble;
        if (insect.isBee)
        {
            wobble = new Vector3(
                Mathf.Sin(t * 13f + insect.seed), Mathf.Sin(t * 11f + insect.seed * 3f),
                Mathf.Cos(t * 12f + insect.seed * 2f)) * 0.15f;
        }
        else
        {
            Vector3 heading = insect.velocity.sqrMagnitude > 0.01f ? insect.velocity.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            wobble = Vector3.up * (Mathf.Sin(t * 5.5f + insect.seed) * 0.35f)
                   + side * (Mathf.Sin(t * 2.1f + insect.seed * 1.7f) * 0.25f);
        }

        position += (insect.velocity + wobble) * dt;
        position.x = Mathf.Clamp(position.x, areaMin.x - 0.3f, areaMax.x + 0.3f);
        position.y = Mathf.Clamp(position.y, floor, areaMax.y + 0.3f);
        position.z = Mathf.Clamp(position.z, areaMin.z - 0.3f, areaMax.z + 0.3f);
        insect.root.position = position;

        // Face where it is going, nose up when climbing and down when diving.
        Vector3 flat = new Vector3(insect.velocity.x, 0f, insect.velocity.z);
        if (flat.sqrMagnitude > 0.01f)
        {
            float pitch = -Mathf.Atan2(insect.velocity.y, flat.magnitude) * Mathf.Rad2Deg * 0.5f;
            var look = Quaternion.LookRotation(flat.normalized, Vector3.up) * Quaternion.Euler(pitch, 0f, 0f);
            insect.root.rotation = Quaternion.Slerp(insect.root.rotation, look, 1f - Mathf.Exp(-5f * dt));
        }

        Flap(insect, dt, false);
    }

    private static void Flap(Insect insect, float dt, bool resting)
    {
        float angle;

        if (insect.isBee)
        {
            // Far faster than the frame rate, so it reads as a buzzing blur.
            insect.flapPhase += dt * (resting ? 20f : 24f) * Mathf.PI * 2f;
            angle = 25f + 30f * Mathf.Sin(insect.flapPhase);
        }
        else if (resting)
        {
            // Wings held up over the back, slowly opening and closing.
            insect.flapPhase += dt * 1.1f * Mathf.PI * 2f;
            angle = 62f + 18f * Mathf.Sin(insect.flapPhase);
        }
        else
        {
            insect.flapPhase += dt * (5.5f + 1.5f * Mathf.Sin(insect.flapPhase * 0.13f + insect.seed)) * Mathf.PI * 2f;
            angle = 14f + 48f * Mathf.Sin(insect.flapPhase);
        }

        insect.wingRight.localRotation = Quaternion.Euler(0f, 0f, angle);
        insect.wingLeft.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    private float Rand(float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    // ------------------------------------------------------------------
    // Building the insects
    // ------------------------------------------------------------------

    private Insect CreateButterfly(int species)
    {
        var root = new GameObject("Butterfly").transform;
        root.SetParent(transform, false);
        root.localScale = Vector3.one * Rand(0.85f, 1.15f);

        // Slim body along +Z with a round head and two feelers.
        Part(PrimitiveType.Capsule, "Body", root, Vector3.zero, new Vector3(0.016f, 0.05f, 0.016f),
            new Vector3(90f, 0f, 0f), bodyMaterial);
        Part(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 0.002f, 0.057f), Vector3.one * 0.024f,
            Vector3.zero, bodyMaterial);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(PrimitiveType.Cylinder, "Feeler", root, new Vector3(side * 0.006f, 0.012f, 0.066f),
                new Vector3(0.003f, 0.017f, 0.003f), new Vector3(70f, side * 12f, 0f), bodyMaterial);
        }

        var insect = new Insect { root = root };
        insect.wingRight = WingPivot(root, 1f, wingMeshRight, wingMaterials[species], 0.17f);
        insect.wingLeft = WingPivot(root, -1f, wingMeshLeft, wingMaterials[species], 0.17f);
        return insect;
    }

    private Insect CreateBee()
    {
        var root = new GameObject("Bee").transform;
        root.SetParent(transform, false);
        root.localScale = Vector3.one * Rand(0.9f, 1.1f);

        // Furry brown thorax, striped abdomen, dark head. The sphere's poles run along its
        // local Y, so each one is turned 90 degrees to lie along the body (+Z).
        Part(PrimitiveType.Sphere, "Thorax", root, Vector3.zero, Vector3.one * 0.045f,
            Vector3.zero, beeThoraxMaterial);
        Part(PrimitiveType.Sphere, "Abdomen", root, new Vector3(0f, -0.004f, -0.052f),
            new Vector3(0.042f, 0.072f, 0.042f), new Vector3(90f, 0f, 0f), beeAbdomenMaterial);
        Part(PrimitiveType.Sphere, "Head", root, new Vector3(0f, 0.002f, 0.042f), Vector3.one * 0.030f,
            Vector3.zero, beeHeadMaterial);
        for (int side = -1; side <= 1; side += 2)
        {
            Part(PrimitiveType.Cylinder, "Feeler", root, new Vector3(side * 0.008f, 0.014f, 0.055f),
                new Vector3(0.004f, 0.015f, 0.004f), new Vector3(60f, side * 15f, 0f), bodyMaterial);
        }

        var insect = new Insect { root = root, isBee = true };
        insect.wingRight = BeeWing(root, 1f);
        insect.wingLeft = BeeWing(root, -1f);
        return insect;
    }

    /// <summary>A hinge on the back of the body; the wing mesh hangs off it so the whole wing flaps from its root.</summary>
    private static Transform WingPivot(Transform root, float side, Mesh mesh, Material material, float size)
    {
        var pivot = new GameObject(side > 0f ? "Wing Right" : "Wing Left").transform;
        pivot.SetParent(root, false);
        pivot.localPosition = new Vector3(side * 0.006f, 0.004f, 0f);

        var go = new GameObject("Wing");
        go.transform.SetParent(pivot, false);
        go.transform.localScale = Vector3.one * size;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        var meshRenderer = go.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        return pivot;
    }

    private static Transform BeeWing(Transform root, float side)
    {
        var pivot = new GameObject(side > 0f ? "Wing Right" : "Wing Left").transform;
        pivot.SetParent(root, false);
        pivot.localPosition = new Vector3(side * 0.006f, 0.022f, 0f);

        // A quad turned to lie flat, so its local Y becomes the body's length.
        Part(PrimitiveType.Quad, "Wing", pivot, new Vector3(side * 0.04f, 0f, -0.005f),
            new Vector3(0.075f, 0.034f, 1f), new Vector3(90f, 0f, 0f), beeWingMaterial);
        return pivot;
    }

    private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 position,
        Vector3 scale, Vector3 euler, Material material)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        Destroy(go.GetComponent<Collider>());

        var meshRenderer = go.GetComponent<Renderer>();
        meshRenderer.sharedMaterial = material;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        meshRenderer.receiveShadows = false;
        return go;
    }

    // ------------------------------------------------------------------
    // Materials, meshes and textures
    // ------------------------------------------------------------------

    private static void EnsureMaterials()
    {
        if (wingMaterials != null && wingMaterials[0] != null)
            return;

        wingMeshRight = WingMesh(false);
        wingMeshLeft = WingMesh(true);

        var styles = new[]
        {
            // Monarch: orange with black veins, a black border and white spots.
            new WingStyle(new Color(0.96f, 0.52f, 0.08f), new Color(0.98f, 0.62f, 0.12f),
                new Color(0.07f, 0.05f, 0.05f), new Color(0.12f, 0.07f, 0.04f), new Color(0.97f, 0.97f, 0.92f)),
            // Blue morpho: shimmering blue.
            new WingStyle(new Color(0.14f, 0.34f, 0.95f), new Color(0.40f, 0.82f, 1.00f),
                new Color(0.04f, 0.05f, 0.14f), new Color(0.07f, 0.12f, 0.32f), new Color(0.90f, 0.95f, 1.00f)),
            // Sulphur: yellow with a brown edge.
            new WingStyle(new Color(0.98f, 0.88f, 0.20f), new Color(1.00f, 0.95f, 0.45f),
                new Color(0.62f, 0.48f, 0.10f), new Color(0.72f, 0.58f, 0.12f), new Color(1.00f, 1.00f, 0.88f)),
            // Pink and white.
            new WingStyle(new Color(0.97f, 0.72f, 0.86f), new Color(1.00f, 0.90f, 0.95f),
                new Color(0.75f, 0.28f, 0.52f), new Color(0.82f, 0.42f, 0.64f), new Color(1f, 1f, 1f))
        };

        wingMaterials = new Material[styles.Length];
        for (int i = 0; i < styles.Length; i++)
        {
            var texture = WingTexture(styles[i]);
            var material = Flat(Color.white, 0.15f);
            material.mainTexture = texture;

            // A little self-light, so the wings keep their colour in the shade of the plants.
            if (material.HasProperty("_EmissionMap") && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", texture);
                material.SetColor("_EmissionColor", new Color(0.20f, 0.20f, 0.20f));
            }
            wingMaterials[i] = material;
        }

        bodyMaterial = Flat(new Color(0.10f, 0.07f, 0.05f), 0.2f);
        beeThoraxMaterial = Flat(new Color(0.72f, 0.50f, 0.12f), 0.1f);
        beeHeadMaterial = Flat(new Color(0.10f, 0.07f, 0.05f), 0.2f);

        beeAbdomenMaterial = Flat(Color.white, 0.25f);
        beeAbdomenMaterial.mainTexture = StripeTexture();

        // The bee's wings are a see-through pane: the always-included sprite shader is unlit,
        // alpha blended and double sided, so nothing about it depends on shader variants.
        var sprite = Shader.Find("Sprites/Default");
        if (sprite != null)
        {
            beeWingMaterial = new Material(sprite) { mainTexture = BeeWingTexture(), color = Color.white };
            beeWingMaterial.renderQueue = 3003;
        }
        else
        {
            beeWingMaterial = Flat(new Color(0.9f, 0.95f, 1f), 0.4f);
        }
    }

    private static Material Flat(Color colour, float smoothness)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        var material = new Material(shader) { color = colour };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        return material;
    }

    /// <summary>
    /// One wing pair half as a flat mesh: forewing and hindwing, each a fan from its centre. Every
    /// triangle exists twice, once facing up and once down, so the wing is solid from both sides.
    /// </summary>
    private static Mesh WingMesh(bool mirror)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();

        AddWingPolygon(ForeWing, 0f, mirror, vertices, normals, uvs, triangles);
        AddWingPolygon(HindWing, -0.002f, mirror, vertices, normals, uvs, triangles);

        var mesh = new Mesh { name = mirror ? "Butterfly Wing Left" : "Butterfly Wing Right" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AddWingPolygon(Vector2[] polygon, float lift, bool mirror, List<Vector3> vertices,
        List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
    {
        var centre = Vector2.zero;
        foreach (var point in polygon)
            centre += point;
        centre /= polygon.Length;

        for (int face = 0; face < 2; face++)
        {
            float y = lift + (face == 0 ? 0.0005f : -0.0005f);
            var normal = face == 0 ? Vector3.up : Vector3.down;
            int start = vertices.Count;

            vertices.Add(WingPoint(centre, y, mirror));
            uvs.Add(WingUv(centre));
            normals.Add(normal);

            foreach (var point in polygon)
            {
                vertices.Add(WingPoint(point, y, mirror));
                uvs.Add(WingUv(point));
                normals.Add(normal);
            }

            for (int i = 0; i < polygon.Length; i++)
            {
                int a = start;
                int b = start + 1 + i;
                int c = start + 1 + (i + 1) % polygon.Length;

                // Wind each triangle so its normal points the way this face is meant to.
                var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                bool facesUp = cross.y > 0f;
                if (facesUp == (face == 0))
                {
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                }
                else
                {
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                }
            }
        }
    }

    private static Vector3 WingPoint(Vector2 point, float y, bool mirror)
    {
        return new Vector3(mirror ? -point.x : point.x, y, point.y);
    }

    private static Vector2 WingUv(Vector2 point)
    {
        return new Vector2(point.x, (point.y + 0.6f) / 1.1f);
    }

    /// <summary>
    /// Paints a wing: a dark border that follows the outline, veins fanning out from the body,
    /// pale spots along the edge and a soft darkening near the body. The texture shades from
    /// the body colour to the tip colour toward the wing's outer edge.
    /// </summary>
    private static Texture2D WingTexture(WingStyle style)
    {
        const int size = 64;
        var pixels = new Color[size * size];

        for (int j = 0; j < size; j++)
        {
            float z = (j + 0.5f) / size * 1.1f - 0.6f;

            for (int i = 0; i < size; i++)
            {
                float u = (i + 0.5f) / size;
                var p = new Vector2(u, z);

                Vector2[] outline = Inside(p, ForeWing) ? ForeWing : Inside(p, HindWing) ? HindWing : null;
                if (outline == null)
                {
                    pixels[j * size + i] = style.body;
                    continue;
                }

                float edge = EdgeDistance(p, outline);
                var colour = Color.Lerp(style.body, style.tip, u);

                // Border band.
                colour = Color.Lerp(style.border, colour, Mathf.SmoothStep(0.55f, 0.9f, Mathf.Clamp01(edge / 0.085f)));

                // Veins and edge spots, both fanning out from near the wing's root.
                float angle = Mathf.Atan2(z - 0.05f, u + 0.02f);
                if (Mathf.Abs(Mathf.Sin(angle * 9f)) < 0.12f && edge > 0.02f && u > 0.08f)
                    colour = Color.Lerp(colour, style.vein, 0.75f);
                if (edge > 0.018f && edge < 0.045f && Mathf.Sin(angle * 22f) > 0.82f)
                    colour = style.spot;

                // Darker, furrier near the body.
                float shade = Mathf.Lerp(0.65f, 1f, Mathf.Clamp01(u / 0.25f));
                pixels[j * size + i] = new Color(colour.r * shade, colour.g * shade, colour.b * shade, 1f);
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Butterfly Wing",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    private static bool Inside(Vector2 p, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            bool crosses = (polygon[i].y > p.y) != (polygon[j].y > p.y);
            if (crosses && p.x < (polygon[j].x - polygon[i].x) * (p.y - polygon[i].y)
                / (polygon[j].y - polygon[i].y) + polygon[i].x)
            {
                inside = !inside;
            }
        }
        return inside;
    }

    private static float EdgeDistance(Vector2 p, Vector2[] polygon)
    {
        float best = float.MaxValue;
        for (int i = 0; i < polygon.Length; i++)
        {
            Vector2 a = polygon[i];
            Vector2 b = polygon[(i + 1) % polygon.Length];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
        }
        return best;
    }

    /// <summary>Yellow and black rings along the abdomen: black at the stinger end, yellow next to the thorax.</summary>
    private static Texture2D StripeTexture()
    {
        const int width = 4;
        const int height = 64;
        var yellow = new Color(0.98f, 0.78f, 0.10f);
        var black = new Color(0.08f, 0.06f, 0.05f);
        var bounds = new[] { 0.14f, 0.30f, 0.44f, 0.60f, 0.74f };
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height;
            int band = 0;
            foreach (float bound in bounds)
            {
                if (v >= bound)
                    band++;
            }

            var colour = band % 2 == 0 ? black : yellow;
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = colour;
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
        {
            name = "Bee Stripes",
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels(pixels);
        texture.Apply(true);
        return texture;
    }

    /// <summary>A pale, see-through oval with a faint central vein.</summary>
    private static Texture2D BeeWingTexture()
    {
        const int width = 32;
        const int height = 16;
        var pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float v = (y + 0.5f) / height * 2f - 1f;

            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width * 2f - 1f;
                float r2 = u * u + v * v;
                float alpha = r2 >= 1f ? 0f : (1f - r2) * 0.55f + 0.12f;
                if (r2 < 1f && Mathf.Abs(v) < 0.06f)
                    alpha += 0.15f;

                pixels[y * width + x] = new Color(0.92f, 0.96f, 1f, Mathf.Clamp01(alpha));
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Bee Wing",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        texture.SetPixels(pixels);
        texture.Apply(false);
        return texture;
    }
}
