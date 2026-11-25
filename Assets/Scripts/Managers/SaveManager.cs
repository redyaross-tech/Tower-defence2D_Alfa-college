using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UIToolkitDemo
{
    /// <summary>
    /// Saves and loads GameData as JSON.
    /// Uses JsonUtility for demo purposes; production work would want something faster
    /// such as MessagePack or Protocol Buffers.
    /// </summary>
    [RequireComponent(typeof(GameDataManager))]
    public class SaveManager : MonoBehaviour
    {

        [Tooltip("Filename to save game and settings data")]
        [SerializeField] string m_SaveFilename = "savegame.dat";
        [Tooltip("Show Debug messages.")]
        [SerializeField] bool m_Debug;

        GameDataManager m_GameDataManager;

        void Awake()
        {
            m_GameDataManager = GetComponent<GameDataManager>();
        }
        void OnApplicationQuit()
        {
            SaveGame();
        }

        void OnEnable()
        {
            EventBus<SettingsShownEvent>.Register(OnSettingsShown);
            EventBus<SettingsUpdatedEvent>.Register(OnSettingsUpdated);
        }

        void OnDisable()
        {
            EventBus<SettingsShownEvent>.Deregister(OnSettingsShown);
            EventBus<SettingsUpdatedEvent>.Deregister(OnSettingsUpdated);
        }
        public GameData NewGame()
        {
            return new GameData();
        }

        public void LoadGame()
        {
            // load saved data from FileDataHandler

            if (m_GameDataManager.GameData == null)
            {
                if (m_Debug)
                {
                    Debug.Log("GAME DATA MANAGER LoadGame: Initializing game data.");
                }

                m_GameDataManager.GameData = NewGame();
            }
            else if (FileManager.LoadFromFile(m_SaveFilename, out var jsonString))
            {
                m_GameDataManager.GameData.LoadJson(jsonString);

                if (m_Debug)
                {
                    Debug.Log("SaveManager.LoadGame: " + m_SaveFilename + " json string: " + jsonString);
                }
            }

            // notify other game objects
            if (m_GameDataManager.GameData != null)
            {
                EventBus<GameDataLoadedEvent>.Raise(new GameDataLoadedEvent { Data = m_GameDataManager.GameData });
            }
        }

        public void SaveGame()
        {
            string jsonFile = m_GameDataManager.GameData.ToJson();

            // save to disk with FileDataHandler
            if (FileManager.WriteToFile(m_SaveFilename, jsonFile) && m_Debug)
            {
                Debug.Log("SaveManager.SaveGame: " + m_SaveFilename + " json string: " + jsonFile);
            }
        }

        // Load the saved GameData and display on the Settings Screen
        void OnSettingsShown(SettingsShownEvent _)
        {
            if (m_GameDataManager.GameData != null)
            {
                EventBus<GameDataLoadedEvent>.Raise(new GameDataLoadedEvent { Data = m_GameDataManager.GameData });
            }
        }

        // Update the GameDataManager data and save
        void OnSettingsUpdated(SettingsUpdatedEvent evt)
        {
            m_GameDataManager.GameData = evt.Settings;
            SaveGame();
        }
    }
}
