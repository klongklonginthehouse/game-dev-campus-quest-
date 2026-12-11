# Defense Guide — Virtual Campus Quest

Everything you need in front of the panel: the pitch, every component explained,
the numbers to memorize, the questions you will actually get asked, and a demo
order that cannot blow up on you.

---

## 1. The 45-second opening

Say it once, in this order, and then stop talking and let them ask.

> "Virtual Campus Quest is a first-person 3D campus game built in Unity. The
> player walks a school campus, clears five learning stations — Math, Science,
> Philippine History, Information Technology and Environment — and reaches the
> graduation gate before the clock runs out. There are three difficulties, and
> the difficulty changes both the timer and the *kind* of question you get: Easy
> asks you to work the arithmetic out loud, Medium gives you the rule, Hard only
> points at the method. Everything in the world — the buildings, the students,
> the trees, the grass, the interface, the sound effects — is generated in code.
> The only imported files are three music tracks."

That last sentence is your strongest card. Play it early.

---

## 2. The one answer that wins the defense

**"Why does everything generate in code instead of using imported assets?"**

Do not answer this with "we didn't have assets." Answer it with engineering.

> "Because a runtime-built world has no asset dependency chain to break. There is
> no `.meta` GUID to corrupt, no prefab missing its material, no scene file with a
> broken reference after a merge. `CampusQuestBootstrap` builds the entire playable
> scene from an empty Unity template scene on load. That means the project opens
> and runs on any machine with Unity installed, and the file that defines a
> building is the same file that describes its dimensions, its collider and its
> sign — so they can never disagree."

Supporting facts:

- 24 C# scripts, about 10,400 lines, zero imported 3D models, zero imported
  textures, zero hand-authored scene YAML.
- `CampusWorld.cs` is 1,520 lines and builds the entire campus from primitives at
  true walking scale.
- Textures are generated from a seeded value-noise function (`ProceduralTexture`),
  then cached and shared — six trees draw from two bark materials and three
  foliage variants, which costs a few hundred kilobytes instead of thirty
  duplicate materials.

That "cache and share" line is what separates this from a toy. Say it.

---

## 3. Every component, and what to say about it

Group them when you present. Nobody wants 24 script names read out loud.

### Group A — The skeleton

| File | Lines | What it does |
|---|---|---|
| `CampusQuestBootstrap.cs` | 17 | One `[RuntimeInitializeOnLoadMethod]`. Runs after scene load, builds everything. No scene wiring. |
| `QuestGame.cs` | 692 | The brain. Owns state, the mission clock, challenge flow, scoring, win/lose. Every other system calls *it*, never each other. |
| `DifficultyKit.cs` | 58 | One place that defines what "Easy / Medium / Hard" means, so the menu button, the HUD label and the question pool can never disagree. |

**Say:** "`QuestGame` is a state machine — MainMenu, Difficulty, Briefing, Playing,
Challenge, Paused, Graduation, Victory, GameOver. Other systems never talk to each
other; they call into `QuestGame`. That one rule is why adding a feature never
broke a different feature."

**If asked why: `Briefing` exists** — that state is roam-only. The player walks
the campus with the clock frozen, and the timer only starts when they go back and
tell the instructor. That is what stops the game from opening with a countdown
already running over someone who has not read the controls yet.

### Group B — The world

| File | Lines | What it does |
|---|---|---|
| `CampusWorld.cs` | 1,520 | The whole campus: four buildings, five stations, the fountain, the gate, the garden, the fence, the lamp posts. Also the pavement map. |
| `GrassGround.cs` | 426 | Two fixes for a lawn that looked like wet plastic: a matte material with a generated tileable grass texture + matching normal map, and a few thousand real 3D blade tufts scattered over it. |
| `StylizedTree.cs` | 377 | Low-poly trees with meshes built in code and cached per style, so every tree of one kind shares one mesh. |
| `ProceduralTexture.cs` | 242 | Seeded value-noise textures for bark and foliage. Built once, cached, shared. |
| `FountainWater.cs` | 138 | Animates only the water parts it finds by name — curtains fall, jet bobs, splash rings breathe. Geometry, not shader. |
| `GardenInsects.cs` | 619 | Bees and butterflies. One manager object moves the entire swarm, so it is a single `Update` call and a few dozen tiny objects with no colliders and no shadows. |
| `PortalEffect.cs` | 57 | The violet side-quest portal. |

**Say about the fountain:** "It is moving geometry, not a scrolling texture,
because at camera distance in a recorded video a thin scrolling texture reads as
nothing and slow geometry motion reads as water."

