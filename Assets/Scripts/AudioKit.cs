using UnityEngine;

/// <summary>
/// Every sound cue plus the recorded tracks. Three binaries ship in Resources:
/// CampusTheme.mp3 for the run, MenuTheme.mp3 for the main menu, and
/// LupangHinira.mp3 for the national anthem. The interface cues and the ambience
/// bed are still synthesized waveforms, each through its own AudioSource.
/// </summary>
public sealed class AudioKit : MonoBehaviour
{
    // Resources.Load paths, without extension, relative to Assets/Resources.
    private const string AnthemResource = "LupangHinira";
    private const string MusicResource = "CampusTheme";
    private const string MenuResource = "MenuTheme";

    // Shared with the pause-menu slider so the mix starts where the control says.
    public const float DefaultMusicVolume = 0.34f;

    // The cues and the footsteps share one source, so the effects slider is a
    // single master level: the per-cue mixes set in Initialize stay as relative
    // balance, and this value scales all of them at once.
    public const float DefaultEffectsVolume = 0.55f;

    // The anthem is a recording on its own source but the player hears it as a
    // cue, so it rides the effects slider at the headroom it was mixed at.
    private const float AnthemHeadroom = 0.65f;

    // The menu track is a mastered recording and sits hot, so it runs a little
    // under the ambient campus loop to keep the interface clicks readable over it.
    private const float MenuVolume = 0.26f;

    private AudioSource effects;
    private AudioSource ambience;
    private AudioSource music;
    private AudioSource menuMusic;
    private AudioSource anthem;
    private AudioClip click;
    private AudioClip correct;
    private AudioClip wrong;
    private AudioClip victory;
    private AudioClip gameOver;
    private AudioClip[] steps;
    private AudioClip musicClip;
    private AudioClip menuClip;
    private bool musicMuted;

    public void Initialize()
    {
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        effects.spatialBlend = 0f;
        effects.volume = DefaultEffectsVolume;

        ambience = gameObject.AddComponent<AudioSource>();
        ambience.playOnAwake = false;
        ambience.spatialBlend = 0f;
        ambience.volume = 0.08f;
        ambience.loop = true;

        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.spatialBlend = 0f;
        music.volume = DefaultMusicVolume;
        music.loop = true;

        // Menu track lives on its own source so entering and leaving the run is a
        // stop/start of two loops rather than a clip swap on one that is playing.
        menuMusic = gameObject.AddComponent<AudioSource>();
        menuMusic.playOnAwake = false;
        menuMusic.spatialBlend = 0f;
        menuMusic.volume = MenuVolume;
        menuMusic.loop = true;

        // The anthem is a one-shot recording, not a loop: it plays once through
        // and the background loop fades back in when it ends.
        anthem = gameObject.AddComponent<AudioSource>();
        anthem.playOnAwake = false;
        anthem.spatialBlend = 0f;
        anthem.volume = AnthemHeadroom;
        anthem.loop = false;

        click = Tone("UI Click", new[] { 660f }, 0.07f, 0.35f);
        correct = Tone("Correct", new[] { 523.25f, 659.25f, 783.99f }, 0.42f, 0.45f);
        wrong = Tone("Incorrect", new[] { 196f, 185f }, 0.32f, 0.45f);
        victory = Tone("Victory", new[] { 392f, 523.25f, 659.25f, 783.99f, 1046.5f }, 1.2f, 0.4f);

        // A loss needs its own cue. Reusing the wrong-answer sting made a lost run
        // sound like a mistyped option, so the run-ending cue is its own thing: two
        // alarm beeps, then a minor triad falling onto a low boom.
        gameOver = TimeUpSting();

        // Two short noise bursts, alternating, so a walk cycle does not retrigger
        // an identical sample every stride and sound like a metronome.
        steps = new[] { Footstep("Footstep A", 0.16f, 0.34f), Footstep("Footstep B", 0.13f, 0.29f) };

        var hum = Tone("Campus Hum", new[] { 55f, 82.5f }, 2f, 0.5f);
        ambience.clip = hum;
        ambience.Play();

        // The recorded theme is the background loop. The synthesized chord bed is
        // kept as the fallback so a project without the mp3 still has music.
        var theme = Resources.Load<AudioClip>(MusicResource);
        if (theme != null)
        {
            musicClip = theme;
        }
        else
        {
            musicClip = ChordLoop("Campus Quest Theme", 16f);
            Debug.LogWarning("AudioKit: missing Resources/" + MusicResource + ".mp3, using the synthesized loop");
        }

        music.clip = musicClip;

        // The menu is its own track; the synthesized bed is the fallback so the
        // main menu is never silent in a project without the mp3.
        var menuTheme = Resources.Load<AudioClip>(MenuResource);
        if (menuTheme != null)
        {
            menuClip = menuTheme;
        }
        else
        {
            menuClip = ChordLoop("Menu Theme", 16f);
            Debug.LogWarning("AudioKit: missing Resources/" + MenuResource + ".mp3, using the synthesized loop");
        }

        menuMusic.clip = menuClip;

        var clip = Resources.Load<AudioClip>(AnthemResource);
        if (clip != null)
            anthem.clip = clip;
        else
            Debug.LogWarning("AudioKit: missing Resources/" + AnthemResource + ".mp3");
    }

