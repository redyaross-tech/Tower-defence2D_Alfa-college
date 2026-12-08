using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One level of the game, stored as an asset (Project window: Create > Tower Defense > Level Data).
/// Holds the grid size, the road path and the start settings for the level.
/// RoadPathRenderer draws it, and the Scene-view painter in RoadPathRendererEditor edits it.
/// </summary>
[CreateAssetMenu(fileName = "Stage1", menuName = "Tower Defense/Level Data")]
public class LevelData : ScriptableObject
{
    [Header("Grid")]
    [Tooltip("Saved road grid width. Updated when the RoadPathRenderer grid width changes.")]
    [Range(12, 32)] public int gridColumns = 16;
    [Tooltip("Saved road grid height. Updated when the RoadPathRenderer grid height changes.")]
    [Range(6, 18)] public int gridRows = 9;

    [Header("Road: every cell from the spawn (first) to the core (last). Row 0 = bottom.")]
    public List<Vector2Int> pathCells = new List<Vector2Int>();

    [Header("Start settings (read these in your own scripts, e.g. TowerDefenseUI)")]
    public int startGold = 100;
    public int maxHealth = 18;
    public int totalWaves = 5;

    public bool IsInside(Vector2Int c)
    {
        return c.x >= 0 && c.y >= 0 && c.x < gridColumns && c.y < gridRows;
    }

    /// <summary>The spawn, every cell where the road turns, and the core. This is what enemies walk between.</summary>
    public List<Vector2Int> GetCorners()
    {
        var result = new List<Vector2Int>();
        if (pathCells.Count == 0) return result;

        result.Add(pathCells[0]);
        for (int i = 1; i < pathCells.Count - 1; i++)
        {
            Vector2Int before = pathCells[i] - pathCells[i - 1];
            Vector2Int after = pathCells[i + 1] - pathCells[i];
            if (before != after) result.Add(pathCells[i]);
        }
        if (pathCells.Count > 1) result.Add(pathCells[pathCells.Count - 1]);

        return result;
    }

    /// <summary>Turns a list of corner cells into every cell along the path.</summary>
    public static List<Vector2Int> ExpandCorners(IList<Vector2Int> corners)
    {
        var cells = new List<Vector2Int>();
        if (corners == null || corners.Count == 0) return cells;

        cells.Add(corners[0]);
        for (int i = 1; i < corners.Count; i++)
        {
            Vector2Int from = corners[i - 1];
            Vector2Int to = corners[i];

            if (from.x != to.x && from.y != to.y)
                Debug.LogWarning("LevelData: corners " + (i - 1) + " and " + i +
                                 " are not in a straight line (same column or same row).");

            var step = new Vector2Int(System.Math.Sign(to.x - from.x), System.Math.Sign(to.y - from.y));
            Vector2Int c = from;
            while (c != to)
            {
                c += step;
                cells.Add(c);
            }
        }
        return cells;
    }

    /// <summary>Returns a list of problems with the path (empty = all good).</summary>
    public List<string> Validate()
    {
        var problems = new List<string>();

        if (pathCells.Count < 2)
        {
            problems.Add("The road needs at least 2 cells (a spawn and a core).");
            return problems;
        }

        var seen = new HashSet<Vector2Int>();
        for (int i = 0; i < pathCells.Count; i++)
        {
            Vector2Int c = pathCells[i];

            if (!IsInside(c))
                problems.Add("Cell " + c + " is outside the " + gridColumns + " x " + gridRows + " grid.");

            if (!seen.Add(c))
                problems.Add("Cell " + c + " is used twice (the road crosses itself).");

            if (i > 0)
            {
                Vector2Int d = c - pathCells[i - 1];
                if (Mathf.Abs(d.x) + Mathf.Abs(d.y) != 1)
                    problems.Add("Cells " + pathCells[i - 1] + " and " + c + " are not next to each other.");
            }
        }

        // Parts of the road that touch without being connected look merged together
        int touching = 0;
        string example = "";
        for (int i = 0; i < pathCells.Count; i++)
        {
            for (int j = i + 2; j < pathCells.Count; j++)
            {
                Vector2Int d = pathCells[j] - pathCells[i];
                if (Mathf.Abs(d.x) + Mathf.Abs(d.y) == 1)
                {
                    touching++;
                    if (example == "") example = pathCells[i] + " and " + pathCells[j];
                }
            }
        }
        if (touching > 0)
            problems.Add(touching + " place(s) where the road touches itself, for example " + example +
                         ". Leave an empty cell between parallel roads so they don't look merged.");

        return problems;
    }
}