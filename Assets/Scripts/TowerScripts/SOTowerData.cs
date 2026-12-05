using UnityEngine;

[CreateAssetMenu(fileName = "Tower", menuName = "Scriptable Objects/Tower")]
public class SOTowerScript : ScriptableObject
{
    [Header("References")]
    [SerializeField] private GameObject basicPref;
    [Header("Settings")]
    public string Name;
    public float Range;
    public int Damage;
    public float FireRate;
    public float ProjectileSpeed = 15f;
}
