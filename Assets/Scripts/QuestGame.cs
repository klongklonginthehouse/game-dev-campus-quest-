using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns game state, the mission clock, challenge flow and screen transitions.
/// All other systems talk to this object rather than to each other.
/// </summary>
public sealed class QuestGame : MonoBehaviour
{
    public enum State { MainMenu, Difficulty, Instructions, Options, Briefing, Playing, Challenge, Paused, Graduation, Victory, GameOver }

    private const float WrongAnswerPenalty = 10f;
    private const float GateRadius = 4.5f;

    // Arch geometry of the gate the finish has to detect. A plain radius check
    // fires three metres short of the arch; these three numbers describe the
    // actual opening, so the win only lands once the player is under the beam.
    private const float GateHalfWidth = 2.15f;
    private const float GateCrossDepth = 0.35f;
    private const float GateBehindDepth = 2.5f;

    // How long the toga is held on screen before the result card comes up. Four
    // seconds is long enough to walk the eye over the whole outfit: robe, trim,
    // sleeves, mortarboard, tassel.
    private const float GraduationHold = 9f;

    private readonly List<ChallengeStation> stations = new();
    private readonly List<CampusNpc> npcs = new();

    private State state;
    private State instructionsReturn;
    private State optionsReturn;
    private State pauseReturn = State.Playing;

    // Hidden side quest: four paper notes on the back walls of the four
    // buildings. Not listed in HOW TO PLAY. Portal spawns on the fourth find.
    private int sideQuestScrolls;
    private const int SideQuestTotal = 4;
    private bool sideQuestPortalSpawned;
    private bool sideQuestVideoPlaying;
    private float sideQuestVideoTimer;
    private const float SideQuestVideoLength = 17f;
    private bool sideQuestVideoFrameSeen;
    private bool sideQuestVideoFallbackTried;
    private QuestDifficulty difficulty = QuestDifficulty.Medium;
    private float timeLeft;
    private float graduationTimer;
    private int solvedCount;
    private int score;
    private ChallengeStation activeStation;

    // True between a correct answer and the CONTINUE press that carries the card
    // on to the station's next question.
    private bool advancePending;
    private FirstPersonPlayer player;
    private InstructorNpc instructor;
    private GraduationCelebration celebration;
    private GameUI ui;
    private AudioKit audioKit;
    private Vector3 gatePosition;

    public State CurrentState => state;
    public int SolvedCount => solvedCount;
    public int TotalStations => stations.Count;
    public int Score => score;
    public float TimeLeft => timeLeft;
    public float MissionSecondsTotal => DifficultyKit.SecondsFor(difficulty);
    public QuestDifficulty Difficulty => difficulty;
    public string DifficultyLabel => DifficultyKit.LabelFor(difficulty);
    public IReadOnlyList<ChallengeStation> Stations => stations;
    public Vector3 GatePosition => gatePosition;
    public bool AllSolved => solvedCount >= stations.Count && stations.Count > 0;

    /// <summary>Sound kit, for systems that need a cue without owning one.</summary>
    public AudioKit Audio => audioKit;

    public void Initialize()
    {
        var world = CampusWorld.Build(transform);
        gatePosition = world.GatePosition;

        audioKit = gameObject.AddComponent<AudioKit>();
        audioKit.Initialize();

        player = FirstPersonPlayer.Create(this, CampusWorld.SpawnPoint);
        instructor = InstructorNpc.Build(transform);
        stations.AddRange(ChallengeSystem.BuildStations(transform));
        npcs.AddRange(CampusNpc.BuildAll(transform));

        ui = GameUI.Create(this, audioKit);
        ResetRun();
        ShowMainMenu();
    }

    private void Update()
    {
        if (sideQuestVideoPlaying)
        {
            sideQuestVideoTimer += Time.unscaledDeltaTime;

            if (!sideQuestVideoFrameSeen && ui.SideQuestVideoHasFrames)
                sideQuestVideoFrameSeen = true;

            // A player that decodes nothing would leave the screen black for the
            // whole seventeen seconds. One retry on the other source, then skip the
            // clip outright so the side quest still finishes.
            if (!sideQuestVideoFrameSeen)
            {
                if (sideQuestVideoTimer >= 4f)
                {
                    Debug.LogWarning("[SideQuest] no video frames after 4 s, skipping the clip.");
                    StopSideQuestVideo();
                    return;
                }

                if (sideQuestVideoTimer >= 1.8f && !sideQuestVideoFallbackTried)
                {
                    sideQuestVideoFallbackTried = true;
                    ui.RetrySideQuestVideo();
                }
            }

            if (sideQuestVideoTimer >= SideQuestVideoLength)
                StopSideQuestVideo();
            return;
        }

        var keyboard = Keyboard.current;

        // The mission clock keeps running while a challenge card is open.
        if (state == State.Playing || state == State.Challenge)
        {
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 0f;
                EndRun(false);
                return;
            }
        }

