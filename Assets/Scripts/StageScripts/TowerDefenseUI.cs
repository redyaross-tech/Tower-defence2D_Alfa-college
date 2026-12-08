
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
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
        [HideInInspector]
        public int cost = 50;
    }

    [Header("Towers")]
    public TowerEntry[] towers =
    {
        new TowerEntry { name = "Basic Tower", cost = 50 },
        new TowerEntry { name = "Railgun", cost = 350 },
        new TowerEntry { name = "Sniper", cost = 200 },
    };

    [Header("Start values")]
    // public int maxHealth = 10;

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
    bool[] towerUnlocked;
    UIButton startWaveButton;
    TextMeshProUGUI startWaveLabel;

    int currentGold;

    UIButton pauseButton;
    TextMeshProUGUI pauseLabel;
    GameObject pausedOverlay;
    GameObject gameOverOverlay;
    TextMeshProUGUI gameOverLabel;
    GameObject bossHealthPanel;
    RectTransform bossHealthFill;
    TextMeshProUGUI bossHealthLabel;
    RectTransform bossArmorFill;
    TextMeshProUGUI bossArmorLabel;
    EnemyScript currentBoss;
    bool isPaused;
    bool gameEnded;

    public bool IsPaused => isPaused;
    public bool IsGameOver => gameEnded;

    void Awake()
    {
        ConfigureCanvas();
        BuildUI();

        SetHealth(0, 0); // filled in when the spawned Base starts
        SetScore(0);
        SetGold(0);
        SetWaveRunning(false);
    }

    void Update()
    {
        if (currentBoss == null)
        {
            if (bossHealthPanel.activeSelf)
                bossHealthPanel.SetActive(false);
            return;
        }

        UpdateBossHealthBar();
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

        if (max > 0 && current <= 0)
            SetGameOver(false);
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
            towerButtons[i].interactable = towerUnlocked[i] && gold >= towers[i].cost;
        }
    }

    public void SetTowerCost(int index, int cost)
    {
        if (index < 0 || index >= towers.Length)
        {
            Debug.LogError("TowerDefenseUI: no tower entry at index " + index + ".");
            return;
        }

        towers[index].cost = cost;
        if (towerButtons == null) return;

        if (index >= towerButtons.Length || towerButtons[index] == null)
        {
            Debug.LogError("TowerDefenseUI: no button exists for tower " + (index + 1) + ".");
            return;
        }

        TextMeshProUGUI label = towerButtons[index].GetComponentInChildren<TextMeshProUGUI>();
        if (label == null)
        {
            Debug.LogError("TowerDefenseUI: tower button " + (index + 1) + " has no text label.");
            return;
        }

        label.text = GetTowerButtonLabel(index);
        towerButtons[index].interactable = towerUnlocked[index] && currentGold >= cost;
    }

    public void SetTowerUnlocked(int index, bool unlocked, int requiredStage)
    {
        if (index < 0 || index >= towers.Length)
        {
            Debug.LogError("TowerDefenseUI: no tower entry at index " + index + ".");
            return;
        }

        towerUnlocked[index] = unlocked;
        if (towerButtons == null) return;

        if (index >= towerButtons.Length || towerButtons[index] == null)
        {
            Debug.LogError("TowerDefenseUI: no button exists for tower " + (index + 1) + ".");
            return;
        }

        TextMeshProUGUI label = towerButtons[index].GetComponentInChildren<TextMeshProUGUI>();
        if (label == null)
        {
            Debug.LogError("TowerDefenseUI: tower button " + (index + 1) + " has no text label.");
            return;
        }

        label.text = unlocked
            ? GetTowerButtonLabel(index)
            : towers[index].name + "\n<size=18><color=#FFD54F>" +
              towers[index].cost + "g - Complete Stage " + requiredStage + "</color></size>";
        towerButtons[index].interactable = unlocked && currentGold >= towers[index].cost;
    }

    string GetTowerButtonLabel(int index)
    {
        return towers[index].name + "\n<size=20><color=#FFD54F>" +
               towers[index].cost + "g</color></size>";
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
        SetGameOver(true);
    }

    public void SetGameOver(bool won)
    {
        if (gameEnded) return;

        gameEnded = true;
        if (won)
            StageProgression.RecordCompletion(SceneManager.GetActiveScene().name);

        isPaused = true;
        Time.timeScale = 0f;
        bossHealthPanel.SetActive(false);

        pausedOverlay.SetActive(false);
        pauseButton.interactable = false;
        startWaveButton.interactable = false;
        foreach (UIButton towerButton in towerButtons)
            towerButton.interactable = false;

        OnPauseChanged?.Invoke(true);
        gameOverLabel.text = won ? "VICTORY!" : "DEFEAT";
        gameOverOverlay.SetActive(true);
    }

    public void ShowBossHealth(EnemyScript boss)
    {
        if (boss == null) return;

        currentBoss = boss;
        bossHealthPanel.SetActive(true);
        UpdateBossHealthBar();
    }

    void RestartLevel()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("TowerDefenseUI: the current scene '" + sceneName + "' is not included in the build.");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    void ReturnToMainMenu()
    {
        const string sceneName = "MainMenu";
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("TowerDefenseUI: the MainMenu scene is not included in the build.");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    void ReturnToStageSelector()
    {
        const string sceneName = "MainMenu";
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("TowerDefenseUI: the MainMenu scene is not included in the build.");
            return;
        }

        MenuManager.RequestStageSelectorOnNextLoad();
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    public void TogglePause()
    {
        SetPaused(!isPaused);
    }

    public void SetPaused(bool paused)
    {
        if (gameEnded && !paused) return;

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
        BuildBossHealthBar();
        BuildGameOverOverlay();
    }

    void BuildBossHealthBar()
    {
        var panel = NewImage("BossHealthBar", transform, new Color(0.08f, 0.08f, 0.12f, 0.95f));
        panel.raycastTarget = false;
        var panelRect = panel.rectTransform;
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -topBarHeight - 12f);
        panelRect.sizeDelta = new Vector2(600f, 64f);

        var healthBackground = NewImage("HealthBackground", panel.transform, new Color32(15, 15, 24, 255));
        var healthRect = healthBackground.rectTransform;
        healthRect.anchorMin = new Vector2(0f, 0.5f);
        healthRect.anchorMax = Vector2.one;
        healthRect.offsetMin = new Vector2(3f, 2f);
        healthRect.offsetMax = new Vector2(-3f, -2f);

        var healthFill = NewImage("HealthFill", healthBackground.transform, healthColor);
        healthFill.raycastTarget = false;
        bossHealthFill = healthFill.rectTransform;
        Stretch(bossHealthFill);

        bossHealthLabel = NewText("BossHealthText", healthBackground.transform, "BOSS", 20,
            Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(bossHealthLabel.rectTransform);

        var armorBackground = NewImage("ArmorBackground", panel.transform, new Color32(15, 15, 24, 255));
        var armorRect = armorBackground.rectTransform;
        armorRect.anchorMin = Vector2.zero;
        armorRect.anchorMax = new Vector2(1f, 0.5f);
        armorRect.offsetMin = new Vector2(3f, 2f);
        armorRect.offsetMax = new Vector2(-3f, -2f);

        var armorFill = NewImage("ArmorFill", armorBackground.transform, new Color32(52, 152, 219, 255));
        armorFill.raycastTarget = false;
        bossArmorFill = armorFill.rectTransform;
        Stretch(bossArmorFill);

        bossArmorLabel = NewText("BossArmorText", armorBackground.transform, "ARMOR", 18,
            Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(bossArmorLabel.rectTransform);

        bossHealthPanel = panel.gameObject;
        bossHealthPanel.SetActive(false);
    }

    void UpdateBossHealthBar()
    {
        float maxHealth = currentBoss.MaxHealth;
        float currentHealth = currentBoss.CurrentHealth;
        float ratio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        string bossName = currentBoss.enemyData != null &&
                          !string.IsNullOrWhiteSpace(currentBoss.enemyData.Name)
            ? currentBoss.enemyData.Name.ToUpperInvariant()
            : "BOSS";

        bossHealthFill.anchorMax = new Vector2(ratio, 1f);
        bossHealthLabel.text = bossName + "  |  " +
                               Mathf.CeilToInt(ratio * 100f) + "%";

        float armorRatio = currentBoss.MaxArmor > 0f
            ? Mathf.Clamp01(currentBoss.CurrentArmor / currentBoss.MaxArmor)
            : 0f;
        bossArmorFill.anchorMax = new Vector2(armorRatio, 1f);
        bossArmorLabel.text = currentBoss.MaxArmor > 0f
            ? "ARMOR  |  " + Mathf.CeilToInt(currentBoss.CurrentArmor) +
              " / " + Mathf.CeilToInt(currentBoss.MaxArmor)
            : "NO ARMOR";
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

        var panel = NewImage("PauseMenuPanel", overlay.transform, panelColor).rectTransform;
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(500f, 360f);

        var text = NewText(
            "PausedText",
            panel,
            "PAUSED",
            72,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        text.rectTransform.anchorMin = new Vector2(0f, 0.62f);
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(12f, 0f);
        text.rectTransform.offsetMax = new Vector2(-12f, -12f);

        var resumeButton = NewButton("ResumeButton", panel, "Resume", accentColor);
        SetEndGameButtonRect(resumeButton.GetComponent<RectTransform>(), new Vector2(0f, -45f));
        resumeButton.onClick.AddListener(TogglePause);

        var stageSelectorButton = NewButton("StageSelectorButton", panel, "Back to Stage Select", buttonColor);
        SetEndGameButtonRect(stageSelectorButton.GetComponent<RectTransform>(), new Vector2(0f, -130f));
        stageSelectorButton.onClick.AddListener(ReturnToStageSelector);

        pausedOverlay = overlay.gameObject;
        pausedOverlay.SetActive(false);
    }

    void BuildGameOverOverlay()
    {
        var overlay = NewImage("GameOverOverlay", transform, new Color(0, 0, 0, 0.75f));
        Stretch(overlay.rectTransform);

        var panel = NewImage("GameOverPanel", overlay.transform, panelColor).rectTransform;
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(600, 360);

        gameOverLabel = NewText(
            "GameOverText",
            panel,
            "",
            64,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );
        gameOverLabel.rectTransform.anchorMin = new Vector2(0, 0.55f);
        gameOverLabel.rectTransform.anchorMax = new Vector2(1, 1);
        gameOverLabel.rectTransform.offsetMin = new Vector2(24, 0);
        gameOverLabel.rectTransform.offsetMax = new Vector2(-24, -24);

        var restartButton = NewButton("RestartButton", panel, "Restart", accentColor);
        SetEndGameButtonRect(restartButton.GetComponent<RectTransform>(), new Vector2(0, -55));
        restartButton.onClick.AddListener(RestartLevel);

        var menuButton = NewButton("MainMenuButton", panel, "Main Menu", buttonColor);
        SetEndGameButtonRect(menuButton.GetComponent<RectTransform>(), new Vector2(0, -145));
        menuButton.onClick.AddListener(ReturnToMainMenu);

        overlay.raycastTarget = true;
        gameOverOverlay = overlay.gameObject;
        gameOverOverlay.SetActive(false);
    }

    void SetEndGameButtonRect(RectTransform rect, Vector2 position)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(300, 70);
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
        towerUnlocked = new bool[towers.Length];

        for (int i = 0; i < towers.Length; i++)
        {
            towerUnlocked[i] = true;
            int index = i;

            var btn = NewButton(
                "TowerButton" + (i + 1),
                panel,
                GetTowerButtonLabel(i),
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
