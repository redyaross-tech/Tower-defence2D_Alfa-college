
using UnityEngine;
using UnityEngine.UIElements;

namespace UIToolkitDemo
{
    /// <summary>
    /// Drives one unit's health bar, keeping it positioned over the unit in panel space.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class HealthBarController : MonoBehaviour
    {

        [Header("HealthBar Elements")]
        [SerializeField] string m_HealthBarName = "HealthBarBase";
        [SerializeField] string m_CharacterName = "Character Name";

        [SerializeField] Vector2 m_WorldSize = new Vector2(1.2f, 0.6f);
        [SerializeField] bool m_ShowStat = true;
        [SerializeField] bool m_ShowNameplate = true;
        [SerializeField] StyleSheet m_StyleSheetOverride;

        [SerializeField] float m_LowHPPercent = 25;
        [SerializeField] Sprite m_LowHPImage;
        [SerializeField] Transform transformToFollow;

        // string IDs
        const string k_NamePlate = "HealthBarTitleBackground";
        const string k_Stat = "HealthBarStat";
        const string k_HPFillImage = "HealthBarProgress";

        HealthBarComponent m_HealthBar;
        StyleBackground m_OriginalHPImage;
        UIDocument m_HealthBarDoc;

        // child elements resolved once in HealthBarSetup, so LateUpdate does not re-query the tree
        VisualElement m_Nameplate;
        VisualElement m_Stat;
        VisualElement m_HPFill;

        // last applied visibility, so repeated calls with unchanged values are skipped
        bool m_NameplateVisible;
        bool m_StatVisible;
        bool m_VisibilityApplied;


        void OnEnable()
        {
            EventBus<CameraResizedEvent>.Register(OnCameraResized);
        }

        void OnDisable()
        {
            EventBus<CameraResizedEvent>.Deregister(OnCameraResized);
        }

        void HealthBarSetup()
        {
            m_HealthBarDoc = GetComponent<UIDocument>();
            
            VisualElement rootElement = m_HealthBarDoc.rootVisualElement;
            
            if (m_StyleSheetOverride != null)
            {
                rootElement.styleSheets.Clear();
                rootElement.styleSheets.Add(m_StyleSheetOverride);
            }
            
            m_HealthBar = rootElement.Q<HealthBarComponent>(m_HealthBarName);
            m_HealthBar.HealthBarTitle = m_CharacterName;

            m_Nameplate = m_HealthBar.Q<VisualElement>(k_NamePlate);
            m_Stat = m_HealthBar.Q<Label>(k_Stat);
            m_HPFill = m_HealthBar.Q<VisualElement>(k_HPFillImage);
            m_VisibilityApplied = false;

            m_HealthBar.HealthData = new HealthData();

            ShowNameAndStats(m_ShowNameplate, m_ShowStat);
            MoveToWorldPosition(m_HealthBar, transformToFollow.position, m_WorldSize);

        }

        public void DisplayHealthBar(bool state)
        {
            if (m_HealthBarDoc == null)
                return;

            VisualElement rootElement = m_HealthBarDoc.rootVisualElement;
            rootElement.style.display = (state) ? DisplayStyle.Flex : DisplayStyle.None;
        }


        /// <summary>
        /// Sets starting health, building the bar on first call.
        /// </summary>
        public void SetHealth(int health, int maxHealth)
        {
            if (m_HealthBar == null)
            {
                HealthBarSetup();
            }
            
            m_HealthBar.HealthData.CurrentHealth = health;
            m_HealthBar.HealthData.MaximumHealth = maxHealth;
        }

      
        // Switch health bar sprites when low on HP
        public void UpdateHealth(int health)
        {
            if (m_OriginalHPImage == null)
            {
                // Store the original background style to reset the health bar sprite
                m_OriginalHPImage = m_HPFill.style.backgroundImage;
            }

            float lowHealth = m_HealthBar.HealthData.MaximumHealth * m_LowHPPercent / 100;
            VisualElement fill = m_HPFill;

            if (health < lowHealth && m_LowHPImage != null)
            {
                fill.style.backgroundImage = new StyleBackground(m_LowHPImage);
            }
            else
            {
                fill.style.backgroundImage = m_OriginalHPImage;
            }

            m_HealthBar.HealthData.CurrentHealth = health;
        }

        void ShowNameAndStats(bool nameVisible, bool statVisible)
        {
            // assigning visible dirties the element even when the value is unchanged, and this runs
            // from LateUpdate every frame, so bail out when nothing has actually changed
            if (m_VisibilityApplied && nameVisible == m_NameplateVisible && statVisible == m_StatVisible)
                return;

            if (m_Nameplate != null)
            {
                m_Nameplate.visible = nameVisible;
            }

            if (m_Stat != null)
            {
                m_Stat.visible = statVisible;
            }

            m_NameplateVisible = nameVisible;
            m_StatVisible = statVisible;
            m_VisibilityApplied = true;
        }

        // moves health bar to match world position
        void MoveToWorldPosition(VisualElement element, Vector3 worldPosition, Vector2 worldSize)
        {
            Rect rect = RuntimePanelUtils.CameraTransformWorldToPanelRect(element.panel, worldPosition, worldSize, Camera.main);
            element.style.translate = new StyleTranslate(new Translate(rect.position.x, rect.position.y));

        }

        // Refresh health bar setup when camera updates
        void OnCameraResized(CameraResizedEvent _)
        {
            UpdateHealthBar();
        }

        void UpdateHealthBar()
        {
            // HealthBarSetup only runs on the first SetHealth call; before that there is nothing to move
            if (m_HealthBar == null)
                return;

            ShowNameAndStats(m_ShowNameplate, m_ShowStat);
            MoveToWorldPosition(m_HealthBar, transformToFollow.position, m_WorldSize);
        }

        void LateUpdate()
        {
            UpdateHealthBar();
        }
    }
}
