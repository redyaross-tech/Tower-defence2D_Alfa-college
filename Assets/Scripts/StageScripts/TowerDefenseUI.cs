
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UIButton = UnityEngine.UI.Button;

[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(CanvasScaler))]
[RequireComponent(typeof(GraphicRaycaster))]
public class TowerDefenseUI : MonoBehaviour
{
    [Serializable]
    public class TowerEntry
    {
        public string name = "Tower";
        public int cost = 50;
    }

    [Header("Towers")]
    public TowerEntry[] towers =
    {
        new TowerEntry { name = "Tower 1", cost = 50 },
        new TowerEntry { name = "Tower 2", cost = 100 },
        new TowerEntry { name = "Tower 3", cost = 150 },
    };

    [Header("Start values")]
    public int startGold = 100;
    // public int maxHealth = 10;
    public int totalWaves = 5;

    [Header("Sizes")]
    public float topBarHeight = 70f;
    public float sidePanelWidth = 300f;

    [Header("Play area")]
    public bool drawPlayAreaBackground = false;

    [Header("Colors")]
    public Color panelColor = new Color32(30, 30, 46, 255);
    public Color buttonColor = new Color32(45, 45, 68, 255);
    public Color buttonHover = new Color32(62, 62, 94, 255);
    public Color buttonPressed = new Color32(26, 26, 42, 255);
    public Color accentColor = new Color32(245, 166, 35, 255);
    public Color goldColor = new Color32(255, 213, 79, 255);
    public Color healthColor = new Color32(231, 76, 60, 255);
    public Color playAreaColor = new Color32(58, 64, 72, 255);

    // Events
    public event Action<int> OnTowerSelected;
    public event Action OnStartWaveClicked;
    public event Action<bool> OnPauseChanged;

    // Play area
    public RectTransform PlayArea { get; private set; }

    // Internals
    RectTransform healthFill;
    TextMeshProUGUI healthText, waveText, scoreText, goldText;

    UIButton[] towerButtons;
    UIButton startWaveButton;
    TextMeshProUGUI startWaveLabel;

    int currentGold;

    UIButton pauseButton;
    TextMeshProUGUI pauseLabel;
    GameObject pausedOverlay;
    bool isPaused;

    public bool IsPaused => isPaused;

    void Awake()
    {
        ConfigureCanvas();
        BuildUI();

        SetHealth(0, 0); // filled in when the spawned Base starts
        SetScore(0);
        SetGold(startGold);
        SetWave(1, totalWaves);
        SetWaveRunning(false);
    }

    void OnEnable()
    {
        Base.HealthChanged += SetHealth;
    }

    void OnDisable()
    {
        Base.HealthChanged -= SetHealth;
    }

    // void Start()
    // {
    //     maxHealth = baseScript.MaxHealth;
    // }

    // Public API

    public void SetHealth(int current, int max)
    {
        float ratio = max > 0
            ? Mathf.Clamp01((float)current / max)
            : 0f;

        healthFill.anchorMax = new Vector2(ratio, 1f);
        healthText.text = current + " / " + max;
    }

    public void SetScore(int score)
    {
        scoreText.text = "Score: " + score;
    }

    public void SetGold(int gold)
    {
        currentGold = gold;
        goldText.text = "Gold: " + gold;

        for (int i = 0; i < towerButtons.Length; i++)
        {
            towerButtons[i].interactable = gold >= towers[i].cost;
        }
    }

    public void SetWave(int current, int total)
    {
        waveText.text = "Wave " + current + " / " + total;
    }

    public void SetWaveRunning(bool running)
    {
        startWaveButton.interactable = !running;

        startWaveLabel.text = running
            ? "Wave in progress..."
            : "Start Next Wave";
    }

    public void SetWavesComplete()
    {
        startWaveButton.interactable = false;
        startWaveLabel.text = "All Waves Complete";
    }

