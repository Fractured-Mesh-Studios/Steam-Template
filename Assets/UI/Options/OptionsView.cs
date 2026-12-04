using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using CoreEngine;

namespace UI
{
    public class OptionsView : BaseView
    {
        [Header("URP Settings")]
        [SerializeField] private UniversalRenderPipelineAsset[] qualityLevels;

        private const string PREFS_QUALITY = "Options.Quality";
        private const string PREFS_RESOLUTION = "Options.Resolution";
        private const string PREFS_FULLSCREEN = "Options.Fullscreen";
        private const string PREFS_DISPLAY_MODE = "Options.DisplayMode";

        private static readonly (string name, FullScreenMode mode)[] DisplayModes =
        {
            ("Fullscreen", FullScreenMode.ExclusiveFullScreen),
            ("Borderless", FullScreenMode.FullScreenWindow),
            ("Windowed", FullScreenMode.Windowed),
        };
        private const string PREFS_VSYNC = "Options.VSync";
        private const string PREFS_ANTIALIASING = "Options.AntiAliasing";
        private const string PREFS_SHADOWS = "Options.Shadows";

        private AudioManager audioManager => AudioManager.instance;

        #region UI Elements - Graphics
        private Button closeButton => GetElement<Button>("Close");
        private Button applyButton => GetElement<Button>("ApplyButton");
        private DropdownField qualityDropdown => GetElement<DropdownField>("QualityDropdown");
        private DropdownField resolutionDropdown => GetElement<DropdownField>("ResolutionDropdown");
        private Toggle fullscreenToggle => GetElement<Toggle>("FullscreenToggle");
        private DropdownField displayModeDropdown => GetElement<DropdownField>("DisplayModeDropdown");
        private Toggle vsyncToggle => GetElement<Toggle>("VsyncToggle");
        private DropdownField antialiasingDropdown => GetElement<DropdownField>("AntialiasingDropdown");
        private DropdownField shadowsDropdown => GetElement<DropdownField>("ShadowsDropdown");
        private DropdownField themeDropdown => GetElement<DropdownField>("ThemeDropdown");
        #endregion

        private ThemeService themeService => CoreEngine.ServiceLocator.GetService<ThemeService>();

        #region UI Elements - Audio
        private Slider masterVolumeSlider => GetElement<Slider>("MasterVolumeSlider");
        private Slider musicVolumeSlider => GetElement<Slider>("MusicVolumeSlider");
        private Slider effectVolumeSlider => GetElement<Slider>("EffectVolumeSlider");
        private Slider voiceVolumeSlider => GetElement<Slider>("VoiceVolumeSlider");
        private Slider interfaceVolumeSlider => GetElement<Slider>("InterfaceVolumeSlider");

        private Label masterVolumeLabel => GetElement<Label>("MasterVolumeLabel");
        private Label musicVolumeLabel => GetElement<Label>("MusicVolumeLabel");
        private Label effectVolumeLabel => GetElement<Label>("EffectVolumeLabel");
        private Label voiceVolumeLabel => GetElement<Label>("VoiceVolumeLabel");
        private Label interfaceVolumeLabel => GetElement<Label>("InterfaceVolumeLabel");
        #endregion

        private Resolution[] availableResolutions;
        private int currentResolutionIndex;

        private const string TAB_ACTIVE_CLASS = "tab-btn-active";
        private static readonly (string tab, string section, string title)[] Tabs =
        {
            ("TabVideo", "VideoSection", "VIDEO SETTINGS"),
            ("TabAudio", "AudioSection", "AUDIO SETTINGS"),
            ("TabControls", "ControlsSection", "CONTROLS SETTINGS"),
            ("TabNetwork", "NetworkSection", "NETWORK SETTINGS"),
        };
        private readonly Dictionary<Button, Action> tabHandlers = new Dictionary<Button, Action>();

        private void ShowTab(int index)
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                var button = GetElement<Button>(Tabs[i].tab);
                var section = GetElement<VisualElement>(Tabs[i].section);
                bool active = i == index;
                button?.EnableInClassList(TAB_ACTIVE_CLASS, active);
                if (section != null) section.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var title = GetElement<Label>("SectionTitle");
            if (title != null) title.text = Tabs[index].title;
        }

