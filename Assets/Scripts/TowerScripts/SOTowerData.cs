using UnityEngine;

[CreateAssetMenu(fileName = "Tower", menuName = "Scriptable Objects/Tower")]
public class SOTowerScript : ScriptableObject
{
    [Header("References")]
    [SerializeField] private GameObject basicPref;
    [Header("Settings")]
    public string Name;
    public int Price;
    public float Range;
    public int Damage;
    public bool ArmorPiercing;
    public float FireRate;
    public float ProjectileSpeed = 15f;
    public AudioClip shootingSound;
    [Header("Charge")]
    public float SecondsPerCharge;
    public int MaxChargedDamage;
    [Header("Sound Settings")]
    public AudioClip shootSound;
}
