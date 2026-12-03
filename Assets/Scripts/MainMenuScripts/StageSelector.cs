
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
    public int stageCount = 10;
    public int columns = 5;

    [Tooltip("Stages above this number are locked.")]
    public int highestUnlockedStage = 10;

    public string title = "Select a Stage";

    [Header("Scene loading (optional)")]
    public bool loadSceneOnClick = false;

    [Tooltip("{0} is replaced by the stage number.")]
    public string sceneNameFormat = "Stage{0}";

    [Header("Layout")]
    public Vector2 panelSize = new Vector2(1300, 760);
    public float titleHeight = 130f;
    public float padding = 40f;
    public float spacing = 20f;

    [Header("Colors")]
    public Color backgroundColor = new Color32(20, 20, 32, 255);
    public Color panelColor = new Color32(30, 30, 46, 255);
    public Color buttonColor = new Color32(245, 245, 245, 255);
    public Color buttonHover = new Color32(220, 232, 255, 255);
    public Color buttonPressed = new Color32(180, 195, 230, 255);
    public Color buttonText = new Color32(30, 30, 46, 255);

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
        SetHighestUnlocked(highestUnlockedStage);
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

        highestUnlockedStage = stage;

        for (int i = 0; i < stageButtons.Length; i++)
        {
            bool unlocked = (i + 1) <= stage;

            stageButtons[i].interactable = unlocked;
            stageLabels[i].alpha = unlocked ? 1f : 0.4f;
        }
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
            title,
            72,
            Color.white,
            TextAlignmentOptions.Center,
            FontStyles.Bold
        );

        RectTransform titleRt = titleText.rectTransform;

        titleRt.anchorMin = new Vector2(0, 1);
        titleRt.anchorMax = new Vector2(1, 1);
        titleRt.offsetMin = new Vector2(0, -titleHeight);
        titleRt.offsetMax = Vector2.zero;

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

        for (int i = 0; i < stageCount; i++)
        {
            int stageNumber = i + 1;

            UIButton btn = NewButton(
                "Stage" + stageNumber,
                gridRt,
                "Stage " + stageNumber
            );

            btn.onClick.AddListener(() =>
            {
                StageClicked(stageNumber);
            });

            stageButtons[i] = btn;

            stageLabels[i] =
                btn.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    // =========================================================
    // Stage selection
    // =========================================================

    private void StageClicked(int stageNumber)
    {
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
        colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 1f);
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
        text.fontSizeMax = 48;
        text.overflowMode = TextOverflowModes.Ellipsis;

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