**Say about the insects:** "One `Update`, not eighty. The swarm costs one call."

### Group C — The player

| File | Lines | What it does |
|---|---|---|
| `FirstPersonPlayer.cs` | 385 | Movement, jump, both camera modes, camera collision, footsteps, the graduation pose trigger. |
| `StudentRig.cs` | 514 | The blocky avatar itself — same rig for the player and every NPC. |
| `NationalAnthem.cs` | 121 | The anthem stance, solved once from three points and held. |
| `GraduationGown.cs` | 133 | The toga, built once as a hidden child and revealed with `SetActive`. |

**Numbers to quote:** walk 5.5 m/s, sprint 8.5 m/s, jump 1.15 m, gravity −22 m/s²,
eye height 1.62 m, third-person distance 4.5 m with a 0.22 m collision sphere.

**Say about the camera:** "Third person casts a sphere backwards from the pivot and
pulls in over 0.02 seconds when something is in the way, then pulls back out over
0.10 seconds. Asymmetric on purpose — snapping out is fine, snapping *in* is what
makes a camera feel like it is fighting you."

**Say about the toga:** "It is built once at load, parented to the avatar and
switched off. The reveal is a `SetActive`, not a rig rebuild — so there is no
re-instantiation and no lost animation reference mid-frame."

**Say about the anthem:** "No animation clip. The pose is solved once from
shoulder, elbow and hand, then held. Only breathing and a one-degree sway change
per frame, because a salute is a posture, not a cycle."

### Group D — The learning content

| File | Lines | What it does |
|---|---|---|
| `ChallengeSystem.cs` | 478 | All 75 questions — five subjects × three tiers × five each. |
| `ChallengeStation.cs` | 1,837 | One station: its data, solved state, and the pulsing in-world beacon. |

**Numbers to quote:**

- 5 subjects × 3 tiers × 5 questions = **75 questions**.
- Each station draws **3 distinct** questions per visit using a partial
  Fisher–Yates shuffle, so a station can never repeat itself inside one run, and
  the order is fresh between runs.
- 15 questions asked per run (3 × 5 stations).

**This is the answer to "is it actually educational?"** Say:

> "The difficulty is not a timer multiplier. Each tier asks a different *kind* of
> question on the same topic. Easy works the arithmetic out loud. Medium states the
> rule. Hard points at the method and never gives you the number. So a player who
> switches from Easy to Hard is not getting less time to do the same work — they
> are being asked to think one level higher."

Have one example ready per subject. Open `ChallengeSystem.cs` and read the Easy and
Hard version of the same subject before the defense so you can recite one pair.

### Group E — The people

| File | Lines | What it does |
|---|---|---|
| `CampusNpc.cs` | 515 | Student who walks a fixed beat, stops when you get close, turns, and gives a greeting then rotating hints. |
| `InstructorNpc.cs` | 208 | Ma'am Rivera. Stationary, gates the mission. First `E` asks the question, second `E` starts the clock. |
| `SpeechBubble.cs` | 203 | The comic balloon — world-space uGUI canvas that yaws to face the camera and fades itself. |

**Say about NPCs:** "Patrol routes are authored as straight runs down the middle of
the walkways, so a student is always standing on pavement and never cuts across the
lawn. They are not pathfinding — the route *is* the path."

**Say about hints:** "The hints scale with the tier you picked. Easy spells the
work out, Hard refuses to. That is why there are 9 hint lines per student instead of
one generic line."

**Say about the instructor:** "She exists to solve a design problem: the game must
not start a countdown on someone who has not read the controls yet. Two `E` presses,
two different meanings, so the choice to start is deliberate."

### Group F — Interface and audio

| File | Lines | What it does |
|---|---|---|
| `GameUI.cs` | 859 | Built at runtime with uGUI: main menu, difficulty, instructions/settings, HUD, challenge card, pause, endings, the side-quest video panel. |
| `AudioKit.cs` | 362 | Every cue. Three recorded tracks plus synthesized interface sounds and the ambience bed. |
| `BeaconGlow.cs` | 212 | The station beacon glow — eleven small transparent quads, no lights and no particle systems. |

**Say about the UI:** "Built from code at runtime with uGUI and
`InputSystemUIInputModule`, so the empty template scene needs no canvas wiring at
all."

**Say about the beacon:** "Eleven quads per beacon, using a generated radial
gradient and the always-included `Sprites/Default` shader. No lights, no particle
systems — a whole effect for eleven small transparent quads."

