using UnityEngine;

/// <summary>
/// One learning station. Owns its question data, solved state and pulsing
/// in-world marker so the player can find it without a minimap.
/// </summary>
public sealed class ChallengeStation : MonoBehaviour
{
    public string Title { get; private set; }
    public string Subject { get; private set; }
    public string Prompt { get; private set; }
    public string[] Options { get; private set; }
    public string Explanation { get; private set; }
    public int CorrectIndex { get; private set; }
    public bool IsSolved { get; private set; }
    public float InteractionRadius => 3.8f;

    private Transform beacon;
    private Renderer beaconRenderer;
    private Color accent;
    private ChallengeQuestion[] pool;

    public static ChallengeStation Create(Transform parent, Vector3 position, string title,
        string subject, ChallengeQuestion[] pool, Color accent)
    {
        var root = new GameObject("Station " + title);
        root.transform.SetParent(parent);
        root.transform.position = position;

        var station = root.AddComponent<ChallengeStation>();
        station.Title = title;
        station.Subject = subject;
        station.pool = pool;
        station.accent = accent;
        station.SelectQuestion();

        var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pedestal.name = "Pedestal";
        pedestal.transform.SetParent(root.transform);
        pedestal.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        pedestal.transform.localScale = new Vector3(1.1f, 0.45f, 1.1f);
        var pedestalRenderer = pedestal.GetComponent<Renderer>();
        pedestalRenderer.material.color = new Color(0.16f, 0.18f, 0.22f);

        var beaconObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        beaconObject.name = "Beacon";
        beaconObject.transform.SetParent(root.transform);
        beaconObject.transform.localPosition = new Vector3(0f, 1.9f, 0f);
        Object.Destroy(beaconObject.GetComponent<Collider>());
        station.beacon = beaconObject.transform;
        station.beaconRenderer = beaconObject.GetComponent<Renderer>();
        station.beaconRenderer.material.color = accent;

        return station;
    }

    public bool IsCorrect(int choice) => choice == CorrectIndex;

    /// <summary>
    /// Swaps the tier the station draws from. Called when a difficulty is chosen,
    /// before the run resets, so the first card a player sees already matches the
    /// tier they picked.
    /// </summary>
    public void SetPool(ChallengeQuestion[] source)
    {
        if (source == null || source.Length == 0)
            return;

        pool = source;
        SelectQuestion();
    }

    /// <summary>
    /// Draws a random question from the pool and shuffles its options so the
    /// correct answer is not always in the same slot. Called on every new run.
    /// </summary>
    public void SelectQuestion()
    {
        if (pool == null || pool.Length == 0)
            return;

        var question = pool[Random.Range(0, pool.Length)];
        Prompt = question.Prompt;
        Explanation = question.Explanation;

        int count = question.Options.Length;
        var order = new int[count];
        for (int i = 0; i < count; i++)
            order[i] = i;

        // Fisher-Yates shuffle of the index order.
        for (int i = count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int swap = order[i];
            order[i] = order[j];
            order[j] = swap;
        }

        var shuffled = new string[count];
        for (int i = 0; i < count; i++)
            shuffled[i] = question.Options[order[i]];

        Options = shuffled;
        CorrectIndex = System.Array.IndexOf(order, question.CorrectIndex);
    }

    public void MarkSolved()
    {
        IsSolved = true;
        if (beaconRenderer != null)
        {
            beaconRenderer.material.color = new Color(0.35f, 0.40f, 0.38f);
        }
    }

    public void ResetStation()
    {
        IsSolved = false;
        if (beaconRenderer != null)
            beaconRenderer.material.color = accent;
    }

    private void Update()
    {
        if (IsSolved || beacon == null)
            return;

        float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * 0.14f;
        beacon.localScale = Vector3.one * pulse;
        beacon.Rotate(0f, 70f * Time.deltaTime, 0f, Space.World);
    }
}

/// <summary>
/// One immutable question in a station's pool. Options are stored in their
/// authored order; the station shuffles them per run before display.
/// </summary>
public sealed class ChallengeQuestion
{
    public readonly string Prompt;
    public readonly string[] Options;
    public readonly int CorrectIndex;
    public readonly string Explanation;

    public ChallengeQuestion(string prompt, string[] options, int correctIndex, string explanation)
    {
        Prompt = prompt;
        Options = options;
        CorrectIndex = correctIndex;
        Explanation = explanation;
    }
}
