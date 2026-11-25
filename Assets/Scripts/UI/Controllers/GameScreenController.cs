using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UIToolkitDemo
{
    /// <summary>
    /// Non-UI logic for the GameScreen.
    /// </summary>
    public class GameScreenController : MonoBehaviour
    {
        [Header("Scenes")]
        [SerializeField] string m_MainMenuSceneName = "MainMenu";
        [SerializeField] string m_GameSceneName = "Game";

        // temp storage to send back to listeners on resume/volume change
        GameData m_SettingsData;

        void OnEnable()
        {
            EventBus<GamePausedEvent>.Register(OnGamePaused);
            EventBus<GameResumedEvent>.Register(OnGameResumed);
            EventBus<GameQuitEvent>.Register(OnGameQuit);
            EventBus<GameRestartedEvent>.Register(OnGameRestarted);
            EventBus<MusicVolumeChangedEvent>.Register(OnMusicVolumeChanged);
            EventBus<SfxVolumeChangedEvent>.Register(OnSfxVolumeChanged);
            EventBus<GameDataLoadedEvent>.Register(OnGameDataLoaded);

            UnitController.UnitDied += OnUnitDied;
        }

        void OnDisable()
        {
            EventBus<GamePausedEvent>.Deregister(OnGamePaused);
            EventBus<GameResumedEvent>.Deregister(OnGameResumed);
            EventBus<GameQuitEvent>.Deregister(OnGameQuit);
            EventBus<GameRestartedEvent>.Deregister(OnGameRestarted);
            EventBus<MusicVolumeChangedEvent>.Deregister(OnMusicVolumeChanged);
            EventBus<SfxVolumeChangedEvent>.Deregister(OnSfxVolumeChanged);
            EventBus<GameDataLoadedEvent>.Deregister(OnGameDataLoaded);

            UnitController.UnitDied -= OnUnitDied;
        }

        IEnumerator PauseGameTime(float delay = 2f)
        {
            float pauseTime = Time.time + delay;
            float decrement = (delay > 0) ? Time.deltaTime / delay : Time.deltaTime;

            while (Time.timeScale > 0.1f || Time.time < pauseTime)
            {
                Time.timeScale = Mathf.Clamp(Time.timeScale - decrement, 0f, Time.timeScale - decrement);
                yield return null;
            }

            // ramp the timeScale down to 0
            Time.timeScale = 0f;
        }

        // scene-management methods
        void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            if (Application.isPlaying)
#endif
                SceneManager.LoadSceneAsync(m_MainMenuSceneName);
        }

        void RestartLevel()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            if (Application.isPlaying)
#endif
                SceneManager.LoadSceneAsync(m_GameSceneName);
        }

        // event-handling methods
        void OnGamePaused(GamePausedEvent evt)
        {
            EventBus<SettingsLoadedEvent>.Raise(default);
            StopAllCoroutines();
            StartCoroutine(PauseGameTime(evt.Delay));
        }

        void OnGameResumed(GameResumedEvent _)
        {
            EventBus<SettingsUpdatedEvent>.Raise(new SettingsUpdatedEvent { Settings = m_SettingsData });
            StopAllCoroutines();
            Time.timeScale = 1f;
        }

        void OnGameRestarted(GameRestartedEvent _)
        {
            RestartLevel();
        }

        void OnGameQuit(GameQuitEvent _)
        {
            QuitGame();
        }

        void OnUnitDied(UnitController deadHero)
        {
            EventBus<CharacterCardHiddenEvent>.Raise(new CharacterCardHiddenEvent { Unit = deadHero });
        }

        void OnSfxVolumeChanged(SfxVolumeChangedEvent evt)
        {
            m_SettingsData.SfxVolume = evt.Volume;
            EventBus<SettingsUpdatedEvent>.Raise(new SettingsUpdatedEvent { Settings = m_SettingsData });
        }

        void OnMusicVolumeChanged(MusicVolumeChangedEvent evt)
        {
            m_SettingsData.MusicVolume = evt.Volume;
            EventBus<SettingsUpdatedEvent>.Raise(new SettingsUpdatedEvent { Settings = m_SettingsData });
        }

        void OnGameDataLoaded(GameDataLoadedEvent evt)
        {
            if (evt.Data == null)
                return;

            m_SettingsData = evt.Data;

            EventBus<SettingsUpdatedEvent>.Raise(new SettingsUpdatedEvent { Settings = m_SettingsData });
        }
    }
}
