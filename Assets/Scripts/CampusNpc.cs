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
    private string[] greetings;
    private string[][] hints;
    private int factIndex;
    private bool greeted;

    // Which tier the run is on. The students are the difficulty dial the player
    // talks to: easy spells the method out, medium nudges, hard only points at
    // where to look. Set before the run starts and left alone until the next one.
    private QuestDifficulty difficulty = QuestDifficulty.Medium;

    /// <summary>
    /// One student's whole script: a greeting per tier plus the hints per tier.
    /// Kept as data so a new line is a string, not a branch inside Talk().
    /// </summary>
    private sealed class Dialogue
    {
        public string[] Greetings = new string[3];
        public string[][] Hints = new string[3][];
    }

    private StudentBody body;
    private Transform player;

    /// <summary>The rig, so the graduation celebration can pose the limbs.</summary>
    internal StudentBody Body => body;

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
    /// The five students, one per subject station. Each walks one arm of the
    /// paved network nearest the building they look after: Ate Joy the west
    /// front walk (Library), Kuya Aldrin the east front walk (Science Lab),
    /// Ate Liway the west crosswalk (History Hall), Kuya Marco the east
    /// crosswalk (Computer Lab), and Bea the northern main walk (Eco Garden).
    /// Every waypoint sits inside a path slab, so a student is never on grass.
    /// </summary>
    public static CampusNpc[] BuildAll(Transform parent)
    {
        var joy = Create(parent, "Ate Joy",
            new[] { new Vector3(-16f, 0.05f, -18f), new Vector3(-5f, 0.05f, -18f) },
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
            new Dialogue
            {
                Greetings = new[]
                {
                    "Hello! Ate Joy, library desk. Easy mode, so I can be generous — ask me anything.",
                    "Hello! I'm Ate Joy from the library desk. Need a hint before you answer?",
                    "Ate Joy, library desk. Hard mode, so I will only point at the method. Bring your own thinking."
                },
                Hints = new[]
                {
                    // Easy: the worked step, almost the answer.
                    new[]
                    {
                        "Easy mode: a percentage is a fraction of one hundred. 18 out of 20 — multiply both sides by five and you have 90 out of 100, so 90 percent.",
                        "Area is length times width, and the unit is squared. A 6 by 4 rectangle is 24 square centimetres. Whatever they give you, multiply, then square the unit.",
                        "A dozen is twelve and a score is twenty. If the clue says a dozen and a half, the answer is eighteen. Read the number words out loud before you click."
                    },

                    // Medium: the concept, no arithmetic.
                    new[]
                    {
                        "Did you know a percentage is just a fraction out of one hundred? 18 out of 20 is the same as 90 out of 100.",
                        "Area is length times width. If the sides are given in centimetres, the answer is in square centimetres.",
                        "Watch the wording. A dozen always means twelve, and the wrong choices usually sit right next to it."
                    },

                    // Hard: the method, never the number.
                    new[]
                    {
                        "Hard mode. I will point, not hand it over: look at what the question is measuring before you look at the numbers.",
                        "Two of those choices come from one wrong operation. Ask yourself which operation the clue actually names.",
                        "The unit tells you the family of the answer. If it ends in squared, nothing you got by adding can be right."
                    }
                }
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
            new Dialogue
            {
                Greetings = new[]
                {
                    "Kuya Marco, this lab is mine. Easy run? Good, I can spell these out for you.",
                    "Kuya Marco here, I keep this lab running. Ask me anything about the machines.",
                    "Marco. Hard tier — I will tell you where to look, not what to write."
                },
                Hints = new[]
                {
                    new[]
                    {
                        "Easy mode: RAM is Random Access Memory. The R is Random — not Read, not Rapid. That one letter is the whole question.",
                        "CPU is Central Processing Unit. Three words, in that order, and the P is Processing. Never Personal, never Program.",
                        "WWW is World Wide Web. World, Wide, Web — three W's for three words in that exact order. Nothing else goes in front."
                    },
                    new[]
                    {
                        "Did you know? RAM stands for Random Access Memory. It is the fast workspace a computer clears when you switch it off.",
                        "CPU is Central Processing Unit. The P is Processing, not Personal and not Program.",
                        "WWW is World Wide Web, three words in that exact order, with no extra letters."
                    },
                    new[]
                    {
                        "Hard mode: every acronym in the bank is expanded word for word. Read each choice literally and one will be wrong by a single letter.",
                        "If a choice adds a word that is not in the acronym, it is the trap. Count the letters before you count on the meaning.",
                        "Do not trust the longest or the shortest choice. Trust the expansion, word by word."
                    }
                }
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
            new Dialogue
            {
                Greetings = new[]
                {
                    "Hi! Bea from the Eco Garden. Easy mode — I can give you these straight, no riddles.",
                    "Hi! I'm Bea from the Eco Garden. Want a tip before you answer the garden question?",
                    "Bea, Eco Garden. Hard mode. I will nudge you, but the answer is yours to find."
                },
                Hints = new[]
                {
                    new[]
                    {
                        "Easy mode: the three R's go Reduce, Reuse, Recycle — in that order. Reduce is first and strongest, so the answer that avoided the waste wins.",
                        "A reusable bottle beats recycling a hundred plastic ones, every time. The best waste is the waste you never made.",
                        "Trees mainly take in carbon dioxide and give back oxygen. Shade is a bonus, not the job. If a choice says shade, it is the decoy."
                    },
                    new[]
                    {
                        "Did you know the 3R's go in order? Reduce first, then Reuse, then Recycle. Reduction always outranks recycling.",
                        "A reusable bottle beats recycling a hundred plastic ones, because the best waste is the waste never made.",
                        "Trees help mostly by absorbing carbon dioxide and giving oxygen back. Shade is the bonus, not the main job."
                    },
                    new[]
                    {
                        "Hard mode: order decides every 3R question. The best answer is the one that produced no rubbish in the first place.",
                        "Watch the choice that sounds green but still creates waste. Recycling is last in the chain, not first.",
                        "If two choices both look good, the one that acts earlier in the chain is the one they want."
                    }
                }
            });

        var aldrin = Create(parent, "Kuya Aldrin",
            new[] { new Vector3(6f, 0.05f, -18f), new Vector3(17f, 0.05f, -18f) },
            1.15f, 2.2f,
            new StudentLook
            {
                Skin = new Color(0.88f, 0.72f, 0.58f),
                SkinShade = new Color(0.77f, 0.61f, 0.48f),
                Hair = new Color(0.09f, 0.07f, 0.06f),
                Haircut = Haircut.ShortFringe,
                Eyes = EyeShape.Wide,
                Mouth = MouthShape.Open,
                Glasses = true
            },
            new Dialogue
            {
                Greetings = new[]
                {
                    "Kuya Aldrin, science lab. Easy mode — I will explain the whole thing, so lean on me.",
                    "Kuya Aldrin, science lab. Ask me about anything living, burning, freezing or falling.",
                    "Aldrin. Hard tier. I will name the family of the answer and nothing more."
                },
                Hints = new[]
                {
                    new[]
                    {
                        "Easy mode: birds lay eggs. A chicken is a bird — dogs, cats and cows are mammals and give birth instead. Pick the bird.",
                        "Water freezes at 0 degrees Celsius and boils at 100. Between those it stays liquid, so the answer is the number at the bottom of that range.",
                        "A natural light source makes its own light. The Sun does. The Moon only bounces sunlight back, and a shadow is the absence of light, not a source."
                    },
                    new[]
                    {
                        "H2O — two hydrogen and one oxygen. The little 2 counts the hydrogens, and the letter with no number is the single oxygen.",
                        "Gravity is the only force on that list that reaches across empty space. The rest need contact or a charge to do anything.",
                        "A liquid turning into a gas is evaporation. Condensation is the same trip run backwards, gas becoming liquid again."
                    },
                    new[]
                    {
                        "Hard mode: think about which part of the cell burns fuel to make ATP. The name they want is not the one that stores the DNA.",
                        "Newton's second law puts acceleration in the formula, not velocity. Look for the choice whose second word is the one that changes with force.",
                        "Neutral is the middle of the pH scale, not either end. Seven is the middle. Zero and fourteen are the extremes."
                    }
                }
            });

        var liway = Create(parent, "Ate Liway",
            new[] { new Vector3(-16f, 0.05f, 4f), new Vector3(-5f, 0.05f, 4f) },
            0.95f, 2.8f,
            new StudentLook
            {
                Skin = new Color(0.82f, 0.63f, 0.48f),
                SkinShade = new Color(0.71f, 0.52f, 0.39f),
                Hair = new Color(0.19f, 0.12f, 0.08f),
                Haircut = Haircut.SidePart,
                Eyes = EyeShape.Almond,
                Mouth = MouthShape.Smile,
                Glasses = false
            },
            new Dialogue
            {
                Greetings = new[]
                {
                    "Ate Liway, History Hall. Easy mode — dates, names, colours, I will hand them over.",
                    "Ate Liway from the History Hall. Need a date, a name or a colour before you answer?",
                    "Liway, History Hall. Hard tier — I will help you rule choices out, not pick one."
                },
                Hints = new[]
                {
                    new[]
                    {
                        "Easy mode: the capital is Manila, and it has been since the Spanish period. Cebu, Davao and Baguio are regional centres, not the capital.",
                        "Jose Rizal is on the one-peso coin, and he is also the national hero. That name will keep coming back in this station, so learn it once.",
                        "On the flag: blue is peace, red is war and courage, white is purity. Read which band the question names before you read the choices."
                    },
                    new[]
                    {
                        "Julian Felipe wrote the melody in 1898. Jose Palma wrote the lyrics later — two different people, and the question names the melody.",
                        "Kawit, Cavite, June 12, 1898. A year ending in 96 or 01 is a neighbouring event, not this one.",
                        "Bonifacio founded the Katipunan in 1892. La Liga Filipina was Rizal's, and it came just before."
                    },
                    new[]
                    {
                        "Hard mode: these dates cluster around the revolution. Biak-na-Bato sits between the outbreak and the declaration, so rule out both ends first.",
                        "Tydings-McDuffie set a ten-year transition under the Commonwealth. The number they want is the decade, not the year that followed it.",
                        "The Silangs belong to Ilocos. If a choice is a province famous for a different revolt, it is a decoy, not a location."
                    }
                }
            });

        return new[] { joy, aldrin, liway, marco, bea };
    }

    private static CampusNpc Create(Transform parent, string name, Vector3[] route,
        float walkSpeed, float pauseSeconds, StudentLook look, Dialogue dialogue)
    {
        var host = new GameObject("Student " + name);
        host.transform.SetParent(parent, false);
        host.transform.position = route[0];

        var npc = host.AddComponent<CampusNpc>();
        npc.displayName = name;
        npc.greetings = dialogue.Greetings;
        npc.hints = dialogue.Hints;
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
    /// The rotation is on the body root, never the host, so the speech bubble
    /// keeps its own upright orientation and the billboard stays stable.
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
    /// Picks which tier's script this student answers from. Called once when the
    /// run is set up, before the player can reach anyone, so the greeting the
    /// player hears already matches the clock they picked.
    /// </summary>
    public void SetDifficulty(QuestDifficulty tier)
    {
        difficulty = tier;
        greeted = false;
        factIndex = 0;
        HideBubble();
    }

    /// <summary>
    /// First press greets, every press after that hands out the next hint for the
    /// current tier and wraps around, so a player can farm the same student for
    /// every hint they have.
    /// </summary>
    public void Talk()
    {
        int tier = Mathf.Clamp((int)difficulty, 0, 2);
        string[] lines = hints != null ? hints[tier] : null;
        if (lines == null || lines.Length == 0)
            return;

        string line;

        if (!greeted)
        {
            greeted = true;
            line = greetings != null && greetings.Length > tier
                ? greetings[tier]
                : "Hi, I'm " + displayName + ".";
        }
        else
        {
            line = lines[factIndex];
            factIndex = (factIndex + 1) % lines.Length;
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
