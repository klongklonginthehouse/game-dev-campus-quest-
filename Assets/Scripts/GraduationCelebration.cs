using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The graduation party. The moment the player walks through the gate with every
/// challenge cleared, this pulls every student and the instructor to the gate in one
/// frame (a pop-in, no walking), has them jump and clap and throw their arms up, fires
/// confetti cannons and a rain of confetti, and plays a crowd's applause.
///
/// It runs on unscaled time, so the party keeps going behind the result card even
/// though the game freezes the world clock when the run ends.
///
/// Nothing here needs editing when a student is added: QuestGame hands over whoever is
/// on the campus. The students' own scripts are switched off for the party and switched
/// back on, with their conversations reset, when it stops.
/// </summary>
public sealed class GraduationCelebration : MonoBehaviour
{
    // The crowd is placed for the camera, not the compass, so it is always in shot:
    // x is to the camera's right, z is away from the camera, both in metres from the
    // graduate. Six slots fan out around and behind them; one is the instructor's.
    private static readonly Vector2[] Slots =
    {
        new Vector2(-3.4f, 0.6f), new Vector2(-2.3f, 2.1f), new Vector2(-0.9f, 3.3f),
        new Vector2(0.9f, 3.3f), new Vector2(2.3f, 2.1f), new Vector2(3.4f, 0.6f)
    };

    private const int InstructorSlot = 2;

    // The camera swings into place over the first moments of the graduation, so the
    // layout is recomputed until it has settled and then left alone.
    private const float SettleSeconds = 0.6f;

    private Transform graduate;
    private Vector3 gate;
    private readonly List<CampusNpc> students = new List<CampusNpc>();
    private InstructorNpc instructor;
    private Vector3 instructorHome;

    private Transform rain;
    private readonly List<Transform> cannons = new List<Transform>();
    private float settleLeft;
    private float startTime = -1f;

