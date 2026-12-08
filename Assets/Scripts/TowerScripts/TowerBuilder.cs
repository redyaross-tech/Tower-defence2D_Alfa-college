using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the player build towers on empty grid cells.
///
///   1. Click a tower button in the side panel (Tower 1, 2, 3) to pick a tower.
///   2. A see-through preview follows the mouse: green = you can build here, red = you can't.
///   3. Click an empty cell to build. Right-click or Escape cancels.
///
/// A cell is buildable when it is inside the grid, is not part of the road (or the core)
/// and has no tower yet.
///
/// This script keeps track of the player's gold. To give gold (for example when an enemy dies)
/// call AddGold(amount) on it instead of calling ui.SetGold yourself.
///
/// Uses the new Input System package (Mouse.current), so it works with your project settings.
/// </summary>
public class TowerBuilder : MonoBehaviour
{
    [Header("References")]
    public RoadPathRenderer road;
    public TowerDefenseUI ui;
    [Tooltip("Leave empty to use the Main Camera.")]
    public Camera cam;

    [Header("Towers: same order as the buttons")]
    [Tooltip("Each prefab needs a Tower component. Prices and combat stats come from its tower data.")]
    public GameObject[] towerPrefabs;

    [Header("Look")]
    [Tooltip("How much of a cell a tower fills (1 = the whole cell).")]
    [Range(0.3f, 1f)] public float fillOfCell = 0.85f;
    [Tooltip("Towers are raised to at least this Sorting Order (the road is -10, enemies are 10).")]
    public int towerSortingOrder = 5;
    public Color canBuildColor = new Color(0.4f, 1f, 0.4f, 0.65f);
    public Color cannotBuildColor = new Color(1f, 0.3f, 0.3f, 0.65f);

    [Header("Behaviour")]
    [Tooltip("On: the tower stays selected after building so you can place several in a row.")]
    public bool keepSelectedAfterBuilding = false;

    /// <summary>Called after a tower is built: cell, the new tower, and its index (0 = Tower 1).</summary>
    public event Action<Vector2Int, GameObject, int> OnTowerBuilt;

    /// <summary>The player's gold.</summary>
    public int Gold { get; private set; }

    readonly Dictionary<Vector2Int, GameObject> towers = new Dictionary<Vector2Int, GameObject>();
    Transform towersRoot;
    GameObject ghost;
    SpriteRenderer ghostRenderer;
    GameObject rangePreview;
    LineRenderer rangeRenderer;
    Material rangePreviewMaterial;
    int selected = -1;

    // =====================================================================
    //  Setup
    // =====================================================================

    void Start()
    {
        if (cam == null) cam = Camera.main;

        if (road == null || ui == null)
        {
            Debug.LogError("TowerBuilder: drag the Road and the Ui into their fields.");
            enabled = false;
            return;
        }

        if (road.level == null)
        {
            Debug.LogError("TowerBuilder: assign a LevelData asset to the road so starting gold can be loaded.");
            enabled = false;
            return;
        }

        if (towerPrefabs.Length != ui.towers.Length)
            Debug.LogWarning("TowerBuilder: " + towerPrefabs.Length + " tower prefabs but " + ui.towers.Length +
                             " tower buttons. Keep both lists in the same order and length.");

        SortTowersByPrice(Mathf.Min(towerPrefabs.Length, ui.towers.Length));

        towersRoot = new GameObject("Towers").transform;

        Gold = road.level.startGold;
        ui.SetGold(Gold);

        ui.OnTowerSelected += SelectTower;
    }

    void SortTowersByPrice(int towerCount)
    {
        int[] prices = new int[towerCount];
        bool[] hasPrice = new bool[towerCount];

        for (int i = 0; i < towerCount; i++)
        {
            Tower tower = towerPrefabs[i] != null
                ? towerPrefabs[i].GetComponentInChildren<Tower>()
                : null;
            if (tower == null)
            {
                Debug.LogError("TowerBuilder: tower prefab " + (i + 1) +
                               " has no Tower component, so its price cannot be loaded.");
                prices[i] = int.MaxValue;
                continue;
            }

            if (tower.Price < 0)
            {
                Debug.LogError("TowerBuilder: tower prefab " + (i + 1) + " has a negative price.");
                prices[i] = int.MaxValue;
                continue;
            }

            prices[i] = tower.Price;
            hasPrice[i] = true;
        }

        for (int i = 1; i < towerCount; i++)
        {
            int price = prices[i];
            bool validPrice = hasPrice[i];
            GameObject prefab = towerPrefabs[i];
            TowerDefenseUI.TowerEntry entry = ui.towers[i];
            int position = i - 1;

            while (position >= 0 && prices[position] > price)
            {
                prices[position + 1] = prices[position];
                hasPrice[position + 1] = hasPrice[position];
                towerPrefabs[position + 1] = towerPrefabs[position];
                ui.towers[position + 1] = ui.towers[position];
                position--;
            }

            prices[position + 1] = price;
            hasPrice[position + 1] = validPrice;
            towerPrefabs[position + 1] = prefab;
            ui.towers[position + 1] = entry;
        }

        for (int i = 0; i < towerCount; i++)
        {
            if (hasPrice[i])
            {
                ui.SetTowerCost(i, prices[i]);
                Tower tower = towerPrefabs[i].GetComponentInChildren<Tower>();
                bool unlocked = tower.UnlockAfterStage <= 0 ||
                                StageProgression.HasCompletedStage(tower.UnlockAfterStage);
                ui.SetTowerUnlocked(i, unlocked, tower.UnlockAfterStage);
            }
        }
    }

