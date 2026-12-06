using UnityEngine;
using UnityEngine.UI;
using static RuntimeUIFactory;

public sealed class GameHud : MonoBehaviour
{
    private Text _phaseText;
    private Text _phaseHint;
    private Image _phasePip;
    private Text _timeText;
    private Text _noteText;
    private Text _healthText;
    private Image _healthFill;
    private Image _progressFill;
    private Image _bloodImage;
    private GameObject _endScreen;
    private GameMenuUI _menus;
    private Text _endTitle;
    private Text _endMessage;
    private float _bloodPulse;
    private Text _pickupFeedback;
    private RectTransform _pickupFeedbackRect;
    private Color _pickupFeedbackColor;
    private Vector2 _pickupFeedbackOrigin;
    private float _pickupFeedbackElapsed;
    private const float PickupFeedbackDuration = 1.35f;

    public static GameHud Create(RedLightGameManager game)
    {
        RuntimeUIFactory.EnsureEventSystem();
        var root = new GameObject("Game HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var hud = root.AddComponent<GameHud>();
        hud.Build(game);
        return hud;
    }

    private void Build(RedLightGameManager game)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        var card = new Color(0.035f, 0.018f, 0.035f, 0.9f);
        var pale = new Color(0.95f, 0.92f, 0.82f);
        var muted = new Color(0.69f, 0.58f, 0.64f);

        var left = Panel("Mission card", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -26f), new Vector2(330f, 112f), card);
        TextBox(left, "Card label", new Vector2(0f, 27f), new Vector2(290f, 30f), "BALLERINA'S BOX", 19, pale, FontStyle.Bold, TextAnchor.MiddleLeft, font);
        TextBox(left, "Card detail", new Vector2(0f, -8f), new Vector2(290f, 46f), "Reach the far gate.\nGather the lost notes.", 15, muted, FontStyle.Normal, TextAnchor.MiddleLeft, font);

        var signal = Panel("Signal card", transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(390f, 112f), card);
        _phasePip = ImageBox(signal, "Signal marker", new Vector2(-151f, 18f), new Vector2(16f, 16f), Color.green);
        _phaseText = TextBox(signal, "Signal phase", new Vector2(10f, 17f), new Vector2(280f, 40f), "GREEN LIGHT", 27, Color.green, FontStyle.Bold, TextAnchor.MiddleCenter, font);
        _phaseHint = TextBox(signal, "Signal instruction", new Vector2(0f, -23f), new Vector2(340f, 30f), "RUN WHILE THE MUSIC PLAYS", 14, pale, FontStyle.Bold, TextAnchor.MiddleCenter, font);

