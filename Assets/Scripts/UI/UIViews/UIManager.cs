using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIToolkitDemo
{
    // High-level manager for the various parts of the Main Menu UI. Here we use one master UXML and one UIDocument.

    [RequireComponent(typeof(UIDocument))]
    public class UIManager : MonoBehaviour
    {
        UIDocument m_MainMenuDocument;

        UIView m_CurrentView;
        UIView m_PreviousView;

        // List of all UIViews
        List<UIView> m_AllViews = new List<UIView>();

        // Modal screens
        UIView m_HomeView;
        UIView m_CharView;
        UIView m_InfoView;
        UIView m_ShopView;
        UIView m_MailView;

        // Overlay screens
        UIView m_InventoryView;
        UIView m_SettingsView;

        // Toolbars
        UIView m_OptionsBarView;
        UIView m_MenuBarView;
        UIView m_LevelMeterView;

        const string k_HomeViewName      = "HomeScreen";
        const string k_InfoViewName      = "InfoScreen";
        const string k_CharViewName      = "CharScreen";
        const string k_ShopViewName      = "ShopScreen";
        const string k_MailViewName      = "MailScreen";
        const string k_InventoryViewName = "InventoryScreen";
        const string k_SettingsViewName  = "SettingsScreen";
        const string k_OptionsBarViewName= "OptionsBar";
        const string k_MenuBarViewName   = "MenuBar";
        const string k_LevelMeterViewName= "LevelMeter";

        void OnEnable()
        {
            m_MainMenuDocument = GetComponent<UIDocument>();

            SetupViews();

            SubscribeToEvents();

            // Start with the home screen
            ShowModalView(m_HomeView);
        }

        void SubscribeToEvents()
        {
            EventBus<HomeScreenShownEvent>.Register(OnHomeScreenShown);
            EventBus<CharScreenShownEvent>.Register(OnCharScreenShown);
            EventBus<InfoScreenShownEvent>.Register(OnInfoScreenShown);
            EventBus<ShopScreenShownEvent>.Register(OnShopScreenShown);
            EventBus<MailScreenShownEvent>.Register(OnMailScreenShown);

            EventBus<InventoryScreenShownEvent>.Register(OnInventoryScreenShown);
            EventBus<InventoryScreenHiddenEvent>.Register(OnInventoryScreenHidden);
            EventBus<SettingsScreenShownEvent>.Register(OnSettingsScreenShown);
            EventBus<SettingsScreenHiddenEvent>.Register(OnSettingsScreenHidden);
        }

        void OnDisable()
        {
            UnsubscribeFromEvents();

            foreach (UIView view in m_AllViews)
            {
                view.Dispose();
            }
        }

        void UnsubscribeFromEvents()
        {
            EventBus<HomeScreenShownEvent>.Deregister(OnHomeScreenShown);
            EventBus<CharScreenShownEvent>.Deregister(OnCharScreenShown);
            EventBus<InfoScreenShownEvent>.Deregister(OnInfoScreenShown);
            EventBus<ShopScreenShownEvent>.Deregister(OnShopScreenShown);
            EventBus<MailScreenShownEvent>.Deregister(OnMailScreenShown);

            EventBus<InventoryScreenShownEvent>.Deregister(OnInventoryScreenShown);
            EventBus<InventoryScreenHiddenEvent>.Deregister(OnInventoryScreenHidden);
            EventBus<SettingsScreenShownEvent>.Deregister(OnSettingsScreenShown);
            EventBus<SettingsScreenHiddenEvent>.Deregister(OnSettingsScreenHidden);
        }

        void Start()
        {
            Time.timeScale = 1f;
        }

        // Queries a named element from the UXML root and logs a clear error if it is missing,
        // rather than letting a null propagate into a UIView constructor as an ArgumentNullException.
        static VisualElement RequireElement(VisualElement root, string name)
        {
            VisualElement element = root.Q<VisualElement>(name);
            if (element == null)
                Debug.LogError($"[UIManager] Required UXML element not found: '{name}'. Check that the name matches the UIDocument.");
            return element;
        }

        void SetupViews()
        {
            VisualElement root = m_MainMenuDocument.rootVisualElement;

            // Load shared asset once — injected into all views that need it
            var gameIcons = Resources.Load<GameIconsSO>("GameData/GameIcons");

            // Create full-screen modal views
            m_HomeView      = new HomeView(RequireElement(root, k_HomeViewName));
            m_CharView      = new CharView(RequireElement(root, k_CharViewName), gameIcons);
            m_InfoView      = new InfoView(RequireElement(root, k_InfoViewName));
            m_ShopView      = new ShopView(RequireElement(root, k_ShopViewName), gameIcons);
            m_MailView      = new MailView(RequireElement(root, k_MailViewName), gameIcons);

            // Overlay views
            m_InventoryView = new InventoryView(RequireElement(root, k_InventoryViewName));
            m_SettingsView  = new SettingsView(RequireElement(root, k_SettingsViewName));

            // Toolbars — read level-meter data directly from CharScreenController (no Func query needed)
            LevelMeterData meterData = CharScreenController.CurrentLevelMeterData;
            m_LevelMeterView = new LevelMeterView(RequireElement(root, k_LevelMeterViewName), meterData);

            m_OptionsBarView = new OptionsBarView(RequireElement(root, k_OptionsBarViewName));
            m_MenuBarView    = new MenuBarView(RequireElement(root, k_MenuBarViewName));

            // Track all views for disposal
            m_AllViews.Add(m_HomeView);
            m_AllViews.Add(m_CharView);
            m_AllViews.Add(m_InfoView);
            m_AllViews.Add(m_ShopView);
            m_AllViews.Add(m_MailView);
            m_AllViews.Add(m_InventoryView);
            m_AllViews.Add(m_SettingsView);
            m_AllViews.Add(m_LevelMeterView);
            m_AllViews.Add(m_OptionsBarView);
            m_AllViews.Add(m_MenuBarView);

            // UI Views enabled by default
            m_HomeView.Show();
            m_OptionsBarView.Show();
            m_MenuBarView.Show();
            m_LevelMeterView.Show();
        }

        // Toggle modal screens on/off
        void ShowModalView(UIView newView)
        {
            if (m_CurrentView != null)
                m_CurrentView.Hide();

            m_PreviousView = m_CurrentView;
            m_CurrentView = newView;

            if (m_CurrentView != null)
            {
                m_CurrentView.Show();
                EventBus<CurrentViewChangedEvent>.Raise(new CurrentViewChangedEvent { ViewName = m_CurrentView.GetType().Name });
            }
        }

        // Modal screen methods
        void OnHomeScreenShown(HomeScreenShownEvent _)        => ShowModalView(m_HomeView);
        void OnCharScreenShown(CharScreenShownEvent _)        => ShowModalView(m_CharView);
        void OnInfoScreenShown(InfoScreenShownEvent _)        => ShowModalView(m_InfoView);
        void OnShopScreenShown(ShopScreenShownEvent _)        => ShowModalView(m_ShopView);
        void OnMailScreenShown(MailScreenShownEvent _)        => ShowModalView(m_MailView);

        // Overlay screen methods
        void OnSettingsScreenShown(SettingsScreenShownEvent _)
        {
            m_PreviousView = m_CurrentView;
            m_SettingsView.Show();
        }

        void OnInventoryScreenShown(InventoryScreenShownEvent _)
        {
            m_PreviousView = m_CurrentView;
            m_InventoryView.Show();
        }

        void OnSettingsScreenHidden(SettingsScreenHiddenEvent _)
        {
            m_SettingsView.Hide();

            if (m_PreviousView != null)
            {
                m_PreviousView.Show();
                m_CurrentView = m_PreviousView;
                EventBus<CurrentViewChangedEvent>.Raise(new CurrentViewChangedEvent { ViewName = m_CurrentView.GetType().Name });
            }
        }

        void OnInventoryScreenHidden(InventoryScreenHiddenEvent _)
        {
            m_InventoryView.Hide();

            if (m_PreviousView != null)
            {
                m_PreviousView.Show();
                m_CurrentView = m_PreviousView;
                EventBus<CurrentViewChangedEvent>.Raise(new CurrentViewChangedEvent { ViewName = m_CurrentView.GetType().Name });
            }
        }
    }
}