    void OnEnable()
    {
        EnemyScript.EnemyKilled += AddGold;
    }

    void OnDisable()
    {
        EnemyScript.EnemyKilled -= AddGold;
    }

    void OnDestroy()
    {
        if (ui != null) ui.OnTowerSelected -= SelectTower;
        DestroyGhost();
    }

    // =====================================================================
    //  Public API
    // =====================================================================

    public void AddGold(int amount)
    {
        Gold += amount;
        ui.SetGold(Gold);
    }

    public GameObject GetTowerAt(Vector2Int cell)
    {
        GameObject go;
        return towers.TryGetValue(cell, out go) && go != null ? go : null;
    }

    /// <summary>Removes the tower on a cell (no refund). Use this when you sell or lose a tower.</summary>
    public void RemoveTowerAt(Vector2Int cell)
    {
        GameObject go;
        if (towers.TryGetValue(cell, out go))
        {
            if (go != null) Destroy(go);
            towers.Remove(cell);
        }
    }

    /// <summary>True if a tower could be built on this cell (ignores gold).</summary>
    public bool CanBuildAt(Vector2Int cell)
    {
        if (!IsInsideGrid(cell)) return false;
        if (road.IsPathCell(cell)) return false;
        return GetTowerAt(cell) == null;
    }

    // =====================================================================
    //  Selecting and building
    // =====================================================================

    void SelectTower(int index)
    {
        // Clicking the same button again cancels
        if (index == selected)
        {
            Deselect();
            return;
        }

        if (index < 0 || index >= towerPrefabs.Length || towerPrefabs[index] == null)
        {
            Debug.LogWarning("TowerBuilder: no prefab assigned for tower " + (index + 1) + ".");
            return;
        }

        Tower tower = towerPrefabs[index].GetComponentInChildren<Tower>();
        if (tower != null && tower.UnlockAfterStage > 0 &&
            !StageProgression.HasCompletedStage(tower.UnlockAfterStage))
        {
            Debug.LogWarning("TowerBuilder: " + tower.name + " is locked until Stage " +
                             tower.UnlockAfterStage + " is completed.");
            return;
        }

        selected = index;
        CreateGhost();
    }

    void Deselect()
    {
        selected = -1;
        DestroyGhost();
    }

    void Update()
    {
        var mouse = Mouse.current;
        var keyboard = Keyboard.current;

        if (ui.IsPaused)
        {
            SetPreviewActive(false);
            return;
        }

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Deselect();
        if (mouse == null) return;
        if (mouse.rightButton.wasPressedThisFrame) Deselect();
        if (selected < 0) return;

        Vector2 screen = mouse.position.ReadValue();
        Vector2Int cell = ScreenToCell(screen);

        // Only react inside the play area (not over the top bar or the side panel)
        bool inPlay = IsOverPlayArea(screen) && IsInsideGrid(cell);
        if (!inPlay)
        {
            SetPreviewActive(false);
            return;
        }

        bool free = CanBuildAt(cell);
        bool affordable = Gold >= Cost(selected);

        if (ghost != null)
        {
            ghost.SetActive(true);
            ghost.transform.position = road.CellToWorld(cell);
            ghostRenderer.color = (free && affordable) ? canBuildColor : cannotBuildColor;
        }
        if (rangePreview != null)
        {
            rangePreview.SetActive(true);
            rangePreview.transform.position = road.CellToWorld(cell);
            Color color = (free && affordable) ? canBuildColor : cannotBuildColor;
            rangeRenderer.startColor = color;
            rangeRenderer.endColor = color;
        }

        if (mouse.leftButton.wasPressedThisFrame && free && affordable)
            Build(cell);
    }

