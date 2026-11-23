using UnityEngine;

/// <summary>
/// A campus student who walks a fixed beat along the paved walks, stops when the
/// player comes close, turns to face them, and hands out a greeting followed by a
/// rotating set of hints. Every NPC wears the same SNSU uniform as the player;
/// only the face and hair differ, which is why the body comes from StudentRig
/// rather than being rebuilt here.
///
/// Patrol routes are authored as straight runs down the middle of the walkways,
/// so a student is always standing on path and never cuts across the lawn. The
/// line itself is a world-space speech bubble billboarded to the camera, so it
/// sits over the head like a comic balloon instead of in a screen panel.
/// </summary>
public sealed class CampusNpc : MonoBehaviour
{
    /// <summary>Matches the station interaction radius so the two prompts agree.</summary>
    public const float TalkRadius = 3.4f;

    private const float BubbleHeight = 2.26f;

    private const float TurnSpeed = 5f;

    // Stops walking this far out so the player can catch up, and turns to look
    // at them a little further out still, before the talk prompt even appears.
    private const float StopRange = 4.2f;
    private const float FaceRange = 6.5f;

    private const float ArriveDistance = 0.08f;
    private const float Cadence = 4.6f;

    private string displayName;
    private string greeting;
    private string[] facts;
    private int factIndex;
    private bool greeted;

    private StudentBody body;
    private Transform player;

    // Patrol: a ping-pong route whose points all sit on the paved walks.
    private Vector3[] route;
    private int routeTarget;
    private int routeStep;
    private float walkSpeed;
    private float pauseSeconds;
    private float waitTimer;
    private bool walking;
    private Vector3 facingDirection = Vector3.forward;
    private float stride;

    private float idlePhase;
    private float walkBlend;

    private SpeechBubble bubble;

    public string DisplayName => displayName;

    // ------------------------------------------------------------------
    // Placement
    // ------------------------------------------------------------------

    /// <summary>
    /// The three students. Each walks one arm of the paved network: Ate Joy the
    /// west side of the crosswalk, Kuya Marco the east side, Bea the northern
    /// stretch of the main walk. Every waypoint sits inside a path slab, so a
    /// student is never on the grass.
    /// </summary>
    public static CampusNpc[] BuildAll(Transform parent)
    {
        var joy = Create(parent, "Ate Joy",
            new[] { new Vector3(-16f, 0.05f, 4f), new Vector3(-5f, 0.05f, 4f) },
            1.05f, 2.4f,
            new StudentLook
            {
                Skin = new Color(0.84f, 0.66f, 0.52f),
                SkinShade = new Color(0.73f, 0.56f, 0.43f),
                Hair = new Color(0.11f, 0.08f, 0.07f),
                Haircut = Haircut.Curtains,
                Eyes = EyeShape.Almond,
                Mouth = MouthShape.Smile,
                Glasses = false
            },
            "Hello! I'm Ate Joy from the library desk. Need a hint before you answer?",
            new[]
            {
                "Did you know a percentage is just a fraction out of one hundred? 18 out of 20 is the same as 90 out of 100.",
                "Area is length times width. If the sides are given in centimetres, the answer is in square centimetres.",
                "Watch the wording. A dozen always means twelve, and the wrong choices usually sit right next to it."
            });

        var marco = Create(parent, "Kuya Marco",
            new[] { new Vector3(5f, 0.05f, 4f), new Vector3(16f, 0.05f, 4f) },
            1.25f, 1.9f,
            new StudentLook
            {
                Skin = new Color(0.74f, 0.55f, 0.40f),
                SkinShade = new Color(0.64f, 0.46f, 0.34f),
                Hair = new Color(0.05f, 0.05f, 0.06f),
                Haircut = Haircut.SidePart,
                Eyes = EyeShape.Narrow,
                Mouth = MouthShape.Neutral,
                Glasses = true
            },
            "Kuya Marco here, I keep this lab running. Ask me anything about the machines.",
            new[]
            {
                "Did you know? RAM stands for Random Access Memory. It is the fast workspace a computer clears when you switch it off.",
                "CPU is Central Processing Unit. The P is Processing, not Personal and not Program.",
                "WWW is World Wide Web, three words in that exact order, with no extra letters."
            });

        var bea = Create(parent, "Bea",
            new[] { new Vector3(0f, 0.05f, 10f), new Vector3(0f, 0.05f, 18f) },
            0.9f, 3.1f,
            new StudentLook
            {
                Skin = new Color(0.80f, 0.60f, 0.45f),
                SkinShade = new Color(0.69f, 0.50f, 0.37f),
                Hair = new Color(0.16f, 0.09f, 0.06f),
                Haircut = Haircut.Bun,
                Eyes = EyeShape.Wide,
                Mouth = MouthShape.Smile,
                Glasses = false,

                // Bea is the only student out of trousers: the SNSU green skirt,
                // matching the campus livery she works in at the Eco Garden.
                Skirt = new Color(0.13f, 0.44f, 0.22f)
            },
            "Hi! I'm Bea from the Eco Garden. Want a tip before you answer the garden question?",
            new[]
            {
                "Did you know the 3R's go in order? Reduce first, then Reuse, then Recycle. Reduction always outranks recycling.",
                "A reusable bottle beats recycling a hundred plastic ones, because the best waste is the waste never made.",
                "Trees help mostly by absorbing carbon dioxide and giving oxygen back. Shade is the bonus, not the main job."
            });

        return new[] { joy, marco, bea };
    }