    private static Mesh quadMesh;
    private static Material confettiMaterial;
    private static AudioClip applauseClip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        quadMesh = null;
        confettiMaterial = null;
        applauseClip = null;
    }

    // ------------------------------------------------------------------
    // Lifecycle
    // ------------------------------------------------------------------

    public static GraduationCelebration Begin(Transform graduate, IReadOnlyList<CampusNpc> npcs,
        InstructorNpc instructor, Vector3 gatePosition)
    {
        var go = new GameObject("Graduation Celebration");
        var party = go.AddComponent<GraduationCelebration>();
        party.startTime = Time.unscaledTime;
        party.graduate = graduate;
        party.gate = gatePosition;
        party.instructor = instructor;
        if (instructor != null)
            party.instructorHome = instructor.transform.position;

        for (int i = 0; i < npcs.Count; i++)
        {
            var npc = npcs[i];
            if (npc == null)
                continue;

            npc.HideBubble();
            npc.enabled = false;
            party.students.Add(npc);
        }
        if (instructor != null)
        {
            instructor.HideBubble();
            instructor.enabled = false;
        }

        party.BuildConfetti();
        party.BuildApplause();
        party.settleLeft = SettleSeconds;
        party.Layout();
        return party;
    }

    /// <summary>Ends the party: everyone goes back to their post and the confetti and applause are removed.</summary>
    public void Stop()
    {
        for (int i = 0; i < students.Count; i++)
        {
            var npc = students[i];
            if (npc == null)
                continue;

            npc.transform.localScale = Vector3.one;
            npc.enabled = true;
            npc.ResetConversation();
        }

        if (instructor != null)
        {
            instructor.transform.localScale = Vector3.one;
            instructor.transform.position = instructorHome;
            instructor.enabled = true;
            instructor.ResetConversation();
        }

        Destroy(gameObject);
    }

    private void Update()
    {
        if (graduate == null)
            return;

        if (settleLeft > 0f)
        {
            settleLeft -= Time.unscaledDeltaTime;
            Layout();
        }

        Vector3 centre = GroundPoint(graduate.position);

        int student = 0;
        for (int slot = 0; slot < Slots.Length; slot++)
        {
            if (slot == InstructorSlot)
            {
                if (instructor != null)
                    CelebrationPose.Tick(instructor.Body, instructor.transform, centre, 1.7f, startTime);
            }
            else if (student < students.Count)
            {
                var npc = students[student++];
                if (npc != null)
                    CelebrationPose.Tick(npc.Body, npc.transform, centre, student * 0.83f, startTime);
            }
        }
    }

    // ------------------------------------------------------------------
    // Teleporting the crowd in
    // ------------------------------------------------------------------

    private static Vector3 GroundPoint(Vector3 position)
    {
        position.y = 0.05f;
        return position;
    }

    /// <summary>Puts everyone at their slot around the graduate, in the camera's frame.</summary>
    private void Layout()
    {
        if (graduate == null)
            return;

        Vector3 forward = Vector3.forward;
        var cam = Camera.main;
        if (cam != null)
            forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = graduate.forward;
            forward.y = 0f;
        }
        forward = forward.sqrMagnitude < 0.01f ? Vector3.forward : forward.normalized;

        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 centre = GroundPoint(graduate.position);

        int student = 0;
        for (int slot = 0; slot < Slots.Length; slot++)
        {
            Vector3 point = centre + right * Slots[slot].x + forward * Slots[slot].y;
            point.y = 0.05f;

            // Stay clear of the gate posts: anyone who would land in the opening is
            // stood just inside it, on the side the player walked in from.
            if (Mathf.Abs(point.x - gate.x) < 2.9f && Mathf.Abs(point.z - gate.z) < 1.0f)
                point.z = gate.z + 1.3f;

            if (slot == InstructorSlot)
            {
                if (instructor != null)
                    instructor.transform.position = point;
            }
            else if (student < students.Count)
            {
                var npc = students[student++];
                if (npc != null)
                    npc.transform.position = point;
            }

            // Cannons stand at the two ends of the crowd and behind the middle of it.
            if (slot == 0 || slot == Slots.Length - 1)
                SetCannon(slot == 0 ? 0 : 1, point);
        }

        SetCannon(2, centre + forward * 4.2f);

        if (rain != null)
            rain.position = centre + Vector3.up * 7.5f;
    }

    private void SetCannon(int index, Vector3 position)
    {
        if (index < cannons.Count)
            cannons[index].position = position;
    }

    // ------------------------------------------------------------------
    // Confetti
    // ------------------------------------------------------------------

    private void BuildConfetti()
    {
        var material = ConfettiMaterial();
        if (material == null)
            return;

        // Flag blue, red and gold, white, green, pink and cyan, picked at random per piece.
        var palette = new[]
        {
            new Color(0.10f, 0.35f, 0.90f), new Color(0.90f, 0.15f, 0.25f), new Color(1.00f, 0.84f, 0.12f),
            new Color(0.98f, 0.98f, 0.98f), new Color(0.15f, 0.70f, 0.35f), new Color(1.00f, 0.45f, 0.75f),
            new Color(0.20f, 0.85f, 0.95f)
        };

        var gradient = new Gradient { mode = GradientMode.Fixed };
        var keys = new GradientColorKey[palette.Length];
        for (int i = 0; i < palette.Length; i++)
            keys[i] = new GradientColorKey(palette[i], (i + 1f) / palette.Length);
        gradient.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });

        var rainSystem = BuildSystem("Confetti Rain", material, gradient, true);
        rain = rainSystem.transform;

        for (int i = 0; i < 3; i++)
            cannons.Add(BuildSystem("Confetti Cannon " + i, material, gradient, false).transform);
    }

    private ParticleSystem BuildSystem(string name, Material material, Gradient colours, bool isRain)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = isRain ? 9f : 4f;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = isRain ? 1200 : 600;
        main.startLifetime = isRain ? new ParticleSystem.MinMaxCurve(5f, 7f) : new ParticleSystem.MinMaxCurve(3.5f, 6f);
        main.startSpeed = isRain ? new ParticleSystem.MinMaxCurve(0f, 1f) : new ParticleSystem.MinMaxCurve(9f, 14f);
        main.gravityModifier = 0.5f;
        main.startColor = new ParticleSystem.MinMaxGradient(colours) { mode = ParticleSystemGradientMode.RandomColor };

        // Each piece is a small paper rectangle that starts at a random tilt.
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
        main.startSizeZ = new ParticleSystem.MinMaxCurve(1f);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);

        var emission = ps.emission;
        if (isRain)
        {
            emission.rateOverTime = 110f;
        }
        else
        {
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.05f, (short)140),
                new ParticleSystem.Burst(1.6f, (short)110),
                new ParticleSystem.Burst(3.2f, (short)110)
            });
        }

        var shape = ps.shape;
        shape.enabled = true;
        if (isRain)
        {
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(9f, 0.5f, 9f);
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
        }

        // Tumbling in three dimensions, drifting on a light breeze, and slowed by air
        // drag so the pieces flutter down instead of dropping like stones.
        var spin = ps.rotationOverLifetime;
        spin.enabled = true;
        spin.separateAxes = true;
        spin.x = new ParticleSystem.MinMaxCurve(-7f, 7f);
        spin.y = new ParticleSystem.MinMaxCurve(-7f, 7f);
        spin.z = new ParticleSystem.MinMaxCurve(-5f, 5f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.7f;
        noise.frequency = 0.5f;
        noise.quality = ParticleSystemNoiseQuality.Low;

        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = new ParticleSystem.MinMaxCurve(60f);
        limit.drag = new ParticleSystem.MinMaxCurve(3f);

        var particleRenderer = go.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Mesh;
        particleRenderer.mesh = ConfettiQuad();
        particleRenderer.sharedMaterial = material;
        particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;

        ps.Play();
        return ps;
    }

    /// <summary>The always-included sprite shader: unlit and double sided, so each piece shows its colour from both faces.</summary>
    private static Material ConfettiMaterial()
    {
        if (confettiMaterial != null)
            return confettiMaterial;

        var shader = Shader.Find("Sprites/Default");
        if (shader == null)
            return null;

        confettiMaterial = new Material(shader) { color = Color.white };
        return confettiMaterial;
    }

    private static Mesh ConfettiQuad()
    {
        if (quadMesh != null)
            return quadMesh;

        quadMesh = new Mesh { name = "Confetti Quad" };
        quadMesh.SetVertices(new[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f)
        });
        quadMesh.SetUVs(0, new[]
        {
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
        });
        quadMesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
        quadMesh.RecalculateNormals();
        quadMesh.RecalculateBounds();
        return quadMesh;
    }

    // ------------------------------------------------------------------
    // Applause
    // ------------------------------------------------------------------

    private void BuildApplause()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = ApplauseClip();
        source.spatialBlend = 0f;
        source.volume = 0.5f;
        source.loop = false;
        source.playOnAwake = false;
        source.Play();
    }

    /// <summary>
    /// Ten seconds of a crowd clapping, made from noise: a soft low murmur underneath and
    /// sixteen hundred short sharp claps on top, building quickly and fading at the end.
    /// </summary>
    private static AudioClip ApplauseClip()
    {
        if (applauseClip != null)
            return applauseClip;

        const int rate = 22050;
        const float seconds = 10f;
        int total = (int)(rate * seconds);
        var data = new float[total];
        var rng = new System.Random(2026);

        // Murmur of voices: low-passed noise that swells with the applause.
        float low = 0f;
        for (int i = 0; i < total; i++)
        {
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            low += (noise - low) * 0.05f;
            data[i] = low * 0.35f * Envelope(i / (float)total);
        }

        // Individual claps: a burst of high-passed noise with a very fast decay.
        const int claps = 1600;
        int length = (int)(rate * 0.04f);
        for (int c = 0; c < claps; c++)
        {
            float time = (float)rng.NextDouble() * seconds;
            int start = (int)(time * rate);
            float amplitude = (0.3f + 0.7f * (float)rng.NextDouble()) * Envelope(time / seconds);

            float previous = 0f;
            for (int k = 0; k < length && start + k < total; k++)
            {
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float highPassed = noise - previous;
                previous = noise;
                float decay = Mathf.Exp(-k / (rate * 0.007f));
                data[start + k] += highPassed * decay * amplitude * 0.22f;
            }
        }

        for (int i = 0; i < total; i++)
            data[i] = (float)System.Math.Tanh(data[i] * 1.4f) * 0.8f;

        applauseClip = AudioClip.Create("Graduation Applause", total, 1, rate, false);
        applauseClip.SetData(data, 0);
        return applauseClip;
    }

    /// <summary>0 at the start, up to full volume by 8 percent of the way in, easing out over the last quarter.</summary>
    private static float Envelope(float x)
    {
        return Mathf.Clamp01(x / 0.08f) * Mathf.Clamp01((1f - x) / 0.25f);
    }
}