    void Build(Vector2Int cell)
    {
        int index = selected;
        int cost = Cost(index);

        GameObject tower = Instantiate(towerPrefabs[index], road.CellToWorld(cell), Quaternion.identity, towersRoot);
        FitToCell(tower);
        RaiseSorting(tower);

        towers[cell] = tower;

        Gold -= cost;
        ui.SetGold(Gold);

        if (OnTowerBuilt != null) OnTowerBuilt(cell, tower, index);

        if (!keepSelectedAfterBuilding || Gold < cost)
            Deselect();
    }

    int Cost(int index)
    {
        return index >= 0 && index < ui.towers.Length ? ui.towers[index].cost : 0;
    }

    // =====================================================================
    //  Grid and screen helpers
    // =====================================================================

    bool IsInsideGrid(Vector2Int c)
    {
        return c.x >= 0 && c.y >= 0 && c.x < road.GridColumns && c.y < road.GridRows;
    }

    Vector2Int ScreenToCell(Vector2 screen)
    {
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, cam.nearClipPlane));
        return road.WorldToCell(world);
    }

    bool IsOverPlayArea(Vector2 screen)
    {
        if (ui.PlayArea == null) return true;
        return RectTransformUtility.RectangleContainsScreenPoint(ui.PlayArea, screen, null);
    }

    // =====================================================================
    //  Preview ghost and tower look
    // =====================================================================

    void CreateGhost()
    {
        DestroyGhost();

        var source = towerPrefabs[selected].GetComponentInChildren<SpriteRenderer>();
        if (source == null)
        {
            Debug.LogWarning("TowerBuilder: the tower prefab has no Sprite Renderer, so there is no preview.");
            return;
        }

        ghost = new GameObject("TowerGhost");
        ghostRenderer = ghost.AddComponent<SpriteRenderer>();
        ghostRenderer.sprite = source.sprite;
        ghostRenderer.color = canBuildColor;
        ghostRenderer.sortingOrder = towerSortingOrder + 20;

        FitToCell(ghost);
        ghost.SetActive(false);

        Tower tower = towerPrefabs[selected].GetComponentInChildren<Tower>();
        if (tower == null)
        {
            Debug.LogWarning("TowerBuilder: tower " + (selected + 1) +
                             " has no Tower component, so its range cannot be previewed.");
            return;
        }

        float placedRange = tower.Range * GetFitScale(towerPrefabs[selected]);
        CreateRangePreview(placedRange, ghostRenderer.sortingLayerID);
    }

    void CreateRangePreview(float radius, int sortingLayerId)
    {
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("TowerBuilder: could not find the Sprites/Default shader for the range preview.");
            return;
        }

        rangePreview = new GameObject("TowerRangePreview");
        rangeRenderer = rangePreview.AddComponent<LineRenderer>();
        rangePreviewMaterial = new Material(shader);
        rangeRenderer.sharedMaterial = rangePreviewMaterial;
        rangeRenderer.useWorldSpace = false;
        rangeRenderer.loop = true;
        rangeRenderer.positionCount = 64;
        rangeRenderer.startWidth = 0.035f;
        rangeRenderer.endWidth = 0.035f;
        rangeRenderer.sortingLayerID = sortingLayerId;
        rangeRenderer.sortingOrder = towerSortingOrder + 19;

        for (int i = 0; i < rangeRenderer.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / rangeRenderer.positionCount;
            rangeRenderer.SetPosition(i, new Vector3(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius,
                0f));
        }

        rangePreview.SetActive(false);
    }

    void SetPreviewActive(bool active)
    {
        if (ghost != null) ghost.SetActive(active);
        if (rangePreview != null) rangePreview.SetActive(active);
    }

    void DestroyGhost()
    {
        if (ghost != null) Destroy(ghost);
        if (rangePreview != null) Destroy(rangePreview);
        if (rangePreviewMaterial != null) Destroy(rangePreviewMaterial);
        ghost = null;
        ghostRenderer = null;
        rangePreview = null;
        rangeRenderer = null;
        rangePreviewMaterial = null;
    }

    float GetFitScale(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 1f;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);

        float size = Mathf.Max(b.size.x, b.size.y);
        if (size < 0.0001f) return 1f;

        return road.cellSize * fillOfCell / size;
    }

    // Scales an object so its sprites fill 'fillOfCell' of one cell
    void FitToCell(GameObject go)
    {
        go.transform.localScale *= GetFitScale(go);
    }

    void RaiseSorting(GameObject go)
    {
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>())
            if (sr.sortingOrder < towerSortingOrder)
                sr.sortingOrder = towerSortingOrder;
    }
}