        var status = Panel("Run status", transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -26f), new Vector2(340f, 138f), card);
        TextBox(status, "Timer label", new Vector2(-105f, 43f), new Vector2(115f, 24f), "TIME LEFT", 13, muted, FontStyle.Bold, TextAnchor.MiddleLeft, font);
        _timeText = TextBox(status, "Timer", new Vector2(-105f, 12f), new Vector2(130f, 45f), "01:30", 30, pale, FontStyle.Bold, TextAnchor.MiddleLeft, font);
        TextBox(status, "Note label", new Vector2(78f, 43f), new Vector2(125f, 24f), "NOTES", 13, muted, FontStyle.Bold, TextAnchor.MiddleLeft, font);
        _noteText = TextBox(status, "Note count", new Vector2(92f, 12f), new Vector2(142f, 45f), "00 / 30", 27, new Color(1f, 0.77f, 0.31f), FontStyle.Bold, TextAnchor.MiddleLeft, font);
        TextBox(status, "Health label", new Vector2(-133f, -38f), new Vector2(90f, 22f), "HEALTH", 13, muted, FontStyle.Bold, TextAnchor.MiddleLeft, font);
        _healthText = TextBox(status, "Health count", new Vector2(128f, -38f), new Vector2(56f, 22f), "3 / 3", 14, pale, FontStyle.Bold, TextAnchor.MiddleRight, font);
        ImageBox(status, "Health bar track", new Vector2(0f, -58f), new Vector2(292f, 7f), new Color(0.16f, 0.22f, 0.21f));
        _healthFill = ImageBox(status, "Health bar", new Vector2(-146f, -58f), new Vector2(292f, 7f), new Color(0.78f, 0.12f, 0.28f));
        _healthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        _healthFill.type = Image.Type.Filled;
        _healthFill.fillMethod = Image.FillMethod.Horizontal;
        _healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;

        TextBox(transform, "Distance label", new Vector2(0f, 86f), new Vector2(370f, 24f), "START", 13, pale, FontStyle.Bold, TextAnchor.MiddleLeft, font,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        TextBox(transform, "Finish label", new Vector2(0f, 86f), new Vector2(370f, 24f), "FINISH", 13, pale, FontStyle.Bold, TextAnchor.MiddleRight, font,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        ImageBox(transform, "Course progress track", new Vector2(0f, 68f), new Vector2(370f, 8f), new Color(0.035f, 0.075f, 0.082f, 0.86f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        _progressFill = ImageBox(transform, "Course progress", new Vector2(-185f, 68f), new Vector2(370f, 8f), new Color(0.98f, 0.76f, 0.32f),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        _progressFill.rectTransform.pivot = new Vector2(0f, 0.5f);
        _progressFill.type = Image.Type.Filled;
        _progressFill.fillMethod = Image.FillMethod.Horizontal;
        _progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;

        var controls = Panel("Controls hint", transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(800f, 54f), card);
        TextBox(controls, "Controls", Vector2.zero, new Vector2(760f, 42f), "WASD / ARROWS MOVE   MOUSE LOOK   SHIFT SPRINT   ESC PAUSE", 13, pale, FontStyle.Bold, TextAnchor.MiddleCenter, font);
        TextBox(transform, "Cover tip", new Vector2(-28f, 31f), new Vector2(500f, 28f), "Freeze when the music stops. Cover hides you.", 14, pale, FontStyle.Normal, TextAnchor.MiddleRight, font,
            new Vector2(1f, 0f), new Vector2(1f, 0f));

        _bloodImage = ImageBox(transform, "Blood vignette", Vector2.zero, Vector2.zero, Color.white,
            Vector2.zero, Vector2.one);
        _bloodImage.rectTransform.offsetMin = Vector2.zero;
        _bloodImage.rectTransform.offsetMax = Vector2.zero;
        _bloodImage.sprite = CreateBloodSprite();
        _bloodImage.color = new Color(1f, 1f, 1f, 0f);
        _bloodImage.raycastTarget = false;

        _endScreen = BuildEndScreen(font);
        _endScreen.SetActive(false);
        BuildPickupFeedback(font);
        _menus = gameObject.AddComponent<GameMenuUI>();
        _menus.Build(game, font, pale, muted);
    }

    private void BuildPickupFeedback(Font font)
    {
        var gold = new Color(1f, 0.78f, 0.34f, 1f);
        _pickupFeedback = TextBox(transform, "Pickup feedback", new Vector2(0f, 235f),
            new Vector2(640f, 78f), string.Empty, 38, gold, FontStyle.Bold, TextAnchor.MiddleCenter, font);
        _pickupFeedbackRect = _pickupFeedback.rectTransform;
        _pickupFeedbackOrigin = _pickupFeedbackRect.anchoredPosition;
        var outline = _pickupFeedback.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);
        _pickupFeedback.gameObject.SetActive(false);
    }

    public void ShowMainMenu() => _menus.ShowMainMenu();
    public void ShowPauseMenu() => _menus.ShowPauseMenu();
    public void HideMenus() => _menus.HideMenus();

    private GameObject BuildEndScreen(Font font)
    {
        var root = new GameObject("Round result", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;
        var shade = root.AddComponent<Image>();
        shade.color = new Color(0.018f, 0.006f, 0.02f, 0.88f);
        shade.raycastTarget = false;

        var panel = Panel("Result card", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(700f, 380f), new Color(0.035f, 0.018f, 0.035f, 0.98f));
        _endTitle = TextBox(panel, "Result title", new Vector2(0f, 100f), new Vector2(620f, 66f), "FINISH LINE", 42, new Color(1f, 0.43f, 0.58f), FontStyle.Bold, TextAnchor.MiddleCenter, font);
        _endMessage = TextBox(panel, "Result details", new Vector2(0f, 12f), new Vector2(590f, 90f), "You made it across.", 20, new Color(0.91f, 0.9f, 0.81f), FontStyle.Normal, TextAnchor.MiddleCenter, font);
        TextBox(panel, "Restart prompt", new Vector2(0f, -126f), new Vector2(560f, 42f), "R RUN AGAIN   ESC MAIN MENU", 17, new Color(1f, 0.77f, 0.31f), FontStyle.Bold, TextAnchor.MiddleCenter, font);
        return root;
    }

    public void SetPhase(bool green)
    {
        var accent = green ? new Color(0.55f, 0.94f, 0.46f) : new Color(1f, 0.2f, 0.27f);
        _phaseText.text = green ? "GREEN LIGHT" : "RED LIGHT";
        _phaseText.color = accent;
        _phasePip.color = accent;
        _phaseHint.text = green ? "RUN WHILE THE MUSIC PLAYS" : "FREEZE OR HIDE WHEN IT STOPS";
    }

    public void UpdateRound(float time, int health, int notes, float progress)
    {
        var seconds = Mathf.Max(0, Mathf.CeilToInt(time));
        _timeText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        _noteText.text = notes.ToString("00") + " / " + RedLightGameManager.TotalNotes.ToString("00");
        _healthText.text = health + " / 3";
        _healthFill.fillAmount = Mathf.Clamp01(health / 3f);
        _healthFill.color = health == 1 ? new Color(1f, 0.1f, 0.16f) : new Color(0.78f, 0.12f, 0.28f);
        _progressFill.fillAmount = Mathf.Clamp01(progress);
        UpdatePickupFeedback();

        if (_bloodPulse > 0f)
        {
            _bloodPulse = Mathf.MoveTowards(_bloodPulse, 0f, Time.deltaTime * 0.82f);
            _bloodImage.color = new Color(1f, 1f, 1f, _bloodPulse);
        }
    }

    public void ShowPickupFeedback(string message, Color color)
    {
        if (_pickupFeedback == null)
            return;
        _pickupFeedback.text = message;
        _pickupFeedbackColor = color;
        _pickupFeedback.color = color;
        _pickupFeedbackElapsed = 0f;
        _pickupFeedbackRect.anchoredPosition = _pickupFeedbackOrigin;
        _pickupFeedbackRect.localScale = Vector3.one * 0.88f;
        _pickupFeedback.gameObject.SetActive(true);
    }

    private void UpdatePickupFeedback()
    {
        if (_pickupFeedback == null || !_pickupFeedback.gameObject.activeSelf)
            return;

        _pickupFeedbackElapsed += Time.deltaTime;
        var progress = Mathf.Clamp01(_pickupFeedbackElapsed / PickupFeedbackDuration);
        var fadeProgress = Mathf.Clamp01((progress - 0.32f) / 0.68f);
        var alpha = _pickupFeedbackColor.a * (1f - Mathf.SmoothStep(0f, 1f, fadeProgress));
        _pickupFeedback.color = new Color(_pickupFeedbackColor.r, _pickupFeedbackColor.g, _pickupFeedbackColor.b, alpha);
        _pickupFeedbackRect.anchoredPosition = _pickupFeedbackOrigin + Vector2.up * (progress * 54f);
        var scaleProgress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress / 0.18f));
        _pickupFeedbackRect.localScale = Vector3.one * Mathf.Lerp(0.88f, 1.04f, scaleProgress);

        if (progress >= 1f)
            _pickupFeedback.gameObject.SetActive(false);
    }
    public void ShowHit()
    {
        _bloodPulse = 0.94f;
        _bloodImage.color = new Color(1f, 1f, 1f, _bloodPulse);
    }

    public void ShowEndScreen(bool victory, string title, string message)
    {
        _endTitle.text = title;
        _endTitle.color = victory ? new Color(1f, 0.43f, 0.58f) : new Color(1f, 0.2f, 0.27f);
        _endMessage.text = message;
        _endScreen.SetActive(true);
    }

    public void HideEndScreen() => _endScreen.SetActive(false);

    private static Sprite CreateBloodSprite()
    {
        const int size = 256;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
        {
            name = "Blood edge vignette",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[size * size];
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var nx = Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);
                var ny = Mathf.Abs((y / (float)(size - 1)) * 2f - 1f);
                var edge = Mathf.Max(nx, ny);
                var alpha = Mathf.Pow(Mathf.Clamp01((edge - 0.54f) / 0.46f), 2.2f) * 0.93f;
                pixels[y * size + x] = new Color(0.72f, 0.018f, 0.035f, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
