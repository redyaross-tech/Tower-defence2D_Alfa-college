using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Draws a level's road with tile sprites (Road_ES, Road_EW, ...) and puts the core at the end.
///
/// The level comes from a LevelData asset (Create > Tower Defense > Level Data).
/// With a Level assigned you can paint the road in the Scene view (see RoadPathRendererEditor).
/// Without one, the fallback "Corners" list at the bottom is used (the old Stage 1 layout).
///
/// Sprite names use the directions the road connects, always in the order N, E, S, W:
///   Road_EW = straight east-west     Road_NS = straight north-south
///   Road_ES, Road_SW, Road_NW, Road_NE = the four curves
/// You only NEED Road_EW and Road_ES. Any tile you don't have is made by rotating those two
/// (a sprite with the exact name always wins).
///
/// Setup: add this to an empty GameObject at position 0,0,0 (scale 1), drag your road sprites
/// into "Road Sprites", press Play. It only draws. It doesn't spawn or move anything.
/// </summary>
public class RoadPathRenderer : MonoBehaviour
{
    public const int MinimumGridColumns = 12;
    public const int MaximumGridColumns = 32;
    public const int MinimumGridRows = 6;
    public const int MaximumGridRows = 18;

    [Header("Level")]
    [Tooltip("The level to draw. If empty, the fallback 'Corners' list at the bottom is used.")]
    public LevelData level;

    [Header("Road sprites (drag all Road_* sprites here)")]
    public Sprite[] roadSprites;

    [Header("Grid")]
    [Tooltip("Drag your HUD Canvas (the one with TowerDefenseUI) here. The road grid is then fitted " +
             "exactly into the space between the top bar and the side panel, at any window size.")]
    public TowerDefenseUI ui;
    [Tooltip("Used when no UI is assigned: fits the grid to the main camera, leaving room for your HUD.")]
    public bool autoFitToCamera = true;
    [Tooltip("When enabled, the fitted grid may add rows or columns to better fill the play area.")]
    public bool expandGridToFitArea;
    [Range(MinimumGridColumns, MaximumGridColumns)]
    [Tooltip("Grid columns (12-32). These are exact unless Expand Grid To Fit Area is enabled.")]
    public int gridColumns = 16;
    [Range(MinimumGridRows, MaximumGridRows)]
    [Tooltip("Grid rows (6-18). These are exact unless Expand Grid To Fit Area is enabled.")]
    public int gridRows = 9;
    [Range(0f, 0.5f)] public float reservedRight = 0.156f;  // side panel: 300 / 1920
    [Range(0f, 0.5f)] public float reservedTop = 0.065f;    // top bar: 70 / 1080

    [Tooltip("Used when Auto Fit is off: world position of the bottom-left corner of cell (0,0).")]
    public Vector2 origin = new Vector2(-8.9f, -5f);
    [Tooltip("Used when Auto Fit is off: size of one tile in world units.")]
    public float cellSize = 1.15f;
    public int sortingOrder = -10;

    [Header("Background (a world sprite behind the road)")]
    public bool drawBackground = true;
    public Color backgroundColor = new Color32(58, 64, 72, 255);

    [Header("Core (always drawn on the last cell of the path)")]
    [Tooltip("Drag the Base prefab here. It is spawned on the last cell of the path.")]
    public GameObject basePrefab;
    [Tooltip("1 = exactly one cell wide. Raise it if the glow gets cut off or the core looks small.")]
    public float coreScale = 1.2f;

    [Header("Fallback path (used when no Level is assigned): corner cells (column, row)")]
    public Vector2Int[] corners =
    {
        new Vector2Int(0, 3),   // spawn
        new Vector2Int(2, 3),
        new Vector2Int(2, 0),
        new Vector2Int(4, 0),
        new Vector2Int(4, 3),
        new Vector2Int(8, 3),
        new Vector2Int(8, 2),
        new Vector2Int(10, 2),
        new Vector2Int(10, 5),
        new Vector2Int(0, 5),
        new Vector2Int(0, 7),
        new Vector2Int(12, 7),
        new Vector2Int(12, 0),
        new Vector2Int(6, 0),
        new Vector2Int(6, 1),   // goal (base)
    };

    // N, E, S, W as bit flags
    const int N = 1, E = 2, S = 4, W = 8;

    readonly List<Vector2Int> cells = new List<Vector2Int>();
    readonly HashSet<Vector2Int> pathCells = new HashSet<Vector2Int>();
    int fittedGridColumns;
    int fittedGridRows;
    Vector2 fittedAreaOrigin;
    Vector2 fittedAreaSize;
    bool hasFittedArea;

