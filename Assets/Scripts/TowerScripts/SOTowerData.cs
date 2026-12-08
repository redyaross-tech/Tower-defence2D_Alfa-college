using UnityEngine;

[CreateAssetMenu(fileName = "Tower", menuName = "Scriptable Objects/Tower")]
public class SOTowerScript : ScriptableObject
{
    [Header("References")]
    [SerializeField] private GameObject basicPref;
    [Header("Settings")]
    public string Name;
    public int Price;
    [Tooltip("Stage that must be completed to unlock this tower. Use 0 for no requirement.")]
    public int UnlockAfterStage;
    public float Range;
    public int Damage;
    public bool ArmorPiercing;
    public float FireRate;
    public float ProjectileSpeed = 15f;
    [Header("Charge")]
    public float SecondsPerCharge;
    public int MaxChargedDamage;
}
