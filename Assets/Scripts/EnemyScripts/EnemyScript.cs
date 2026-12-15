using System;
using UnityEngine;
using UnityEngine.UI;

public class EnemyScript : MonoBehaviour
{
    private const float HealthBarScale = 0.01f;

    public static event Action<int> EnemyKilled;

    public SOEnemyData enemyData;

    [Header("Fallbacks")]
    [Tooltip("Used when the enemy's EnemyData.Speed is 0 or missing, so enemies never stand still.")]
    public float FallbackSpeed = 3f;

    // Corner points of the road in world space: first = spawn, last = goal
    private Vector3[] waypoints = new Vector3[0];

    private NextPointData next;
    private float currentHealth;
    private float maxHealth;
    private float currentArmor;
    private float maxArmor;
    private Canvas healthBarCanvas;
    private RectTransform healthBarFill;
    private RectTransform armorBarFill;
    private bool isDead;

    public float Speed => enemyData != null && enemyData.Speed > 0 ? enemyData.Speed : FallbackSpeed;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float CurrentArmor => currentArmor;
    public float MaxArmor => maxArmor;

    void Awake()
    {
        next = GetComponent<NextPointData>();
        maxArmor = enemyData != null ? Mathf.Max(0f, enemyData.Armor) : 0f;
        currentArmor = maxArmor;
        maxHealth = CalculateMaxHealth();
        currentHealth = maxHealth;
        BuildHealthBars();
        UpdateHealthBars();
    }

    public void SetPath(Vector3[] roadPoints)
    {
        waypoints = roadPoints;
    }

    public void TakeDamage(float amount, bool armorPiercing = false)
    {
        if (isDead || amount <= 0f) return;

        if (armorPiercing && currentArmor > 0f)
        {
            float previousMaxHealth = maxHealth;
            float armorDamage = Mathf.Min(currentArmor, amount);
            currentArmor -= armorDamage;
            amount -= armorDamage;

            maxHealth = CalculateMaxHealth();
            if (previousMaxHealth > 0f)
                currentHealth *= maxHealth / previousMaxHealth;
        }
        else if (!armorPiercing)
        {
            amount *= GetNormalDamageMultiplier();
        }

        currentHealth -= amount;
        Die();
    }

    void Die()
    {
        if (currentHealth <= 0)
        {
            isDead = true;
            AudioManager.Instance.PlaySFX(enemyData.deathSound);
            EnemyKilled?.Invoke(enemyData != null ? enemyData.GoldReward : 10);
            Destroy(gameObject);
        }
    }

    void LateUpdate()
    {
        UpdateHealthBars();
    }

    private float CalculateMaxHealth()
    {
        float baseHealth = enemyData != null ? Mathf.Max(0f, enemyData.MaxHealth) : 1f;
        return baseHealth * GetNormalDamageMultiplier();
    }

    private float GetNormalDamageMultiplier()
    {
        if (currentArmor <= 0f)
            return 1f;

        return enemyData != null ? enemyData.GetDamageMultiplier(currentArmor) : 1f;
    }

    private void BuildHealthBars()
    {
        bool isBoss = enemyData != null &&
                      string.Equals(enemyData.Name, "Boss", StringComparison.OrdinalIgnoreCase);
        float width = isBoss ? 140f : 70f;
        float height = isBoss ? 10f : 6f;
        float canvasHeight = maxArmor > 0f ? height * 2f + 4f : height;

        GameObject canvasObject = new GameObject("EnemyHealthBars", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(transform, false);
        healthBarCanvas = canvasObject.GetComponent<Canvas>();
        healthBarCanvas.renderMode = RenderMode.WorldSpace;
        healthBarCanvas.overrideSorting = true;
        healthBarCanvas.sortingOrder = 32767;
        healthBarCanvas.worldCamera = Camera.main;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(width, canvasHeight);
        canvasRect.localScale = Vector3.one * HealthBarScale;
        canvasRect.localPosition = Vector3.zero;

        float rowOffset = maxArmor > 0f ? height * 0.5f + 1f : 0f;
        healthBarFill = CreateBarFill(
            canvasRect,
            "HealthBar",
            new Vector2(width, height),
            new Vector2(0f, -rowOffset),
            new Color32(25, 25, 25, 220),
            new Color32(46, 204, 113, 255));

        if (maxArmor > 0f)
        {
            armorBarFill = CreateBarFill(
                canvasRect,
                "ArmorBar",
                new Vector2(width, height),
                new Vector2(0f, rowOffset),
                new Color32(25, 25, 25, 220),
                new Color32(52, 152, 219, 255));
        }
    }

    private RectTransform CreateBarFill(
        Transform parent,
        string name,
        Vector2 size,
        Vector2 position,
        Color backgroundColor,
        Color fillColor)
    {
        GameObject background = new GameObject(name, typeof(RectTransform), typeof(Image));
        background.transform.SetParent(parent, false);
        RectTransform backgroundRect = background.GetComponent<RectTransform>();
        backgroundRect.sizeDelta = size;
        backgroundRect.anchoredPosition = position;
        Image backgroundImage = background.GetComponent<Image>();
        backgroundImage.color = backgroundColor;
        backgroundImage.raycastTarget = false;

        GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(background.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(1f, 1f);
        fillRect.offsetMax = new Vector2(-1f, -1f);
        Image fillImage = fill.GetComponent<Image>();
        fillImage.color = fillColor;
        fillImage.raycastTarget = false;
        return fillRect;
    }

    private void UpdateHealthBars()
    {
        if (healthBarCanvas == null)
            return;

        healthBarCanvas.transform.position = transform.position +
                                             Vector3.up * (maxArmor > 0f ? 0.85f : 0.7f);
        healthBarCanvas.transform.rotation = Quaternion.identity;

        float healthRatio = maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        healthBarFill.anchorMax = new Vector2(healthRatio, 1f);

        if (armorBarFill != null)
        {
            float armorRatio = maxArmor > 0f ? Mathf.Clamp01(currentArmor / maxArmor) : 0f;
            armorBarFill.anchorMax = new Vector2(armorRatio, 1f);
        }
    }

    void FixedUpdate()
    {
        if (waypoints.Length >= 2)
        {
            Move();
        }
    }

    void Move()
    {
        Vector3 target = waypoints[next.NextPointID];

        float step = Speed * Time.fixedDeltaTime;
        transform.position = Vector3.MoveTowards(transform.position, target, step);

        if (transform.position == target)
        {
            if (next.NextPointID < waypoints.Length - 1)
            {
                next.NextPointID++;
            }
            // else
            // {
            //     Destroy(gameObject);
            // }
        }
    }
}
