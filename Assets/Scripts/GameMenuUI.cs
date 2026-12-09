using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;
using static RuntimeUIFactory;

public sealed class GameMenuUI : MonoBehaviour
{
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

    public void Build(RedLightGameManager game, Font font, Color pale, Color muted)
    {
        _game = game;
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
WASD or arrows move. Mouse looks. Hold Shift to sprint.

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

Ballora Model by @Priorities on Sketchfab
Candle Model by @charliesketch on Sketchfab
Teddy Bear Model by @KieranH on Sketchfab
Menu background from https://wallpapers.com
Background music by R3 Music Box on YouTube

Music Box and other Assets by me

Built with Unity by Vanessa Widmer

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
}
