using UnityEngine;

/// <summary>The three ways the campus challenge can be played.</summary>
public enum QuestDifficulty { Easy, Medium, Hard }

/// <summary>
/// One place that owns what a difficulty means. The clock and the question tiers
/// are both keyed off this, so a menu button, the HUD label and the station pool
/// can never disagree about what "hard" is.
/// </summary>
public static class DifficultyKit
{
    // Eight, six and four minutes. The clock is the whole difficulty curve, so
    // these are named rather than inlined at the call sites.
    public const float EasySeconds = 480f;
    public const float MediumSeconds = 360f;
    public const float HardSeconds = 240f;

    public static float SecondsFor(QuestDifficulty difficulty)
    {
        switch (difficulty)
        {
            case QuestDifficulty.Easy: return EasySeconds;
            case QuestDifficulty.Hard: return HardSeconds;
            default: return MediumSeconds;
        }
    }

    public static string LabelFor(QuestDifficulty difficulty)
    {
        switch (difficulty)
        {
            case QuestDifficulty.Easy: return "EASY";
            case QuestDifficulty.Hard: return "HARD";
            default: return "MEDIUM";
        }
    }

    /// <summary>Colour used for the difficulty readout, matching the menu button.</summary>
    public static Color ColorFor(QuestDifficulty difficulty)
    {
        switch (difficulty)
        {
            case QuestDifficulty.Easy: return new Color(0.48f, 0.92f, 0.56f, 1f);
            case QuestDifficulty.Hard: return new Color(1f, 0.55f, 0.46f, 1f);
            default: return new Color(0.98f, 0.82f, 0.38f, 1f);
        }
    }

    /// <summary>One-line menu blurb under each button.</summary>
    public static string BlurbFor(QuestDifficulty difficulty)
    {
        switch (difficulty)
        {
            case QuestDifficulty.Easy: return "Warm-up questions, eight minutes on the clock";
            case QuestDifficulty.Hard: return "Trick questions, four minutes on the clock";
            default: return "Standard questions, six minutes on the clock";
        }
    }

    public static string MinutesText(QuestDifficulty difficulty)
    {
        return Mathf.RoundToInt(SecondsFor(difficulty) / 60f) + " MINUTES";
    }
}
