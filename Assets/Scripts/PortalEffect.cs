using UnityEngine;

/// <summary>
/// Violet portal that appears once all four hidden notes are found. Spins,
/// pulses and glows; walking into it triggers the side-quest video.
/// </summary>
public class PortalEffect : MonoBehaviour
{
    public QuestGame game;
    public float triggerRadius = 1.8f;
    private Transform ring;
    private Light glow;
    private float t;
    private bool triggered;

    void Awake()
    {
        if (game == null)
            game = FindObjectOfType<QuestGame>();
        ring = transform.Find("Ring");
        glow = GetComponentInChildren<Light>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered)
            return;
        var player = other.GetComponent<FirstPersonPlayer>();
        if (player == null)
            player = other.GetComponentInParent<FirstPersonPlayer>();
        if (player == null)
            return;
        triggered = true;
        if (game != null)
            game.StartSideQuestVideo();
    }

    void Update()
    {
        t += Time.deltaTime;
        if (ring != null)
        {
            ring.Rotate(Vector3.up, 110f * Time.deltaTime, Space.Self);
            float s = 1f + 0.14f * Mathf.Sin(t * 3.2f);
            ring.localScale = new Vector3(s, 1f, s);
        }
        if (glow != null)
            glow.intensity = 3.5f + 2f * Mathf.Sin(t * 2.6f);

        if (triggered)
            return;
        var player = FindObjectOfType<FirstPersonPlayer>();
        if (player == null)
            return;
        if (Vector3.Distance(player.transform.position, transform.position) < triggerRadius)
        {
            triggered = true;
            if (game != null)
                game.StartSideQuestVideo();
        }
    }
}
