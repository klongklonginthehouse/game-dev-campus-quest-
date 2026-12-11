using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Screen stack for menu, instructions, HUD, challenges, pause and endings.
/// Built at runtime from uGUI so the empty template needs no scene wiring.
/// </summary>
public sealed class GameUI : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.05f, 0.07f, 0.12f, 0.96f);
    private static readonly Color CardColor = new Color(0.10f, 0.14f, 0.21f, 0.97f);
    private static readonly Color ButtonColor = new Color(0.18f, 0.42f, 0.62f, 1f);
    private static readonly Color TextColor = new Color(0.94f, 0.95f, 0.97f, 1f);
    private static readonly Color GoldColor = new Color(1f, 0.86f, 0.38f, 1f);

    // Brightness is a multiplier on the rendered image. 0.6 is dim enough to
    // matter without hiding the campus; 1.4 lifts a dark monitor without
    // washing the interface out, because the tint sits under every panel.
    private const float MinBrightness = 0.6f;
    private const float MaxBrightness = 1.4f;

    private QuestGame game;
    private AudioKit sfx;
    private Font font;
    private Canvas canvas;

    private GameObject mainPanel;
    private GameObject difficultyPanel;
    private GameObject instructionsPanel;
    private GameObject optionsPanel;
    private GameObject hudPanel;
    private GameObject challengePanel;
    private GameObject pausePanel;
    private GameObject endPanel;

    private Text hudObjectives;
    private Text hudScore;
    private Text hudTimer;
    private Text hudDifficulty;
    private Text promptText;
    private Text challengeTitle;
    private Text challengeSubject;
    private Text challengePrompt;
    private Text challengeFeedback;
    private Text challengeTimer;
    private Button continueButton;
    private Text continueLabel;    private Text endTitle;
    private Text endBody;
    private Button[] optionButtons = Array.Empty<Button>();
    private Button startButton;
    private Button easyButton;
    private Button resumeButton;
    private Slider optionsMusicSlider;
    private Slider optionsEffectsSlider;
    private Slider brightnessSlider;

    // Hidden side-quest video (Rick Roll, 17 s) + the pop-up that follows it.
    private const string SideQuestVideoResource = "rikkyrold";
    private const string SideQuestVideoFile = "rikkyrold.mp4";
    private const string SideQuestVideoTrack = "RickRollTheme";
    private GameObject sideQuestVideoPanel;
    private RawImage sideQuestVideoImage;
    private VideoPlayer sideQuestVideoPlayer;
    private RenderTexture sideQuestRenderTexture;
    private AudioSource sideQuestVideoAudio;
    private GameObject sideQuestPlayAgainPanel;
    private bool sideQuestVideoFromFile;

    // Full-screen tint that dims or lifts the whole 3D view. It is the first
    // child of the canvas, so every panel draws over it and the brightness
    // control never washes out the interface it lives in.
    private Image brightnessOverlay;
    private float brightness = 1f;

    private string lastHudKey = string.Empty;

    public static GameUI Create(QuestGame game, AudioKit sfx)
    {
        var host = new GameObject("Game UI");
        var ui = host.AddComponent<GameUI>();
        ui.game = game;
        ui.sfx = sfx;
        ui.Build();
        return ui;
    }

    private void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        if (EventSystem.current == null)
        {
            var eventHost = new GameObject("EventSystem");
            eventHost.AddComponent<EventSystem>();
            eventHost.AddComponent<InputSystemUIInputModule>();
        }

        // Built before any panel so it sits at index 0 and renders behind them.
        // Fill() skips the Image when alpha is zero, so the component is added by
        // hand and simply starts fully transparent.
        var overlay = Fill("Brightness", canvas.transform, new Color(0f, 0f, 0f, 0f));
        brightnessOverlay = overlay.gameObject.AddComponent<Image>();
        brightnessOverlay.color = new Color(0f, 0f, 0f, 0f);
        brightnessOverlay.raycastTarget = false;

        BuildMainMenu();
        BuildDifficulty();
        BuildInstructions();
        BuildOptions();
        BuildHud();
        BuildChallenge();
        BuildPause();
        BuildEnd();
        BuildSideQuestVideo();
        BuildSideQuestPlayAgain();

        HideAll();
    }

    private void BuildMainMenu()
    {
        mainPanel = Fill("Main Menu", canvas.transform, PanelColor).gameObject;
        TextArea("Title", mainPanel.transform, "VIRTUAL CAMPUS QUEST", 74, TextAnchor.MiddleCenter,
            GoldColor, new Vector2(0.5f, 0.5f), new Vector2(1300f, 150f), new Vector2(0f, 270f), FontStyle.Bold);
        TextArea("Subtitle", mainPanel.transform,
            "Explore the school. Clear five learning challenges. Reach the Graduation Gate before time runs out.",
            28, TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.5f),
            new Vector2(1200f, 90f), new Vector2(0f, 155f));

        startButton = ButtonArea("Start Quest", mainPanel.transform, "START QUEST",
            new Vector2(0f, 20f), new Vector2(360f, 72f), ButtonColor, () => game.OpenDifficulty());
        ButtonArea("Settings", mainPanel.transform, "SETTINGS",
            new Vector2(0f, -68f), new Vector2(360f, 72f), new Color(0.20f, 0.34f, 0.46f, 1f),
            () => game.OpenOptions());
        ButtonArea("How To Play", mainPanel.transform, "HOW TO PLAY",
            new Vector2(0f, -156f), new Vector2(360f, 72f), new Color(0.22f, 0.30f, 0.42f, 1f),
            () => game.OpenInstructions());
        ButtonArea("Quit", mainPanel.transform, "QUIT GAME",
            new Vector2(0f, -244f), new Vector2(360f, 72f), new Color(0.28f, 0.20f, 0.24f, 1f), QuitGame);

        TextArea("Credits", mainPanel.transform, "A 3D educational quest built in Unity 6.3",
            20, TextAnchor.MiddleCenter, new Color(0.65f, 0.70f, 0.78f, 1f),
            new Vector2(0.5f, 0f), new Vector2(900f, 50f), new Vector2(0f, 34f));
    }

    private void BuildDifficulty()
    {
        difficultyPanel = Fill("Difficulty", canvas.transform, PanelColor).gameObject;
        TextArea("Title", difficultyPanel.transform, "CHOOSE YOUR DIFFICULTY", 58,
            TextAnchor.MiddleCenter, GoldColor, new Vector2(0.5f, 0.5f), new Vector2(1100f, 100f),
            new Vector2(0f, 290f), FontStyle.Bold);
        TextArea("Subtitle", difficultyPanel.transform,
            "The tier sets both the clock and the questions waiting at every station.",
            26, TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.5f),
            new Vector2(1100f, 70f), new Vector2(0f, 210f));

        // One button per tier, each carrying its own clock. The choice is made
        // here and only here: the instructor's first E starts whatever was picked.
        easyButton = ButtonArea("Easy", difficultyPanel.transform, "EASY\n8 MINUTES",
            new Vector2(-340f, 60f), new Vector2(300f, 100f),
            new Color(0.16f, 0.48f, 0.28f, 1f), () => game.StartRun(QuestDifficulty.Easy));
        ButtonArea("Medium", difficultyPanel.transform, "MEDIUM\n6 MINUTES",
            new Vector2(0f, 60f), new Vector2(300f, 100f),
            new Color(0.52f, 0.42f, 0.14f, 1f), () => game.StartRun(QuestDifficulty.Medium));
        ButtonArea("Hard", difficultyPanel.transform, "HARD\n4 MINUTES",
            new Vector2(340f, 60f), new Vector2(300f, 100f),
            new Color(0.46f, 0.18f, 0.18f, 1f), () => game.StartRun(QuestDifficulty.Hard));

        TextArea("Easy Blurb", difficultyPanel.transform, "Warm-up questions", 19, TextAnchor.MiddleCenter,
            new Color(0.70f, 0.86f, 0.74f, 1f), new Vector2(0.5f, 0.5f), new Vector2(300f, 40f),
            new Vector2(-340f, -8f));
        TextArea("Medium Blurb", difficultyPanel.transform, "Standard questions", 19, TextAnchor.MiddleCenter,
            new Color(0.88f, 0.82f, 0.62f, 1f), new Vector2(0.5f, 0.5f), new Vector2(300f, 40f),
            new Vector2(0f, -8f));
        TextArea("Hard Blurb", difficultyPanel.transform, "Trick questions", 19, TextAnchor.MiddleCenter,
            new Color(0.90f, 0.70f, 0.68f, 1f), new Vector2(0.5f, 0.5f), new Vector2(300f, 40f),
            new Vector2(340f, -8f));

        ButtonArea("Back", difficultyPanel.transform, "BACK", new Vector2(0f, -230f),
            new Vector2(260f, 64f), ButtonColor, () => game.CloseDifficulty());
    }

    private void BuildInstructions()
    {
        instructionsPanel = Fill("Instructions", canvas.transform, PanelColor).gameObject;
        TextArea("Title", instructionsPanel.transform, "HOW TO PLAY", 58, TextAnchor.MiddleCenter,
            GoldColor, new Vector2(0.5f, 0.5f), new Vector2(1000f, 100f), new Vector2(0f, 330f), FontStyle.Bold);

        string guide =
            "<b>MISSION</b>\n" +
            "Five glowing stations are placed around the campus: Library, Science Lab, History Hall,\n" +
            "Computer Lab and Eco Garden. Each station asks three questions in a row, and clearing\n" +
            "all three clears the station. Clear all five, then walk through the Graduation Gate.\n\n" +
            "<b>DIFFICULTY</b>\n" +
            "EASY - warm-up questions and 8 minutes on the clock.\n" +
            "MEDIUM - standard questions and 6 minutes on the clock.\n" +
            "HARD - trick questions and 4 minutes on the clock.\n\n" +
            "<b>CONTROLS</b>\n" +
            "W A S D  -  Move        SHIFT  -  Sprint        SPACE  -  Jump\n" +
            "MOUSE  -  Look around        E  -  Talk to a student / enter a station\n" +
            "1 2 3 4  -  Pick answer A B C D        V  -  Toggle first / third person view\n" +
            "F  -  Stand at attention        ESC  -  Pause or close a challenge\n" +
            "G  -  Play / stop Lupang Hinirang        MIDDLE MOUSE  -  Camera to the character's front\n\n" +
            "<b>SCORING</b>\n" +
            "Each correct answer is worth 100 points plus a time bonus. A wrong answer costs 10 seconds,\n" +
            "and the clock keeps running while a question is open.\n\n" +
            "<b>TIPS</b>\n" +
            "Five students patrol the paths, one per station: Ate Joy (Math), Kuya Aldrin (Science), Ate Liway (History), Kuya Marco (IT), Bea (Environment). Press E twice for hints — how much they give away follows the difficulty you picked.\n" +
            "The gold beacons are visible from the main walk. Use the building signs as landmarks.\n" +
            "Press F to hold the national-anthem stance, right hand flat over the heart — your avatar's salute alone. Press G to play or stop Lupang Hinirang; the campus loop mutes itself for as long as the recording sounds.\n" +
            "Pause any time with ESC if you need a breather.";

        // The guide is 26 lines and used to overflow its 620-tall box, so the
        // last TIPS lines ran straight through the BACK button. Smaller type,
        // tighter leading, and a box pinned from the top keeps the copy inside
        // its own space; the button then has clear pavement underneath it.
        var guideText = TextArea("Guide", instructionsPanel.transform, guide, 22, TextAnchor.UpperLeft,
            TextColor, new Vector2(0.5f, 0.5f), new Vector2(1250f, 680f), new Vector2(0f, -90f));
        guideText.lineSpacing = 0.94f;

        ButtonArea("Back", instructionsPanel.transform, "BACK", new Vector2(0f, -455f),
            new Vector2(260f, 62f), ButtonColor, () => game.CloseInstructions());
    }

    /// <summary>
    /// Sound and display settings, reachable from the main menu and from the
    /// pause card. One screen for both, so the mix is set the same way whether
    /// the player is between runs or mid-quest.
    /// </summary>
    private void BuildOptions()
    {
        optionsPanel = Fill("Settings", canvas.transform, PanelColor).gameObject;
        TextArea("Title", optionsPanel.transform, "SETTINGS", 58, TextAnchor.MiddleCenter,
            GoldColor, new Vector2(0.5f, 0.5f), new Vector2(900f, 100f), new Vector2(0f, 250f),
            FontStyle.Bold);
        TextArea("Subtitle", optionsPanel.transform,
            "Sound and display. Everything applies immediately, in the menu and during a run.",
            24, TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.5f),
            new Vector2(1000f, 60f), new Vector2(0f, 180f));

        TextArea("MusicLabel", optionsPanel.transform, "MUSIC VOLUME", 22, TextAnchor.MiddleCenter,
            TextColor, new Vector2(0.5f, 0.5f), new Vector2(420f, 30f), new Vector2(0f, 112f),
            FontStyle.Bold);
        optionsMusicSlider = SliderArea("MusicVolume", optionsPanel.transform, new Vector2(0f, 76f),
            new Vector2(420f, 26f), sfx != null ? sfx.MusicVolume : AudioKit.DefaultMusicVolume,
            new UnityEngine.Events.UnityAction<float>((v) => sfx.SetMusicVolume(v)));

        // Cues get their own level so a player who wants the music loud can keep
        // the click and the time-up bell quiet, or the reverse. They share one
        // master in AudioKit, so this is a single slider, not one per cue.
        TextArea("EffectsLabel", optionsPanel.transform, "SOUND EFFECTS", 22, TextAnchor.MiddleCenter,
            TextColor, new Vector2(0.5f, 0.5f), new Vector2(420f, 30f), new Vector2(0f, 24f),
            FontStyle.Bold);
        optionsEffectsSlider = SliderArea("EffectsVolume", optionsPanel.transform,
            new Vector2(0f, -12f), new Vector2(420f, 26f),
            sfx != null ? sfx.EffectsVolume : AudioKit.DefaultEffectsVolume,
            new UnityEngine.Events.UnityAction<float>((v) => sfx.SetEffectsVolume(v)));

        TextArea("BrightnessLabel", optionsPanel.transform, "BRIGHTNESS", 22, TextAnchor.MiddleCenter,
            TextColor, new Vector2(0.5f, 0.5f), new Vector2(420f, 30f), new Vector2(0f, -64f),
            FontStyle.Bold);
        brightnessSlider = SliderArea("Brightness", optionsPanel.transform, new Vector2(0f, -100f),
            new Vector2(420f, 26f), Mathf.InverseLerp(MinBrightness, MaxBrightness, brightness),
            new UnityEngine.Events.UnityAction<float>(
                (v) => ApplyBrightness(Mathf.Lerp(MinBrightness, MaxBrightness, v))));

        ButtonArea("Back", optionsPanel.transform, "BACK", new Vector2(0f, -225f),
            new Vector2(260f, 64f), ButtonColor, () => game.CloseOptions());
    }

    /// <summary>
    /// One overlay does both jobs: below 1 the tint goes black and dims the scene,
    /// above 1 it goes white and lifts it. The 3D view is the only thing it
    /// covers, because the overlay is the canvas's first child and every panel
    /// draws over it, so the interface stays readable at either extreme.
    /// </summary>
    public void ApplyBrightness(float value)
    {
        brightness = Mathf.Clamp(value, MinBrightness, MaxBrightness);

        if (brightnessOverlay == null)
            return;

        brightnessOverlay.color = brightness < 1f
            ? new Color(0f, 0f, 0f, (1f - brightness) * 0.85f)
            : new Color(1f, 1f, 1f, (brightness - 1f) * 0.55f);
    }

    private void BuildHud()
    {
        hudPanel = Fill("HUD", canvas.transform, Color.clear).gameObject;
        hudPanel.AddComponent<SafeAreaFitter>();

        hudObjectives = TextArea("Objectives", hudPanel.transform, "CHALLENGES 0 / 5", 30,
            TextAnchor.MiddleLeft, TextColor, new Vector2(0f, 1f), new Vector2(520f, 60f),
            new Vector2(35f, -48f), FontStyle.Bold, new Vector2(0f, 1f));

        hudScore = TextArea("Score", hudPanel.transform, "SCORE 0", 26, TextAnchor.MiddleRight,
            GoldColor, new Vector2(1f, 1f), new Vector2(360f, 56f), new Vector2(-35f, -50f),
            FontStyle.Bold, new Vector2(1f, 1f));

        hudTimer = TextArea("Timer", hudPanel.transform, "TIME 07:00", 30, TextAnchor.MiddleRight,
            TextColor, new Vector2(1f, 1f), new Vector2(360f, 60f), new Vector2(-35f, -112f),
            FontStyle.Bold, new Vector2(1f, 1f));

        // The tier stays on screen for the whole run: the clock alone does not
        // tell a player why the questions are the way they are.
        hudDifficulty = TextArea("Difficulty", hudPanel.transform, "MEDIUM", 22, TextAnchor.MiddleRight,
            GoldColor, new Vector2(1f, 1f), new Vector2(360f, 44f), new Vector2(-35f, -166f),
            FontStyle.Bold, new Vector2(1f, 1f));

        ImageArea("Crosshair H", hudPanel.transform, Color.white, new Vector2(0.5f, 0.5f),
            new Vector2(18f, 2f), Vector2.zero);
        ImageArea("Crosshair V", hudPanel.transform, Color.white, new Vector2(0.5f, 0.5f),
            new Vector2(2f, 18f), Vector2.zero);

        promptText = TextArea("Prompt", hudPanel.transform, string.Empty, 28, TextAnchor.MiddleCenter,
            Color.white, new Vector2(0.5f, 0f), new Vector2(1150f, 70f), new Vector2(0f, 42f),
            FontStyle.Bold, new Vector2(0.5f, 0f));

        TextArea("Hint", hudPanel.transform,
            "WASD move   MOUSE look   E interact   V view   F stance   G anthem   MIDDLE MOUSE front view   ESC pause", 19,
            TextAnchor.MiddleCenter, new Color(0.82f, 0.85f, 0.90f, 1f), new Vector2(0.5f, 0f),
            new Vector2(1250f, 40f), new Vector2(0f, 8f), FontStyle.Normal, new Vector2(0.5f, 0f));
    }

    private void BuildChallenge()
    {
        challengePanel = CenterCard("Challenge", 1000f, 720f);
        challengeTitle = TextArea("Station Title", challengePanel.transform, string.Empty, 44,
            TextAnchor.MiddleCenter, GoldColor, new Vector2(0.5f, 0.5f),
            new Vector2(900f, 70f), new Vector2(0f, 295f), FontStyle.Bold);
        challengeSubject = TextArea("Subject", challengePanel.transform, string.Empty, 22,
            TextAnchor.MiddleCenter, new Color(0.60f, 0.78f, 0.95f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(900f, 40f), new Vector2(0f, 250f));

        // Live mission clock on the card itself, since the HUD is hidden here.
        challengeTimer = TextArea("Clock", challengePanel.transform, "TIME  07:00", 24,
            TextAnchor.MiddleRight, TextColor, new Vector2(1f, 1f), new Vector2(280f, 40f),
            new Vector2(-30f, -26f), FontStyle.Bold, new Vector2(1f, 1f));
        challengePrompt = TextArea("Question", challengePanel.transform, string.Empty, 29,
            TextAnchor.UpperCenter, TextColor, new Vector2(0.5f, 0.5f),
            new Vector2(880f, 110f), new Vector2(0f, 165f));

        // Right/wrong notification strip placed directly above Option A (the 'A' button),
        // centralized in the space between the question prompt and the option list.
        challengeFeedback = TextArea("Feedback", challengePanel.transform, string.Empty, 21,
            TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.5f),
            new Vector2(860f, 50f), new Vector2(0f, 75f), FontStyle.Bold);

        var buttons = new Button[4];
        float[] ys = { 10f, -58f, -126f, -194f };
        for (int i = 0; i < 4; i++)
        {
            int choice = i;
            buttons[i] = WideOption("Option " + (i + 1), challengePanel.transform,
                ys[i], new Vector2(30f, 8f), new Color(0.20f, 0.27f, 0.38f, 1f),
                () => game.SubmitAnswer(choice));
        }
        optionButtons = buttons;

        continueButton = ButtonArea("Continue", challengePanel.transform, "CONTINUE", new Vector2(0f, -280f),
            new Vector2(280f, 58f), ButtonColor, () => game.ContinueChallenge());
        continueLabel = continueButton.transform.Find("Label")?.GetComponent<Text>();
    }

    private void BuildPause()
    {
        pausePanel = CenterCard("Pause", 620f, 560f);
        TextArea("Title", pausePanel.transform, "PAUSED", 52, TextAnchor.MiddleCenter,
            GoldColor, new Vector2(0.5f, 0.5f), new Vector2(520f, 90f), new Vector2(0f, 170f), FontStyle.Bold);

        // Same three actions as the main menu, plus resume: the pause card is a
        // menu, so SETTINGS sits where it sits out there. Volume and brightness
        // are no longer duplicated inline - the settings screen owns them.
        resumeButton = ButtonArea("Resume", pausePanel.transform, "RESUME", new Vector2(0f, 105f),
            new Vector2(340f, 54f), ButtonColor, () => game.Resume());
        ButtonArea("Settings", pausePanel.transform, "SETTINGS", new Vector2(0f, 38f),
            new Vector2(340f, 54f), new Color(0.24f, 0.34f, 0.46f, 1f), () => game.OpenOptions());
        ButtonArea("Instructions", pausePanel.transform, "HOW TO PLAY", new Vector2(0f, -29f),
            new Vector2(340f, 54f), new Color(0.22f, 0.30f, 0.42f, 1f), () => game.OpenInstructions());
        ButtonArea("Restart", pausePanel.transform, "RESTART QUEST", new Vector2(0f, -96f),
            new Vector2(340f, 54f), new Color(0.24f, 0.36f, 0.30f, 1f), () => game.Restart());
        ButtonArea("Menu", pausePanel.transform, "MAIN MENU", new Vector2(0f, -163f),
            new Vector2(340f, 54f), new Color(0.32f, 0.22f, 0.26f, 1f), () => game.ShowMainMenu());
    }

    private void BuildEnd()
    {
        endPanel = CenterCard("End", 900f, 580f);
        endTitle = TextArea("Title", endPanel.transform, string.Empty, 56, TextAnchor.MiddleCenter,
            GoldColor, new Vector2(0.5f, 0.5f), new Vector2(820f, 100f), new Vector2(0f, 190f), FontStyle.Bold);
        endBody = TextArea("Body", endPanel.transform, string.Empty, 28, TextAnchor.MiddleCenter,
            TextColor, new Vector2(0.5f, 0.5f), new Vector2(800f, 190f), new Vector2(0f, 35f));

        ButtonArea("Again", endPanel.transform, "PLAY AGAIN", new Vector2(0f, -145f),
            new Vector2(330f, 68f), ButtonColor, () => game.Restart());
        ButtonArea("Menu", endPanel.transform, "MAIN MENU", new Vector2(0f, -230f),
            new Vector2(330f, 68f), new Color(0.28f, 0.22f, 0.28f, 1f), () => game.ShowMainMenu());
    }

    private void BuildSideQuestVideo()
    {
        // The backdrop is an Image; the video surface is a child RawImage.
        // One GameObject cannot hold two Graphic components, so they stay split.
        sideQuestVideoPanel = Fill("SideQuestVideo", canvas.transform, Color.black).gameObject;

        sideQuestRenderTexture = new RenderTexture(1280, 720, 0);
        sideQuestRenderTexture.Create();

        var surface = new GameObject("Video Surface", typeof(RectTransform));
        surface.transform.SetParent(sideQuestVideoPanel.transform, false);
        var rect = (RectTransform)surface.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var rt = surface.AddComponent<RawImage>();
        rt.texture = sideQuestRenderTexture;
        rt.color = Color.white;
        sideQuestVideoImage = rt;

        // Keep the 16:9 frame inside whatever screen the player has, so the clip
        // letterboxes instead of stretching on a 4:3 or ultrawide display.
        var fitter = surface.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;

        sideQuestVideoPlayer = sideQuestVideoPanel.AddComponent<VideoPlayer>();
        sideQuestVideoPlayer.playOnAwake = false;
        sideQuestVideoPlayer.waitForFirstFrame = true;
        sideQuestVideoPlayer.skipOnDrop = false;
        sideQuestVideoPlayer.isLooping = false;
        sideQuestVideoPlayer.renderMode = VideoRenderMode.RenderTexture;
        sideQuestVideoPlayer.targetTexture = sideQuestRenderTexture;
        // The clip's audio track is what trips Windows Media Foundation
        // (0xc00d36e6 "attribute not found"). Play video-only to be safe.
        sideQuestVideoPlayer.audioOutputMode = VideoAudioOutputMode.None;
        sideQuestVideoPlayer.errorReceived += (player, message) =>
            Debug.LogWarning("[SideQuest] video error: " + message);
        sideQuestVideoPlayer.prepareCompleted += StartSideQuestPlayback;

        // The song rides its own AudioSource rather than the VideoPlayer's audio
        // output. A clip imported with importAudio: 0 carries no track to fail, and
        // the mp3 never asks Media Foundation to open a container at all. That is
        // the whole reason the audio and the picture are two separate assets.
        sideQuestVideoAudio = sideQuestVideoPanel.AddComponent<AudioSource>();
        sideQuestVideoAudio.playOnAwake = false;
        sideQuestVideoAudio.loop = false;
        sideQuestVideoAudio.spatialBlend = 0f;
        sideQuestVideoAudio.clip = Resources.Load<AudioClip>(SideQuestVideoTrack);

        if (sideQuestVideoAudio.clip == null)
            Debug.LogWarning("[SideQuest] no song at Resources/" + SideQuestVideoTrack + ".mp3");

        LoadSideQuestClip(false);
    }

    /// <summary>
    /// Fires when the clip is decoded and ready. Picture and song start on the same
    /// call, so the two stay together without a manual offset.
    /// </summary>
    private void StartSideQuestPlayback(VideoPlayer player)
    {
        player.Play();

        if (sideQuestVideoAudio == null || sideQuestVideoAudio.clip == null)
            return;

        // The song follows the music slider at its own headroom: unity at the
        // default level, silent at zero, so the settings screen tells the truth.
        float level = sfx != null && AudioKit.DefaultMusicVolume > 0f
            ? sfx.MusicVolume / AudioKit.DefaultMusicVolume
            : 1f;

        sideQuestVideoAudio.volume = Mathf.Clamp01(level);
        sideQuestVideoAudio.Stop();
        sideQuestVideoAudio.Play();
    }

    /// <summary>
    /// Points the video player at the imported clip in Resources, which is the
    /// reliable path: Unity transcodes the file at import, so playback never asks
    /// Media Foundation to open the container itself. The StreamingAssets copy is
    /// the fallback for a machine whose importer refuses the file.
    /// </summary>
    private void LoadSideQuestClip(bool forceFile)
    {
        var clip = forceFile ? null : Resources.Load<VideoClip>(SideQuestVideoResource);
        if (clip != null)
        {
            sideQuestVideoFromFile = false;
            sideQuestVideoPlayer.source = VideoSource.VideoClip;
            sideQuestVideoPlayer.clip = clip;
            return;
        }

        var path = System.IO.Path
            .Combine(Application.streamingAssetsPath, SideQuestVideoFile)
            .Replace('\\', '/');

        sideQuestVideoFromFile = true;
        sideQuestVideoPlayer.source = VideoSource.Url;
        sideQuestVideoPlayer.url = "file://" + path;
        // Control no audio tracks, so the player never asks Media Foundation to open
        // the container's AAC stream. That request is what returns 0xc00d36e6 here.
        sideQuestVideoPlayer.controlledAudioTrackCount = 0;

        if (!System.IO.File.Exists(path))
            Debug.LogWarning("[SideQuest] no clip in Resources and no file at " + path);
    }

    private void BuildSideQuestPlayAgain()
    {
        sideQuestPlayAgainPanel = CenterCard("SideQuestPlayAgain", 620f, 420f);
        TextArea("Title", sideQuestPlayAgainPanel.transform, "SIDE QUEST COMPLETE", 46,
            TextAnchor.MiddleCenter, GoldColor, new Vector2(0.5f, 0.5f),
            new Vector2(560f, 80f), new Vector2(0f, 120f), FontStyle.Bold);
        TextArea("Body", sideQuestPlayAgainPanel.transform,
            "You found all four hidden notes.\nRick would be proud.", 24,
            TextAnchor.MiddleCenter, TextColor, new Vector2(0.5f, 0.5f),
            new Vector2(560f, 120f), new Vector2(0f, 20f));
        ButtonArea("Again", sideQuestPlayAgainPanel.transform, "PLAY AGAIN", new Vector2(0f, -90f),
            new Vector2(300f, 60f), ButtonColor, () => game.Restart());
        ButtonArea("Menu", sideQuestPlayAgainPanel.transform, "MAIN MENU", new Vector2(0f, -165f),
            new Vector2(300f, 60f), new Color(0.28f, 0.22f, 0.28f, 1f),
            () => game.ShowMainMenu());
    }

    private GameObject CenterCard(string name, float width, float height)
    {
        var card = CenterArea(name, canvas.transform, new Vector2(width, height));
        var image = card.gameObject.AddComponent<Image>();
        image.color = CardColor;
        var outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.48f, 0.62f, 0.78f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
        return card.gameObject;
    }

    public void HideAll()
    {
        mainPanel.SetActive(false);
        difficultyPanel.SetActive(false);
        instructionsPanel.SetActive(false);
        optionsPanel.SetActive(false);
        hudPanel.SetActive(false);
        challengePanel.SetActive(false);
        pausePanel.SetActive(false);
        endPanel.SetActive(false);
        sideQuestVideoPanel.SetActive(false);
        sideQuestPlayAgainPanel.SetActive(false);
    }

    public void ShowMainMenu()
    {
        HideAll();
        mainPanel.SetActive(true);
        Focus(startButton);
    }

    public void ShowDifficulty()
    {
        HideAll();
        difficultyPanel.SetActive(true);
        Focus(easyButton);
    }

    public void ShowInstructions()
    {
        HideAll();
        instructionsPanel.SetActive(true);
    }

    public void ShowGameplay()
    {
        HideAll();
        hudPanel.SetActive(true);
        ResetHud();
    }

    public void ShowChallenge(ChallengeStation station)
    {
        HideAll();
        FillChallenge(station);
        challengePanel.SetActive(true);
        Focus(optionButtons[0]);
    }

    /// <summary>
    /// Swaps the card on to the station's next question without closing and
    /// reopening it, so the timer, panel and focus never flicker mid-visit.
    /// </summary>
    public void RefreshChallenge(ChallengeStation station)
    {
        FillChallenge(station);
        Focus(optionButtons[0]);
    }

    private void FillChallenge(ChallengeStation station)
    {
        challengeTitle.text = station.Title;
        challengeSubject.text = station.Subject + "  |  QUESTION "
            + station.QuestionNumber + " OF " + ChallengeStation.QuestionsPerStation;
        challengePrompt.text = station.Prompt;
        challengeFeedback.text = string.Empty;
        UpdateHudTimer(game.TimeLeft);

        // The button's job changes on the last card: it carries the player on to
        // the next question for the first two, and finishes the station on the
        // third, so the label says which one is about to happen.
        if (continueLabel != null)
        {
            continueLabel.text = station.QuestionNumber >= ChallengeStation.QuestionsPerStation
                ? "FINISH"
                : "CONTINUE";
        }

        for (int i = 0; i < optionButtons.Length && i < station.Options.Length; i++)
        {
            optionButtons[i].interactable = true;
            var letter = optionButtons[i].transform.Find("Letter");
            if (letter != null)
            {
                var lt = letter.GetComponent<Text>();
                if (lt != null)
                    lt.text = ((char)('A' + i)).ToString();
            }
            var label = optionButtons[i].transform.Find("Label");
            if (label != null)
            {
                var lx = label.GetComponent<Text>();
                if (lx != null)
                    lx.text = station.Options[i];
            }
        }
    }

    public void ShowFeedback(string message, bool correct, int solved, int total, int score)
    {
        challengeFeedback.text = (correct ? "CORRECT!  " : "") + message;
        challengeFeedback.color = correct ? new Color(0.48f, 0.92f, 0.56f, 1f) : new Color(1f, 0.62f, 0.55f, 1f);
        if (correct)
        {
            for (int i = 0; i < optionButtons.Length; i++)
                optionButtons[i].interactable = false;
        }
        UpdateHudValues(solved, total, score, null);
    }

    public void HideChallenge()
    {
        challengePanel.SetActive(false);
        hudPanel.SetActive(true);
    }

    public void ShowOptions()
    {
        HideAll();
        optionsPanel.SetActive(true);

        // The sliders are the truth for the player, so they are re-seeded from
        // the live values each time the screen opens: the settings outlive the
        // screen, and it has to show them when it returns.
        if (optionsMusicSlider != null && sfx != null)
            optionsMusicSlider.SetValueWithoutNotify(sfx.MusicVolume);
        if (optionsEffectsSlider != null && sfx != null)
            optionsEffectsSlider.SetValueWithoutNotify(sfx.EffectsVolume);
        if (brightnessSlider != null)
            brightnessSlider.SetValueWithoutNotify(
                Mathf.InverseLerp(MinBrightness, MaxBrightness, brightness));

        Focus(optionsPanel.transform.Find("Back")?.GetComponent<Button>());
    }

    /// <summary>
    /// The pause card is reached from the options and HOW TO PLAY screens too,
    /// so it clears every other panel first. Those screens are built after the
    /// pause card and would otherwise sit on top of it, leaving BACK looking
    /// like it did nothing.
    /// </summary>
    public void ShowPause()
    {
        HideAll();
        hudPanel.SetActive(true);
        pausePanel.SetActive(true);

        Focus(resumeButton);
    }

    public void HidePause()
    {
        pausePanel.SetActive(false);
    }

    public void ShowSideQuestVideo()
    {
        HideAll();
        sideQuestVideoPanel.SetActive(true);
        RestartSideQuestVideo();
    }

    /// <summary>
    /// Rewinds the clip and prepares it. Playback starts on prepareCompleted, which
    /// is what makes a clip survive the panel being switched off between runs.
    /// </summary>
    public void RestartSideQuestVideo()
    {
        if (sideQuestVideoAudio != null)
            sideQuestVideoAudio.Stop();

        if (sideQuestVideoPlayer == null)
            return;

        sideQuestVideoPlayer.Stop();
        sideQuestVideoPlayer.Prepare();
    }

    /// <summary>
    /// True once the player is actually pushing frames out. A prepared player that
    /// decoded nothing reports false here, which is what the game watches to decide
    /// whether the screen is going to stay black.
    /// </summary>
    public bool SideQuestVideoHasFrames =>
        sideQuestVideoPlayer != null
        && sideQuestVideoPlayer.isPrepared
        && sideQuestVideoPlayer.isPlaying
        && sideQuestVideoPlayer.frame > 0;

    /// <summary>Second attempt on the other source, used when the first produced no frames.</summary>
    public void RetrySideQuestVideo()
    {
        if (sideQuestVideoPlayer == null)
            return;
        sideQuestVideoPlayer.Stop();
        LoadSideQuestClip(!sideQuestVideoFromFile);
        RestartSideQuestVideo();
    }

    public void HideSideQuestVideo()
    {
        if (sideQuestVideoPlayer != null)
            sideQuestVideoPlayer.Stop();
        if (sideQuestVideoAudio != null)
            sideQuestVideoAudio.Stop();
        sideQuestVideoPanel.SetActive(false);
    }

    public void ShowSideQuestPlayAgain()
    {
        HideAll();
        sideQuestPlayAgainPanel.SetActive(true);
    }

    public void ShowEnd(bool victory, int score, int solved, int total)
    {
        HideAll();
        endTitle.text = victory ? "QUEST COMPLETE" : "TIME'S UP";
        endTitle.color = victory ? GoldColor : new Color(1f, 0.55f, 0.50f, 1f);
        endBody.text = (victory
            ? "You cleared all " + total + " challenges and reached the Graduation Gate."
            : "You solved " + solved + " of " + total + " challenges before the bell.")
            + "\n\nDifficulty: " + game.DifficultyLabel
            + "\nFinal score: " + score;
        endPanel.SetActive(true);
        Focus(endPanel.transform.Find("Again")?.GetComponent<Button>());
    }

    public void ResetHud()
    {
        lastHudKey = string.Empty;
        UpdateHudValues(0, game.TotalStations, 0, null);
    }

    public void UpdateHud(QuestGame current, string prompt)
    {
        var key = current.SolvedCount + "|" + current.Score + "|" + Mathf.CeilToInt(current.TimeLeft) + "|" + prompt;
        if (key == lastHudKey)
            return;

        lastHudKey = key;
        UpdateHudValues(current.SolvedCount, current.TotalStations, current.Score, prompt, current.TimeLeft);
    }

    /// <summary>
    /// HUD during the briefing: the station and score readouts are live, the
    /// clock is not running yet, so the timer shows dashes instead of a countdown
    /// that has not started. Cached the same way as the playing HUD.
    /// </summary>
    public void UpdateBriefingHud(string prompt)
    {
        var key = "brief|" + game.SolvedCount + "|" + game.TotalStations + "|" + prompt;
        if (key == lastHudKey)
            return;

        lastHudKey = key;
        hudObjectives.text = "CHALLENGES  " + game.SolvedCount + " / " + game.TotalStations;
        hudScore.text = "SCORE  " + game.Score;
        hudTimer.text = "TIME  --:--";
        hudTimer.color = TextColor;
        SetDifficultyLabel();
        promptText.text = prompt;
    }

    private void UpdateHudValues(int solved, int total, int score, string prompt, float? seconds = null)
    {
        hudObjectives.text = "CHALLENGES  " + solved + " / " + total;
        hudScore.text = "SCORE  " + score;
        SetDifficultyLabel();
        if (seconds.HasValue)
            UpdateHudTimer(seconds.Value);
        if (prompt != null)
            promptText.text = prompt;
    }

    private void SetDifficultyLabel()
    {
        if (hudDifficulty == null)
            return;

        hudDifficulty.text = game.DifficultyLabel;
        hudDifficulty.color = DifficultyKit.ColorFor(game.Difficulty);
    }

    /// <summary>Refreshes the mission clock on both the HUD and the open challenge card.</summary>
    public void UpdateHudTimer(float seconds)
    {
        int whole = Mathf.CeilToInt(seconds);
        string label = "TIME  " + (whole / 60).ToString("00") + ":" + (whole % 60).ToString("00");
        Color color = whole <= 60 ? new Color(1f, 0.55f, 0.50f, 1f) : TextColor;
        hudTimer.text = label;
        hudTimer.color = color;
        if (challengeTimer != null)
        {
            challengeTimer.text = label;
            challengeTimer.color = color;
        }
    }

    private static void Focus(Button button)
    {
        if (button != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private RectTransform Fill(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        if (color.a > 0f)
            go.AddComponent<Image>().color = color;
        return rect;
    }

    private RectTransform CenterArea(string name, Transform parent, Vector2 size)
    {
        return Anchored(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, Vector2.zero);
    }

    private RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 pivot,
        Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private Text TextArea(string name, Transform parent, string content, int size, TextAnchor align,
        Color color, Vector2 anchor, Vector2 areaSize, Vector2 position,
        FontStyle style = FontStyle.Normal, Vector2? pivot = null)
    {
        var rect = Anchored(name, parent, anchor, pivot ?? new Vector2(0.5f, 0.5f), areaSize, position);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = align;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = true;
        text.raycastTarget = false;
        return text;
    }

    // Answer buttons use two fixed columns instead of one text blob:
    //   [Letter]  [Option text]
    // The letter rect is a fixed 44px column and the text rect always starts at
    // x = 76, so A./B./C./D. and every option line share one edge no matter how
    // long the option is. padding.x is the outer indent from the card edge.
    private Button WideOption(string name, Transform parent, float y, Vector2 padding,
        Color color, Action action)
    {
        var rect = Anchored(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(860f, 58f), new Vector2(0f, y));
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(0.34f, 0.58f, 0.78f, 1f);
        colors.pressedColor = new Color(0.12f, 0.28f, 0.44f, 1f);
        colors.disabledColor = new Color(0.24f, 0.26f, 0.30f, 0.7f);
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            if (sfx != null)
                sfx.PlayClick();
            action();
        });

        var letterRect = Anchored("Letter", rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(40f, 50f), new Vector2(padding.x, 0f));
        var letter = letterRect.gameObject.AddComponent<Text>();
        letter.font = font;
        letter.text = string.Empty;
        letter.fontSize = 26;
        letter.fontStyle = FontStyle.Bold;
        letter.alignment = TextAnchor.MiddleLeft;
        letter.color = GoldColor;
        letter.raycastTarget = false;

        var textRect = Anchored("Label", rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(770f, 50f), new Vector2(padding.x + 46f, 0f));
        var text = textRect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = string.Empty;
        text.fontSize = 26;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleLeft;
        text.color = TextColor;
        text.raycastTarget = false;
        return button;
    }

    private Button ButtonArea(string name, Transform parent, string label, Vector2 position,
        Vector2 size, Color color, Action action)
    {
        var rect = Anchored(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(0.34f, 0.58f, 0.78f, 1f);
        colors.pressedColor = new Color(0.12f, 0.28f, 0.44f, 1f);
        colors.disabledColor = new Color(0.24f, 0.26f, 0.30f, 0.7f);
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            if (sfx != null)
                sfx.PlayClick();
            action();
        });

        var textRect = Anchored("Label", rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            size - new Vector2(20f, 8f), Vector2.zero);
        var text = textRect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = label;
        text.fontSize = 26;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = TextColor;
        text.raycastTarget = false;
        return button;
    }

    private Image ImageArea(string name, Transform parent, Color color, Vector2 anchor,
        Vector2 size, Vector2 position)
    {
        var rect = Anchored(name, parent, anchor, new Vector2(0.5f, 0.5f), size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Slider SliderArea(string name, Transform parent, Vector2 position,
        Vector2 size, float defaultValue, UnityEngine.Events.UnityAction<float> onValueChanged)
    {
        var rect = Anchored(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, position);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.15f, 0.18f, 0.24f, 1f);

        var slider = rect.gameObject.AddComponent<Slider>();
        slider.targetGraphic = image;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = defaultValue;
        slider.wholeNumbers = false;

        var handleRect = new GameObject("Handle", typeof(RectTransform));
        handleRect.transform.SetParent(rect, false);
        var handleImage = handleRect.AddComponent<Image>();
        handleImage.color = ButtonColor;
        var handleRT = (RectTransform)handleRect.transform;
        handleRT.sizeDelta = new Vector2(22f, 22f);
        handleRT.pivot = new Vector2(0.5f, 0.5f);
        slider.handleRect = handleRT;

        var fillRect = new GameObject("Fill", typeof(RectTransform));
        fillRect.transform.SetParent(rect, false);
        var fillImage = fillRect.AddComponent<Image>();
        fillImage.color = new Color(0.34f, 0.58f, 0.78f, 1f);
        var fillRT = (RectTransform)fillRect.transform;
        fillRT.anchorMin = Vector2.zero;
        fillRT.anchorMax = Vector2.one;
        fillRT.pivot = new Vector2(0f, 0.5f);
        fillRT.sizeDelta = Vector2.zero;
        fillRT.offsetMin = Vector2.zero;
        fillRT.offsetMax = Vector2.zero;
        slider.fillRect = fillRT;

        slider.onValueChanged.AddListener(onValueChanged);
        return slider;
    }
}

/// <summary>Keeps corner HUD elements inside the display cutout on phones.</summary>
internal sealed class SafeAreaFitter : MonoBehaviour
{
    private RectTransform rect;
    private int lastWidth;
    private int lastHeight;

    private void Awake()
    {
        rect = (RectTransform)transform;
        Apply();
    }

    private void Update()
    {
        if (Screen.width != lastWidth || Screen.height != lastHeight)
            Apply();
    }

    private void Apply()
    {
        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        var safe = Screen.safeArea;
        rect.anchorMin = new Vector2(safe.x / Screen.width, safe.y / Screen.height);
        rect.anchorMax = new Vector2((safe.x + safe.width) / Screen.width,
            (safe.y + safe.height) / Screen.height);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        lastWidth = Screen.width;
        lastHeight = Screen.height;
    }
}

// touch
