using UnityEngine;

namespace UIToolkitDemo
{
    /// <summary>
    /// Manages the settings data and controls the flow of this data
    /// between the SaveManager and the UI.
    /// </summary>
    public class SettingsScreenController : MonoBehaviour
    {
        GameData m_SettingsData;

        // Manages localization settings
        LocalizationManager m_LocalizationManager;

        // Aspect ratio for Theme
        MediaAspectRatio m_MediaAspectRatio = MediaAspectRatio.Undefined;

        [SerializeField] bool m_Debug;

        void OnEnable()
        {
            EventBus<ResolutionUpdatedEvent>.Register(OnResolutionUpdated);
            EventBus<UIGameDataUpdatedEvent>.Register(OnUISettingsUpdated);
            EventBus<GameDataLoadedEvent>.Register(OnGameDataLoaded);

            m_LocalizationManager = new LocalizationManager(m_Debug);
        }

        void OnDisable()
        {
            EventBus<ResolutionUpdatedEvent>.Deregister(OnResolutionUpdated);
            EventBus<UIGameDataUpdatedEvent>.Deregister(OnUISettingsUpdated);
            EventBus<GameDataLoadedEvent>.Deregister(OnGameDataLoaded);
        }

        void Awake()
        {
            if (m_Debug)
                m_LocalizationManager.LogAvailableLocales();
        }

        /// <summary>
        /// Target frame rate based on radio button selection ( -1 = as fast as possible, 60fps, 30fps)
        /// </summary>
        void SelectTargetFrameRate(int selectedIndex)
        {
            switch (selectedIndex)
            {
                case 0:
                    EventBus<TargetFrameRateSetEvent>.Raise(new TargetFrameRateSetEvent { FrameRate = -1 });
                    break;
                case 1:
                    EventBus<TargetFrameRateSetEvent>.Raise(new TargetFrameRateSetEvent { FrameRate = 60 });
                    break;
                case 2:
                    EventBus<TargetFrameRateSetEvent>.Raise(new TargetFrameRateSetEvent { FrameRate = 30 });
                    break;
                default:
                    EventBus<TargetFrameRateSetEvent>.Raise(new TargetFrameRateSetEvent { FrameRate = 60 });
                    break;
            }
        }

        /// <summary>
        /// Handle updated Settings Data from the UI.
        /// </summary>
        void OnUISettingsUpdated(UIGameDataUpdatedEvent evt)
        {
            GameData newSettingsData = evt.Data;
            if (newSettingsData == null)
                return;

            m_SettingsData = newSettingsData;

            EventBus<FpsCounterToggledEvent>.Raise(new FpsCounterToggledEvent { IsEnabled = m_SettingsData.IsFpsCounterEnabled });
            SelectTargetFrameRate(m_SettingsData.TargetFrameRateSelection);

            // Notify the GameDataManager and other listeners
            EventBus<SettingsUpdatedEvent>.Raise(new SettingsUpdatedEvent { Settings = m_SettingsData });

            ApplyThemeSettings();
            ApplyLocalizationSettings();
        }

        /// <summary>
        /// Sync loaded data from SaveManager to the controller's local cache.
        /// SettingsView receives the same event directly from SaveManager via EventBus.
        /// </summary>
        void OnGameDataLoaded(GameDataLoadedEvent evt)
        {
            if (evt.Data == null)
                return;

            m_SettingsData = evt.Data;
        }

        /// <summary>
        /// Store portrait/landscape for Theme.
        /// </summary>
        void OnResolutionUpdated(ResolutionUpdatedEvent evt)
        {
            m_MediaAspectRatio = MediaQuery.CalculateAspectRatio(evt.Resolution);
        }

        /// <summary>
        /// Sets the Locale based on language selection in m_SettingsData.
        /// </summary>
        void ApplyLocalizationSettings()
        {
            m_LocalizationManager.SetLocale(m_SettingsData.LanguageSelection);
        }

        /// <summary>
        /// Sets the Theme based on the m_SettingsData.
        /// </summary>
        void ApplyThemeSettings()
        {
            // SettingsData stores the Theme as a string key. The basename is the aspect ratio (Landscape or Portrait) plus
            // a modifier for the seasonal decorations. This sample includes 6 themes.
            string newTheme = m_MediaAspectRatio.ToString() + "--" + m_SettingsData.Theme;
            EventBus<ThemeChangedEvent>.Raise(new ThemeChangedEvent { ThemeName = newTheme });
        }
    }
}