    /// <summary>The core object on the last cell of the path (null if there is none).</summary>
    public Transform Core { get; private set; }

    /// <summary>Grid size: fitted dimensions, or the component/path dimensions before fitting.</summary>
    public int GridColumns { get { return fittedGridColumns > 0 ? fittedGridColumns : ConfiguredGridColumns; } }
    public int GridRows { get { return fittedGridRows > 0 ? fittedGridRows : ConfiguredGridRows; } }

    int ConfiguredGridColumns
    {
        get
        {
            return Mathf.Clamp(
                Mathf.Max(gridColumns, GetPathGridColumns()),
                MinimumGridColumns,
                MaximumGridColumns);
        }
    }

    int ConfiguredGridRows
    {
        get
        {
            return Mathf.Clamp(
                Mathf.Max(gridRows, GetPathGridRows()),
                MinimumGridRows,
                MaximumGridRows);
        }
    }

    int GetPathGridColumns()
    {
        IList<Vector2Int> path = level != null ? (IList<Vector2Int>)level.pathCells : corners;
        int columns = 0;
        if (path == null) return columns;

        foreach (Vector2Int cell in path)
            columns = Mathf.Max(columns, cell.x + 1);
        return columns;
    }

    int GetPathGridRows()
    {
        IList<Vector2Int> path = level != null ? (IList<Vector2Int>)level.pathCells : corners;
        int rows = 0;
        if (path == null) return rows;

        foreach (Vector2Int cell in path)
            rows = Mathf.Max(rows, cell.y + 1);
        return rows;
    }

    System.Collections.IEnumerator Start()
    {
        if (ui != null)
        {
            // Wait one frame so the Canvas Scaler and layout have been applied
            yield return null;
            Canvas.ForceUpdateCanvases();
            FitToRect(ui.PlayArea);
        }
        else if (autoFitToCamera)
        {
            FitToCamera();
        }

        Build();
    }

#if UNITY_EDITOR
    // Edit mode: redraw the preview whenever a field changes (e.g. a different Level is dragged in)
    // and when the scene is opened, so the assigned level is always visible on screen.
    void OnValidate()
    {
        if (Application.isPlaying) return;
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null || Application.isPlaying || !gameObject.scene.IsValid()) return;
            Rebuild();
        };
    }