    /// <summary>
    /// Mutes the background loop for exactly as long as the anthem is sounding.
    /// Driven from Update rather than Play/Stop so a stopped run, a restart or a
    /// clip that ends on its own all restore the loop without extra bookkeeping.
    /// </summary>
    private void Update()
    {
        if (music == null)
            return;

        bool shouldMute = anthem != null && anthem.isPlaying;
        if (shouldMute == musicMuted)
            return;

        musicMuted = shouldMute;
        music.mute = shouldMute;
    }

    public void ToggleAnthem()
    {
        if (anthem == null || anthem.clip == null)
            return;

        if (anthem.isPlaying)
            StopAnthem();
        else
            PlayAnthem();
    }

    public void PlayAnthem()
    {
        if (anthem == null || anthem.clip == null)
            return;

        anthem.Stop();
        anthem.Play();
    }

    public void StopAnthem()
    {
        if (anthem != null)
            anthem.Stop();
    }

    public bool AnthemPlaying => anthem != null && anthem.isPlaying;

    /// <summary>Current background level, so a slider can open showing the truth.</summary>
    public float MusicVolume => music != null ? music.volume : DefaultMusicVolume;

    public void PlayClick() => effects.PlayOneShot(click);
    public void PlayCorrect() => effects.PlayOneShot(correct);
    public void PlayWrong() => effects.PlayOneShot(wrong);
    public void PlayVictory() => effects.PlayOneShot(victory);
    public void PlayGameOver() => effects.PlayOneShot(gameOver, 1f);

    /// <summary>
    /// One stride landing. The player alternates the two samples itself, so this
    /// takes the side it wants instead of keeping a counter here; the kit stays a
    /// box of sounds with no idea who is walking on it.
    /// </summary>
    public void PlayFootstep(int side, float volume)
    {
        if (effects == null || steps == null || steps.Length == 0)
            return;

        var clip = steps[Mathf.Abs(side) % steps.Length];
        if (clip != null)
            effects.PlayOneShot(clip, volume);
    }

    public void PlayMusic()
    {
        if (music == null || musicClip == null)
            return;

        music.Play();
    }

    public void StopMusic()
    {
        if (music == null)
            return;

        music.Stop();
    }

    /// <summary>
    /// Main-menu track. Only ever runs while the menu or its instructions card is
    /// on screen; <see cref="StopMenuMusic"/> is called the moment a run starts.
    /// </summary>
    public void PlayMenuMusic()
    {
        if (menuMusic == null || menuClip == null)
            return;

        if (!menuMusic.isPlaying)
            menuMusic.Play();
    }

    public void StopMenuMusic()
    {
        if (menuMusic != null)
            menuMusic.Stop();
    }

    public void SetMusicVolume(float volume)
    {
        if (music != null)
            music.volume = volume;

        // The slider drives the whole soundtrack, so the menu follows it too but
        // keeps its own headroom instead of copying the campus level outright.
        if (menuMusic != null)
            menuMusic.volume = volume * (MenuVolume / DefaultMusicVolume);
    }

    /// <summary>
    /// Master level for every cue: the click, the right/wrong stings, the
    /// victory fanfare, the time-up bell and both footsteps. The values each cue
    /// was mixed at in <see cref="Initialize"/> stay intact, so turning this down
    /// keeps the balance between them instead of flattening the mix.
    /// </summary>
    public void SetEffectsVolume(float volume)
    {
        float level = Mathf.Clamp01(volume);

        if (effects != null)
            effects.volume = level;

        // The anthem is a cue to the player even though it lives on its own
        // source, so it tracks the same slider at its original headroom.
        if (anthem != null)
            anthem.volume = level * (AnthemHeadroom / DefaultEffectsVolume);
    }

    /// <summary>Current effects level, so a slider can open showing the truth.</summary>
    public float EffectsVolume => effects != null ? effects.volume : DefaultEffectsVolume;

