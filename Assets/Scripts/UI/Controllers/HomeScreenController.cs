using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UIToolkitDemo
{
    // non-UI logic for HomeScreen
    public class HomeScreenController : MonoBehaviour
    {
        [Header("Level Data")]
        [Tooltip("This ScriptableObject contains information about the gameplay level (e.g. level index, name, and background image")]
        [SerializeField] LevelSO m_LevelData;

        [Header("Chat Data")]
        [SerializeField] string m_ChatResourcePath = "GameData/Chat";

        [Tooltip("This list of ScriptableObjects stores the demo chat messages")]
        [SerializeField] List<ChatSO> m_ChatData = new List<ChatSO>();

        void Awake()
        {
            m_ChatData.AddRange(Resources.LoadAll<ChatSO>(m_ChatResourcePath));
        }

        void OnEnable()
        {
            EventBus<PlayButtonClickedEvent>.Register(OnPlayGameLevel);
        }

        void OnDisable()
        {
            EventBus<PlayButtonClickedEvent>.Deregister(OnPlayGameLevel);
        }

        void Start()
        {
            EventBus<LevelInfoShownEvent>.Raise(new LevelInfoShownEvent { Level = m_LevelData });
            EventBus<ChatWindowShownEvent>.Raise(new ChatWindowShownEvent { Chats = m_ChatData });
        }

        /// <summary>
        /// Play the game level.
        /// </summary>
        public void OnPlayGameLevel(PlayButtonClickedEvent _)
        {
            // Do nothing without level data
            if (m_LevelData == null)
                return;

            // Notify about main menu exit
            EventBus<MainMenuExitedEvent>.Raise(default);

            // Load the level scene if in the Unity Editor and playing
#if UNITY_EDITOR
            if (Application.isPlaying)
#endif
                SceneManager.LoadSceneAsync(m_LevelData.SceneName);
        }
    }
}
