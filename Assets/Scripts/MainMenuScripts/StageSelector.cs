
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Explicitly use Unity's UI Button component
using UIButton = UnityEngine.UI.Button;

/// <summary>
/// Builds a "Select a Stage" screen at runtime.
/// Requires TextMeshPro (Window > TextMeshPro > Import TMP Essentials).
/// </summary>
[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(CanvasScaler))]
[RequireComponent(typeof(GraphicRaycaster))]
public class StageSelectUI : MonoBehaviour
{
    [Header("Stages")]
    public int stageCount = 6;
    public int columns = 5;

    [Tooltip("Stages above this number are locked.")]
    private int highestUnlockedStage = 1;

    public string title = "Select a Stage";

    [Header("Scene loading (optional)")]
    public bool loadSceneOnClick = false;

    [Tooltip("{0} is replaced by the stage number.")]
    public string sceneNameFormat = "Stage{0}";

    [Header("Layout")]
    public Vector2 panelSize = new Vector2(1380, 780);
    public float titleHeight = 200f;
    public float padding = 54f;
    public float spacing = 24f;

    [Header("Colors")]
    public Color backgroundColor = new Color32(8, 13, 18, 255);
    public Color panelColor = new Color32(20, 29, 37, 255);
    public Color buttonColor = new Color32(37, 49, 56, 255);
    public Color buttonHover = new Color32(238, 137, 67, 255);
    public Color buttonPressed = new Color32(190, 83, 43, 255);
    public Color buttonText = new Color32(238, 232, 216, 255);

    /// <summary>
    /// Called with the selected stage number (1-based).
    /// </summary>
    public event Action<int> OnStageSelected;

    /// <summary>
    /// Called when the Back button is clicked.
    /// </summary>
    public event Action OnBackClicked;

    private UIButton[] stageButtons;
    private TextMeshProUGUI[] stageLabels;
    private TextMeshProUGUI[] stageStars;
    private Image[] stageAccents;
    private TextMeshProUGUI totalStarsLabel;
    private bool built;

    private void Awake()
    {
        EnsureBuilt();
    }

    private void EnsureBuilt()
    {
        if (built)
            return;

        built = true;

        ConfigureCanvas();
        BuildUI();
        SetHighestUnlocked(StageProgression.HighestUnlockedStage);
    }

    // =========================================================
    // Public API
    // =========================================================

    public void SetHighestUnlocked(int stage)
    {
        if (!built)
        {
            EnsureBuilt();
            return;
        }

        highestUnlockedStage = Mathf.Clamp(stage, 1, stageCount);

        for (int i = 0; i < stageButtons.Length; i++)
        {
            bool unlocked = (i + 1) <= highestUnlockedStage;
            bool completed = StageProgression.StarsForStage(i + 1) > 0;

            stageButtons[i].interactable = unlocked;
            stageLabels[i].alpha = unlocked ? 1f : 0.4f;
            stageStars[i].text = completed ? "★" : "☆";
            stageStars[i].color = completed
                ? new Color32(255, 213, 79, 255)
                : new Color32(120, 130, 135, 255);
            stageAccents[i].color = unlocked
                ? new Color32(238, 137, 67, 255)
                : new Color32(80, 91, 94, 255);
        }

        totalStarsLabel.text = "★  " + StageProgression.TotalStars(stageCount) + " / " + stageCount;
    }

    // =========================================================
    // Canvas configuration
    // =========================================================