    /// <summary>
    /// The run-ending cue for a lost clock. Two alarm beeps land first, then a
    /// minor triad falls onto a low boom: the beeps read as the bell, the fall
    /// reads as the loss, and the boom carries it on laptop speakers where a
    /// pure sine would disappear.
    /// </summary>
    private static AudioClip TimeUpSting()
    {
        const int sampleRate = 44100;
        const float duration = 2.6f;
        int length = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[length];

        Strike(samples, sampleRate, 880f, 0f, 0.14f, 0.30f);
        Strike(samples, sampleRate, 880f, 0.17f, 0.14f, 0.26f);
        Strike(samples, sampleRate, 587.33f, 0.32f, 0.55f, 0.34f);
        Strike(samples, sampleRate, 466.16f, 0.64f, 0.60f, 0.34f);
        Strike(samples, sampleRate, 349.23f, 0.98f, 1.45f, 0.36f);
        Strike(samples, sampleRate, 116.54f, 0.98f, 1.55f, 0.38f);

        // Summing six layers can overshoot on the last chord, so the tail is
        // clamped rather than left to clip the mixer.
        for (int i = 0; i < length; i++)
            samples[i] = Mathf.Clamp(samples[i], -0.95f, 0.95f);

        var clip = AudioClip.Create("Time Up", length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// One struck note: fast attack, exponential decay, fundamental plus a quiet
    /// octave and twelfth so it rings like a bell instead of a test tone.
    /// </summary>
    private static void Strike(float[] buffer, int sampleRate, float frequency, float start,
        float duration, float volume)
    {
        int from = Mathf.Clamp(Mathf.RoundToInt(start * sampleRate), 0, buffer.Length);
        int count = Mathf.Min(Mathf.CeilToInt(duration * sampleRate), buffer.Length - from);

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / sampleRate;
            float attack = Mathf.Clamp01(t / 0.006f);
            float decay = Mathf.Exp(-3.4f * t / duration);
            float phase = 2f * Mathf.PI * frequency * t;
            float wave = Mathf.Sin(phase)
                + 0.30f * Mathf.Sin(phase * 2f)
                + 0.12f * Mathf.Sin(phase * 3f);
            buffer[from + i] += wave * attack * decay * volume * 0.5f;
        }
    }

    private static AudioClip Tone(string name, float[] frequencies, float duration, float volume)
    {
        const int sampleRate = 44100;
        int length = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[length];

        for (int i = 0; i < length; i++)
        {
            float t = (float)i / sampleRate;
            float attack = Mathf.Clamp01(t / 0.01f);
            float release = Mathf.Clamp01((duration - t) / 0.08f);
            float envelope = attack * release;
            float wave = 0f;
            for (int f = 0; f < frequencies.Length; f++)
                wave += Mathf.Sin(2f * Mathf.PI * frequencies[f] * t);
            samples[i] = wave / frequencies.Length * envelope * volume;
        }

        var clip = AudioClip.Create(name, length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    /// <summary>
    /// A step is filtered noise, not a tone: gravel and paving do not have a
    /// pitch. White noise through a one-pole low-pass gives the dull thud, and a
    /// short exponential decay keeps it from overlapping the next stride.
    /// </summary>
    private static AudioClip Footstep(string name, float duration, float volume)
    {
        const int sampleRate = 44100;
        int length = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[length];

        // Seeded so the two samples differ from each other but not from run to
        // run; an unseeded Random would rebuild a different clip every load.
        var noise = new System.Random(name.GetHashCode());
        float smoothed = 0f;

        for (int i = 0; i < length; i++)
        {
            float t = (float)i / sampleRate;
            float white = (float)(noise.NextDouble() * 2.0 - 1.0);

            // One-pole low-pass at roughly 900 Hz removes the hiss and leaves the
            // body of the footfall.
            smoothed += (white - smoothed) * 0.12f;

            float attack = Mathf.Clamp01(t / 0.004f);
            float decay = Mathf.Exp(-t * 26f);
            samples[i] = smoothed * attack * decay * volume;
        }

        var clip = AudioClip.Create(name, length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip ChordLoop(string name, float duration)
    {
        const int sampleRate = 44100;
        int length = Mathf.CeilToInt(sampleRate * duration);
        var samples = new float[length];

        // Gentle lo-fi loop: I - vi - IV - V in C major (C, Am, F, G)
        // Each chord holds for 4 seconds over a 16-second loop.
        float[][] chords = new[]
        {
            new[] { 261.63f, 329.63f, 392.00f, 523.25f }, // C major
            new[] { 220.00f, 261.63f, 329.63f, 440.00f }, // A minor
            new[] { 174.61f, 261.63f, 349.23f, 523.25f }, // F major
            new[] { 196.00f, 246.94f, 293.66f, 392.00f }, // G major
        };

        for (int i = 0; i < length; i++)
        {
            float t = (float)i / sampleRate;
            float chordTime = t % 16f;
            int chordIndex = (int)(chordTime / 4f);
            if (chordIndex >= chords.Length)
                chordIndex = chords.Length - 1;

            float[] chord = chords[chordIndex];

            float attack = Mathf.Clamp01((chordTime % 4f) / 0.05f);
            float release = Mathf.Clamp01((4f - (chordTime % 4f)) / 1.2f);
            float envelope = attack * release;

            float wave = 0f;
            for (int f = 0; f < chord.Length; f++)
                wave += Mathf.Sin(2f * Mathf.PI * chord[f] * t) / chord.Length;

            // Simple low-pass feel: blend with previous sample
            if (i > 0)
                samples[i] = Mathf.Lerp(samples[i - 1], wave * envelope * 0.18f, 0.12f);
            else
                samples[i] = wave * envelope * 0.18f;
        }

        var clip = AudioClip.Create(name, length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}