    public void TogglePause()
    {
        SetPaused(!isPaused);
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        pausedOverlay.SetActive(paused);
        pauseLabel.text = paused ? "Resume" : "Pause";

        OnPauseChanged?.Invoke(paused);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    // UI Building

    void ConfigureCanvas()
    {
        var canvas = GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    void BuildUI()
    {
        BuildPlayArea();
        BuildTopBar();
        BuildSidePanel();
        BuildPauseOverlay();
    }

    void BuildPauseOverlay()
    {
        var overlay = NewImage(
            "PausedOverlay",
            transform,
            new Color(0, 0, 0, 0.55f)
        );

        overlay.raycastTarget = false;

        var rt = overlay.rectTransform;

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = new Vector2(-sidePanelWidth, -topBarHeight);

        var text = NewText(
            "PausedText",
            overlay.transform,
            "PAUSED",
            72,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        Stretch(text.rectTransform);

        pausedOverlay = overlay.gameObject;
        pausedOverlay.SetActive(false);
    }

    void BuildPlayArea()
    {
        var img = NewImage(
            "PlayArea",
            transform,
            drawPlayAreaBackground ? playAreaColor : Color.clear
        );

        img.raycastTarget = drawPlayAreaBackground;

        PlayArea = img.rectTransform;

        PlayArea.anchorMin = Vector2.zero;
        PlayArea.anchorMax = Vector2.one;
        PlayArea.offsetMin = Vector2.zero;
        PlayArea.offsetMax = new Vector2(-sidePanelWidth, -topBarHeight);
    }

    void BuildTopBar()
    {
        var bar = NewImage("TopBar", transform, panelColor).rectTransform;

        bar.anchorMin = new Vector2(0, 1);
        bar.anchorMax = new Vector2(1, 1);
        bar.offsetMin = new Vector2(0, -topBarHeight);
        bar.offsetMax = Vector2.zero;

        var hlg = bar.gameObject.AddComponent<HorizontalLayoutGroup>();

        hlg.padding = new RectOffset(20, 20, 16, 16);
        hlg.spacing = 24;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        // Health bar
        var healthBg = NewImage(
            "HealthBar",
            bar,
            new Color32(15, 15, 24, 255)
        );

        SetLayout(healthBg.gameObject, prefW: 360);

        healthFill = NewImage(
            "Fill",
            healthBg.transform,
            healthColor
        ).rectTransform;

        healthFill.anchorMin = Vector2.zero;
        healthFill.anchorMax = Vector2.one;
        healthFill.offsetMin = new Vector2(4, 4);
        healthFill.offsetMax = new Vector2(-4, -4);

        healthText = NewText(
            "HealthText",
            healthBg.transform,
            "",
            24,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        Stretch(healthText.rectTransform);

        // Wave
        waveText = NewText(
            "WaveText",
            bar,
            "",
            32,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        SetLayout(waveText.gameObject, flexW: 1);

        // Score
        scoreText = NewText(
            "ScoreText",
            bar,
            "",
            28,
            Color.white,
            TextAlignmentOptions.Right
        );

        SetLayout(scoreText.gameObject, prefW: 220);

        // Gold
        goldText = NewText(
            "GoldText",
            bar,
            "",
            28,
            goldColor,
            TextAlignmentOptions.Right,
            FontStyles.Bold
        );

        SetLayout(goldText.gameObject, prefW: 220);

        // Pause button
        pauseButton = NewButton(
            "PauseButton",
            bar,
            "Pause",
            buttonColor
        );

        pauseLabel = pauseButton.GetComponentInChildren<TextMeshProUGUI>();
        pauseLabel.fontSize = 24;

        SetLayout(pauseButton.gameObject, prefW: 150);

        pauseButton.onClick.AddListener(TogglePause);
    }

    void BuildSidePanel()
    {
        var panel = NewImage("SidePanel", transform, panelColor).rectTransform;

        panel.anchorMin = new Vector2(1, 0);
        panel.anchorMax = new Vector2(1, 1);
        panel.offsetMin = new Vector2(-sidePanelWidth, 0);
        panel.offsetMax = new Vector2(0, -topBarHeight);

        var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();

        vlg.padding = new RectOffset(16, 16, 16, 16);
        vlg.spacing = 12;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Header
        var header = NewText(
            "TowersHeader",
            panel,
            "TOWERS",
            22,
            new Color(1, 1, 1, 0.6f),
            TextAlignmentOptions.Left,
            FontStyles.Bold
        );

        SetLayout(header.gameObject, prefH: 36);

        // Tower buttons
        towerButtons = new UIButton[towers.Length];

        for (int i = 0; i < towers.Length; i++)
        {
            int index = i;

            var btn = NewButton(
                "TowerButton" + (i + 1),
                panel,
                towers[i].name + "\n<size=20><color=#FFD54F>" +
                towers[i].cost + "g</color></size>",
                buttonColor
            );

            SetLayout(btn.gameObject, prefH: 90);

            btn.onClick.AddListener(
                () => OnTowerSelected?.Invoke(index)
            );

            towerButtons[i] = btn;
        }

        // Spacer
        var spacer = NewRect("Spacer", panel);

        SetLayout(spacer.gameObject, flexH: 1);

        // Start wave button
        startWaveButton = NewButton(
            "StartWaveButton",
            panel,
            "Start Next Wave",
            accentColor
        );

        startWaveLabel = startWaveButton.GetComponentInChildren<TextMeshProUGUI>();
        startWaveLabel.color = new Color32(30, 30, 46, 255);

        SetLayout(startWaveButton.gameObject, prefH: 80);

        startWaveButton.onClick.AddListener(
            () => OnStartWaveClicked?.Invoke()
        );
    }

    // Helpers

    RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));

        go.transform.SetParent(parent, false);

        return go.GetComponent<RectTransform>();
    }

    Image NewImage(string name, Transform parent, Color color)
    {
        var rt = NewRect(name, parent);

        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;

        return img;
    }

    TextMeshProUGUI NewText(
        string name,
        Transform parent,
        string text,
        float size,
        Color color,
        TextAlignmentOptions align,
        FontStyles style = FontStyles.Normal
    )
    {
        var rt = NewRect(name, parent);

        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();

        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;

        return t;
    }

    UIButton NewButton(
        string name,
        Transform parent,
        string label,
        Color normal
    )
    {
        var img = NewImage(name, parent, Color.white);

        var btn = img.gameObject.AddComponent<UIButton>();

        btn.targetGraphic = img;

        var colors = btn.colors;

        colors.normalColor = normal;

        colors.highlightedColor =
            normal == accentColor
            ? Color.Lerp(normal, Color.white, 0.2f)
            : buttonHover;

        colors.pressedColor =
            normal == accentColor
            ? Color.Lerp(normal, Color.black, 0.2f)
            : buttonPressed;

        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.35f, 0.35f, 0.4f, 0.8f);
        colors.fadeDuration = 0.1f;

        btn.colors = colors;

        var text = NewText(
            "Label",
            img.transform,
            label,
            26,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        Stretch(text.rectTransform);

        return btn;
    }

    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void SetLayout(
        GameObject go,
        float prefW = -1,
        float prefH = -1,
        float flexW = -1,
        float flexH = -1
    )
    {
        var le = go.GetComponent<LayoutElement>();

        if (le == null)
            le = go.AddComponent<LayoutElement>();

        if (prefW >= 0)
            le.preferredWidth = prefW;

        if (prefH >= 0)
            le.preferredHeight = prefH;

        if (flexW >= 0)
            le.flexibleWidth = flexW;

        if (flexH >= 0)
            le.flexibleHeight = flexH;
    }
}
