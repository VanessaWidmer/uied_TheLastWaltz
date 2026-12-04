using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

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
    private GameObject _menuRoot;
    private GameObject _mainMenuPage;
    private GameObject _tutorialPage;
    private GameObject _creditsPage;
    private GameObject _pausePage;
    private RedLightGameManager _game;
    private Button _mainStartButton;
    private Button _tutorialBackButton;
    private Button _creditsBackButton;
    private Button _resumeButton;
    private Text _endTitle;
    private Text _endMessage;
    private float _bloodPulse;

    public static GameHud Create(RedLightGameManager game)
    {
        EnsureEventSystem();
        var root = new GameObject("Game HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var hud = root.AddComponent<GameHud>();
        hud._game = game;
        hud.Build();
        return hud;
    }

    private static void EnsureEventSystem()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem == null)
            eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
        {
            foreach (var module in eventSystem.GetComponents<BaseInputModule>())
                module.enabled = false;
            eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private void Build()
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
        TextBox(controls, "Controls", Vector2.zero, new Vector2(760f, 42f), "WASD / ARROWS MOVE   MOUSE LOOK   SHIFT SPRINT   CTRL / C CROUCH   ESC PAUSE", 13, pale, FontStyle.Bold, TextAnchor.MiddleCenter, font);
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
        SetPhase(true);
        BuildMenus(font, pale, muted);
    }

    private void BuildMenus(Font font, Color pale, Color muted)
    {
        _menuRoot = new GameObject("Menu Screens", typeof(RectTransform));
        _menuRoot.transform.SetParent(transform, false);
        SetFullRect(_menuRoot.GetComponent<RectTransform>());
        _menuRoot.transform.SetAsLastSibling();

        var backgroundObject = new GameObject("Menu background", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        backgroundObject.transform.SetParent(_menuRoot.transform, false);
        SetFullRect(backgroundObject.GetComponent<RectTransform>());
        var background = backgroundObject.GetComponent<RawImage>();
        background.texture = Resources.Load<Texture2D>("UI/MainMenuBackground");
        background.color = background.texture != null ? Color.white : new Color(0.006f, 0.01f, 0.035f, 1f);
        background.raycastTarget = false;

        var wash = ImageBox(_menuRoot.transform, "Blue menu tint", Vector2.zero, Vector2.zero,
            new Color(0.012f, 0.02f, 0.07f, 0.16f), Vector2.zero, Vector2.one);
        wash.raycastTarget = false;

        _mainMenuPage = CreateMenuPage("Main menu page");
        Panel("Menu backing", _mainMenuPage.transform, new Vector2(0.06f, 0.5f), new Vector2(0.06f, 0.5f),
            Vector2.zero, new Vector2(690f, 860f), new Color(0.005f, 0.012f, 0.045f, 0.66f));
        var leftAnchor = new Vector2(0.235f, 0.5f);
        TextBox(_mainMenuPage.transform, "Game title", new Vector2(0f, 236f), new Vector2(610f, 92f),
            "THE LAST WALTZ", 43, pale, FontStyle.Bold, TextAnchor.MiddleCenter, font, leftAnchor, leftAnchor);
        TextBox(_mainMenuPage.transform, "Game subtitle", new Vector2(0f, 177f), new Vector2(550f, 40f),
            "ONE LAST DANCE. ONE LAST RUN.", 17, muted, FontStyle.Bold, TextAnchor.MiddleCenter, font, leftAnchor, leftAnchor);
        _mainStartButton = CreateMenuButton(_mainMenuPage.transform, "Start game", "START GAME",
            new Vector2(0f, 55f), new Vector2(450f, 68f), leftAnchor, pale, font, _game.StartGame);
        CreateMenuButton(_mainMenuPage.transform, "Tutorial", "TUTORIAL",
            new Vector2(0f, -35f), new Vector2(450f, 68f), leftAnchor, pale, font, ShowTutorialPage);
        CreateMenuButton(_mainMenuPage.transform, "Credits", "CREDITS",
            new Vector2(0f, -125f), new Vector2(450f, 68f), leftAnchor, pale, font, ShowCreditsPage);
        TextBox(_mainMenuPage.transform, "Menu footer", new Vector2(0f, -255f), new Vector2(560f, 34f),
            "ESC pauses during play", 14, muted, FontStyle.Normal, TextAnchor.MiddleCenter, font, leftAnchor, leftAnchor);

        _tutorialPage = CreateMenuPage("Tutorial page");
        Panel("Tutorial backing", _tutorialPage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(920f, 760f), new Color(0.008f, 0.014f, 0.05f, 0.91f));
        TextBox(_tutorialPage.transform, "Tutorial title", new Vector2(0f, 288f), new Vector2(780f, 60f),
            "HOW TO PLAY", 37, pale, FontStyle.Bold, TextAnchor.MiddleCenter, font);
        var tutorial = TextBox(_tutorialPage.transform, "Tutorial details", new Vector2(0f, 20f), new Vector2(770f, 480f),
            @"GREEN LIGHT
WASD or arrows move. Mouse looks. Hold Shift to sprint; Ctrl or C crouches.

RED LIGHT
Freeze when the music stops, or hide behind teddy-bear cover.

COLLECT 30 NOTES
Gather 30 golden notes and reach the finish before the timer expires.
Uncollected notes move to a new field location every 5-10 seconds.

PAUSE
Press Escape to pause or resume. Choose Main Menu on the pause screen to leave.",
            19, pale, FontStyle.Normal, TextAnchor.MiddleLeft, font);
        tutorial.horizontalOverflow = HorizontalWrapMode.Wrap;
        tutorial.verticalOverflow = VerticalWrapMode.Overflow;
        _tutorialBackButton = CreateMenuButton(_tutorialPage.transform, "Back to main menu", "BACK",
            new Vector2(0f, -300f), new Vector2(350f, 60f), new Vector2(0.5f, 0.5f), pale, font, ShowMainMenuPage);

        _creditsPage = CreateMenuPage("Credits page");
        Panel("Credits backing", _creditsPage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(820f, 690f), new Color(0.008f, 0.014f, 0.05f, 0.91f));
        TextBox(_creditsPage.transform, "Credits title", new Vector2(0f, 235f), new Vector2(700f, 60f),
            "CREDITS", 37, pale, FontStyle.Bold, TextAnchor.MiddleCenter, font);
        TextBox(_creditsPage.transform, "Credits details", new Vector2(0f, 15f), new Vector2(660f, 330f),
            @"THE LAST WALTZ

Character and music-note models: project assets

Built with Unity

Thank you for playing.",
            21, pale, FontStyle.Normal, TextAnchor.MiddleCenter, font);
        _creditsBackButton = CreateMenuButton(_creditsPage.transform, "Credits back", "BACK",
            new Vector2(0f, -245f), new Vector2(350f, 60f), new Vector2(0.5f, 0.5f), pale, font, ShowMainMenuPage);

        _pausePage = CreateMenuPage("Pause page");
        var pauseShade = ImageBox(_pausePage.transform, "Pause shade", Vector2.zero, Vector2.zero,
            new Color(0f, 0.005f, 0.025f, 0.76f), Vector2.zero, Vector2.one);
        pauseShade.raycastTarget = false;
        Panel("Pause backing", _pausePage.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(620f, 560f), new Color(0.008f, 0.014f, 0.05f, 0.96f));
        TextBox(_pausePage.transform, "Pause title", new Vector2(0f, 155f), new Vector2(520f, 72f),
            "PAUSED", 40, pale, FontStyle.Bold, TextAnchor.MiddleCenter, font);
        TextBox(_pausePage.transform, "Pause hint", new Vector2(0f, 92f), new Vector2(500f, 36f),
            "Press Escape to resume", 17, muted, FontStyle.Normal, TextAnchor.MiddleCenter, font);
        _resumeButton = CreateMenuButton(_pausePage.transform, "Resume", "RESUME",
            new Vector2(0f, -5f), new Vector2(420f, 66f), new Vector2(0.5f, 0.5f), pale, font, _game.ResumeGame);
        CreateMenuButton(_pausePage.transform, "Pause main menu", "MAIN MENU",
            new Vector2(0f, -95f), new Vector2(420f, 66f), new Vector2(0.5f, 0.5f), pale, font, _game.ReturnToMainMenu);

        _tutorialPage.SetActive(false);
        _creditsPage.SetActive(false);
        _pausePage.SetActive(false);
        _menuRoot.SetActive(false);
    }

    private GameObject CreateMenuPage(string name)
    {
        var page = new GameObject(name, typeof(RectTransform));
        page.transform.SetParent(_menuRoot.transform, false);
        SetFullRect(page.GetComponent<RectTransform>());
        return page;
    }

    private static void SetFullRect(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Button CreateMenuButton(Transform parent, string name, string label,
        Vector2 position, Vector2 size, Vector2 anchor, Color textColor, Font font, UnityAction onClick)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        var image = buttonObject.GetComponent<Image>();
        image.sprite = WhiteSprite();
        image.color = new Color(0.04f, 0.07f, 0.15f, 0.91f);
        image.raycastTarget = true;

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(0.06f, 0.09f, 0.18f, 0.92f);
        colors.highlightedColor = new Color(0.2f, 0.17f, 0.3f, 0.98f);
        colors.pressedColor = new Color(0.37f, 0.22f, 0.24f, 1f);
        colors.selectedColor = colors.highlightedColor;
        button.colors = colors;
        button.onClick.AddListener(onClick);
        TextBox(buttonObject.transform, "Button label", Vector2.zero, size, label, 20, textColor,
            FontStyle.Bold, TextAnchor.MiddleCenter, font);
        return button;
    }

    public void ShowMainMenu()
    {
        ShowOnlyMenuPage(_mainMenuPage);
        SelectMenuButton(_mainStartButton);
    }

    public void ShowTutorialPage()
    {
        ShowOnlyMenuPage(_tutorialPage);
        SelectMenuButton(_tutorialBackButton);
    }

    public void ShowCreditsPage()
    {
        ShowOnlyMenuPage(_creditsPage);
        SelectMenuButton(_creditsBackButton);
    }

    public void ShowPauseMenu()
    {
        ShowOnlyMenuPage(_pausePage);
        SelectMenuButton(_resumeButton);
    }

    public void HideMenus()
    {
        if (_menuRoot != null)
            _menuRoot.SetActive(false);
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void ShowMainMenuPage()
    {
        ShowOnlyMenuPage(_mainMenuPage);
        SelectMenuButton(_mainStartButton);
    }

    private void ShowOnlyMenuPage(GameObject page)
    {
        if (_menuRoot == null)
            return;
        _menuRoot.SetActive(true);
        _mainMenuPage.SetActive(page == _mainMenuPage);
        _tutorialPage.SetActive(page == _tutorialPage);
        _creditsPage.SetActive(page == _creditsPage);
        _pausePage.SetActive(page == _pausePage);
    }

    private static void SelectMenuButton(Button button)
    {
        if (button != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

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

        if (_bloodPulse > 0f)
        {
            _bloodPulse = Mathf.MoveTowards(_bloodPulse, 0f, Time.deltaTime * 0.82f);
            _bloodImage.color = new Color(1f, 1f, 1f, _bloodPulse);
        }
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

    private static RectTransform Panel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size, Color color)
    {
        var image = ImageBox(parent, name, position, size, color, anchorMin, anchorMax);
        image.rectTransform.pivot = new Vector2(anchorMin.x, anchorMax.y);
        return image.rectTransform;
    }

    private static Image ImageBox(Transform parent, string name, Vector2 position, Vector2 size, Color color,
        Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
        rect.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.sprite = WhiteSprite();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text TextBox(Transform parent, string name, Vector2 position, Vector2 size,
        string value, int fontSize, Color color, FontStyle style, TextAnchor alignment, Font font,
        Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        var rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
        rect.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = go.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static Sprite WhiteSprite()
    {
        var texture = Texture2D.whiteTexture;
        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
    }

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