**Say about audio:** "Three recorded tracks: campus theme for the run, menu theme
for the main menu only, Lupang Hinirang on `G`. Everything else — clicks, right and
wrong stings, victory, the time-up bell, footsteps — is synthesized at load. And
the settings screen has three independent controls: music volume, sound-effects
volume as one master, and brightness as a canvas overlay, reachable from the main
menu *and* the pause card."

### Group G — The payoff

| File | Lines | What it does |
|---|---|---|
| `GraduationCelebration.cs` | 449 | The party at the gate. |
| `SideQuestScroll.cs` | 24 | The hidden note. |

**Say about the celebration:** "Three confetti cannons fire three bursts each while
a rain of tumbling paper falls from above, ten seconds of generated crowd applause
plays under the victory chime, and all six characters pop into an arc around the
player. The whole thing runs on unscaled time, so it keeps going behind the result
card even though the game freezes the clock. That is the detail people notice
without knowing why."

**Say about the side quest:** "Four paper notes on the back walls of four buildings.
Never mentioned in HOW TO PLAY, no marker, no tutorial. Collect all four and a
violet portal spawns. It exists to reward the player who actually explores instead
of beelining the objectives."

---

## 4. Numbers sheet — memorize these

| Thing | Value |
|---|---|
| Stations | 5 |
| Students | 5 (one per station) |
| Total questions | 75 (5 subjects × 3 tiers × 5) |
| Questions per station per run | 3 |
| Questions asked per run | 15 |
| Easy clock | 480 s (8 min) |
| Medium clock | 360 s (6 min) |
| Hard clock | 240 s (4 min) |
| Score per correct answer | `100 + round(timeLeft × 0.1)` |
| Wrong answer cost | 10 seconds |
| Graduation hold | 9 seconds |
| Hidden notes | 4 |
| Side-quest video | cut at 17 s |
| Scripts / lines | 24 / ~10,400 |

**The scoring formula is a design decision, not a number.** If asked:

> "Score is 100 flat plus a tenth of the seconds you had left. So answering fast
> earns more than answering slow, but the flat 100 dominates — a player who
> struggles but finishes can still beat someone who raced and got things wrong.
> Those are the two things we wanted to reward."

---

## 5. Questions you will actually get

**"So is this a game or a learning app?"**
> "A game with the learning as the obstacle. If the questions were removed there
> would be no game left, and that is the test — the content is the gameplay, not a
> pop quiz bolted onto a walk."

**"How did you test it?"**
> "Compile-clean plus playtests by hand, and we deliberately broke it in specific
> ways to check that it fails safely — a wrong answer costs time instead of closing
> the card, the timer keeps running while a question is open so you cannot pause to
> think, and closing all the menus returns to exactly the state that opened them."

**"What happens if the player fails?"**
> "Time runs out and they get a game-over card with the sting that goes with it.
> Restart resets everything in one place — `ResetRun` puts the player back at spawn,
> resets the clock, clears the score, re-draws three fresh questions for every
> station, re-enables the four hidden notes and deletes the portal, and resets every
> NPC's conversation. Nothing is left half-finished between runs."

**"Why five stations and not ten?"**
> "Five subjects is one per core subject, and each station is a real landmark on the
> campus, so the player learns the space at the same time as the content. Ten
> stations would have meant either a bigger campus than we could fill with detail,
> or doubling landmarks up."

**"What is the hardest technical thing in here?"**
> Pick one and commit. Best candidates, in order:
> 1. The NPC hint system — 45 authored hint lines, tiered by difficulty, indexed by
>    `(int)QuestDifficulty`, with dialogue as data instead of branching code.
> 2. The runtime world builder — 1,520 lines that lay out a campus at true walking
>    scale with the pavement matched to the collider footprint.
> 3. The graduation celebration — six characters repositioned relative to the
>    camera each frame until it settles, three particle systems, generated applause
>    on unscaled time.

**"What would you do differently?"**
> Have an answer ready and make it *specific and technical*, not "more time."
> Good ones: "The NPC movement is `transform.position` writes with no pathfinding —
> it works because the routes are straight lines down the middle of pavement, but it
> is the first thing I would replace if routes ever had a corner in them." Or:
> "Questions are authored in C# arrays. It works and it is fast, but it means a new
> question needs a recompile — JSON in `StreamingAssets` would have let the teacher
> add content without touching the build."

