using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

namespace UIToolkitDemo
{
    /// <summary>
    /// Plays music and one-shot sound effects through the project's AudioMixer.
    /// Use the static methods to trigger sounds from anywhere.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        // AudioMixerGroup names
        public static string MusicGroup = "Music";
        public static string SfxGroup = "SFX";

        // parameter suffix
        const string k_Parameter = "Volume";

        // pooled AudioSources for one-shot SFX
        const int k_InitialPoolSize = 8;
        const int k_MaxPoolSize = 32;

        private static float s_LastSFXPlayTime = -1f;
        private static float sfxCooldown = 0.1f; // Global cooldown for playing sound effects

        // cached scene instance; avoids a FindAnyObjectByType on every static call
        static AudioManager s_Instance;

        [SerializeField] AudioMixer m_MainAudioMixer;

        // basic range of UI sound clips
        [Header("UI Sounds")]
        [Tooltip("General button click.")]
        [SerializeField] AudioClip m_DefaultButtonSound;
        [Tooltip("General button click.")]
        [SerializeField] AudioClip m_AltButtonSound;
        [Tooltip("General shop purchase clip.")]
        [SerializeField] AudioClip m_TransactionSound;
        [Tooltip("General error sound.")]
        [SerializeField] AudioClip m_DefaultWarningSound;

        [Header("Game Sounds")]
        [Tooltip("Level up or level win sound.")]
        [SerializeField] AudioClip m_VictorySound;
        [Tooltip("Level defeat sound.")]
        [SerializeField] AudioClip m_DefeatSound;
        [SerializeField] AudioClip m_PotionSound;

        readonly List<AudioSource> m_SfxPool = new List<AudioSource>();

        // FindMatchingGroups does a string search, so resolve the SFX group once
        AudioMixerGroup m_SfxMixerGroup;
        bool m_SfxMixerGroupResolved;

