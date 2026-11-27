using UnityEngine;

/// <summary>
/// A paper note tucked on the back wall of a campus building. Hidden from the
/// HOW TO PLAY guide on purpose. Collecting all four (see QuestGame) spawns the
/// side-quest portal. Nothing here is advertised to the player.
/// </summary>
public class SideQuestScroll : MonoBehaviour
{
    public bool collected = false;
    private QuestGame game;

    void Awake()
    {
        game = FindObjectOfType<QuestGame>();
    }

    public void TryCollect()
    {
        if (collected)
            return;
        collected = true;
        gameObject.SetActive(false);
        if (game != null)
            game.CollectSideQuestScroll();
    }
}