        private void RegisterTabCallbacks()
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                var button = GetElement<Button>(Tabs[i].tab);
                if (button == null) continue;
                int index = i;
                Action handler = () => ShowTab(index);
                button.clicked += handler;
                tabHandlers[button] = handler;
            }
            ShowTab(0);
        }

        private void UnregisterTabCallbacks()
        {
            foreach (var pair in tabHandlers)
                pair.Key.clicked -= pair.Value;
            tabHandlers.Clear();
        }

        public override void OnEnableSafe()
        {
            RegisterTabCallbacks();
            InitializeGraphicsOptions();
            InitializeAudioOptions();
            RegisterCallbacks();
            LoadSettings();
        }

        public override void OnDisableSafe()
        {
            UnregisterTabCallbacks();
            UnregisterCallbacks();
        }

        #region Initialization
        private void InitializeGraphicsOptions()
        {
            InitializeQualityLevels();
            InitializeResolutions();
            InitializeAntiAliasing();
            InitializeShadows();
            InitializeThemes();
            InitializeDisplayModes();
        }

        private void InitializeDisplayModes()
        {
            if (displayModeDropdown == null) return;
            displayModeDropdown.choices = DisplayModes.Select(d => d.name).ToList();
            displayModeDropdown.SetValueWithoutNotify(DisplayModes[GetDisplayModeIndex(Screen.fullScreenMode)].name);
        }

        private static int GetDisplayModeIndex(FullScreenMode mode)
        {
            if (mode == FullScreenMode.MaximizedWindow) mode = FullScreenMode.Windowed;
            int index = Array.FindIndex(DisplayModes, d => d.mode == mode);
            return index < 0 ? 0 : index;
        }

        private void InitializeThemes()
        {
            if (themeDropdown == null) return;
            var service = themeService;
            if (service == null || service.Count == 0)
            {
                themeDropdown.SetEnabled(false);
                return;
            }
            themeDropdown.SetEnabled(true);
            themeDropdown.choices = service.GetThemeNames();
            themeDropdown.SetValueWithoutNotify(service.CurrentIndex >= 0 ? themeDropdown.choices[service.CurrentIndex] : null);
        }

        private void InitializeQualityLevels()
        {
            var qualityNames = QualitySettings.names.ToList();
            qualityDropdown.choices = qualityNames;
            qualityDropdown.index = QualitySettings.GetQualityLevel();
        }

        private void InitializeResolutions()
        {
            availableResolutions = Screen.resolutions
                .Where(r => r.refreshRate == Screen.currentResolution.refreshRate)
                .Distinct()
                .OrderByDescending(r => r.width)
                .ToArray();

            var resolutionStrings = availableResolutions
                .Select(r => $"{r.width} x {r.height}")
                .ToList();

            resolutionDropdown.choices = resolutionStrings;

            currentResolutionIndex = FindCurrentResolutionIndex();
            resolutionDropdown.index = currentResolutionIndex;
        }

        private int FindCurrentResolutionIndex()
        {
            for (int i = 0; i < availableResolutions.Length; i++)
            {
                if (availableResolutions[i].width == Screen.currentResolution.width &&
                    availableResolutions[i].height == Screen.currentResolution.height)
                {
                    return i;
                }
            }
            return 0;
        }

        private void InitializeAntiAliasing()
        {
            antialiasingDropdown.choices = new List<string> { "Off", "2x", "4x", "8x" };
            antialiasingDropdown.index = GetCurrentAAIndex();
        }

        private void InitializeShadows()
        {
            shadowsDropdown.choices = new List<string> { "Disabled", "Hard Only", "All" };
            shadowsDropdown.index = (int)QualitySettings.shadows;
        }

        private void InitializeAudioOptions()
        {
            if (audioManager == null) return;

            SetupAudioSlider(masterVolumeSlider, masterVolumeLabel, AudioCategory.Master);
            SetupAudioSlider(musicVolumeSlider, musicVolumeLabel, AudioCategory.Music);
            SetupAudioSlider(effectVolumeSlider, effectVolumeLabel, AudioCategory.Effect);
            SetupAudioSlider(voiceVolumeSlider, voiceVolumeLabel, AudioCategory.Voice);
            SetupAudioSlider(interfaceVolumeSlider, interfaceVolumeLabel, AudioCategory.Interface);
        }

        private void SetupAudioSlider(Slider slider, Label label, AudioCategory category)
        {
            slider.lowValue = 0f;
            slider.highValue = 1f;

            float volume = audioManager.GetVolume(category);
            slider.value = volume;
            UpdateVolumeLabel(label, volume);
        }
        #endregion

        #region Callbacks Registration
        private void RegisterCallbacks()
        {
            closeButton.clicked += OnCloseClick;
            applyButton.clicked += OnApplyClick;

            qualityDropdown.RegisterValueChangedCallback(OnQualityChanged);
            resolutionDropdown.RegisterValueChangedCallback(OnResolutionChanged);
            fullscreenToggle.RegisterValueChangedCallback(OnFullscreenChanged);
            vsyncToggle.RegisterValueChangedCallback(OnVsyncChanged);
            antialiasingDropdown.RegisterValueChangedCallback(OnAntialiasingChanged);
            shadowsDropdown.RegisterValueChangedCallback(OnShadowsChanged);
            themeDropdown?.RegisterValueChangedCallback(OnThemeChanged);
            displayModeDropdown?.RegisterValueChangedCallback(OnDisplayModeChanged);

            masterVolumeSlider.RegisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Master, masterVolumeLabel));
            musicVolumeSlider.RegisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Music, musicVolumeLabel));
            effectVolumeSlider.RegisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Effect, effectVolumeLabel));
            voiceVolumeSlider.RegisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Voice, voiceVolumeLabel));
            interfaceVolumeSlider.RegisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Interface, interfaceVolumeLabel));
        }

        private void UnregisterCallbacks()
        {
            closeButton.clicked -= OnCloseClick;
            applyButton.clicked -= OnApplyClick;

            qualityDropdown.UnregisterValueChangedCallback(OnQualityChanged);
            resolutionDropdown.UnregisterValueChangedCallback(OnResolutionChanged);
            fullscreenToggle.UnregisterValueChangedCallback(OnFullscreenChanged);
            vsyncToggle.UnregisterValueChangedCallback(OnVsyncChanged);
            antialiasingDropdown.UnregisterValueChangedCallback(OnAntialiasingChanged);
            shadowsDropdown.UnregisterValueChangedCallback(OnShadowsChanged);
            themeDropdown?.UnregisterValueChangedCallback(OnThemeChanged);
            displayModeDropdown?.UnregisterValueChangedCallback(OnDisplayModeChanged);

            masterVolumeSlider.UnregisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Master, masterVolumeLabel));
            musicVolumeSlider.UnregisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Music, musicVolumeLabel));
            effectVolumeSlider.UnregisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Effect, effectVolumeLabel));
            voiceVolumeSlider.UnregisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Voice, voiceVolumeLabel));
            interfaceVolumeSlider.UnregisterValueChangedCallback(evt => OnVolumeChanged(evt, AudioCategory.Interface, interfaceVolumeLabel));
        }
        #endregion

        #region Graphics Callbacks
        private void OnQualityChanged(ChangeEvent<string> evt)
        {
            int qualityIndex = qualityDropdown.choices.IndexOf(evt.newValue);
            QualitySettings.SetQualityLevel(qualityIndex);
            PlayerPrefs.SetInt(PREFS_QUALITY, qualityIndex);
        }

        private void OnResolutionChanged(ChangeEvent<string> evt)
        {
            currentResolutionIndex = resolutionDropdown.choices.IndexOf(evt.newValue);
            PlayerPrefs.SetInt(PREFS_RESOLUTION, currentResolutionIndex);
        }

        private void OnFullscreenChanged(ChangeEvent<bool> evt)
        {
            Screen.fullScreen = evt.newValue;
            displayModeDropdown?.SetValueWithoutNotify(DisplayModes[evt.newValue ? 0 : 2].name);
            PlayerPrefs.SetInt(PREFS_DISPLAY_MODE, evt.newValue ? 0 : 2);
            PlayerPrefs.SetInt(PREFS_FULLSCREEN, evt.newValue ? 1 : 0);
        }

        private void OnVsyncChanged(ChangeEvent<bool> evt)
        {
            QualitySettings.vSyncCount = evt.newValue ? 1 : 0;
            PlayerPrefs.SetInt(PREFS_VSYNC, evt.newValue ? 1 : 0);
        }

        private void OnAntialiasingChanged(ChangeEvent<string> evt)
        {
            int aaIndex = antialiasingDropdown.choices.IndexOf(evt.newValue);
            ApplyAntiAliasing(aaIndex);
            PlayerPrefs.SetInt(PREFS_ANTIALIASING, aaIndex);
        }

        private void OnShadowsChanged(ChangeEvent<string> evt)
        {
            int shadowIndex = shadowsDropdown.choices.IndexOf(evt.newValue);
            QualitySettings.shadows = (UnityEngine.ShadowQuality)shadowIndex;
            PlayerPrefs.SetInt(PREFS_SHADOWS, shadowIndex);
        }

        private void OnDisplayModeChanged(ChangeEvent<string> evt)
        {
            int index = displayModeDropdown.choices.IndexOf(evt.newValue);
            if (index < 0) return;
            ApplyDisplayMode(index);
            PlayerPrefs.SetInt(PREFS_DISPLAY_MODE, index);
        }

        private void ApplyDisplayMode(int index)
        {
            FullScreenMode mode = DisplayModes[index].mode;
            Screen.fullScreenMode = mode;
            fullscreenToggle?.SetValueWithoutNotify(mode != FullScreenMode.Windowed);
        }

        private void OnThemeChanged(ChangeEvent<string> evt)
        {
            int themeIndex = themeDropdown.choices.IndexOf(evt.newValue);
            if (themeIndex >= 0) themeService?.SetTheme(themeIndex);
        }

        private void ApplyAntiAliasing(int index)
        {
            var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                int msaaValue = index switch
                {
                    0 => 1,
                    1 => 2,
                    2 => 4,
                    3 => 8,
                    _ => 1
                };
                pipeline.msaaSampleCount = msaaValue;
            }
        }

        private int GetCurrentAAIndex()
        {
            var pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
            {
                return pipeline.msaaSampleCount switch
                {
                    1 => 0,
                    2 => 1,
                    4 => 2,
                    8 => 3,
                    _ => 0
                };
            }
            return 0;
        }
        #endregion

        #region Audio Callbacks
        private void OnVolumeChanged(ChangeEvent<float> evt, AudioCategory category, Label label)
        {
            if (audioManager != null)
            {
                audioManager.SetVolume(category, evt.newValue, true);
                UpdateVolumeLabel(label, evt.newValue);
            }
        }

        private void UpdateVolumeLabel(Label label, float volume)
        {
            label.text = $"{Mathf.RoundToInt(volume * 100)}%";
        }
        #endregion

        #region Button Callbacks
        private void OnCloseClick()
        {
            controller.Prev();
        }

        private void OnApplyClick()
        {
            ApplyResolution();
            SaveSettings();
            notification.ShowNotification("Settings Applied", "Your settings have been saved successfully", 2f);
        }

        private void ApplyResolution()
        {
            if (currentResolutionIndex >= 0 && currentResolutionIndex < availableResolutions.Length)
            {
                Resolution resolution = availableResolutions[currentResolutionIndex];
                Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
            }
        }
        #endregion

        #region Save/Load
        private void SaveSettings()
        {
            PlayerPrefs.Save();
        }

        private void LoadSettings()
        {
            LoadGraphicsSettings();
            LoadAudioSettings();
        }

        private void LoadGraphicsSettings()
        {
            if (PlayerPrefs.HasKey(PREFS_QUALITY))
            {
                int quality = PlayerPrefs.GetInt(PREFS_QUALITY);
                QualitySettings.SetQualityLevel(quality);
                qualityDropdown.index = quality;
            }

            if (PlayerPrefs.HasKey(PREFS_RESOLUTION))
            {
                currentResolutionIndex = PlayerPrefs.GetInt(PREFS_RESOLUTION);
                resolutionDropdown.index = currentResolutionIndex;
            }

            if (PlayerPrefs.HasKey(PREFS_FULLSCREEN))
            {
                bool fullscreen = PlayerPrefs.GetInt(PREFS_FULLSCREEN) == 1;
                fullscreenToggle.value = fullscreen;
            }
            else
            {
                fullscreenToggle.value = Screen.fullScreen;
            }

            if (displayModeDropdown != null && PlayerPrefs.HasKey(PREFS_DISPLAY_MODE))
            {
                int modeIndex = Mathf.Clamp(PlayerPrefs.GetInt(PREFS_DISPLAY_MODE), 0, DisplayModes.Length - 1);
                displayModeDropdown.SetValueWithoutNotify(DisplayModes[modeIndex].name);
                ApplyDisplayMode(modeIndex);
            }

            if (PlayerPrefs.HasKey(PREFS_VSYNC))
            {
                bool vsync = PlayerPrefs.GetInt(PREFS_VSYNC) == 1;
                vsyncToggle.value = vsync;
            }
            else
            {
                vsyncToggle.value = QualitySettings.vSyncCount > 0;
            }

            if (PlayerPrefs.HasKey(PREFS_ANTIALIASING))
            {
                int aa = PlayerPrefs.GetInt(PREFS_ANTIALIASING);
                antialiasingDropdown.index = aa;
            }

            if (PlayerPrefs.HasKey(PREFS_SHADOWS))
            {
                int shadows = PlayerPrefs.GetInt(PREFS_SHADOWS);
                shadowsDropdown.index = shadows;
            }
        }

        private void LoadAudioSettings()
        {
            if (audioManager == null) return;

            masterVolumeSlider.value = audioManager.GetVolume(AudioCategory.Master);
            musicVolumeSlider.value = audioManager.GetVolume(AudioCategory.Music);
            effectVolumeSlider.value = audioManager.GetVolume(AudioCategory.Effect);
            voiceVolumeSlider.value = audioManager.GetVolume(AudioCategory.Voice);
            interfaceVolumeSlider.value = audioManager.GetVolume(AudioCategory.Interface);
        }
        #endregion
    }
}

