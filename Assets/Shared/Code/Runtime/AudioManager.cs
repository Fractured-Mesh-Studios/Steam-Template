using CoreEngine;
using LoggerEngine;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace CoreEngine
{

    public sealed class AudioManager : Singleton<AudioManager>
    {
        private const float MIN_VOLUME = 0.0001f;
        private const float MAX_VOLUME = 1f;

        [Header("Mixer")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private bool showLog = false;

        [Header("Settings")]
        public float defaultVolume = 1f;
        public string defaultSaveName = "Audio.Volume.";

        private readonly Dictionary<AudioCategory, string> volumeParameters = new();
        private readonly Dictionary<AudioCategory, AudioMixerGroup> cachedGroups = new();

        #region Unity

        protected override void Awake()
        {
            base.Awake();

            CacheMixerData();
        }

        private void Start()
        {
            LoadParameters();
        }

        #endregion

        #region Public API
        public void SetVolume(AudioCategory category, float volume)
        {
            SetVolume(category, volume, false);
        }

        public void SetVolume(AudioCategory category, float volume, bool save)
        {
            bool validate = false;
            if (!volumeParameters.TryGetValue(category, out string parameter))
            {
                if (showLog)
                    DebugClient.LogWarning($"No volume parameter mapped for {category}");
                return;
            }

            volume = Mathf.Clamp(volume, MIN_VOLUME, MAX_VOLUME);
            validate = mixer.SetFloat(parameter, LinearToDecibel(volume));

            if (showLog)
            {
                DebugClient.Log(validate
                    ? $"Set volume for {category}: {volume}".Color(Color.white)
                    : $"Failed to set volume for {category}".Color(Color.red));
            }

            if (save)
            {
                PlayerPrefs.SetFloat(defaultSaveName + category, volume);
                PlayerPrefs.Save();

                if (showLog)
                    DebugClient.Log($"Saved volume for {category}: {volume}".Color(Color.green));
            }
        }

        public float GetVolume(AudioCategory category)
        {
            if (!volumeParameters.TryGetValue(category, out string parameter))
            {
                if (showLog)
                    DebugClient.LogWarning($"No volume parameter mapped for {category}");
                return 0f;
            }

            if (PlayerPrefs.HasKey(defaultSaveName + category))
            {
                float value = PlayerPrefs.GetFloat(defaultSaveName + category, defaultVolume);

                SetVolume(category, value);
            }

            if (mixer.GetFloat(parameter, out float dB))
            {
                return DecibelToLinear(dB);
            }

            if (showLog)
                DebugClient.LogWarning($"Mixer parameter '{parameter}' not found.");
            return 0f;
        }

        public AudioMixerGroup GetGroup(AudioCategory category)
        {
            if (cachedGroups.TryGetValue(category, out AudioMixerGroup group))
                return group;

            if (showLog)
                DebugClient.LogWarning($"AudioMixerGroup not cached for {category}");
            return null;
        }
        #endregion

        #region Initialization
        private void CacheMixerData()
        {
            void CacheCategory(AudioCategory category)
            {
                string path = category == AudioCategory.Master
                    ? "Master"
                    : $"Master/{category}";

                var groups = mixer.FindMatchingGroups(path);
                if (groups.Length > 0)
                {
                    cachedGroups[category] = groups[0];
                }
                else
                {
                    if (showLog)
                        DebugClient.LogWarning($"AudioMixerGroup not found at path '{path}'");
                }
            }

            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
            {
                string parameter = $"{category}_Vol";
                volumeParameters[category] = parameter;

                CacheCategory(category);
            }
        }

        private void LoadParameters()
        {
            if (IsMuted()) return;

            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
            {
                float volume = GetVolume(category);

                if (showLog)
                    DebugClient.Log($"Loaded volume for {category}: {volume}");

                SetVolume(category, volume);
            }
        }

        /// <summary>
        /// Determines whether all audio categories are muted.
        /// Iterates through every value of the <see cref="AudioCategory"/> enum,
        /// checks each category's current volume via <see cref="GetVolume(AudioCategory)"/>,
        /// counts how many categories have a volume less than or equal to zero,
        /// and returns true when every category is considered muted.
        /// </summary>
        /// <returns>
        /// True if all audio categories are muted (volume &lt;= 0); otherwise false.
        /// </returns>
        private bool IsMuted()
        {
            int count = 0;
            bool muted = false;
            Array container = Enum.GetValues(typeof(AudioCategory));
            foreach (AudioCategory category in container)
            {
                muted = GetVolume(category) <= 0;

                count += muted ? 1 : 0;
            }

            return count >= container.Length;
        }
        #endregion

        #region Utils
        private static float LinearToDecibel(float linear)
        {
            return Mathf.Log10(linear) * 20f;
        }

        private static float DecibelToLinear(float dB)
        {
            return Mathf.Pow(10f, dB / 20f);
        }
        #endregion
    }
}