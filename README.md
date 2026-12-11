# Virtual Campus Quest

A first-person 3D educational game built in Unity 6.3 LTS (6000.3.28f1) for the
IT316 final project. Explore a procedurally generated campus, clear five
subject challenges, then reach the Graduation Gate before the mission clock
runs out.

## How to run

1. Open the project folder in Unity Hub (Unity 6000.3.28f1).
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press Play. The game bootstraps itself at runtime — no scene wiring required.

The whole game (world, stations, UI, audio) is created at runtime by
`CampusQuestBootstrap` via `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]`,
so it also works from a clean build of the sample scene.

## Controls

| Input | Action |
|---|---|
| `W` `A` `S` `D` | Move |
| Mouse | Look around |
| `Left Shift` | Sprint |
| `Space` | Jump |
| `E` | Talk to the instructor / start the challenge / enter a station |
| `1` `2` `3` `4` | Answer A / B / C / D without the mouse |
| `V` | Toggle first-person / third-person view |
| `F` | National-anthem stance, hand over the heart (auto-switches to third person) |
| `G` | Play / stop Lupang Hinirang |
| `Middle Mouse` | Third person only: swing the camera around to the character's front |
| `Esc` | Pause / resume / close a challenge |

## Settings

`SETTINGS` opens the sound and display screen, from the main menu and from the
pause card, so the mix can be fixed mid-run:

- **MUSIC VOLUME** drives the campus theme and the menu theme together.
- **SOUND EFFECTS** is one master level for every cue: the interface click, the
  right and wrong stings, the victory fanfare, the time-up bell, both footsteps
  and the national anthem. Each cue keeps the balance it was mixed at, so turning
  the slider down keeps the mix intact instead of flattening it.
- **BRIGHTNESS** is a multiplier from 0.6 to 1.4 applied to the 3D view only.
  Below 1 a black tint dims the scene, above 1 a white tint lifts it, and the
  interface is drawn on top of the tint so the menus stay readable at either
  extreme.

All three apply immediately. `BACK` or `ESC` returns to whichever screen opened
it: the main menu, or the pause card.

## How to play

- The main menu keeps `START QUEST`. Pressing it opens the difficulty screen:
  `EASY` (8 minutes, warm-up questions), `MEDIUM` (6 minutes, standard
  questions) or `HARD` (4 minutes, trick questions). `BACK` or `ESC` returns to
  the menu. The tier also picks which question pool each station draws from, and
  the choice is shown on the HUD for the whole run.
- You spawn facing Ma'am Rivera, the instructor standing on the main walk. The
  run opens in a briefing: the mission clock is stopped and the stations are
  inactive, so you can walk the whole campus first and get your bearings.
- She asks whether you want to start. The first `E` asks the question, the
  second starts the clock. Walking away and coming back is allowed at any point
  before that second press.
- Follow the glowing beacons to the five station buildings around the plaza.
- Press `E` near a station to open its multiple-choice challenge. The clock
  keeps running while a challenge is open, and a live clock shows on the card.
- Five students patrol the paved walks, one per station: **Ate Joy**
  (Mathematics), **Kuya Aldrin** (Science), **Ate Liway** (Philippine History),
  **Kuya Marco** (Information Technology) and **Bea** (Environment). Press `E` to
  greet them, `E` again for a hint. **How much they give away follows the
  difficulty**: on easy they work the method out loud and come close to the
  answer, on medium they offer the rule and let you apply it, and on hard they
  only point at where to look — never the answer. Their greeting changes with
  the tier too, and Ma'am Rivera announces the policy in the briefing.
- Each station asks **three questions in a row**, and clearing all three clears
  that station. Each question is drawn from a pool of 15 for the chosen
  difficulty, with the options shuffled, so every run presents a different set.
- Answer correctly to score. A wrong answer costs 10 seconds but lets you retry
  the same question. Answers can be clicked, or picked with `1`-`4` for A-D.
- Clearing all five stations lights the gold Graduation Gate beacon.
- Walk through the gate to graduate. There is no key to press: the arch is a
  trigger, and crossing it with every station cleared ends the run.
- The mission clock is 480, 360 or 240 seconds depending on the difficulty. If
  it reaches zero, it is game over.
- Press `V` to switch views. Third-person shows a blocky avatar with a walk
  cycle that swings faster when you sprint and settles when you stand still.
- Press `F` to hold the national-anthem stance: right hand flat over the heart,
  left arm at the side, chin up, with a slow breath and a one-degree sway. The
  pose is solved once from three avatar-space points (shoulder, elbow, hand) in
  `NationalAnthem.cs` and held rather than looped, because a salute is a posture,
  not a cycle. It auto-switches to third person. Any movement input drops it.
  It is the player's avatar alone: the five students keep walking their beats.
- Press `G` to play Lupang Hinirang from `Assets/Resources/LupangHinira.mp3`.
  The recorded anthem is one-shot, not looped, and the procedural campus loop
  mutes itself for as long as the recording is sounding. `G` again stops it, and
  leaving the run, pausing or opening the menu stops it too. It works in free
  roam and during the run.
