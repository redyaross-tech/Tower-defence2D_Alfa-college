using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SOEnemyData))]
public class SOEnemyDataArmorInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        ArmorReductionInspector.Draw((SOEnemyData)target);
    }
}

[CustomEditor(typeof(EnemyScript))]
public class EnemyScriptArmorInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EnemyScript enemy = (EnemyScript)target;
        if (enemy.enemyData != null)
            ArmorReductionInspector.Draw(enemy.enemyData);
    }
}

internal static class ArmorReductionInspector
{
    public static void Draw(SOEnemyData enemyData)
    {
        EditorGUILayout.LabelField(
            new GUIContent(
                "Normal damage reduction",
                "Calculated at full armor using the configured armor and exponent."),
            enemyData.TotalDamageReduction.ToString("P1"));
    }
}
