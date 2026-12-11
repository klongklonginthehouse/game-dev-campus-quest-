using UnityEngine;

/// <summary>
/// The faculty member who stands at the mouth of the main walk, right in front
/// of the spawn point, and gates the mission. She never walks: the whole point
/// of the briefing is that the player can roam the campus with the clock frozen,
/// and the only way to start the timer is to come back and tell her so.
///
/// Two presses of E do two different things. The first one asks the question and
/// leaves the clock alone. The second one returns true from <see cref="TalkOrStart"/>,
/// which is the game's cue to leave the briefing and begin the run. Resetting a
/// run puts her back to the un-asked state.
/// </summary>
public sealed class InstructorNpc : MonoBehaviour
{
    /// <summary>Matches the students and the stations so every prompt agrees.</summary>
    public const float TalkRadius = 3.4f;

    private const float BubbleHeight = 2.26f;

    // Standing still still needs to look alive, so the pose breathes and drifts
    // a little and the head tracks the player inside this range.
    private const float FaceRange = 8f;
    private const float TurnSpeed = 2.6f;

    private static readonly Color Navy = new Color(0.10f, 0.16f, 0.32f);
    private static readonly Color NavyShade = new Color(0.07f, 0.11f, 0.23f);

    private string displayName;
    private StudentBody body;
    private SpeechBubble bubble;

    /// <summary>The rig, so the graduation celebration can pose the limbs.</summary>
    internal StudentBody Body => body;

    private Transform player;
    private Quaternion restRotation;
    private bool asked;
    private float idlePhase;

    // She is the one who sets expectations before the clock starts, so she is
    // also the one who tells the player how generous the students will be.
    private QuestDifficulty difficulty = QuestDifficulty.Medium;

    public string DisplayName => displayName;

    /// <summary>True once she has asked the question and is waiting on a confirm.</summary>
    public bool HasAsked => asked;

    // ------------------------------------------------------------------
    // Placement
    // ------------------------------------------------------------------

    /// <summary>
    /// Builds her on the centre line of the main walk a couple of metres in
    /// front of the spawn point, facing back down the path so she is looking at
    /// the player the moment the run starts.
    /// </summary>
    public static InstructorNpc Build(Transform parent)
    {
        var host = new GameObject("Instructor Rivera");
        host.transform.SetParent(parent, false);
        host.transform.position = new Vector3(0f, 0.05f, 0.7f);

        var npc = host.AddComponent<InstructorNpc>();
        npc.displayName = "Ma'am Rivera";

        npc.player = Object.FindFirstObjectByType<FirstPersonPlayer>() is FirstPersonPlayer found
            ? found.transform
            : null;

        npc.body = StudentRig.Build(host.transform, "Body", new StudentLook
        {
            Skin = new Color(0.79f, 0.60f, 0.46f),
            SkinShade = new Color(0.68f, 0.50f, 0.37f),

            // Greying side part and a low bun: reads as faculty at a glance
            // without needing a second mesh or a separate rig.
            Hair = new Color(0.22f, 0.20f, 0.19f),
            Haircut = Haircut.Bun,
            Eyes = EyeShape.Almond,
            Mouth = MouthShape.Neutral,
            Glasses = true,

            Shirt = Navy,
            ShirtShade = NavyShade,
            Tie = true
        });

        // The rig faces +Z; she looks back down the walk toward the spawn.
        npc.restRotation = Quaternion.Euler(0f, 180f, 0f);
        npc.body.Root.localRotation = npc.restRotation;

        npc.bubble = SpeechBubble.Create(host.transform, new Vector3(0f, BubbleHeight, 0f));
        return npc;
    }