        if (state == State.Difficulty)
        {
            // The tier picker is a menu screen, not part of the run: ESC backs out
            // to the main menu instead of pausing anything.
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                CloseDifficulty();
            return;
        }

        if (state == State.Options)
        {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                CloseOptions();
            return;
        }

        if (state == State.Graduation)
        {
            // Frozen clock, frozen input, fixed camera: the reveal gets its moment
            // before the result card lands.
            graduationTimer -= Time.deltaTime;
            if (graduationTimer <= 0f)
                EndRun(true);
            return;
        }

        if (state == State.Briefing)
        {
            // Briefing is roam-only: no clock, no stations, just the walk back
            // to the instructor when the player has seen enough.
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Pause();
                return;
            }

            if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
                audioKit.ToggleAnthem();

            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                TryInteract();

            ui.UpdateBriefingHud(PromptForPlayer());
        }
        else if (state == State.Playing)
        {
            // Walking through the arch finishes the quest. No prompt, no key: the
            // gate is a trigger, which is how the assignment's "reach the
            // graduation gate" objective reads.
            if (AllSolved && ThroughGate())
            {
                BeginGraduation();
                return;
            }

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Pause();
                return;
            }

            if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
                audioKit.ToggleAnthem();

            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                if (!TryCollectNearbyScroll())
                    TryInteract();
            }

            ui.UpdateHud(this, PromptForPlayer());
        }
        else if (state == State.Challenge)
        {
            ui.UpdateHudTimer(timeLeft);
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                    CloseChallenge();
                else
                    ReadAnswerKeys();
            }
        }
        else if (state == State.Paused && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Resume();
        }
    }

    /// <summary>
    /// Digits 1-4 pick an answer, so the challenge card is playable without
    /// leaving the mouse parked over a button. Bounded by the live option count
    /// because the pools are not all four-wide.
    /// </summary>
    private void ReadAnswerKeys()
    {
        if (activeStation == null || activeStation.Options == null)
            return;

        var keys = Keyboard.current;
        if (keys == null)
            return;

        int options = activeStation.Options.Length;
        var digits = new[]
        {
            keys.digit1Key, keys.digit2Key, keys.digit3Key, keys.digit4Key,
        };

        for (int i = 0; i < digits.Length && i < options; i++)
        {
            if (!digits[i].wasPressedThisFrame)
                continue;

            SubmitAnswer(i);
            return;
        }
    }

    private string PromptForPlayer()
    {
        if (state == State.Briefing)
        {
            if (instructor == null)
                return "Explore the campus before the challenge begins";

            if (instructor.DistanceTo(player.transform.position) <= CampusNpc.TalkRadius)
            {
                return instructor.HasAsked
                    ? "Press E to start the SNSU Campus Challenge"
                    : "Press E to talk to " + instructor.DisplayName;
            }

            return "Free roam: the clock is stopped. Report to " + instructor.DisplayName
                + " on the main walk when you are ready";
        }

        if (AllSolved)
        {
            float gateDistance = Vector3.Distance(player.transform.position, gatePosition);
            if (gateDistance <= GateRadius)
                return "Walk through the Graduation Gate to graduate";
            return "All challenges cleared! Follow the gold beacon to the Graduation Gate";
        }

        var neighbour = NearestNpc();
        if (neighbour != null)
            return "Press E to talk to " + neighbour.DisplayName;

        // Hidden side quest: a subtle prompt only when standing next to a note.
        foreach (var s in FindObjectsOfType<SideQuestScroll>())
        {
            if (s.collected)
                continue;
            if (Vector3.Distance(player.transform.position, s.transform.position) <= 2.2f)
                return "Press E to pick up a hidden note";
        }

        var nearest = NearestStation();
        if (nearest != null)
        {
            if (nearest.AnsweredCount > 0)
                return "Press E to continue " + nearest.Title + "  ("
                    + nearest.QuestionNumber + " of " + ChallengeStation.QuestionsPerStation + ")";
            return "Press E to enter " + nearest.Title;
        }

        return "Explore the campus. Find the glowing stations and press E to learn";
    }

    private CampusNpc NearestNpc()
    {
        CampusNpc best = null;
        float bestDistance = CampusNpc.TalkRadius;
        Vector3 position = player.transform.position;

        for (int i = 0; i < npcs.Count; i++)
        {
            var npc = npcs[i];
            float distance = npc.DistanceTo(position);
            if (distance <= bestDistance)
            {
                best = npc;
                bestDistance = distance;
            }
        }

        return best;
    }

    private ChallengeStation NearestStation()
    {
        ChallengeStation best = null;
        float bestDistance = float.MaxValue;
        Vector3 position = player.transform.position;

        for (int i = 0; i < stations.Count; i++)
        {
            var station = stations[i];
            if (station.IsSolved)
                continue;

            float distance = Vector3.Distance(position, station.transform.position);
            if (distance <= station.InteractionRadius && distance < bestDistance)
            {
                best = station;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>
    /// True once the player is standing in the opening and has crossed the plane
    /// the gate posts stand on. The distance test alone would fire while they were
    /// still three metres short, which reads as a win before the arch.
    /// </summary>
    private bool ThroughGate()
    {
        Vector3 offset = player.transform.position - gatePosition;
        return Mathf.Abs(offset.x) <= GateHalfWidth
            && offset.z <= GateCrossDepth
            && offset.z >= -GateBehindDepth;
    }

    /// <summary>
    /// Fires the moment the player walks through the gate with every station
    /// cleared. The clock and movement stop, the toga goes on, and the result
    /// card lands a beat later so the change is seen before the score.
    /// </summary>
    private void BeginGraduation()
    {
        if (state != State.Playing)
            return;

        state = State.Graduation;
        graduationTimer = GraduationHold;
        HideBubbles();
        player.PlayGraduation();
        celebration = GraduationCelebration.Begin(player.transform, npcs, instructor, gatePosition);
        audioKit.PlayVictory();
        ui.UpdateHud(this, "Graduating...");
    }

    /// <summary>
    /// Tears the party down and puts every student back on their beat. Called
    /// before a run resets and before the menu opens, so the confetti and the
    /// crowd never leak into the next state.
    /// </summary>
    private void ClearCelebration()
    {
        if (celebration == null)
            return;

        celebration.Stop();
        celebration = null;
    }

    private void TryInteract()
    {
        if (state == State.Briefing)
        {
            if (instructor == null
                || instructor.DistanceTo(player.transform.position) > CampusNpc.TalkRadius)
                return;

            audioKit.PlayClick();
            if (instructor.TalkOrStart())
                BeginMission();
            return;
        }

        var neighbour = NearestNpc();
        if (neighbour != null)
        {
            neighbour.Talk();
            audioKit.PlayClick();
            return;
        }

        var station = NearestStation();
        if (station == null)
            return;

        activeStation = station;
        state = State.Challenge;
        ui.ShowChallenge(station);
        SetCursor(true);
        audioKit.PlayClick();
    }

    public void SubmitAnswer(int choice)
    {
        if (state != State.Challenge || activeStation == null)
            return;

        if (activeStation.IsCorrect(choice))
        {
            // Each station asks three questions. The station only counts as
            // cleared on the third correct answer, so the HUD counter and the
            // gate check stay a count of stations, not of questions.
            bool cleared = activeStation.AnswerCorrect();
            advancePending = !cleared;
            score += 100 + Mathf.RoundToInt(timeLeft * 0.1f);
            audioKit.PlayCorrect();

            if (cleared)
            {
                solvedCount++;
                ui.ShowFeedback(activeStation.Explanation, true, solvedCount, stations.Count, score);
            }
            else
            {
                ui.ShowFeedback("Correct. Question " + (activeStation.QuestionNumber + 1)
                    + " of " + ChallengeStation.QuestionsPerStation + " is next.",
                    true, solvedCount, stations.Count, score);
            }
        }
        else
        {
            timeLeft = Mathf.Max(0f, timeLeft - WrongAnswerPenalty);
            audioKit.PlayWrong();
            ui.ShowFeedback("Not quite. That costs you 10 seconds. Read the clue once more and try another answer.",
                false, solvedCount, stations.Count, score);
            ui.UpdateHudTimer(timeLeft);
            if (timeLeft <= 0f)
                EndRun(false);
        }
    }

    /// <summary>
    /// The CONTINUE button on the challenge card. A correct answer that was not
    /// the station's last one moves the card on to the next question; anything
    /// else closes the card and puts the player back on the campus.
    /// </summary>
    public void ContinueChallenge()
    {
        if (state != State.Challenge)
            return;

        if (advancePending && activeStation != null && !activeStation.IsSolved)
        {
            advancePending = false;
            activeStation.NextQuestion();
            ui.RefreshChallenge(activeStation);
            return;
        }

        CloseChallenge();
    }

    public void CloseChallenge()
    {
        if (state != State.Challenge)
            return;

        advancePending = false;
        activeStation = null;
        ui.HideChallenge();
        state = State.Playing;
        SetCursor(false);
    }

    public void StartRun()
    {
        StartRun(difficulty);
    }

    /// <summary>
    /// Starts a run at the tier picked on the main menu. The station pools are
    /// swapped before the reset, so every station already holds a question from
    /// the right tier by the time the briefing opens.
    /// </summary>
    public void StartRun(QuestDifficulty tier)
    {
        difficulty = tier;
        ApplyDifficulty();
        ResetRun();

        // The run opens in a briefing, not on the clock: the player is free to
        // walk the campus and nothing is timed until the instructor says go.
        state = State.Briefing;
        pauseReturn = State.Briefing;
        ui.ShowGameplay();
        ui.UpdateBriefingHud(PromptForPlayer());
        SetCursor(false);
        Time.timeScale = 1f;
        audioKit.PlayClick();
        audioKit.StopAnthem();
        audioKit.PlayMusic();
        audioKit.StopMenuMusic();
        if (instructor != null)
            instructor.Greet();
    }

    private void ApplyDifficulty()
    {
        for (int i = 0; i < stations.Count; i++)
            stations[i].SetPool(ChallengeSystem.PoolFor(stations[i].Title, difficulty));

        // The students are the second half of the dial: their hints and their
        // greeting change with the tier, so easy actually feels easier than hard
        // beyond just the clock and the question bank.
        for (int i = 0; i < npcs.Count; i++)
            npcs[i].SetDifficulty(difficulty);

        if (instructor != null)
            instructor.SetDifficulty(difficulty);
    }

    /// <summary>Leaves the briefing and starts the mission clock.</summary>
    private void BeginMission()
    {
        if (state != State.Briefing)
            return;

        state = State.Playing;
        pauseReturn = State.Playing;
        Time.timeScale = 1f;
        if (instructor != null)
            instructor.HideBubble();
        ui.ResetHud();
        ui.UpdateHud(this, PromptForPlayer());
    }

    public void Pause()
    {
        if (state != State.Playing && state != State.Briefing)
            return;

        pauseReturn = state;
        state = State.Paused;
        Time.timeScale = 0f;
        // The anthem lives on its own source, so freezing time does not silence
        // it; a recording over the pause card would fight the interface clicks.
        audioKit.StopAnthem();
        HideBubbles();
        ui.ShowPause();
        SetCursor(true);
    }

    public void Resume()
    {
        if (state != State.Paused)
            return;

        Time.timeScale = 1f;
        state = pauseReturn;
        ui.HidePause();
        SetCursor(false);
    }

    public void OpenInstructions()
    {
        if (state == State.Instructions)
            return;

        instructionsReturn = state;
        state = State.Instructions;
        ui.ShowInstructions();
        SetCursor(true);
    }

    public void CloseInstructions()
    {
        if (state != State.Instructions)
            return;

        state = instructionsReturn;
        if (state == State.Paused)
            ui.ShowPause();
        else
            ui.ShowMainMenu();
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        StartRun();
    }

    public void ShowMainMenu()
    {
        ClearCelebration();
        state = State.MainMenu;
        Time.timeScale = 1f;
        audioKit.StopAnthem();
        audioKit.StopMusic();
        audioKit.PlayMenuMusic();
        ui.ShowMainMenu();
        SetCursor(true);
    }

    /// <summary>Second menu screen: the three tiers, reached from START QUEST.</summary>
    public void OpenDifficulty()
    {
        if (state != State.MainMenu)
            return;

        state = State.Difficulty;
        audioKit.PlayClick();
        ui.ShowDifficulty();
    }

    public void CloseDifficulty()
    {
        if (state != State.Difficulty)
            return;

        audioKit.PlayClick();
        ShowMainMenu();
    }

    /// <summary>
    /// Sound and display settings. Reachable from the main menu and from the
    /// pause card, so the mix can be fixed mid-run; the clock stays frozen
    /// either way because the run is already paused when it opens.
    /// </summary>
    public void OpenOptions()
    {
        if (state != State.MainMenu && state != State.Paused)
            return;

        optionsReturn = state;
        state = State.Options;
        audioKit.PlayClick();
        ui.ShowOptions();
        SetCursor(true);
    }

    public void CloseOptions()
    {
        if (state != State.Options)
            return;

        audioKit.PlayClick();
        state = optionsReturn;
        if (state == State.Paused)
            ui.ShowPause();
        else
            ShowMainMenu();
    }

    public void CollectSideQuestScroll()
    {
        sideQuestScrolls++;
        audioKit.PlayClick();
        if (sideQuestScrolls >= SideQuestTotal && !sideQuestPortalSpawned)
        {
            sideQuestPortalSpawned = true;
            CampusWorld.SpawnPortal(new Vector3(0f, 0f, 3f));
        }
    }

    public void StartSideQuestVideo()
    {
        if (sideQuestVideoPlaying)
            return;
        sideQuestVideoPlaying = true;
        sideQuestVideoTimer = 0f;
        sideQuestVideoFrameSeen = false;
        sideQuestVideoFallbackTried = false;
        // Deliberately not Time.timeScale = 0. The VideoPlayer renders on its own
        // clock, and a frozen game timeline is one way to end up with a prepared
        // clip that never puts out a frame. The player is frozen instead, and the
        // mission clock already stops because Update returns above.
        if (player != null)
            player.enabled = false;
        // The campus loop would sit under the song like a second radio. It comes
        // back with the next run; the card that follows this offers only restart
        // or menu, and both of those set music themselves.
        audioKit.StopMusic();
        SetCursor(true);
        ui.ShowSideQuestVideo();
    }

    private void StopSideQuestVideo()
    {
        sideQuestVideoPlaying = false;
        Time.timeScale = 1f;
        if (player != null)
            player.enabled = true;
        ui.HideSideQuestVideo();
        ui.ShowSideQuestPlayAgain();
    }

    private bool TryCollectNearbyScroll()
    {
        foreach (var s in FindObjectsOfType<SideQuestScroll>())
        {
            if (s.collected)
                continue;
            if (Vector3.Distance(player.transform.position, s.transform.position) <= 2.2f)
            {
                s.TryCollect();
                return true;
            }
        }
        return false;
    }

    public void ResetSideQuest()
    {
        sideQuestScrolls = 0;
        sideQuestPortalSpawned = false;
        sideQuestVideoPlaying = false;
        sideQuestVideoTimer = 0f;
    }
    private void EndRun(bool victory)
    {
        // A win that already started with the graduation chime must not fire a
        // second one when the result card lands.
        bool alreadyCelebrated = state == State.Graduation;

        state = victory ? State.Victory : State.GameOver;
        Time.timeScale = 0f;
        audioKit.StopAnthem();
        audioKit.StopMusic();
        HideBubbles();
        if (victory)
        {
            if (!alreadyCelebrated)
                audioKit.PlayVictory();
        }
        else
        {
            audioKit.PlayGameOver();
        }
        SetCursor(true);
        ui.ShowEnd(victory, score, solvedCount, stations.Count);
    }

    private void ResetRun()
    {
        ClearCelebration();
        // A run that was interrupted while the video owned the screen has to come
        // back with the player component switched on and the timeline running.
        if (player != null)
            player.enabled = true;
        Time.timeScale = 1f;
        timeLeft = DifficultyKit.SecondsFor(difficulty);
        solvedCount = 0;
        score = 0;
        activeStation = null;
        ResetSideQuest();
        // Re-enable any scrolls/portal from a previous run.
        foreach (var s in FindObjectsOfType<SideQuestScroll>())
        {
            s.collected = false;
            s.gameObject.SetActive(true);
        }
        // Remove any portal from a previous run.
        var portal = GameObject.Find("Side Quest Portal");
        if (portal != null)
            Object.Destroy(portal);
        for (int i = 0; i < stations.Count; i++)
        {
            stations[i].ResetStation();
            stations[i].SelectQuestion();
        }

        player.ResetToSpawn(CampusWorld.SpawnPoint);

        for (int i = 0; i < npcs.Count; i++)
            npcs[i].ResetConversation();

        if (instructor != null)
            instructor.ResetConversation();

        ui.ResetHud();
    }

    private void HideBubbles()
    {
        for (int i = 0; i < npcs.Count; i++)
            npcs[i].HideBubble();
        if (instructor != null)
            instructor.HideBubble();
    }

    private static void SetCursor(bool visible)
    {
        Cursor.visible = visible;
        Cursor.lockState = visible ? CursorLockMode.None : CursorLockMode.Locked;
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (SceneManager.GetActiveScene().isLoaded)
        {
            // Nothing to unload; kept explicit so restart policy stays local to this class.
        }
    }
}
