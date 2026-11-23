using UnityEngine;

/// <summary>
/// Boots the entire game from the empty template scene, so no hand-authored
/// scene YAML or .meta GUID wiring is required to get a playable build.
/// </summary>
public static class CampusQuestBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (Object.FindAnyObjectByType<QuestGame>() != null)
            return;

        Application.targetFrameRate = 60;
        var quest = new GameObject("CampusQuest").AddComponent<QuestGame>();
        quest.Initialize();
    }
}