    // ------------------------------------------------------------------
    // Behaviour
    // ------------------------------------------------------------------

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || body == null)
            return;

        idlePhase += dt;

        TurnToPlayer();

        float breath = Mathf.Sin(idlePhase * 0.95f);
        float settle = Mathf.Sin(idlePhase * 0.43f);

        // Hands stay loosely together in front: a small forward lean on both
        // shoulders and a little inward roll, breathing against it.
        body.LeftArm.localRotation = Quaternion.Euler(-7f + breath * 0.9f, 0f,
            -StudentRig.ArmRestAngle - 3f);
        body.RightArm.localRotation = Quaternion.Euler(-7f - breath * 0.9f, 0f,
            StudentRig.ArmRestAngle + 3f);

        body.LeftElbow.localRotation = Quaternion.Euler(-9f, 0f, -6f);
        body.RightElbow.localRotation = Quaternion.Euler(-9f, 0f, 6f);

        body.LeftLeg.localRotation = Quaternion.identity;
        body.RightLeg.localRotation = Quaternion.identity;

        body.Torso.localRotation = Quaternion.Euler(breath * 0.45f, settle * 1.6f, 0f);
        body.Head.localRotation = Quaternion.Euler(2f + breath * 0.5f, settle * 3.2f, 0f);
    }

    private void TurnToPlayer()
    {
        Transform target = player;
        if (target == null && Camera.main != null)
            target = Camera.main.transform;

        if (target == null)
            return;

        Vector3 offset = target.position - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > FaceRange * FaceRange || offset.sqrMagnitude < 0.0001f)
        {
            // Out of range she drifts back to her post facing, which is also how
            // she recovers her bearing after a ceremony turns her to the flag.
            body.Root.rotation = Quaternion.Slerp(body.Root.rotation, restRotation,
                Mathf.Clamp01(TurnSpeed * 0.5f * Time.deltaTime));
            return;
        }

        Quaternion desired = Quaternion.LookRotation(offset.normalized, Vector3.up);
        body.Root.rotation = Quaternion.Slerp(body.Root.rotation, desired,
            Mathf.Clamp01(TurnSpeed * Time.deltaTime));
    }

    public float DistanceTo(Vector3 point)
    {
        return Vector3.Distance(transform.position, point);
    }

    /// <summary>
    /// Sets which tier she is briefing, and puts her back to un-asked so the
    /// question is asked once more for this run. The student hint policy below
    /// follows from the same value.
    /// </summary>
    public void SetDifficulty(QuestDifficulty tier)
    {
        difficulty = tier;
        asked = false;
        HideBubble();
    }

    /// <summary>
    /// What the students will and will not give away at this tier. Said out loud
    /// in the briefing so the player is never surprised by how blunt or how coy
    /// Ate Joy turns out to be.
    /// </summary>
    private string HintPolicy()
    {
        switch (difficulty)
        {
            case QuestDifficulty.Easy:
                return "On easy the students are generous: they will walk you through the method and "
                    + "come close to telling you the answer. Use them.";
            case QuestDifficulty.Hard:
                return "On hard the students only point. They will tell you where to look, never what to "
                    + "write, so do not expect the answer out of them.";
            default:
                return "On medium the students nudge: a rule here, a definition there, enough to check "
                    + "your thinking but not to replace it.";
        }
    }

    /// <summary>
    /// The line she opens the briefing with, so the player knows the clock is
    /// frozen before they wander off. Shown automatically when the run starts.
    /// </summary>
    public void Greet()
    {
        bubble.Show(displayName,
            "Welcome to SNSU! You are on "
            + DifficultyKit.LabelFor(difficulty)
            + ", so the clock has not started yet. Walk the campus and get your bearings, then come "
            + "back and tell me you are ready. " + HintPolicy());
    }

    /// <summary>
    /// One press asks, the next press starts. Returns false on the question and
    /// true once the player has confirmed, which is the game's signal to run
    /// <c>BeginMission</c>.
    /// </summary>
    public bool TalkOrStart()
    {
        if (!asked)
        {
            asked = true;
            bubble.Show(displayName,
                "Ready for the SNSU Campus Challenge on "
                + DifficultyKit.LabelFor(difficulty)
                + "? Five stations, a clock that only runs once I say go, and a wrong answer costs you "
                + "ten seconds. Press E once more to start.");
            return false;
        }

        bubble.Hide();
        return true;
    }

    public void HideBubble()
    {
        bubble.Hide();
    }

    /// <summary>
    /// Back to un-asked for a fresh run: the question has to be asked again, and
    /// she returns to her original facing so she is not left staring at wherever
    /// the last run ended.
    /// </summary>
    public void ResetConversation()
    {
        asked = false;
        idlePhase = 0f;
        HideBubble();
        if (body != null)
            body.Root.localRotation = restRotation;
    }
}