        // statics survive a disabled domain reload, so clear them on play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_Instance = null;
            s_LastSFXPlayTime = -1f;
        }

        // resolves the scene instance, falling back to a search if the cache is cold
        static AudioManager Instance
        {
            get
            {
                if (s_Instance == null)
                    s_Instance = FindAnyObjectByType<AudioManager>();

                return s_Instance;
            }
        }

        void Awake()
        {
            s_Instance = this;

            for (int i = 0; i < k_InitialPoolSize; i++)
                CreatePooledSource();
        }

        void OnEnable()
        {
            s_Instance = this;
            EventBus<SettingsUpdatedEvent>.Register(OnSettingsUpdated);
        }

        void OnDisable()
        {
            EventBus<SettingsUpdatedEvent>.Deregister(OnSettingsUpdated);

            if (s_Instance == this)
                s_Instance = null;
        }

        /// <summary>
        /// Plays a one-shot clip through a pooled AudioSource, subject to a global cooldown.
        /// </summary>
        public static void PlayOneSFX(AudioClip clip, Vector3 sfxPosition)
        {
            if (clip == null)
                return;

            // Check if the global cooldown has passed
            if (Time.time - s_LastSFXPlayTime < sfxCooldown)
            {
                return; // Don't play the clip if within cooldown
            }

            AudioManager audioManager = Instance;

            if (audioManager == null)
                return;

            AudioSource source = audioManager.GetPooledSource();

            if (source == null)
                return; // pool is at capacity and every source is busy

            // Update last play time
            s_LastSFXPlayTime = Time.time;

            source.transform.position = sfxPosition;
            source.clip = clip;

            // set the mixer group (e.g. music, sfx, etc.)
            source.outputAudioMixerGroup = audioManager.GetSfxMixerGroup();
            source.Play();
        }

        // returns an idle pooled source, growing the pool up to k_MaxPoolSize
        AudioSource GetPooledSource()
        {
            for (int i = 0; i < m_SfxPool.Count; i++)
            {
                if (!m_SfxPool[i].isPlaying)
                    return m_SfxPool[i];
            }

            if (m_SfxPool.Count >= k_MaxPoolSize)
                return null;

            return CreatePooledSource();
        }

        AudioSource CreatePooledSource()
        {
            GameObject sfxInstance = new GameObject($"PooledSFX_{m_SfxPool.Count}");
            sfxInstance.transform.SetParent(transform);

            AudioSource source = sfxInstance.AddComponent<AudioSource>();
            source.playOnAwake = false;

            m_SfxPool.Add(source);
            return source;
        }

        AudioMixerGroup GetSfxMixerGroup()
        {
            if (!m_SfxMixerGroupResolved)
            {
                m_SfxMixerGroup = GetAudioMixerGroup(SfxGroup);
                m_SfxMixerGroupResolved = true;
            }

            return m_SfxMixerGroup;
        }

        // return an AudioMixerGroup by name
        public static AudioMixerGroup GetAudioMixerGroup(string groupName)
        {
            AudioManager audioManager = Instance;

            if (audioManager == null)
                return null;

            if (audioManager.m_MainAudioMixer == null)
                return null;

            AudioMixerGroup[] groups = audioManager.m_MainAudioMixer.FindMatchingGroups(groupName);

            foreach (AudioMixerGroup match in groups)
            {
                if (match.ToString() == groupName)
                    return match;
            }
            return null;

        }
        // convert linear value between 0 and 1 to decibels
        public static float GetDecibelValue(float linearValue)
        {
            // commonly used for linear to decibel conversion
            float conversionFactor = 20f;

            float decibelValue = (linearValue != 0) ? conversionFactor * Mathf.Log10(linearValue) : -144f;
            return decibelValue;
        }

        // convert decibel value to a range between 0 and 1
        public static float GetLinearValue(float decibelValue)
        {
            float conversionFactor = 20f;

            return Mathf.Pow(10f, decibelValue / conversionFactor);

        }

        // converts linear value between 0 and 1 into decibels and sets AudioMixer level
        public static void SetVolume(string groupName, float linearValue)
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            float decibelValue = GetDecibelValue(linearValue);

            if (audioManager.m_MainAudioMixer != null)
            {
                audioManager.m_MainAudioMixer.SetFloat(groupName, decibelValue);
            }
        }

        // returns a value between 0 and 1 based on the AudioMixer's decibel value
        public static float GetVolume(string groupName)
        {

            AudioManager audioManager = Instance;
            if (audioManager == null)
                return 0f;

            float decibelValue = 0f;
            if (audioManager.m_MainAudioMixer != null)
            {
                audioManager.m_MainAudioMixer.GetFloat(groupName, out decibelValue);
            }
            return GetLinearValue(decibelValue);
        }

        // convenient methods for playing a range of pre-defined sounds
        public static void PlayDefaultButtonSound()
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            PlayOneSFX(audioManager.m_DefaultButtonSound, Vector3.zero);
        }

        public static void PlayAltButtonSound()
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            PlayOneSFX(audioManager.m_AltButtonSound, Vector3.zero);
        }

        public static void PlayDefaultTransactionSound()
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            PlayOneSFX(audioManager.m_TransactionSound, Vector3.zero);
        }

        public static void PlayDefaultWarningSound()
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            PlayOneSFX(audioManager.m_DefaultWarningSound, Vector3.zero);
        }
        public static void PlayVictorySound()
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            PlayOneSFX(audioManager.m_VictorySound, Vector3.zero);
        }

        public static void PlayDefeatSound()
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            PlayOneSFX(audioManager.m_DefeatSound, Vector3.zero);
        }

        public static void PlayPotionDropSound()
        {
            AudioManager audioManager = Instance;
            if (audioManager == null)
                return;

            PlayOneSFX(audioManager.m_PotionSound, Vector3.zero);
        }

        // event-handling methods
        void OnSettingsUpdated(SettingsUpdatedEvent evt)
        {
            // use the gameData to set the music and sfx volume
            SetVolume(MusicGroup + k_Parameter, evt.Settings.MusicVolume / 100f);
            SetVolume(SfxGroup + k_Parameter, evt.Settings.SfxVolume / 100f);
        }
    }
}
