using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EducationSayans
{
    public enum TreeStyle
    {
        Broadleaf, // round, mango-like campus tree
        RainTree,  // wide umbrella canopy (acacia / rain tree), great for shade
        Pine       // tiered conifer (Baguio-pine feel)
    }

    /// <summary>
    /// Procedural low-poly trees for the campus. Meshes are built in code (no assets) and
    /// cached per style/variant, so every tree of the same kind shares one mesh. Bark and
    /// leaves use the project's own ProceduralTexture materials, so they match the rest of
    /// the scene.
    ///
    /// Usage:  StylizedTree.Create(TreeStyle.RainTree, position, seed, scale, parent);
    /// </summary>
    public static class StylizedTree
    {
        const int VariantsPerStyle = 4;

        static readonly Dictionary<int, Mesh> meshCache = new Dictionary<int, Mesh>();
        static readonly Dictionary<int, Material> leafCache = new Dictionary<int, Material>();
        static List<Vector3> icoVerts;
        static List<int> icoTris;

        // Multiplied into the shared foliage tint so each species reads differently.
        static readonly Color[] LeafTint =
        {
            new Color(1.18f, 1.18f, 1.00f), // Broadleaf: bright, slightly warm
            new Color(1.00f, 1.15f, 1.00f), // RainTree: fresh green
            new Color(0.60f, 0.82f, 0.72f)  // Pine: dark blue-green
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            meshCache.Clear();
            leafCache.Clear();
            icoVerts = null;
            icoTris = null;
        }

        // ------------------------------------------------------------------
        // Public API
        // ------------------------------------------------------------------

        public static GameObject Create(TreeStyle style, Vector3 position, int seed = 0,
                                        float scale = 1f, Transform parent = null, bool addCollider = true)
        {
            int variant = Mathf.Abs(seed) % VariantsPerStyle;
            var rng = new System.Random(seed);

            var go = new GameObject("Tree_" + style + "_" + variant);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, Rnd(rng, 0f, 360f), 0f);
            go.transform.localScale = Vector3.one * scale * Rnd(rng, 0.92f, 1.12f);

            go.AddComponent<MeshFilter>().sharedMesh = GetMesh(style, variant);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[]
            {
                ProceduralTexture.BarkMaterial((int)style + variant),
                GetLeafMaterial(style, variant)
            };
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            if (addCollider)
            {
                // Trunk-only collider so the player can walk under the canopy.
                float radius = style == TreeStyle.RainTree ? 0.45f : style == TreeStyle.Pine ? 0.28f : 0.32f;
                float height = style == TreeStyle.Pine ? 4f : 2.6f;
                var cc = go.AddComponent<CapsuleCollider>();
                cc.radius = radius;
                cc.height = height;
                cc.center = new Vector3(0f, height * 0.5f, 0f);
            }
            return go;
        }

        // ------------------------------------------------------------------
        // Mesh construction (submesh 0 = bark, submesh 1 = leaves)
        // ------------------------------------------------------------------

        static Mesh GetMesh(TreeStyle style, int variant)
        {
            int key = (int)style * 100 + variant;
            if (meshCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var rng = new System.Random(key * 7919 + 13);
            var m = new MeshData();
            switch (style)
            {
                case TreeStyle.Broadleaf: BuildBroadleaf(m, rng); break;
                case TreeStyle.RainTree: BuildRainTree(m, rng); break;
                default: BuildPine(m, rng); break;
            }

            var mesh = m.ToMesh("StylizedTree_" + style + "_" + variant);
            meshCache[key] = mesh;
            return mesh;
        }

        static void BuildBroadleaf(MeshData m, System.Random rng)
        {
            float h = Rnd(rng, 2.3f, 2.9f);
            var trunk = MakeTrunk(m, h, 0.30f, 0.15f, 0.7f, Rnd(rng, 0.1f, 0.5f), rng, 6);

            int branches = rng.Next(3, 5);
            float a0 = Rnd(rng, 0f, 360f);
            for (int i = 0; i < branches; i++)
            {
                float ang = (a0 + i * 360f / branches + Rnd(rng, -25f, 25f)) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), Rnd(rng, 0.5f, 0.9f), Mathf.Sin(ang)).normalized;
                Vector3 start = Along(trunk, Rnd(rng, 0.55f, 0.85f));
                Vector3 tip = AddBranch(m, start, dir, Rnd(rng, 1.0f, 1.5f), 0.13f, 0.05f);

                float r = Rnd(rng, 0.9f, 1.3f);
                AddBlob(m, 1, tip + Vector3.up * r * 0.25f,
                        new Vector3(r, r * Rnd(rng, 0.75f, 0.95f), r), rng, 0.18f);
            }

            float tr = Rnd(rng, 1.2f, 1.6f);
            AddBlob(m, 1, trunk[trunk.Count - 1] + Vector3.up * tr * 0.45f,
                    new Vector3(tr, tr * 0.85f, tr), rng, 0.15f);
        }

        static void BuildRainTree(MeshData m, System.Random rng)
        {
            float h = Rnd(rng, 2.4f, 3.0f);
            var trunk = MakeTrunk(m, h, 0.45f, 0.30f, 0.9f, Rnd(rng, 0.1f, 0.6f), rng, 6);

            int branches = rng.Next(4, 7);
            float a0 = Rnd(rng, 0f, 360f);
            for (int i = 0; i < branches; i++)
            {
                float ang = (a0 + i * 360f / branches + Rnd(rng, -20f, 20f)) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), Rnd(rng, 0.35f, 0.7f), Mathf.Sin(ang)).normalized;
                Vector3 start = Along(trunk, Rnd(rng, 0.75f, 1.0f));
                Vector3 tip = AddBranch(m, start, dir, Rnd(rng, 1.8f, 2.6f), 0.22f, 0.07f);

                float rx = Rnd(rng, 1.7f, 2.3f);
                AddBlob(m, 1, tip + Vector3.up * 0.3f,
                        new Vector3(rx, rx * 0.42f, rx * Rnd(rng, 0.85f, 1.1f)), rng, 0.15f);
            }

            AddBlob(m, 1, trunk[trunk.Count - 1] + Vector3.up * 0.6f,
                    new Vector3(2.4f, 1.0f, 2.4f), rng, 0.12f);
        }

        static void BuildPine(MeshData m, System.Random rng)
        {
            float h = Rnd(rng, 4.0f, 5.0f);
            MakeTrunk(m, h, 0.26f, 0.07f, 0.5f, 0f, rng, 5);

            int tiers = rng.Next(5, 7);
            float yStart = 0.9f;
            float yEnd = h * 0.82f;
            for (int t = 0; t < tiers; t++)
            {
                float f = t / (float)(tiers - 1);
                float y = Mathf.Lerp(yStart, yEnd, f);
                float radius = Mathf.Lerp(1.7f, 0.5f, f) * Rnd(rng, 0.92f, 1.08f);
                float height = Mathf.Lerp(1.6f, 1.1f, f);
                AddConeTier(m, 1, new Vector3(0f, y, 0f), radius, height, 8, rng, 0.12f);
            }
            AddConeTier(m, 1, new Vector3(0f, yEnd + 0.5f, 0f), 0.3f, 0.9f, 6, rng, 0.05f);
        }

        // ------------------------------------------------------------------
        // Geometry helpers
        // ------------------------------------------------------------------

        static List<Vector3> MakeTrunk(MeshData m, float height, float baseR, float topR, float flare,
                                       float lean, System.Random rng, int segs)
        {
            var pts = new List<Vector3>();
            var rad = new List<float>();
            Vector2 leanDir = new Vector2(Rnd(rng, -1f, 1f), Rnd(rng, -1f, 1f)).normalized * lean;
            float phase = Rnd(rng, 0f, 6.28f);

            for (int k = 0; k <= segs; k++)
            {
                float f = k / (float)segs;
                Vector3 p = new Vector3(
                    leanDir.x * f * f + Mathf.Sin(f * 3.1f + phase) * 0.06f * lean,
                    height * f,
                    leanDir.y * f * f + Mathf.Cos(f * 2.7f + phase) * 0.06f * lean);
                float r = Mathf.Lerp(baseR, topR, f) * (1f + flare * Mathf.Pow(1f - f, 6f));
                pts.Add(p);
                rad.Add(r);
            }
            AddTube(m, pts, rad, 8, 0);
            return pts;
        }

        static Vector3 Along(List<Vector3> pts, float f)
        {
            float x = Mathf.Clamp01(f) * (pts.Count - 1);
            int i = Mathf.Min((int)x, pts.Count - 2);
            return Vector3.Lerp(pts[i], pts[i + 1], x - i);
        }

        static Vector3 AddBranch(MeshData m, Vector3 start, Vector3 dir, float length, float r0, float r1)
        {
            var pts = new List<Vector3>
            {
                start - dir * 0.12f, // starts slightly inside the trunk so there is no gap
                start + dir * length * 0.45f + Vector3.up * length * 0.06f,
                start + dir * length
            };
            var rad = new List<float> { r0 * 1.1f, Mathf.Lerp(r0, r1, 0.55f), r1 };
            AddTube(m, pts, rad, 6, 0);
            return pts[2];
        }

        // Smooth-shaded tapered tube along a polyline (parallel-transport frames).
        // Each ring has a duplicated seam vertex so the bark texture wraps cleanly.
        static void AddTube(MeshData m, List<Vector3> pts, List<float> radii, int sides, int sub)
        {
            int n = pts.Count;
            int stride = sides + 1;
            Vector3 t0 = (pts[1] - pts[0]).normalized;
            Vector3 u = Vector3.Cross(t0, Mathf.Abs(t0.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            int first = m.V.Count;
            float along = 0f;

            for (int k = 0; k < n; k++)
            {
                if (k > 0) along += (pts[k] - pts[k - 1]).magnitude;

                Vector3 tk = k == 0 ? pts[1] - pts[0]
                           : k == n - 1 ? pts[n - 1] - pts[n - 2]
                           : pts[k + 1] - pts[k - 1];
                tk.Normalize();
                u = (u - tk * Vector3.Dot(u, tk)).normalized;
                Vector3 w = Vector3.Cross(tk, u);

                for (int i = 0; i <= sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    Vector3 d = u * Mathf.Cos(a) + w * Mathf.Sin(a);
                    m.Add(pts[k] + d * radii[k], d, new Vector2(i / (float)sides, along * 0.5f));
                }
            }

            for (int k = 0; k < n - 1; k++)
            {
                for (int i = 0; i < sides; i++)
                {
                    int a0 = first + k * stride + i;
                    int a1 = a0 + 1;
                    int b0 = first + (k + 1) * stride + i;
                    int b1 = b0 + 1;
                    m.Tri(sub, a0, a1, b0);
                    m.Tri(sub, a1, b1, b0);
                }
            }
        }

        // Faceted (flat-shaded) leaf clump: an icosphere with jittered vertices.
        static void AddBlob(MeshData m, int sub, Vector3 center, Vector3 radii, System.Random rng, float jitter)
        {
            EnsureIcosphere();
            var verts = new Vector3[icoVerts.Count];
            for (int i = 0; i < verts.Length; i++)
            {
                float j = 1f + Rnd(rng, -jitter, jitter); // per shared vertex => no cracks
                verts[i] = center + Vector3.Scale(icoVerts[i] * j, radii);
            }
            for (int i = 0; i < icoTris.Count; i += 3)
                m.FlatTri(sub, verts[icoTris[i]], verts[icoTris[i + 1]], verts[icoTris[i + 2]], center);
        }

        // One tier of a pine: a faceted cone with a drooping, slightly irregular skirt.
        static void AddConeTier(MeshData m, int sub, Vector3 baseCenter, float radius, float height,
                                int sides, System.Random rng, float jitter)
        {
            Vector3 apex = baseCenter + Vector3.up * height;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides + Rnd(rng, -0.15f, 0.15f);
                float r = radius * (1f + Rnd(rng, -jitter, jitter));
                ring[i] = baseCenter + new Vector3(Mathf.Cos(a) * r, Rnd(rng, -0.12f, 0.05f), Mathf.Sin(a) * r);
            }

            Vector3 inside = baseCenter + Vector3.up * height * 0.3f;
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                m.FlatTri(sub, ring[i], ring[j], apex, inside);                        // side
                m.FlatTri(sub, ring[i], ring[j], baseCenter, baseCenter + Vector3.up); // underside
            }
        }

        static void EnsureIcosphere()
        {
            if (icoVerts != null) return;

            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;

            var f = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(key, out int idx)) return idx;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                cache[key] = v.Count - 1;
                return v.Count - 1;
            }

            var nf = new List<int>();
            for (int i = 0; i < f.Count; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }

            icoVerts = v;
            icoTris = nf;
        }

        sealed class MeshData
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            readonly List<int>[] tris = { new List<int>(), new List<int>() };

            public int Add(Vector3 p, Vector3 n, Vector2 uv)
            {
                V.Add(p); N.Add(n); UV.Add(uv);
                return V.Count - 1;
            }

            public void Tri(int sub, int a, int b, int c)
            {
                tris[sub].Add(a); tris[sub].Add(b); tris[sub].Add(c);
            }

            // Flat triangle whose normal always faces away from 'inside' (no winding headaches).
            // UVs are a planar projection along the face's dominant axis, which keeps the leaf
            // texture continuous across neighbouring facets.
            public void FlatTri(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                n.Normalize();
                if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f)
                {
                    Vector3 tmp = b; b = c; c = tmp;
                    n = -n;
                }
                int i = Add(a, n, PlanarUV(n, a));
                Add(b, n, PlanarUV(n, b));
                Add(c, n, PlanarUV(n, c));
                Tri(sub, i, i + 1, i + 2);
            }

            static Vector2 PlanarUV(Vector3 n, Vector3 p)
            {
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                Vector2 uv = (ay >= ax && ay >= az) ? new Vector2(p.x, p.z)
                           : (ax >= az) ? new Vector2(p.z, p.y)
                           : new Vector2(p.x, p.y);
                return uv * 0.7f;
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(V);
                mesh.SetNormals(N);
                mesh.SetUVs(0, UV);
                mesh.subMeshCount = 2;
                mesh.SetTriangles(tris[0], 0);
                mesh.SetTriangles(tris[1], 1);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        // ------------------------------------------------------------------
        // Materials (shared ProceduralTexture foliage, tinted per species)
        // ------------------------------------------------------------------

        static Material GetLeafMaterial(TreeStyle style, int variant)
        {
            int tex = variant % 3;
            int key = (int)style * 10 + tex;
            if (leafCache.TryGetValue(key, out var mat) && mat != null) return mat;

            Material src = ProceduralTexture.FoliageMaterial(tex);
            mat = new Material(src) { name = "TreeLeaf_" + style + "_" + tex };
            Color t = LeafTint[(int)style];
            Color c = src.color;
            mat.color = new Color(c.r * t.r, c.g * t.g, c.b * t.b, 1f);
            leafCache[key] = mat;
            return mat;
        }

        static float Rnd(System.Random rng, float a, float b)
        {
            return a + (float)rng.NextDouble() * (b - a);
        }
    }
}