    private static CampusNpc Create(Transform parent, string name, Vector3[] route,
        float walkSpeed, float pauseSeconds, StudentLook look, string greeting, string[] facts)
    {
        var host = new GameObject("Student " + name);
        host.transform.SetParent(parent, false);
        host.transform.position = route[0];

        var npc = host.AddComponent<CampusNpc>();
        npc.displayName = name;
        npc.greeting = greeting;
        npc.facts = facts;
        npc.route = route;
        npc.walkSpeed = walkSpeed;
        npc.pauseSeconds = pauseSeconds;
        npc.routeTarget = 1;
        npc.routeStep = 1;

        npc.player = Object.FindFirstObjectByType<FirstPersonPlayer>() is FirstPersonPlayer found
            ? found.transform
            : null;

        npc.body = StudentRig.Build(host.transform, "Body", look);
        npc.bubble = SpeechBubble.Create(host.transform, new Vector3(0f, BubbleHeight, 0f));
        return npc;
    }

    // ------------------------------------------------------------------
    // Behaviour
    // ------------------------------------------------------------------

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        idlePhase += dt;
        walking = false;

        bool playerNear = PlayerWithin(FaceRange);
        bool playerClose = PlayerWithin(StopRange);

        // A student stops for the player, and stops while a line is on screen so
        // nobody has to chase their own hint down the walkway.
        if (!playerClose && !bubble.IsShowing)
            Patrol(dt);