#endif

    // =====================================================================
    //  Helpers you can use for tower placement, enemy waypoints, etc.
    // =====================================================================

    public Vector3 CellToWorld(Vector2Int c)
    {
        return new Vector3(origin.x + (c.x + 0.5f) * cellSize,
                           origin.y + (c.y + 0.5f) * cellSize, 0f);
    }

    public Vector2Int WorldToCell(Vector3 p)
    {
        return new Vector2Int(Mathf.FloorToInt((p.x - origin.x) / cellSize),
                              Mathf.FloorToInt((p.y - origin.y) / cellSize));
    }

    /// <summary>True if this cell is part of the road (e.g. block building towers here).</summary>
    public bool IsPathCell(Vector2Int c)
    {
        return pathCells.Contains(c);
    }

    /// <summary>World positions of the spawn, the turns and the core, in order. Enemies walk between these.</summary>
    public Vector3[] GetCornerWorldPositions()
    {
        IList<Vector2Int> list = level != null ? (IList<Vector2Int>)level.GetCorners() : corners;

        var pts = new Vector3[list.Count];
        for (int i = 0; i < pts.Length; i++) pts[i] = CellToWorld(list[i]);
        return pts;
    }

    // =====================================================================
    //  Fitting the grid
    // =====================================================================

    // Fits the grid inside a UI rectangle (Overlay canvas: its world corners are screen pixels)
    void FitToRect(RectTransform rect)
    {
        hasFittedArea = false;
        var cam = Camera.main;
        if (cam == null || !cam.orthographic || rect == null)
        {
            Debug.LogWarning("RoadPathRenderer: needs an orthographic camera tagged MainCamera and a UI play area.");
            return;
        }

        var screenCorners = new Vector3[4];
        rect.GetWorldCorners(screenCorners);   // 0 = bottom-left, 2 = top-right
        Vector3 bl = cam.ScreenToWorldPoint(new Vector3(screenCorners[0].x, screenCorners[0].y, cam.nearClipPlane));
        Vector3 tr = cam.ScreenToWorldPoint(new Vector3(screenCorners[2].x, screenCorners[2].y, cam.nearClipPlane));

        float rw = tr.x - bl.x;
        float rh = tr.y - bl.y;
        FitGridToArea(bl, rw, rh);
    }

    [ContextMenu("Fit Grid To Main Camera")]
    void FitToCameraMenu()
    {
        FitToCamera();
    }

    /// <summary>Fits the grid to the main camera, leaving room for the HUD.</summary>
    public void FitToCamera(bool quiet = false)
    {
        hasFittedArea = false;
        var cam = Camera.main;
        if (cam == null || !cam.orthographic)
        {
            if (!quiet)
                Debug.LogWarning("RoadPathRenderer: needs an orthographic camera tagged MainCamera.");
            return;
        }

        float h = cam.orthographicSize * 2f;
        float w = h * cam.aspect;

        FitGridToArea(
            new Vector2(cam.transform.position.x - w / 2f, cam.transform.position.y - h / 2f),
            w * (1f - reservedRight),
            h * (1f - reservedTop));
    }

    void FitGridToArea(Vector2 bottomLeft, float width, float height)
    {
        if (width <= 0f || height <= 0f)
        {
            Debug.LogWarning("RoadPathRenderer: the fitted play area must have positive width and height.");
            hasFittedArea = false;
            fittedGridColumns = 0;
            fittedGridRows = 0;
            return;
        }

        fittedAreaOrigin = bottomLeft;
        fittedAreaSize = new Vector2(width, height);
        hasFittedArea = true;

        int minColumns = ConfiguredGridColumns;
        int minRows = ConfiguredGridRows;
        float sizeFromWidth = width / minColumns;
        float sizeFromHeight = height / minRows;

        fittedGridColumns = minColumns;
        fittedGridRows = minRows;

        if (expandGridToFitArea && sizeFromWidth > sizeFromHeight)
        {
            fittedGridColumns = Mathf.Clamp(
                Mathf.RoundToInt(width / sizeFromHeight),
                minColumns,
                MaximumGridColumns);
        }
        else if (expandGridToFitArea)
        {
            fittedGridRows = Mathf.Clamp(
                Mathf.RoundToInt(height / sizeFromWidth),
                minRows,
                MaximumGridRows);
        }

        cellSize = Mathf.Min(width / fittedGridColumns, height / fittedGridRows);
        float gridWidth = fittedGridColumns * cellSize;
        float gridHeight = fittedGridRows * cellSize;
        origin = new Vector2(
            bottomLeft.x + (width - gridWidth) / 2f,
            bottomLeft.y + (height - gridHeight) / 2f);
    }

    // =====================================================================
    //  Building
    // =====================================================================

    /// <summary>Redraws the road. Works in play mode and in edit mode (used by the Scene-view painter).</summary>
    public void Rebuild()
    {
        if (!Application.isPlaying)
        {
            if (autoFitToCamera)
            {
                FitToCamera(true);
            }
            else
            {
                fittedGridColumns = 0;
                fittedGridRows = 0;
                hasFittedArea = false;
            }
        }

        Build();
    }

    /// <summary>Draws (or redraws) the road.</summary>
    public void Build()
    {
        var old = transform.Find("Road");
        if (old != null) RemoveObject(old.gameObject);

        var root = new GameObject("Road").transform;
        root.SetParent(transform, false);

        if (drawBackground) BuildBackground(root);

        // Look sprites up by their name
        var lookup = new Dictionary<string, Sprite>();
        if (roadSprites != null)
            foreach (var s in roadSprites)
                if (s != null) lookup[s.name] = s;

        if (lookup.Count == 0)
            Debug.LogWarning("RoadPathRenderer: 'Road Sprites' is empty. Drag your Road_* sprites into it.");

        RefreshPath();

        int placed = 0;
        for (int i = 0; i < cells.Count; i++)
        {
            int mask = 0;
            if (i > 0) mask |= Direction(cells[i], cells[i - 1]);
            if (i < cells.Count - 1) mask |= Direction(cells[i], cells[i + 1]);
            if (PlaceTile(root, cells[i], mask, lookup)) placed++;
        }

        if (Application.isPlaying)
            Debug.Log("RoadPathRenderer: placed " + placed + " of " + cells.Count + " road tiles.");

        BuildCore(root);
        IsBuilt = true;

        // In edit mode the drawing is only a preview: don't save it into the scene
        if (!Application.isPlaying) HidePreview(root);
    }

    static void RemoveObject(GameObject go)
    {
        if (Application.isPlaying) Destroy(go);
        else DestroyImmediate(go);
    }

    static void HidePreview(Transform root)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            t.gameObject.hideFlags = HideFlags.DontSaveInEditor | HideFlags.NotEditable;
    }

    /// <summary>True once the grid is fitted and the road is drawn, so the corner positions are final.</summary>
    public bool IsBuilt { get; private set; }

    void BuildCore(Transform root)
    {
        Core = null;
        if (cells.Count == 0) return;

        if (basePrefab == null)
        {
            Debug.LogWarning("RoadPathRenderer: no base prefab. Drag the 'Base' prefab into 'Base Prefab'.");
            return;
        }

        var go = Instantiate(basePrefab, root, false);
        go.name = "Core";
        go.transform.position = CellToWorld(cells[cells.Count - 1]);   // the end of the path

        // Scale so the prefab's sprite is coreScale cells wide
        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            float spriteSize = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
            go.transform.localScale = Vector3.one * (cellSize * coreScale / spriteSize);
            sr.sortingOrder = sortingOrder + 3;   // above the road, below enemies (their order is 0 or more)
        }

        Core = go.transform;
    }

    // A flat colored rectangle behind the road, filling the fitted play area
    void BuildBackground(Transform root)
    {
        var go = new GameObject("Background");
        go.transform.SetParent(root, false);

        // A 1x1 world-unit white sprite, which we scale and tint
        var tex = Texture2D.whiteTexture;
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                                   new Vector2(0.5f, 0.5f), tex.width);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = backgroundColor;
        sr.sortingOrder = sortingOrder - 5;   // well behind the road tiles

        Vector2 backgroundOrigin = hasFittedArea
            ? fittedAreaOrigin
            : origin;
        Vector2 backgroundSize = hasFittedArea
            ? fittedAreaSize
            : new Vector2(GridColumns * cellSize, GridRows * cellSize);
        go.transform.position = new Vector3(
            backgroundOrigin.x + backgroundSize.x / 2f,
            backgroundOrigin.y + backgroundSize.y / 2f,
            0f);
        go.transform.localScale = new Vector3(backgroundSize.x, backgroundSize.y, 1f);
    }

    // Collects every cell of the path (from the Level, or from the fallback corners)
    void RefreshPath()
    {
        cells.Clear();
        pathCells.Clear();

        if (level != null) cells.AddRange(level.pathCells);
        else cells.AddRange(LevelData.ExpandCorners(corners));

        foreach (var c in cells) pathCells.Add(c);
    }

    static int Direction(Vector2Int from, Vector2Int to)
    {
        var d = to - from;
        if (d.y > 0) return N;
        if (d.x > 0) return E;
        if (d.y < 0) return S;
        return W;
    }

    static string Letters(int mask)
    {
        string s = "";
        if ((mask & N) != 0) s += "N";
        if ((mask & E) != 0) s += "E";
        if ((mask & S) != 0) s += "S";
        if ((mask & W) != 0) s += "W";
        return s;
    }

    bool PlaceTile(Transform root, Vector2Int cell, int mask, Dictionary<string, Sprite> lookup)
    {
        string exactName = "Road_" + Letters(mask);
        Sprite sprite;
        float rotation = 0f;

        if (!lookup.TryGetValue(exactName, out sprite))
        {
            // No sprite with that exact name: rotate Road_EW (straight) or Road_ES (curve)
            string baseName;
            switch (mask)
            {
                case N: case S: case N | S: baseName = "Road_EW"; rotation = 90f; break;   // vertical
                case E: case W: case E | W: baseName = "Road_EW"; rotation = 0f; break;    // horizontal
                case E | S: baseName = "Road_ES"; rotation = 0f; break;
                case S | W: baseName = "Road_ES"; rotation = -90f; break;
                case N | W: baseName = "Road_ES"; rotation = 180f; break;
                case N | E: baseName = "Road_ES"; rotation = 90f; break;
                default: baseName = null; break;
            }

            if (baseName == null || !lookup.TryGetValue(baseName, out sprite))
            {
                Debug.LogWarning("RoadPathRenderer: missing sprite " + (baseName ?? exactName) +
                                 " (needed at cell " + cell.x + "," + cell.y + ").");
                return false;
            }
        }

        var go = new GameObject(exactName + " (" + cell.x + "," + cell.y + ")");
        go.transform.SetParent(root, false);
        go.transform.position = CellToWorld(cell);
        go.transform.rotation = Quaternion.Euler(0f, 0f, rotation);

        // Scale the sprite so it exactly fills one cell
        float spriteSize = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        go.transform.localScale = Vector3.one * (cellSize / spriteSize);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return true;
    }
}