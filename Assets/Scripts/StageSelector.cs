using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds a "Select a Stage" screen at runtime:
///   - Dark full-screen background
///   - Centered panel with a title
///   - Grid of stage buttons (columns/rows computed for you)
///
/// Setup: create an empty Canvas, add this script to it, press Play.
/// Requires TextMeshPro (Window > TextMeshPro > Import TMP Essentials).
///
/// The panel has a fixed size and is anchored to the center, and the Canvas Scaler
/// is set to Scale With Screen Size, so the whole screen scales together when you
/// resize the Game window. The labels use Auto Size, so they never overflow.
/// </summary>
[RequireComponent(typeof(Canvas))]
[RequireComponent(typeof(CanvasScaler))]
[RequireComponent(typeof(GraphicRaycaster))]
public class StageSelectUI : MonoBehaviour
{
    [Header("Stages")]
    public int stageCount = 10;
    public int columns = 5;
    [Tooltip("Stages above this number are locked (greyed out).")]
    public int highestUnlockedStage = 10;
    public string title = "Select a Stage";

    [Header("Scene loading (optional)")]
    public bool loadSceneOnClick = false;
    [Tooltip("{0} is replaced by the stage number. Scenes must be added in Build Settings.")]
    public string sceneNameFormat = "Stage{0}";

    [Header("Layout (in reference pixels, 1920x1080)")]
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

    /// <summary>Called with the stage number (1-based) when a stage button is clicked.</summary>
    public event Action<int> OnStageSelected;

    /// <summary>Called when the Back button is clicked.</summary>
    public event Action OnBackClicked;

    Button[] stageButtons;
    TextMeshProUGUI[] stageLabels;
    bool built;

    // Awake runs the first time this GameObject becomes active, so if the canvas
    // starts disabled, nothing is drawn until you call SetActive(true) on it.
    void Awake()
    {
        EnsureBuilt();
    }

    void EnsureBuilt()
    {
        if (built) return;
        built = true;
        ConfigureCanvas();
        BuildUI();
        SetHighestUnlocked(highestUnlockedStage);
    }

    // =====================================================================
    //  Public API
    // =====================================================================

    public void SetHighestUnlocked(int stage)
    {
        EnsureBuilt();
        highestUnlockedStage = stage;
        for (int i = 0; i < stageButtons.Length; i++)
        {
            bool unlocked = (i + 1) <= stage;
            stageButtons[i].interactable = unlocked;
            stageLabels[i].alpha = unlocked ? 1f : 0.4f;
        }
    }

    // =====================================================================
    //  Building the UI
    // =====================================================================

    void ConfigureCanvas()
    {
        GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    void BuildUI()
    {
        // Full-screen background
        var bg = NewImage("Background", transform, backgroundColor).rectTransform;
        Stretch(bg);

        // Centered panel with a fixed size
        var panel = NewImage("Panel", transform, panelColor).rectTransform;
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = panelSize;
        panel.anchoredPosition = Vector2.zero;

        // Title (top of the panel)
        var titleText = NewText("Title", panel, title, 72, Color.white,
                                TextAlignmentOptions.Center, FontStyles.Bold);
        var titleRt = titleText.rectTransform;
        titleRt.anchorMin = new Vector2(0, 1);
        titleRt.anchorMax = new Vector2(1, 1);
        titleRt.offsetMin = new Vector2(0, -titleHeight);
        titleRt.offsetMax = Vector2.zero;

        // Back button (top-left corner of the panel)
        var back = NewButton("BackButton", panel, "Back");
        var backRt = (RectTransform)back.transform;
        backRt.anchorMin = new Vector2(0, 1);
        backRt.anchorMax = new Vector2(0, 1);
        backRt.pivot = new Vector2(0, 1);
        backRt.sizeDelta = new Vector2(200, 70);
        backRt.anchoredPosition = new Vector2(30, -30);
        back.onClick.AddListener(() => OnBackClicked?.Invoke());

        // Grid container (everything below the title)
        var gridRt = NewRect("StageGrid", panel);
        gridRt.anchorMin = Vector2.zero;
        gridRt.anchorMax = Vector2.one;
        gridRt.offsetMin = new Vector2(padding, padding);
        gridRt.offsetMax = new Vector2(-padding, -titleHeight);

        int cols = Mathf.Max(1, columns);
        int rows = Mathf.Max(1, Mathf.CeilToInt(stageCount / (float)cols));

        float gridW = panelSize.x - padding * 2f;
        float gridH = panelSize.y - titleHeight - padding;
        float cellW = (gridW - spacing * (cols - 1)) / cols;
        float cellH = (gridH - spacing * (rows - 1)) / rows;
        float cell = Mathf.Min(cellW, cellH);   // square buttons that always fit

        var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cell, cell);
        grid.spacing = new Vector2(spacing, spacing);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;

        // Stage buttons
        stageButtons = new Button[stageCount];
        stageLabels = new TextMeshProUGUI[stageCount];
        for (int i = 0; i < stageCount; i++)
        {
            int stageNumber = i + 1;   // capture for the lambda
            var btn = NewButton("Stage" + stageNumber, gridRt, "Stage " + stageNumber);
            btn.onClick.AddListener(() => StageClicked(stageNumber));
            stageButtons[i] = btn;
            stageLabels[i] = btn.GetComponentInChildren<TextMeshProUGUI>();
        }
    }

    void StageClicked(int stageNumber)
    {
        OnStageSelected?.Invoke(stageNumber);

        if (loadSceneOnClick)
            SceneManager.LoadScene(string.Format(sceneNameFormat, stageNumber));
    }

    // =====================================================================
    //  Small helpers
    // =====================================================================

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

    TextMeshProUGUI NewText(string name, Transform parent, string text, float size, Color color,
                            TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        return t;
    }

    Button NewButton(string name, Transform parent, string label)
    {
        var img = NewImage(name, parent, Color.white);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        var colors = btn.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonHover;
        colors.pressedColor = buttonPressed;
        colors.selectedColor = buttonHover;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.5f, 1f);
        colors.fadeDuration = 0.1f;
        btn.colors = colors;

        var text = NewText("Label", img.transform, label, 40, buttonText,
                           TextAlignmentOptions.Center, FontStyles.Bold);

        // Fill the button with some margin, and shrink the text to fit
        var rt = text.rectTransform;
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

    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}