- In third person, click the middle mouse button to swing the camera to the
  character's front and inspect the uniform; click again to go back behind.
- **Five** students walk the paved walks, one per subject station: Ate Joy paces
  the west front walk outside the Library, Kuya Aldrin the east front walk by the
  Science Lab, Ate Liway the west crosswalk toward the History Hall, Kuya Marco
  the east crosswalk by the Computer Lab, and Bea the northern stretch of the main
  walk at the Eco Garden. Every waypoint sits inside a path slab, so a student is
  never standing on grass, and they stop walking when you come within about four
  metres. The first `E` gets a greeting in a speech bubble over their head; each
  later `E` hands out the next hint and wraps around. They wear the same SNSU polo
  as the player and only the face and hair differ, because the body is built by
  `StudentRig` for everyone.
  Bea is the exception below the waist: she wears the SNSU green skirt with bare
  legs and white ankle socks instead of the black trousers.
- Restarting a run resets the conversations and sends each student back to the
  start of their beat, so the greetings come back.

## Subject stations

| Building | Subject |
|---|---|
| Library | Math |
| Science Lab | Science |
| History Hall | Philippine History |
| Computer Lab | Information Technology |
| Eco Garden | Environment |

## Game states

`MainMenu` → `Difficulty` → `Briefing` → `Playing` ↔ `Challenge` / `Paused` →
`Graduation` → `Victory` or `GameOver`, with `Instructions` and `Options`
reachable from both the main menu and the pause card. State, timer, scoring and
transitions are
owned by `QuestGame`; other systems call into it rather than into each other.
`Briefing` is roam-only: `FirstPersonPlayer` runs, the clock does not, and
`NearestStation` is never consulted until the instructor starts the run.

`Graduation` is the nine-second party between the gate and the result card. The
clock and input are frozen, `FirstPersonPlayer.PlayGraduation` swaps the SNSU
uniform for the academic toga, forces third person and swings the camera to the
front, and `GraduationCelebration.Begin` pulls all five students and Ma'am Rivera
into an arc around the graduate. They pop in with a small overshoot, turn to face
the player, hop and clap in their own time, and throw both arms up in a V every
few seconds. Three confetti cannons fire three bursts each while a rain of
tumbling paper rectangles falls from above, and a ten-second generated crowd
applause plays under the victory chime. The whole party runs on unscaled time,
so it keeps going behind the result card; the card only appears when
`GraduationHold` runs out, and `ClearCelebration()` tears the party down and sends
everyone back to their post on restart or on the way to the main menu. The toga is
built once as a hidden child of the avatar (`GraduationGown`) and revealed with
`SetActive`, so nothing is re-instantiated mid-run and the animation references
survive the change.

## Systems

- `CampusQuestBootstrap` — runtime entry point; builds everything after scene load.
- `QuestGame` — state machine, mission clock, difficulty selection, challenge
  flow, scoring, win/lose.
- `DifficultyKit` — what a tier means: the clock (480 / 360 / 240 s), the HUD
  label and colour, and the menu blurb, all keyed in one place.
- `CampusWorld` — procedural campus ground, paths, buildings, signage, the
  fenced perimeter, the graduation gate and the planted eco garden.
- `ChallengeSystem` — three question tiers per subject, fifteen questions each,
  and `PoolFor(title, difficulty)` to hand a station the right one.
- `ChallengeStation` — station data, difficulty pool swap, a per-visit queue of
  three distinct questions, option shuffle, beacon, solved state.
- `FirstPersonPlayer` — character controller: WASD, mouse look, sprint, jump.
- `GraduationGown` — the academic toga (robe, gold trim, bell sleeves,
  mortarboard, cord and tassel) built on the avatar and revealed at the gate.
- `StudentRig` — the SNSU student built from primitives; `StudentLook` varies
  skin, hair, eyes and mouth, and optionally the shirt colours, a tie and a skirt,
  while the uniform cut stays identical for everyone.
- `CampusNpc` — five students, one per station, with greetings and per-difficulty
  hint lines in a world-space billboarded speech bubble.
- `InstructorNpc` — Ma'am Rivera, stationary on the main walk in a navy uniform
  and tie; asks the start question, then starts the mission clock.
- `SpeechBubble` — the shared world-space comic balloon (rounded panel, name,
  line, yaw billboard, timed fade) used by the students and the instructor.
- `GameUI` — main menu, instructions, HUD, challenge/feedback panels, pause and
  end screens (uGUI with `InputSystemUIInputModule`).
- `AudioKit` — procedurally generated ambience and sound effects, plus three
  recorded assets: `Resources/MenuTheme.mp3` (main-menu loop only),
  `Resources/CampusTheme.mp3` (background loop during a run) and
  `Resources/LupangHinira.mp3` (the national anthem on `G`). The menu loop stops
  the moment a run starts and comes back when you return to the menu.
