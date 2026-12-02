using UnityEngine;

[CreateAssetMenu(fileName = "Enemy", menuName = "Scriptable Objects/Enemy")]
public class SOEnemyData : ScriptableObject
{
    [SerializeField] private GameObject basicPref;
    public string Name;
    public float Health;
    public float Speed;
<<<<<<< HEAD
    public int Damage;
=======
    public float Damage;
>>>>>>> Tom-UI
}