    private void ConfigureCanvas()
    {
        GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    // =========================================================
    // Build UI
    // =========================================================

    private void BuildUI()
    {
        // Background
        RectTransform bg = NewImage(
            "Background",
            transform,
            backgroundColor
        ).rectTransform;

        Stretch(bg);

        // Main panel
        RectTransform panel = NewImage(
            "Panel",
            transform,
            panelColor
        ).rectTransform;

        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = panelSize;
        panel.anchoredPosition = Vector2.zero;

        // Title
        TextMeshProUGUI titleText = NewText(
            "Title",
            panel,
            title.ToUpperInvariant(),
            56,
            new Color32(238, 232, 216, 255),
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        RectTransform titleRt = titleText.rectTransform;

        titleRt.anchorMin = new Vector2(0, 1);
        titleRt.anchorMax = new Vector2(1, 1);
        titleRt.offsetMin = new Vector2(padding, -112);
        titleRt.offsetMax = new Vector2(-padding, -18);
        titleText.characterSpacing = 5f;

        TextMeshProUGUI subtitle = NewText(
            "Subtitle",
            panel,
            "CORE DEFENSE NETWORK  //  DEPLOYMENT SELECTION",
            18,
            new Color32(68, 205, 184, 255),
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );
        RectTransform subtitleRt = subtitle.rectTransform;
        subtitleRt.anchorMin = new Vector2(0, 1);
        subtitleRt.anchorMax = new Vector2(1, 1);
        subtitleRt.offsetMin = new Vector2(padding, -158);
        subtitleRt.offsetMax = new Vector2(-padding, -120);
        subtitle.characterSpacing = 2f;

        totalStarsLabel = NewText(
            "TotalStars",
            transform,
            "",
            28,
            new Color32(255, 213, 79, 255),
            TextAlignmentOptions.Right,
            FontStyles.Bold
        );
        RectTransform totalStarsRt = totalStarsLabel.rectTransform;
        totalStarsRt.anchorMin = new Vector2(1f, 1f);
        totalStarsRt.anchorMax = new Vector2(1f, 1f);
        totalStarsRt.pivot = new Vector2(1f, 1f);
        totalStarsRt.sizeDelta = new Vector2(260f, 60f);
        totalStarsRt.anchoredPosition = new Vector2(-32f, -30f);

        RectTransform headerRule = NewImage(
            "HeaderAccent",
            panel,
            new Color32(238, 137, 67, 255)
        ).rectTransform;
        headerRule.anchorMin = new Vector2(0, 1);
        headerRule.anchorMax = new Vector2(1, 1);
        headerRule.offsetMin = new Vector2(padding, -184);
        headerRule.offsetMax = new Vector2(-padding, -181);

        // Back button
        UIButton back = NewButton(
            "BackButton",
            panel,
            "Back"
        );

        RectTransform backRt = (RectTransform)back.transform;

        backRt.anchorMin = new Vector2(0, 1);
        backRt.anchorMax = new Vector2(0, 1);
        backRt.pivot = new Vector2(0, 1);
        backRt.sizeDelta = new Vector2(200, 70);
        backRt.anchoredPosition = new Vector2(30, -30);

        back.onClick.AddListener(() =>
        {
            OnBackClicked?.Invoke();
        });

        // Stage grid
        RectTransform gridRt = NewRect("StageGrid", panel);

        gridRt.anchorMin = Vector2.zero;
        gridRt.anchorMax = Vector2.one;
        gridRt.offsetMin = new Vector2(padding, padding);
        gridRt.offsetMax = new Vector2(-padding, -titleHeight);

        int cols = Mathf.Max(1, columns);
        int rows = Mathf.Max(
            1,
            Mathf.CeilToInt(stageCount / (float)cols)
        );

        float gridW = panelSize.x - padding * 2f;
        float gridH = panelSize.y - titleHeight - padding;

        float cellW = (gridW - spacing * (cols - 1)) / cols;
        float cellH = (gridH - spacing * (rows - 1)) / rows;

        float cell = Mathf.Min(cellW, cellH);

        GridLayoutGroup grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();

        grid.cellSize = new Vector2(cell, cell);
        grid.spacing = new Vector2(spacing, spacing);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;

        // Create stage buttons
        stageButtons = new UIButton[stageCount];
        stageLabels = new TextMeshProUGUI[stageCount];
        stageStars = new TextMeshProUGUI[stageCount];
        stageAccents = new Image[stageCount];

        for (int i = 0; i < stageCount; i++)
        {
            int stageNumber = i + 1;

            UIButton btn = NewButton(
                "Stage" + stageNumber,
                gridRt,
                "STAGE\n" + stageNumber.ToString("00")
            );

            stageAccents[i] = NewImage(
                "StatusAccent",
                btn.transform,
                new Color32(238, 137, 67, 255)
            );
            RectTransform accentRt = stageAccents[i].rectTransform;
            accentRt.anchorMin = new Vector2(0, 1);
            accentRt.anchorMax = new Vector2(1, 1);
            accentRt.pivot = new Vector2(0.5f, 1);
            accentRt.sizeDelta = new Vector2(0, 6);
            accentRt.anchoredPosition = Vector2.zero;
            stageAccents[i].raycastTarget = false;

            btn.onClick.AddListener(() =>
            {
                StageClicked(stageNumber);
            });

            stageButtons[i] = btn;

            stageLabels[i] =
                btn.GetComponentInChildren<TextMeshProUGUI>();
            RectTransform labelRt = stageLabels[i].rectTransform;
            labelRt.anchorMin = new Vector2(0.05f, 0.24f);
            labelRt.anchorMax = new Vector2(0.95f, 0.96f);
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;

            stageStars[i] = NewText(
                "EarnedStar",
                btn.transform,
                "",
                36,
                new Color32(255, 213, 79, 255),
                TextAlignmentOptions.Center,
                FontStyles.Bold
            );
            RectTransform starRt = stageStars[i].rectTransform;
            starRt.anchorMin = new Vector2(0f, 0f);
            starRt.anchorMax = new Vector2(1f, 0.28f);
            starRt.offsetMin = new Vector2(4f, 2f);
            starRt.offsetMax = new Vector2(-4f, -2f);
        }
    }

    // =========================================================
    // Stage selection
    // =========================================================

    private void StageClicked(int stageNumber)
    {
        if (stageNumber < 1 || stageNumber > highestUnlockedStage)
            return;

        OnStageSelected?.Invoke(stageNumber);

        if (loadSceneOnClick)
        {
            string sceneName = string.Format(
                sceneNameFormat,
                stageNumber
            );

            SceneManager.LoadScene(sceneName);
        }
    }

    // =========================================================
    // UI helper methods
    // =========================================================

    private RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform)
        );

