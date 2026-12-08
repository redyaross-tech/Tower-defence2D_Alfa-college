using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Adds a Scene-view road painter to RoadPathRenderer.
/// IMPORTANT: this file must be inside a folder named "Editor" (for example Assets/Editor).
///
/// How to paint (select the object with RoadPathRenderer, assign or create a Level, press "Paint road"):
///   - Click a cell to start the road (the first cell is the spawn).
///   - Click a cell in the same row or column as the end of the road (red) to extend it in a straight line.
///   - Backspace or Delete removes the last cell. Ctrl+Z / Ctrl+Y also work.
///   - The last cell is where the core goes.
/// </summary>
[CustomEditor(typeof(RoadPathRenderer))]
public class RoadPathRendererEditor : Editor
{
    const string GridColumnsControlName = "RoadPathGridColumns";
    const string GridRowsControlName = "RoadPathGridRows";

    static bool paintMode;
    string status = "";
    string gridColumnsText;
    string gridRowsText;
    int lastGridColumns;
    int lastGridRows;
    bool gridTextInitialized;

    void OnEnable()
    {
        var road = target as RoadPathRenderer;
        if (road != null)
            ResetGridText(road);
        Undo.undoRedoPerformed += RefreshPreview;
    }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= RefreshPreview;
    }

    void RefreshPreview()
    {
        var road = target as RoadPathRenderer;
        if (road != null && !Application.isPlaying) road.Rebuild();
        SceneView.RepaintAll();
    }

    // =====================================================================
    //  Inspector
    // =====================================================================

    public override void OnInspectorGUI()
    {
        var road = (RoadPathRenderer)target;

        DrawRoadRendererProperties(road);

        GUILayout.Space(10);
        EditorGUILayout.LabelField("Level editor", EditorStyles.boldLabel);

        if (road.level == null)
        {
            EditorGUILayout.HelpBox(
                "No Level assigned. Create one to paint the road in the Scene view.",
                MessageType.Info);

            if (GUILayout.Button("Create Level from the fallback path (Stage 1)"))
                CreateLevel(road, true);
            if (GUILayout.Button("Create empty Level"))
                CreateLevel(road, false);
            return;
        }

        var level = road.level;

        string label = paintMode ? "Painting: ON  (click cells in the Scene view)" : "Paint road in Scene view";
        bool newPaint = GUILayout.Toggle(paintMode, label, "Button", GUILayout.Height(30));
        if (newPaint != paintMode)
        {
            paintMode = newPaint;
            SceneView.RepaintAll();
        }

        EditorGUILayout.LabelField("Road length: " + level.pathCells.Count + " cells");

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Remove last cell")) RemoveLast(road);
            if (GUILayout.Button("Clear road")) ClearRoad(road);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Redraw preview")) road.Rebuild();
            if (GUILayout.Button("Show Level asset")) EditorGUIUtility.PingObject(level);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            bool dirty = EditorUtility.IsDirty(level);
            if (GUILayout.Button(dirty ? "Save road *" : "Save road", GUILayout.Height(26)))
                SaveLevel(level);
            if (GUILayout.Button("Save as new Level", GUILayout.Height(26)))
                SaveLevelAs(road);
        }

        if (GUILayout.Button("New empty Level (then paint it)"))
            NewEmptyLevel(road);

        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.HelpBox(status, MessageType.Warning);

        // Problems with the road
        List<string> problems = level.Validate();
        if (problems.Count == 0)
            EditorGUILayout.HelpBox("The road looks valid.", MessageType.Info);
        else
            foreach (string p in problems)
                EditorGUILayout.HelpBox(p, MessageType.Warning);

        EditorGUILayout.HelpBox(
            "The preview needs the Road_* sprites in 'Road Sprites'. Grid values on this component set " +
            "the scene grid and are copied to the Level asset when changed. Start gold, health and waves " +
            "are edited on the Level asset.",
            MessageType.None);
    }

    void DrawRoadRendererProperties(RoadPathRenderer road)
    {
        serializedObject.Update();
        SerializedProperty columns = serializedObject.FindProperty("gridColumns");
        SerializedProperty rows = serializedObject.FindProperty("gridRows");
        SerializedProperty levelProperty = serializedObject.FindProperty("level");

        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (property.name == "gridColumns")
            {
                DrawGridSizeProperties(
                    road,
                    (LevelData)levelProperty.objectReferenceValue,
                    columns,
                    rows,
                    serializedObject.FindProperty("corners"));
                continue;
            }

            if (property.name == "gridRows")
                continue;

            using (new EditorGUI.DisabledScope(property.name == "m_Script"))
                EditorGUILayout.PropertyField(property, true);
        }

        serializedObject.ApplyModifiedProperties();
    }

    void DrawGridSizeProperties(
        RoadPathRenderer road,
        LevelData level,
        SerializedProperty columns,
        SerializedProperty rows,
        SerializedProperty fallbackCorners)
    {
        SyncGridText(road);

        Event currentEvent = Event.current;
        bool submitColumns = IsEnterPressed(currentEvent, GridColumnsControlName);
        bool submitRows = IsEnterPressed(currentEvent, GridRowsControlName);

        GUI.SetNextControlName(GridColumnsControlName);
        gridColumnsText = EditorGUILayout.TextField(
            new GUIContent(columns.displayName, columns.tooltip), gridColumnsText);
        GUI.SetNextControlName(GridRowsControlName);
        gridRowsText = EditorGUILayout.TextField(
            new GUIContent(rows.displayName, rows.tooltip), gridRowsText);
        EditorGUILayout.LabelField("Press Enter to apply grid changes.", EditorStyles.miniLabel);

        if (submitColumns || submitRows)
        {
            currentEvent.Use();
            CommitGridSize(
                road,
                level,
                columns,
                rows,
                fallbackCorners);
        }
    }

    void CommitGridSize(
        RoadPathRenderer road,
        LevelData level,
        SerializedProperty columns,
        SerializedProperty rows,
        SerializedProperty fallbackCorners)
    {
        int requestedColumns;
        int requestedRows;
        if (!int.TryParse(gridColumnsText, out requestedColumns) ||
            !int.TryParse(gridRowsText, out requestedRows))
        {
            ResetGridText(road);
            return;
        }

        requestedColumns = Mathf.Clamp(
            requestedColumns,
            RoadPathRenderer.MinimumGridColumns,
            RoadPathRenderer.MaximumGridColumns);
        requestedRows = Mathf.Clamp(
            requestedRows,
            RoadPathRenderer.MinimumGridRows,
            RoadPathRenderer.MaximumGridRows);

        bool mapWouldBeOutsideGrid = GridWouldExcludeMap(
            level, road.corners, requestedColumns, requestedRows);
        if (mapWouldBeOutsideGrid &&
            !EditorUtility.DisplayDialog(
                "Grid smaller than map",
                "The new grid size is smaller than the saved road. Do you want to delete the map? " +
                "Confirming clears the road path.",
                "Yes, delete the map",
                "No, keep the current grid"))
        {
            ResetGridText(road);
            return;
        }

        columns.intValue = requestedColumns;
        rows.intValue = requestedRows;

        if (level != null)
        {
            Undo.RecordObject(level, mapWouldBeOutsideGrid ? "Delete map" : "Resize level grid");
            if (mapWouldBeOutsideGrid && level.pathCells != null)
                level.pathCells.Clear();

            level.gridColumns = requestedColumns;
            level.gridRows = requestedRows;
            EditorUtility.SetDirty(level);
        }
        else if (mapWouldBeOutsideGrid)
        {
            Undo.RecordObject(road, "Delete map");
            fallbackCorners.arraySize = 0;
        }

        gridColumnsText = requestedColumns.ToString();
        gridRowsText = requestedRows.ToString();
        lastGridColumns = requestedColumns;
        lastGridRows = requestedRows;
    }

    static bool IsEnterPressed(Event currentEvent, string controlName)
    {
        return currentEvent.rawType == EventType.KeyDown &&
               (currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter) &&
               GUI.GetNameOfFocusedControl() == controlName;
    }

    static bool GridWouldExcludeMap(LevelData level, Vector2Int[] fallbackPath, int columns, int rows)
    {
        IList<Vector2Int> path = level != null ? (IList<Vector2Int>)level.pathCells : fallbackPath;
        if (path == null)
            return false;

        foreach (Vector2Int cell in path)
        {
            if (cell.x < 0 || cell.y < 0 || cell.x >= columns || cell.y >= rows)
                return true;
        }

        return false;
    }

    void SyncGridText(RoadPathRenderer road)
    {
        string focusedControl = GUI.GetNameOfFocusedControl();
        if (!gridTextInitialized || (road.gridColumns != lastGridColumns &&
                                     focusedControl != GridColumnsControlName))
        {
            gridColumnsText = road.gridColumns.ToString();
            lastGridColumns = road.gridColumns;
        }

        if (!gridTextInitialized || (road.gridRows != lastGridRows &&
                                     focusedControl != GridRowsControlName))
        {
            gridRowsText = road.gridRows.ToString();
            lastGridRows = road.gridRows;
        }

        gridTextInitialized = true;
    }

    void ResetGridText(RoadPathRenderer road)
    {
        gridColumnsText = road.gridColumns.ToString();
        gridRowsText = road.gridRows.ToString();
        lastGridColumns = road.gridColumns;
        lastGridRows = road.gridRows;
        gridTextInitialized = true;
    }

    // =====================================================================
    //  Scene view
    // =====================================================================

    void OnSceneGUI()
    {
        var road = (RoadPathRenderer)target;
        if (road == null || road.level == null || Application.isPlaying) return;

        var level = road.level;
        Event e = Event.current;

        // Keep the grid in the same place the game will put it
        if (road.autoFitToCamera) road.FitToCamera(true);

        if (e.type == EventType.Repaint)
            DrawGrid(road, level);

        if (!paintMode) return;

        // Stop Unity from selecting other objects when we click
        int controlId = GUIUtility.GetControlID(FocusType.Passive);
        if (e.type == EventType.Layout)
            HandleUtility.AddDefaultControl(controlId);

        Vector2Int? hover = MouseCell(road, e);

        if (e.type == EventType.Repaint && hover.HasValue && level.IsInside(hover.Value))
        {
            Handles.DrawSolidRectangleWithOutline(CellRect(road, hover.Value),
                new Color(1f, 0.92f, 0.2f, 0.25f), new Color(1f, 0.92f, 0.2f, 1f));
        }

        if (e.type == EventType.MouseDown && e.button == 0 && !e.alt && hover.HasValue)
        {
            Paint(road, hover.Value);
            e.Use();
        }

        if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Backspace || e.keyCode == KeyCode.Delete))
        {
            RemoveLast(road);
            e.Use();
        }

        if (e.type == EventType.MouseMove)
            HandleUtility.Repaint();
    }

    void DrawGrid(RoadPathRenderer road, LevelData level)
    {
        float s = road.cellSize;
        int cols = road.GridColumns;
        int rows = road.GridRows;
        Vector3 o = new Vector3(road.origin.x, road.origin.y, 0f);

        // Grid lines
        Handles.color = new Color(1f, 1f, 1f, 0.18f);
        for (int x = 0; x <= cols; x++)
            Handles.DrawLine(o + new Vector3(x * s, 0f, 0f), o + new Vector3(x * s, rows * s, 0f));
        for (int y = 0; y <= rows; y++)
            Handles.DrawLine(o + new Vector3(0f, y * s, 0f), o + new Vector3(cols * s, y * s, 0f));

        // Road cells
        int count = level.pathCells.Count;
        for (int i = 0; i < count; i++)
        {
            Color fill = new Color(0f, 0.9f, 1f, 0.25f);
            if (i == 0) fill = new Color(0.2f, 1f, 0.3f, 0.45f);                // spawn
            else if (i == count - 1) fill = new Color(1f, 0.25f, 0.2f, 0.5f);   // core

            Handles.DrawSolidRectangleWithOutline(CellRect(road, level.pathCells[i]), fill,
                new Color(0f, 0.9f, 1f, 0.6f));
        }

        if (count > 0)
        {
            Handles.Label(road.CellToWorld(level.pathCells[0]), "SPAWN");
            if (count > 1)
                Handles.Label(road.CellToWorld(level.pathCells[count - 1]), "CORE");
        }
    }

    static Vector3[] CellRect(RoadPathRenderer road, Vector2Int c)
    {
        float s = road.cellSize;
        Vector3 bl = new Vector3(road.origin.x + c.x * s, road.origin.y + c.y * s, 0f);
        return new[]
        {
            bl,
            bl + new Vector3(s, 0f, 0f),
            bl + new Vector3(s, s, 0f),
            bl + new Vector3(0f, s, 0f),
        };
    }

    // The grid cell under the mouse (the Scene view ray hits the z = 0 plane)
    static Vector2Int? MouseCell(RoadPathRenderer road, Event e)
    {
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
        var plane = new Plane(Vector3.back, Vector3.zero);

        float enter;
        if (!plane.Raycast(ray, out enter)) return null;

        return road.WorldToCell(ray.GetPoint(enter));
    }

    // =====================================================================
    //  Editing the road
    // =====================================================================

    void Paint(RoadPathRenderer road, Vector2Int clicked)
    {
        LevelData level = road.level;

        if (!level.IsInside(clicked))
        {
            status = "That cell is outside the grid.";
            return;
        }

        List<Vector2Int> cells = level.pathCells;

        // First click: this cell is the spawn
        if (cells.Count == 0)
        {
            Undo.RecordObject(level, "Paint road");
            cells.Add(clicked);
            Changed(road);
            return;
        }

        Vector2Int last = cells[cells.Count - 1];
        if (clicked == last) return;

        if (clicked.x != last.x && clicked.y != last.y)
        {
            status = "Click in the same row or column as the end of the road (the red cell).";
            return;
        }

        // Add every cell from the end of the road up to the clicked cell
        var step = new Vector2Int(System.Math.Sign(clicked.x - last.x), System.Math.Sign(clicked.y - last.y));
        var toAdd = new List<Vector2Int>();
        Vector2Int c = last;
        while (c != clicked)
        {
            c += step;
            if (cells.Contains(c))
            {
                status = "The road would cross itself at " + c + ".";
                return;
            }
            toAdd.Add(c);
        }

        Undo.RecordObject(level, "Paint road");
        cells.AddRange(toAdd);
        Changed(road);
    }

    void RemoveLast(RoadPathRenderer road)
    {
        LevelData level = road.level;
        if (level == null || level.pathCells.Count == 0) return;

        Undo.RecordObject(level, "Remove road cell");
        level.pathCells.RemoveAt(level.pathCells.Count - 1);
        Changed(road);
    }

    void ClearRoad(RoadPathRenderer road)
    {
        LevelData level = road.level;
        if (level == null || level.pathCells.Count == 0) return;

        if (!EditorUtility.DisplayDialog("Clear road", "Remove the whole road from this level?", "Clear", "Cancel"))
            return;

        Undo.RecordObject(level, "Clear road");
        level.pathCells.Clear();
        Changed(road);
    }

    void Changed(RoadPathRenderer road)
    {
        status = "";
        EditorUtility.SetDirty(road.level);
        road.Rebuild();
        Repaint();
        SceneView.RepaintAll();
    }

    // Writes the painted road (stored in the Level asset) to disk
    void SaveLevel(LevelData level)
    {
        EditorUtility.SetDirty(level);
        AssetDatabase.SaveAssetIfDirty(level);
        status = "";
        Debug.Log("RoadPathRenderer: saved road (" + level.pathCells.Count + " cells) to " +
                  AssetDatabase.GetAssetPath(level), level);
    }

    // Copies the current Level (grid, road, start settings) into a new file (Stage2, Stage3, ...)
    // next to the current one, attaches it to the RoadPathRenderer and draws it.
    void SaveLevelAs(RoadPathRenderer road)
    {
        LevelData source = road.level;

        var copy = Instantiate(source);   // same type (LevelData), same values
        copy.pathCells = new List<Vector2Int>(source.pathCells);

        CreateAndAttach(road, copy, NextLevelPath());
    }

    // Creates an empty Level with the same grid and start settings, attaches it and turns painting on
    void NewEmptyLevel(RoadPathRenderer road)
    {
        LevelData source = road.level;

        var level = Instantiate(source);
        level.pathCells = new List<Vector2Int>();

        CreateAndAttach(road, level, NextLevelPath());
        paintMode = true;
        SceneView.RepaintAll();
    }

    void CreateAndAttach(RoadPathRenderer road, LevelData level, string path)
    {
        AssetDatabase.CreateAsset(level, path);
        AssetDatabase.SaveAssets();

        Undo.RecordObject(road, "Assign level");
        road.level = level;
        EditorUtility.SetDirty(road);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(road.gameObject.scene);

        status = "";
        road.Rebuild();
        Repaint();
        SceneView.RepaintAll();
        EditorGUIUtility.PingObject(level);
        Debug.Log("RoadPathRenderer: created level " + path + " and attached it.", level);
    }

    // Where saved road (LevelData) files go
    const string LevelsFolder = "Assets/ScriptableObjects/Levels";

    static void EnsureLevelsFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/ScriptableObjects"))
            AssetDatabase.CreateFolder("Assets", "ScriptableObjects");
        if (!AssetDatabase.IsValidFolder(LevelsFolder))
            AssetDatabase.CreateFolder("Assets/ScriptableObjects", "Levels");
    }

    // First "StageN" name not used by any LevelData in the project, inside the Levels folder
    static string NextLevelPath()
    {
        EnsureLevelsFolder();

        var used = new HashSet<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:LevelData"))
            used.Add(System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)));

        int n = 1;
        while (used.Contains("Stage" + n) ||
               AssetDatabase.LoadAssetAtPath<Object>(LevelsFolder + "/Stage" + n + ".asset") != null) n++;
        return LevelsFolder + "/Stage" + n + ".asset";
    }

    void CreateLevel(RoadPathRenderer road, bool fromFallbackPath)
    {
        EnsureLevelsFolder();
        string path = NextLevelPath();

        var level = CreateInstance<LevelData>();
        level.gridColumns = road.gridColumns;
        level.gridRows = road.gridRows;
        if (fromFallbackPath)
            level.pathCells = LevelData.ExpandCorners(road.corners);

        AssetDatabase.CreateAsset(level, path);
        AssetDatabase.SaveAssets();

        Undo.RecordObject(road, "Assign level");
        road.level = level;
        EditorUtility.SetDirty(road);

        road.Rebuild();
        EditorGUIUtility.PingObject(level);
    }
}