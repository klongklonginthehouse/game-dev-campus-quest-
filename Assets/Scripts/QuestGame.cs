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
    public enum State { MainMenu, Instructions, Briefing, Playing, Challenge, Paused, Graduation, Victory, GameOver }

    private const float MissionSeconds = 420f;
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
    private const float GraduationHold = 4f;

    private readonly List<ChallengeStation> stations = new();
    private readonly List<CampusNpc> npcs = new();

    private State state;
    private State instructionsReturn;
    private State pauseReturn = State.Playing;
    private float timeLeft = MissionSeconds;
    private float graduationTimer;
    private int solvedCount;
    private int score;
    private ChallengeStation activeStation;
    private FirstPersonPlayer player;
    private InstructorNpc instructor;
    private GameUI ui;
    private AudioKit audioKit;
    private Vector3 gatePosition;

    public State CurrentState => state;
    public int SolvedCount => solvedCount;
    public int TotalStations => stations.Count;
    public int Score => score;
    public float TimeLeft => timeLeft;
    public float MissionSecondsTotal => MissionSeconds;
    public IReadOnlyList<ChallengeStation> Stations => stations;
    public Vector3 GatePosition => gatePosition;
    public bool AllSolved => solvedCount >= stations.Count && stations.Count > 0;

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
                TryInteract();

            ui.UpdateHud(this, PromptForPlayer());
        }
        else if (state == State.Challenge)
        {
            ui.UpdateHudTimer(timeLeft);
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                CloseChallenge();
        }
        else if (state == State.Paused && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Resume();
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

        var nearest = NearestStation();
        if (nearest != null)
            return "Press E to enter " + nearest.Title;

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
        audioKit.PlayVictory();
        ui.UpdateHud(this, "Graduating...");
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
            activeStation.MarkSolved();
            solvedCount++;
            score += 100 + Mathf.RoundToInt(timeLeft * 0.1f);
            audioKit.PlayCorrect();
            ui.ShowFeedback(activeStation.Explanation, true, solvedCount, stations.Count, score);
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

    public void CloseChallenge()
    {
        if (state != State.Challenge)
            return;

        activeStation = null;
        ui.HideChallenge();
        state = State.Playing;
        SetCursor(false);
    }

    public void StartRun()
    {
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
        audioKit.PlayMusic();
        audioKit.StopMenuMusic();
        if (instructor != null)
            instructor.Greet();
    }

    /// <summary>Leaves the briefing and starts the mission clock.</summary>
    private void BeginMission()
    {
        if (state != State.Briefing)
            return;

        state = State.Playing;
        pauseReturn = State.Playing;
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
        state = State.MainMenu;
        Time.timeScale = 1f;
        audioKit.StopAnthem();
        audioKit.StopMusic();
        audioKit.PlayMenuMusic();
        ui.ShowMainMenu();
        SetCursor(true);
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
            audioKit.PlayWrong();
        }
        SetCursor(true);
        ui.ShowEnd(victory, score, solvedCount, stations.Count);
    }

    private void ResetRun()
    {
        timeLeft = MissionSeconds;
        solvedCount = 0;
        score = 0;
        activeStation = null;
        audioKit.StopAnthem();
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
