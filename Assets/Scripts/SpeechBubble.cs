using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The comic balloon that floats over a character's head. It is a world-space
/// uGUI canvas built at runtime: rounded panel, speaker name, body line, and a
/// small diamond tail pointing down at the head. The panel yaws to face the
/// camera every frame and fades itself out once the line has been up long
/// enough, so the owner only has to call Show and forget about it.
///
/// Lives on its own component because two very different characters talk: the
/// patrolling students and the stationary instructor. Same balloon, same
/// behaviour, one implementation.
/// </summary>
public sealed class SpeechBubble : MonoBehaviour
{
    private const float FadeTime = 0.35f;
    private const float MinHold = 3.4f;
    private const float MaxHold = 9f;
    private const float HoldPerCharacter = 0.04f;

    private static Sprite sprite;
    private static Font font;
    private static Camera bubbleCamera;

    private CanvasGroup group;
    private Text nameText;
    private Text lineText;
    private float timeLeft;

    /// <summary>Seconds left before the line fades. Zero means nothing on screen.</summary>
    public float Remaining => timeLeft;

    public bool IsShowing => timeLeft > 0f;

    /// <summary>
    /// Builds a balloon as a child of <paramref name="host"/>. The offset is in
    /// the host's local space, which keeps the balloon upright over the head
    /// even when the body underneath is turning.
    /// </summary>
    public static SpeechBubble Create(Transform host, Vector3 localOffset,
        float width = 500f, float scale = 0.0046f)
    {
        var go = new GameObject("Speech Bubble", typeof(RectTransform));
        go.transform.SetParent(host, false);
        go.transform.localPosition = localOffset;
        go.transform.localScale = new Vector3(scale, scale, scale);

        var rect = (RectTransform)go.transform;
        rect.sizeDelta = new Vector2(width, 120f);
        rect.pivot = new Vector2(0.5f, 0f);

        var bubble = go.AddComponent<SpeechBubble>();
        bubble.Build();
        go.SetActive(false);
        return bubble;
    }

    public void Show(string speaker, string line)
    {
        if (group == null)
            return;

        nameText.text = speaker;
        lineText.text = line;
        group.alpha = 1f;
        gameObject.SetActive(true);

        // Longer lines stay up longer, with a floor so a short greeting is still
        // readable and a ceiling so a wall of text does not block the view.
        timeLeft = Mathf.Clamp(MinHold + line.Length * HoldPerCharacter, MinHold, MaxHold);
    }

    public void Hide()
    {
        timeLeft = 0f;
        if (gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    /// <summary>
    /// Holds a line open indefinitely, for a prompt that must survive until the
    /// owner takes it down. A very large hold is enough because fade only starts
    /// once the timer drops under the fade window.
    /// </summary>
    public void ShowPersistent(string speaker, string line)
    {
        Show(speaker, line);
        timeLeft = 3600f;
    }

    private void Update()
    {
        if (timeLeft <= 0f)
            return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            Hide();
            return;
        }

        if (timeLeft < FadeTime)
            group.alpha = timeLeft / FadeTime;
    }

    private void LateUpdate()
    {
        if (!gameObject.activeSelf)
            return;

        if (bubbleCamera == null)
            bubbleCamera = Camera.main;
        if (bubbleCamera == null)
            return;

        // uGUI text faces the canvas' local -Z, so -Z has to point at the lens.
        // Yaw only: tilting the panel toward a low camera rakes the text.
        Vector3 toCamera = transform.position - bubbleCamera.transform.position;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
    }

    // ------------------------------------------------------------------
    // Construction
    // ------------------------------------------------------------------

    private void Build()
    {
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 40;

        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 1f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var background = gameObject.AddComponent<Image>();
        background.sprite = BubbleSprite();
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 1f;
        background.color = new Color(0.99f, 0.98f, 0.93f, 1f);
        background.raycastTarget = false;

        var layout = gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(24, 24, 14, 20);
        layout.spacing = 3f;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        nameText = BubbleText("Name", transform, 21, FontStyle.Bold,
            new Color(0.09f, 0.38f, 0.20f));
        lineText = BubbleText("Line", transform, 27, FontStyle.Normal,
            new Color(0.10f, 0.12f, 0.16f));

        var tail = new GameObject("Tail", typeof(RectTransform));
        tail.transform.SetParent(transform, false);
        var tailRect = (RectTransform)tail.transform;
        tailRect.anchorMin = new Vector2(0.5f, 0f);
        tailRect.anchorMax = new Vector2(0.5f, 0f);
        tailRect.pivot = new Vector2(0.5f, 0.5f);
        tailRect.sizeDelta = new Vector2(26f, 26f);
        tailRect.anchoredPosition = new Vector2(0f, -8f);
        tailRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        var tailImage = tail.AddComponent<Image>();
        tailImage.color = new Color(0.99f, 0.98f, 0.93f, 1f);
        tailImage.raycastTarget = false;

        var ignore = tail.AddComponent<LayoutElement>();
        ignore.ignoreLayout = true;
    }

    private static Text BubbleText(string name, Transform parent, int size, FontStyle style, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    /// <summary>
    /// Rounded rectangle generated at runtime so the bubble is not a hard box.
    /// A 64 px tile with an 18 px radius, sliced with the same border, keeps the
    /// corners circular at any panel size.
    /// </summary>
    private static Sprite BubbleSprite()
    {
        if (sprite != null)
            return sprite;

        const int size = 64;
        const float radius = 18f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float dx = Mathf.Max(radius - px, px - (size - radius), 0f);
                float dy = Mathf.Max(radius - py, py - (size - radius), 0f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        return sprite;
    }
}