- `ProceduralTexture` — bark grain and mottled leaf-block textures generated from
  seeded value noise at load; no image files ship for them.

## Trees

The six campus trees are Minecraft-style oaks, rebuilt from source each run:

- A single-log bark trunk with the crown sitting on top of it (1:11 trunk-to-
  crown width, matching the reference silhouette).
- The crown is a voxel grid: six stepped layers that widen at the bottom and
  taper upward, with two humps on top and a notch between them.
- Every leaf block is real geometry. Faces buried against a neighbouring block are
  dropped and the rest are merged into three meshes per tree (one per foliage
  tint), so ~430 blocks cost about 1.3k triangles and three draw calls.
- Blocks are drawn at 86% of the grid pitch, so the seams between them read the
  way stacked leaf blocks do instead of looking like one green mass.

## Gallery windows

Each building front carries a photo gallery where the glass window used to be:

- A charcoal mounting board with a thin white mat, both `0.14 m` proud of the wall.
- Nine photographic tiles on a single mesh, one per cell of the 3x3 collage in
  `Assets/Resources/CampusGallery.jpg`. The tiles are UV-mapped into the contact
  sheet, so the whole gallery costs one material and one draw call per window.
- Tiles are inset by half a texel at each edge so bilinear filtering never bleeds
  a neighbouring photo into the seam.
- A small emission on the material keeps the photos readable — the wall faces the
  plaza under a high sun and would otherwise sit in its own shade.
- If the jpg is missing, the panel falls back to the original blue window plate
  and logs a warning instead of showing a hole.

## Hidden side quest

Deliberately absent from HOW TO PLAY and from every other document in the game:

- Four paper notes sit on the back walls of the four school buildings. Each one is a
  `SideQuestScroll` with no marker, no arrow and no counter on the HUD.
- The fourth note spawns a violet portal on the main walk at `(0, 0, 3)`. Walking into
  it, or the trigger collider, calls `QuestGame.StartSideQuestVideo()`.
- The clip is `Assets/Resources/rikkyrold.mp4`, imported as a `VideoClip` and played
  into a `1280 x 720` RenderTexture on a full-screen `RawImage`. Loading through
  `Resources` matters: playing the file by URL is what used to fail here.
- The clip is imported with `importAudio: 0` in its `.meta`. The file's AAC track is
  what trips Windows Media Foundation (`0xc00d36e6`), so it is stripped at import and
  the player runs with `audioOutputMode = None`.
- The song is a second asset, not the clip's track: `Assets/Resources/RickRollTheme.mp3`,
  the first `17 s` of the same file with a `0.6 s` fade out, played by an `AudioSource`
  on the video panel. Picture and song start on the same `prepareCompleted` callback,
  so they stay locked without a hand-tuned offset. Its level is
  `MusicVolume / DefaultMusicVolume`, so the music slider drives it and nobody has to
  guess that a second audio path exists.
- The campus loop stops when the video starts. The card that follows only offers
  restart or menu, and both of those set music themselves.
- The video cuts at `17 s` on unscaled time, then the `SIDE QUEST COMPLETE` card
  offers PLAY AGAIN or MAIN MENU.
- If no frame arrives within `1.8 s` the player retries the other source once; at
  `4 s` it gives up and shows the card, so a dead clip can never leave the screen
  black or trap the player.

## Eco garden

A raised timber bed at the north end of the main walk holds a real soil surface,
not lawn:

- `6.2 m` timber rim with a `5.7 m` soil disc whose top sits at `y = 0.37`. Every
  plant is built upward from that height, so nothing is planted in mid-air.
- Five tilled furrows run between the four crop rows.
- Twenty planted crops, five per row: lettuce (outer leaves plus a pale heart),
  tomato (stem, crown, three fruit hung at the crown edge), cabbage (four leaves
  laid on the soil around a tight head), and chili (bush with two hanging pods).
- Two sunflowers at the back, `2.2 m` tall, with an eight-petal ring facing the
  walk so the head reads from the path.
- Crop foliage reuses the procedural leaf texture from `ProceduralTexture` at a
  tighter tiling, so the garden matches the trees without another asset.
- The sign hangs on a board carried by two posts standing on the lawn, with the
  label on two lines sized to fit the board — TextMesh has no autofit.

## Technical notes

- Input uses the Input System package directly (`Keyboard.current`,
  `Mouse.current`); the project's active input handler is the new Input System.
- Rendering uses URP/Lit materials with a Standard fallback.
- UI uses uGUI with a `CanvasScaler` tuned for 1920x1080.
- All geometry, UI and audio cues are generated in code. The only imported binary
  assets live in `Assets/Resources`: the Lupang Hinirang and campus theme
  recordings, plus the 3x3 collage used by the gallery windows.

## Submission checklist

- [x] Complete Unity source project (this folder)
- [ ] PowerPoint/Canva presentation
- [ ] 3–5 minute gameplay video

Deadline: December 14, 2026. Showcase: December 15–18, 2026.