        UpdateFacing(playerNear);
        Animate(dt, playerNear);
    }

    private bool PlayerWithin(float range)
    {
        Transform target = player;
        if (target == null && Camera.main != null)
            target = Camera.main.transform;

        if (target == null)
            return false;

        Vector3 offset = target.position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= range * range;
    }

    /// <summary>
    /// Walks straight to the next waypoint, pauses there, then turns around. Two
    /// points per route means the student paces one stretch of path instead of
    /// wandering, which keeps every step on the pavement.
    /// </summary>
    private void Patrol(float dt)
    {
        if (waitTimer > 0f)
        {
            waitTimer -= dt;
            return;
        }

        Vector3 target = route[routeTarget];
        Vector3 offset = target - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        if (distance <= ArriveDistance || distance < 0.0001f)
        {
            routeTarget += routeStep;
            if (routeTarget >= route.Length)
            {
                routeTarget = route.Length - 2;
                routeStep = -1;
            }
            else if (routeTarget < 0)
            {
                routeTarget = 1;
                routeStep = 1;
            }

            waitTimer = pauseSeconds;
            return;
        }

        Vector3 direction = offset / distance;
        float step = Mathf.Min(walkSpeed * dt, distance);
        transform.position += direction * step;

        facingDirection = direction;
        stride += step;
        walking = true;
    }

    /// <summary>
    /// Turns to the player when they are close, otherwise keeps the walk heading.
    /// The rotation is on the body root, never the host, so the speech bubble keeps
    /// its own upright orientation and the billboard stays stable.
    /// </summary>
    private void UpdateFacing(bool playerNear)
    {
        if (body == null)
            return;

        Vector3 lookDirection = facingDirection;

        if (playerNear)
        {
            Transform target = player;
            if (target == null && Camera.main != null)
                target = Camera.main.transform;

            if (target != null)
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.0001f)
                    lookDirection = toTarget.normalized;
            }
        }

        if (lookDirection.sqrMagnitude <= 0.0001f)
            return;

        Quaternion desired = Quaternion.LookRotation(lookDirection, Vector3.up);
        body.Root.rotation = Quaternion.Slerp(body.Root.rotation, desired,
            Mathf.Clamp01(TurnSpeed * Time.deltaTime));
    }

    /// <summary>
    /// Walk cycle blended against the idle. The stride is driven by distance
    /// actually travelled, not by a clock, so the feet never skate when the
    /// student is stopped or turning.
    /// </summary>
    private void Animate(float dt, bool playerNear)
    {
        if (body == null)
            return;

        walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1f : 0f, dt * 6f);

        float breath = Mathf.Sin(idlePhase * 1.05f) * 1.1f * (1f - walkBlend);
        float scan = Mathf.Sin(idlePhase * 0.31f) * 5f * (1f - walkBlend);
        float swing = Mathf.Sin(stride * Cadence) * 42f * walkBlend;

        body.LeftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
        body.RightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);

        body.LeftArm.localRotation = Quaternion.Euler(-swing * 0.75f + breath * 0.5f, 0f,
            -StudentRig.ArmRestAngle);
        body.RightArm.localRotation = Quaternion.Euler(swing * 0.75f - breath * 0.5f, 0f,
            StudentRig.ArmRestAngle);

        body.LeftElbow.localRotation = Quaternion.identity;
        body.RightElbow.localRotation = Quaternion.identity;

        body.Torso.localRotation = Quaternion.Euler(breath * 0.35f, 0f, 0f);
        body.Head.localRotation = Quaternion.Euler(-breath * 0.25f, scan, 0f);

        float bob = Mathf.Abs(Mathf.Sin(stride * Cadence)) * 0.04f * walkBlend;
        body.Root.localPosition = new Vector3(0f, bob, 0f);

        // Standing inches from the player looks wrong with a dead stare, so a
        // stopped student gets a small nod instead of a fixed head.
        if (playerNear && walkBlend < 0.05f)
            body.Head.localRotation = Quaternion.Euler(-2.5f + breath * 0.2f, scan * 0.35f, 0f);
    }

    public float DistanceTo(Vector3 point)
    {
        return Vector3.Distance(transform.position, point);
    }

    /// <summary>
    /// First press greets, every press after that hands out the next fact and
    /// wraps around, so a player can farm the same student for every hint.
    /// </summary>
    public void Talk()
    {
        string line;

        if (!greeted)
        {
            greeted = true;
            line = greeting;
        }
        else
        {
            line = facts[factIndex];
            factIndex = (factIndex + 1) % facts.Length;
        }

        ShowBubble(line);
    }

    public void HideBubble()
    {
        bubble.Hide();
    }

    /// <summary>
    /// A fresh run greets again and sends the student back to the start of its
    /// beat. The greeted flag survives a pause or a walk-off on purpose, so the
    /// hints cannot be farmed by stepping out of range.
    /// </summary>
    public void ResetConversation()
    {
        greeted = false;
        factIndex = 0;
        waitTimer = 0f;
        routeTarget = 1;
        routeStep = 1;
        walkBlend = 0f;
        stride = 0f;
        transform.position = route[0];
        HideBubble();
    }

    private void ShowBubble(string line)
    {
        bubble.Show(displayName, line);
    }
}