**"Could a teacher add their own questions?"**
> Answer honestly: "Not without touching the code today — the pool is a C# array
> per subject and tier. The structure is already right for it though: a pool is just
> a list of prompt / options / correct index / explanation, so it is a data-loading
> change, not an architecture change."

**"How big is the build?"**
> Have this number ready. Check `Build` output before the defense.

**"Who did what?"**
> Have the four-way split memorized and rehearsed. See section 8.

---

## 6. Demo order that cannot blow up

Do it in this order. Every step is reversible and nothing starts a timer you did not
ask for.

1. **Main menu.** Move the mouse slowly over each button. Open **SETTINGS** from the
   main menu, nudge all three sliders, go back. This proves settings returns to the
   screen that opened it.
2. **START QUEST → Medium.** Point at the three clocks as you hover them.
3. **Spawn.** Stand still. Let them read the HUD. Then walk to Ma'am Rivera.
4. **First `E`** — the question bubble. **Second `E`** — the clock starts. Say
   "that is the only way the timer starts."
5. **One station, full.** Answer one clearly correct, one deliberately wrong (call
   out "-10 seconds" as it happens), then the third, then **FINISH**. This is the
   whole loop in 40 seconds.
6. **`V`** — third person, walk a stride. **`F`** — the anthem stance, hold 6
   seconds so the breath reads. Middle mouse — front view.
7. **Talk to a student twice.** The second press is the hint. Say "the hint you get
   depends on the tier you picked."
8. **Cleared gate** — the toga, then the party. Let the confetti run.
9. **Side quest** if time allows: one note, then say "there are four, I will not
   spoil where the others are."

### Failure recovery

- **Game crashes / Unity hangs:** you have the recorded gameplay video. Say "I have
  a recording of this exact run" and play it. Do not debug live.
- **Question looks wrong:** do not apologize for the content. Say "that is the Hard
  tier — it deliberately does not give you the number."
- **A student clips something:** "NPCs have no colliders — they move by writing
  transform position, so any clipping is purely visual and cannot affect the
  player." That is true and it is a calm answer.
- **Clock runs out mid-demo:** "Good, that is the fail state" and then restart. Never
  look flustered at your own game.

---

## 7. Weak spots — and the honest framing

Know these so nobody can ambush you with them.

| Weak spot | How to field it |
|---|---|
| Questions live in C# arrays | "Deliberate for v1 — it is fast and impossible to mis-load. Making it data-driven is a loading change, not a redesign." |
| No pathfinding for NPCs | "The routes are straight runs down paved walks. Pathfinding would be more engineering for a worse result here." |
| NPCs have no colliders | "They are pure visual agents. Nothing they do can affect the player's physics." |
| One NPC per station, not a crowd | "One is enough to give a hint and a face to the station. Five stations, five people you can name." |
| The confetti shader | Only if it comes up, and only if you saw it fail: "It needs `Sprites/Default` in Always Included Shaders for a built player." |
| Timer during a question | If someone calls it unfair: "It is intentional. Otherwise the card becomes a free pause and the timer means nothing." |

---

## 8. Four members — the split

Fill in the names and rehearsed one-liners. Every member must be able to answer
follow-ups on *their* area and hand off cleanly on someone else's.

| Member | Owns | One-liner |
|---|---|---|
| Jave Gajelloma | `QuestGame` state machine, `DifficultyKit`, scoring, the run loop | "I own the state machine and the clock — the game loop, the difficulty tiers and the scoring." |
| [MEMBER 2] | `CampusWorld`, `GrassGround`, `StylizedTree`, `ProceduralTexture` | "I built the campus and everything that fills it, all from primitives at walking scale." |
| [MEMBER 3] | `ChallengeSystem`, `ChallengeStation`, the 75 questions, `GameUI` | "I wrote the content and the interface — every question and every screen." |
| [MEMBER 4] | `FirstPersonPlayer`, `StudentRig`, `CampusNpc`, `InstructorNpc`, `GraduationCelebration` | "I own everything that moves: the player, the camera, the NPCs and the graduation party." |

**Handoff rule:** if a question lands on someone else's system, answer with the name
of the file and the design reason, then pass it: "the beacon glow is `BeaconGlow`,
eleven quads per beacon — [name] can go deeper on that."

Never say "I did not work on that." Say "that one is [name]'s."

---

## 9. The close

End on the party, not on a slide.

> "The last thing is the one nobody asks for and everybody remembers — you clear
> five stations, walk through the gate, and the whole class teleports in around you
> with confetti and applause while the result card lands. That is the difference
> between a demo and a game."