        go.transform.SetParent(parent, false);

        return go.GetComponent<RectTransform>();
    }

    private Image NewImage(
        string name,
        Transform parent,
        Color color
    )
    {
        RectTransform rt = NewRect(name, parent);

        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = Resources.GetBuiltinResource<Sprite>("UI/Skin/UISprite.psd");
        img.color = color;

        return img;
    }

    private TextMeshProUGUI NewText(
        string name,
        Transform parent,
        string text,
        float size,
        Color color,
        TextAlignmentOptions align,
        FontStyles style = FontStyles.Normal
    )
    {
        RectTransform rt = NewRect(name, parent);

        TextMeshProUGUI t =
            rt.gameObject.AddComponent<TextMeshProUGUI>();

        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;

        return t;
    }

    private UIButton NewButton(
        string name,
        Transform parent,
        string label
    )
    {
        Image img = NewImage(
            name,
            parent,
            Color.white
        );

        UIButton btn = img.gameObject.AddComponent<UIButton>();

        btn.targetGraphic = img;

        ColorBlock colors = btn.colors;

        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonHover;
        colors.pressedColor = buttonPressed;
        colors.selectedColor = buttonHover;
        colors.disabledColor = new Color32(37, 42, 44, 255);
        colors.fadeDuration = 0.1f;

        btn.colors = colors;

        TextMeshProUGUI text = NewText(
            "Label",
            img.transform,
            label,
            40,
            buttonText,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        RectTransform rt = text.rectTransform;

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8, 8);
        rt.offsetMax = new Vector2(-8, -8);

        text.enableAutoSizing = true;
        text.fontSizeMin = 14;
        text.fontSizeMax = 54;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.characterSpacing = 2f;

        return btn;
    }

    private void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}

public static class StageProgression
{
    private const string HighestUnlockedStageKey = "HighestUnlockedStage";
    private const string StageStarsKeyPrefix = "CompletedStageStars";

    public static int HighestUnlockedStage =>
        Mathf.Max(1, PlayerPrefs.GetInt(HighestUnlockedStageKey, 1));

    public static int StarsForStage(int stageNumber)
    {
        if (stageNumber < 1)
            return 0;

        return Mathf.Clamp(PlayerPrefs.GetInt(StageStarsKeyPrefix + stageNumber, 0), 0, 1);
    }

    public static bool HasCompletedStage(int stageNumber)
    {
        return StarsForStage(stageNumber) > 0;
    }

    public static int TotalStars(int stageCount)
    {
        int total = 0;
        for (int stage = 1; stage <= stageCount; stage++)
            total += StarsForStage(stage);

        return total;
    }

    public static void RecordCompletion(string sceneName)
    {
        const string stagePrefix = "Stage";
        if (!sceneName.StartsWith(stagePrefix, StringComparison.Ordinal) ||
            !int.TryParse(sceneName.Substring(stagePrefix.Length), out int completedStage) ||
            completedStage < 1)
        {
            Debug.LogWarning("StageProgression: cannot determine the completed stage from scene '" + sceneName + "'.");
            return;
        }

        bool progressChanged = false;
        string starsKey = StageStarsKeyPrefix + completedStage;
        if (StarsForStage(completedStage) == 0)
        {
            PlayerPrefs.SetInt(starsKey, 1);
            progressChanged = true;
        }

        int nextStage = completedStage + 1;
        if (Application.CanStreamedLevelBeLoaded("Stage" + nextStage) &&
            nextStage > HighestUnlockedStage)
        {
            PlayerPrefs.SetInt(HighestUnlockedStageKey, nextStage);
            progressChanged = true;
        }

        if (progressChanged)
            PlayerPrefs.Save();
    }
}
