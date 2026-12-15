using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "Enemy", menuName = "Scriptable Objects/Enemy")]
public class SOEnemyData : ScriptableObject
{
    [SerializeField] private GameObject basicPref;
    
    public string Name;
    public float MaxHealth;
    [Min(0f)] public float Armor;
    [Min(0f)] public float ArmorDamageReductionExponent = 0.5f;
    public float TotalDamageReduction => 1f - GetDamageMultiplier(Armor);
    public float Speed;
    public int Damage;
    [Min(0)] public int GoldReward = 10;
    [Header("Sound Settings")]
    public AudioClip deathSound;

    public float GetDamageMultiplier(float armor)
    {
        return Mathf.Pow(
            1f + Mathf.Max(0f, armor),
            -Mathf.Max(0f, ArmorDamageReductionExponent));
    }
}