/// <summary>
/// The party pose for one student: they hop on the spot, clapping in time with it, and
/// every few seconds throw both arms in the air for a bigger jump. Each person has their
/// own timing offset, so the crowd does not move as one block. Uses unscaled time.
/// </summary>
internal static class CelebrationPose
{
    private const float Cycle = 6f;

    internal static void Tick(StudentBody body, Transform host, Vector3 lookAt, float seed, float startTime)
    {
        if (body == null)
            return;

        float now = Time.unscaledTime;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float t = now + seed;

        // Pop in: grows from nothing with a little overshoot, which is what makes the
        // sudden appearance read as a teleport rather than a glitch.
        host.localScale = Vector3.one * PopScale((now - startTime) / 0.35f);

        // Turn to face the graduate.
        Vector3 toward = lookAt - host.position;
        toward.y = 0f;
        if (toward.sqrMagnitude > 0.0001f)
        {
            var desired = Quaternion.LookRotation(toward.normalized, Vector3.up);
            body.Root.rotation = Quaternion.Slerp(body.Root.rotation, desired, 1f - Mathf.Exp(-9f * dt));
        }

        // Most of the cycle is clapping with small hops; the last stretch is arms up and
        // big jumps. `cheer` eases between the two.
        float phase = Mathf.Repeat(t, Cycle);
        float cheer = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((phase - 3.4f) / 0.4f))
                    - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((phase - 5.6f) / 0.4f));

        float hop = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.4f));
        body.Root.localPosition = new Vector3(0f, hop * Mathf.Lerp(0.14f, 0.34f, cheer), 0f);

        // Clapping: arms forward, forearms bent up, hands swinging together and apart.
        float apart = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f * 4.8f);
        var clapLeft = Quaternion.Euler(-38f, 0f, Mathf.Lerp(20f, -14f, apart));
        var clapRight = Quaternion.Euler(-38f, 0f, Mathf.Lerp(-20f, 14f, apart));
        var elbowClap = Quaternion.Euler(-82f, 0f, 0f);

        // Cheering: both arms thrown up in a V, hands waving.
        float wave = Mathf.Sin(t * 11f);
        var cheerLeft = Quaternion.Euler(-165f, 0f, -18f + 8f * wave);
        var cheerRight = Quaternion.Euler(-165f, 0f, 18f - 8f * wave);

        body.LeftArm.localRotation = Quaternion.Slerp(clapLeft, cheerLeft, cheer);
        body.RightArm.localRotation = Quaternion.Slerp(clapRight, cheerRight, cheer);
        body.LeftElbow.localRotation = Quaternion.Slerp(elbowClap, Quaternion.Euler(-14f + 8f * wave, 0f, 0f), cheer);
        body.RightElbow.localRotation = Quaternion.Slerp(elbowClap, Quaternion.Euler(-14f - 8f * wave, 0f, 0f), cheer);

        // Chin up, a little spring in the body, legs drawn up while airborne.
        body.Torso.localRotation = Quaternion.Euler(-3f + hop * 4f, 0f, 0f);
        body.Head.localRotation = Quaternion.Euler(-9f - 6f * cheer + hop * 3f, 0f, 0f);

        float tuck = -16f * hop * (0.6f + 0.4f * cheer);
        body.LeftLeg.localRotation = Quaternion.Euler(tuck, 0f, 0f);
        body.RightLeg.localRotation = Quaternion.Euler(tuck, 0f, 0f);
    }

    /// <summary>Ease-out-back: 0 at p = 0, overshoots to about 1.1, settles on 1 at p = 1.</summary>
    private static float PopScale(float p)
    {
        p = Mathf.Clamp01(p);
        float q = p - 1f;
        return 1f + 2.70158f * q * q * q + 1.70158f * q * q;
    }
}
