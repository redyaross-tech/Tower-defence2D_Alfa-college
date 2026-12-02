using UnityEngine;

[CreateAssetMenu(fileName = "Enemy", menuName = "Scriptable Objects/Enemy")]
public class SOEnemyData : ScriptableObject
{
    [SerializeField] private GameObject basicPref;
    public string Name;
    public float MaxHealth;
    public float CurrentHealth;
    public float Speed;
    public int Damage;
}
