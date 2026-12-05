using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using CoreEngine;

namespace UI
{
    public class OptionsView : BaseView
    {
        private const string CUSTOM_QUALITY = "Custom";
        private const string TAB_ACTIVE_CLASS = "tab-btn-active";

        private static readonly (string tab, string section, string title)[] Tabs =
        {
            ("TabVideo", "VideoSection", "VIDEO SETTINGS"),
            ("TabAudio", "AudioSection", "AUDIO SETTINGS"),
            ("TabControls", "ControlsSection", "CONTROLS SETTINGS"),
            ("TabNetwork", "NetworkSection", "NETWORK SETTINGS"),
        };

        private static readonly (string name, FullScreenMode mode)[] DisplayModes =
        {
            ("Fullscreen", FullScreenMode.ExclusiveFullScreen),
            ("Borderless", FullScreenMode.FullScreenWindow),
            ("Windowed", FullScreenMode.Windowed),
        };

        private static readonly (string name, int fps)[] FrameLimits =
        {
            ("Unlimited", -1), ("30 FPS", 30), ("60 FPS", 60), ("120 FPS", 120), ("144 FPS", 144), ("240 FPS", 240),
        };

        private static readonly (string name, int ping)[] PingLimits =
        {
            ("Unlimited", 0), ("50 ms", 50), ("100 ms", 100), ("150 ms", 150), ("250 ms", 250),
        };

        private static readonly (AudioCategory category, string name)[] Volumes =
        {
            (AudioCategory.Master, "MasterVolume"),
            (AudioCategory.Music, "MusicVolume"),
            (AudioCategory.Effect, "EffectVolume"),
            (AudioCategory.Voice, "VoiceVolume"),
            (AudioCategory.Interface, "InterfaceVolume"),
        };

        private static readonly List<string> AntiAliasingNames = new List<string> { "Off", "FXAA", "SMAA", "TAA", "MSAA 2x", "MSAA 4x", "MSAA 8x" };
        private static readonly List<string> ShadowNames = new List<string> { "Off", "Low", "Medium", "High", "Ultra" };
        private static readonly List<string> TextureNames = new List<string> { "Low", "Medium", "High" };

        private AudioManager audioManager => AudioManager.instance;
        private ThemeService themeService => ServiceLocator.GetService<ThemeService>();

        #region UI Elements
        private DropdownField languageDropdown => GetElement<DropdownField>("LanguageDropdown");
        private DropdownField displayModeDropdown => GetElement<DropdownField>("DisplayModeDropdown");
        private DropdownField qualityDropdown => GetElement<DropdownField>("QualityDropdown");
        private DropdownField resolutionDropdown => GetElement<DropdownField>("ResolutionDropdown");
        private DropdownField antialiasingDropdown => GetElement<DropdownField>("AntialiasingDropdown");
        private DropdownField shadowsDropdown => GetElement<DropdownField>("ShadowsDropdown");
        private DropdownField texturesDropdown => GetElement<DropdownField>("TexturesDropdown");
        private DropdownField frameLimitDropdown => GetElement<DropdownField>("FrameLimitDropdown");
        private DropdownField themeDropdown => GetElement<DropdownField>("ThemeDropdown");
        private Toggle fullscreenToggle => GetElement<Toggle>("FullscreenToggle");
        private Toggle vsyncToggle => GetElement<Toggle>("VsyncToggle");
        private Toggle ambientOcclusionToggle => GetElement<Toggle>("AmbientOcclusionToggle");
        private Slider renderScaleSlider => GetElement<Slider>("RenderScaleSlider");
        private Label renderScaleLabel => GetElement<Label>("RenderScaleLabel");
        private Slider sensitivitySlider => GetElement<Slider>("SensitivitySlider");
        private Label sensitivityLabel => GetElement<Label>("SensitivityLabel");
        private Toggle invertYToggle => GetElement<Toggle>("InvertYToggle");
        private DropdownField maxPingDropdown => GetElement<DropdownField>("MaxPingDropdown");
        private Toggle showStatsToggle => GetElement<Toggle>("ShowStatsToggle");
        private Label regionLabel => GetElement<Label>("RegionLabel");
        private VisualElement rebindOverlay => GetElement<VisualElement>("RebindOverlay");
        #endregion

        private readonly List<Action> unbinders = new List<Action>();
        private readonly List<(Button button, InputAction action, int binding)> bindingButtons = new List<(Button, InputAction, int)>();
        private List<Vector2Int> resolutions = new List<Vector2Int>();
        private int currentTab;

        public override void OnEnableSafe()
        {
            InitializeChoices();
            CreateBindingRows();
            RefreshAll();
            BindCallbacks();
            ShowTab(0);
            LocalizationSettings.SelectedLocaleChanged += OnLanguageChanged;
        }

        public override void OnDisableSafe()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLanguageChanged;
            ControlsOptions.CancelRebind();
            foreach (Action unbind in unbinders) unbind();
            unbinders.Clear();
            PlayerPrefs.Save();
        }

        private static string Translate(string text, params object[] args) => L10n.Get("Options", text, args);

        private static List<string> Translate(IEnumerable<string> texts) => texts.Select(t => Translate(t)).ToList();

        private void OnLanguageChanged(Locale language)
        {
            InitializeChoices();
            CreateBindingRows();
            RefreshAll();
            ShowTab(currentTab);
        }

        #region Initialization
        private void InitializeChoices()
        {
            var current = new Vector2Int(Screen.width, Screen.height);
            resolutions = Screen.resolutions
                .Select(r => new Vector2Int(r.width, r.height))
                .Append(current)
                .Distinct()
                .OrderByDescending(r => r.x)
                .ThenByDescending(r => r.y)
                .ToList();

            resolutionDropdown.choices = resolutions.Select(r => $"{r.x} x {r.y}").ToList();
            resolutionDropdown.SetValueWithoutNotify(resolutionDropdown.choices[resolutions.IndexOf(current)]);

            languageDropdown.choices = L10n.Languages.Select(l => l.LocaleName).ToList();
            languageDropdown.SetValueWithoutNotify(L10n.Language.LocaleName);

            displayModeDropdown.choices = Translate(DisplayModes.Select(d => d.name));
            antialiasingDropdown.choices = Translate(AntiAliasingNames);
            shadowsDropdown.choices = Translate(ShadowNames);
            texturesDropdown.choices = Translate(TextureNames);
            frameLimitDropdown.choices = Translate(FrameLimits.Select(f => f.name));
            maxPingDropdown.choices = Translate(PingLimits.Select(p => p.name));
        }

        private void BindCallbacks()
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                int index = i;
                BindClick(Tabs[i].tab, () => ShowTab(index));
            }
            BindClick("Close", () => controller.Prev());
            BindClick("ApplyButton", OnApplyClick);
            BindClick("RestoreButton", OnRestoreClick);

            BindDropdown(languageDropdown, i => L10n.Language = L10n.Languages[i]);
            BindDropdown(qualityDropdown, i => { if (i < QualitySettings.count) GraphicsOptions.Quality = i; });
            BindDropdown(antialiasingDropdown, i => GraphicsOptions.AntiAliasing = (AntiAliasingOption)i);
            BindDropdown(shadowsDropdown, i => GraphicsOptions.Shadows = (ShadowOption)i);
            BindDropdown(texturesDropdown, i => GraphicsOptions.Textures = (TextureOption)i);
            BindDropdown(frameLimitDropdown, i => GraphicsOptions.FrameLimit = FrameLimits[i].fps);
            BindDropdown(themeDropdown, i => themeService?.SetTheme(i));
            BindDropdown(displayModeDropdown, i => SetDisplayMode(i));

            Bind<bool>(fullscreenToggle, value => SetDisplayMode(value ? 0 : 2));
            Bind<bool>(vsyncToggle, value => { GraphicsOptions.VSync = value; RefreshGraphics(); });
            Bind<bool>(ambientOcclusionToggle, value => { GraphicsOptions.AmbientOcclusion = value; RefreshGraphics(); });
            Bind<float>(renderScaleSlider, value => { GraphicsOptions.RenderScale = Mathf.RoundToInt(value); RefreshGraphics(); });

            Bind<float>(sensitivitySlider, value => { ControlsOptions.MouseSensitivity = value; RefreshControls(); });
            Bind<bool>(invertYToggle, value => ControlsOptions.InvertY = value);

            BindDropdown(maxPingDropdown, i => NetworkOptions.MaxPing = PingLimits[i].ping);
            Bind<bool>(showStatsToggle, value => NetworkOptions.ShowStats = value);
            IVisualElementScheduledItem region = regionLabel.schedule.Execute(() => regionLabel.text = NetworkStats.Region).Every(1000);
            unbinders.Add(region.Pause);

            foreach (var (category, name) in Volumes)
            {
                Bind<float>(GetElement<Slider>(name + "Slider"), value =>
                {
                    if (audioManager == null) return;
                    audioManager.SetVolume(category, value, true);
                    SetVolumeLabel(name, value);
                });
            }
        }

        private void CreateBindingRows()
        {
            var list = GetElement<VisualElement>("BindingsList");
            list.Clear();
            bindingButtons.Clear();

            foreach (var (action, binding, label) in ControlsOptions.GetBindings())
            {
                var row = new VisualElement();
                row.AddToClassList("option-row");

                var title = new Label(Translate(label.ToUpperInvariant()));
                title.AddToClassList("option-name");
                row.Add(title);

                var button = new Button(() => OnRebindClick(action, binding, label));
                button.AddToClassList("btn-flat");
                button.AddToClassList("btn-outline");
                button.AddToClassList("option-field");
                row.Add(button);

                list.Add(row);
                bindingButtons.Add((button, action, binding));
            }
        }

        private void BindClick(string elementName, Action action)
        {
            var button = GetElement<Button>(elementName);
            button.clicked += action;
            unbinders.Add(() => button.clicked -= action);
        }

        private void Bind<T>(INotifyValueChanged<T> field, Action<T> action)
        {
            EventCallback<ChangeEvent<T>> callback = evt => action(evt.newValue);
            field.RegisterValueChangedCallback(callback);
            unbinders.Add(() => field.UnregisterValueChangedCallback(callback));
        }

        private void BindDropdown(DropdownField dropdown, Action<int> action)
        {
            Bind<string>(dropdown, value =>
            {
                int index = dropdown.choices.IndexOf(value);
                if (index < 0) return;
                action(index);
                RefreshGraphics();
            });
        }
        #endregion

        #region Refresh
        private void RefreshAll()
        {
            RefreshGraphics();
            RefreshDisplayMode(Screen.fullScreenMode);
            RefreshTheme();
            RefreshAudio();
            RefreshControls();
            RefreshNetwork();
        }

        private void RefreshNetwork()
        {
            int limit = Mathf.Max(0, Array.FindIndex(PingLimits, p => p.ping == NetworkOptions.MaxPing));
            maxPingDropdown.SetValueWithoutNotify(maxPingDropdown.choices[limit]);
            showStatsToggle.SetValueWithoutNotify(NetworkOptions.ShowStats);
        }

        private void RefreshControls()
        {
            sensitivitySlider.SetValueWithoutNotify(ControlsOptions.MouseSensitivity);
            sensitivityLabel.text = ControlsOptions.MouseSensitivity.ToString("0.00");
            invertYToggle.SetValueWithoutNotify(ControlsOptions.InvertY);
            foreach (var (button, action, binding) in bindingButtons)
                button.text = action.GetBindingDisplayString(binding).ToUpperInvariant();
        }

        private void RefreshGraphics()
        {
            List<string> qualityNames = Translate(QualitySettings.names);
            bool custom = GraphicsOptions.IsCustom;
            if (custom) qualityNames.Add(Translate(CUSTOM_QUALITY));
            qualityDropdown.choices = qualityNames;
            qualityDropdown.SetValueWithoutNotify(custom ? qualityNames.Last() : qualityNames[GraphicsOptions.Quality]);

            antialiasingDropdown.SetValueWithoutNotify(antialiasingDropdown.choices[(int)GraphicsOptions.AntiAliasing]);
            shadowsDropdown.SetValueWithoutNotify(shadowsDropdown.choices[(int)GraphicsOptions.Shadows]);
            texturesDropdown.SetValueWithoutNotify(texturesDropdown.choices[(int)GraphicsOptions.Textures]);
            ambientOcclusionToggle.SetValueWithoutNotify(GraphicsOptions.AmbientOcclusion);
            renderScaleSlider.SetValueWithoutNotify(GraphicsOptions.RenderScale);
            renderScaleLabel.text = $"{GraphicsOptions.RenderScale}%";

            vsyncToggle.SetValueWithoutNotify(GraphicsOptions.VSync);
            int limit = Mathf.Max(0, Array.FindIndex(FrameLimits, f => f.fps == GraphicsOptions.FrameLimit));
            frameLimitDropdown.SetValueWithoutNotify(frameLimitDropdown.choices[limit]);
            frameLimitDropdown.SetEnabled(!GraphicsOptions.VSync);
        }

        private void RefreshDisplayMode(FullScreenMode mode)
        {
            if (mode == FullScreenMode.MaximizedWindow) mode = FullScreenMode.Windowed;
            int index = Mathf.Max(0, Array.FindIndex(DisplayModes, d => d.mode == mode));
            displayModeDropdown.SetValueWithoutNotify(displayModeDropdown.choices[index]);
            fullscreenToggle.SetValueWithoutNotify(mode != FullScreenMode.Windowed);
        }

        private void RefreshTheme()
        {
            ThemeService service = themeService;
            bool available = service != null && service.Count > 0;
            themeDropdown.SetEnabled(available);
            if (!available) return;

            themeDropdown.choices = service.GetThemeNames();
            themeDropdown.SetValueWithoutNotify(service.CurrentIndex >= 0 ? themeDropdown.choices[service.CurrentIndex] : null);
        }

        private void RefreshAudio()
        {
            if (audioManager == null) return;
            foreach (var (category, name) in Volumes)
            {
                float volume = audioManager.GetVolume(category);
                GetElement<Slider>(name + "Slider").SetValueWithoutNotify(volume);
                SetVolumeLabel(name, volume);
            }
        }

        private void SetVolumeLabel(string name, float volume)
        {
            GetElement<Label>(name + "Label").text = $"{Mathf.RoundToInt(volume * 100)}%";
        }
        #endregion

        #region Actions
        private void ShowTab(int index)
        {
            currentTab = index;
            for (int i = 0; i < Tabs.Length; i++)
            {
                bool active = i == index;
                GetElement<Button>(Tabs[i].tab).EnableInClassList(TAB_ACTIVE_CLASS, active);
                GetElement<VisualElement>(Tabs[i].section).style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            }
            GetElement<Label>("SectionTitle").text = Translate(Tabs[index].title);
        }

        private void SetDisplayMode(int index)
        {
            Screen.fullScreenMode = DisplayModes[index].mode;
            RefreshDisplayMode(DisplayModes[index].mode);
        }

        private void OnApplyClick()
        {
            int index = resolutionDropdown.choices.IndexOf(resolutionDropdown.value);
            int mode = displayModeDropdown.choices.IndexOf(displayModeDropdown.value);
            if (index >= 0) Screen.SetResolution(resolutions[index].x, resolutions[index].y, DisplayModes[mode].mode);

            PlayerPrefs.Save();
            notification.ShowNotification(Translate("Settings Applied"), Translate("Your settings have been saved successfully"), 2f);
        }

        private void OnRestoreClick()
        {
            switch (Tabs[currentTab].section)
            {
                case "VideoSection":
                    GraphicsOptions.ResetToDefaults();
                    break;
                case "AudioSection":
                    if (audioManager == null) return;
                    foreach (var (category, _) in Volumes) audioManager.SetVolume(category, audioManager.defaultVolume, true);
                    break;
                case "ControlsSection":
                    ControlsOptions.ResetToDefaults();
                    break;
                case "NetworkSection":
                    NetworkOptions.ResetToDefaults();
                    break;
                default:
                    return;
            }

            PlayerPrefs.Save();
            RefreshAll();
            notification.ShowNotification(Translate("Defaults Restored"), Translate("This section is back to its recommended values"), 2f);
        }

        private void OnRebindClick(InputAction action, int binding, string label)
        {
            // The overlay covers the window so the chosen key or click does not trigger another control.
            VisualElement overlay = rebindOverlay;
            GetElement<Label>("RebindLabel").text = Translate("PRESS A KEY FOR {0}", Translate(label.ToUpperInvariant()));
            overlay.style.display = DisplayStyle.Flex;
            overlay.Focus();

            ControlsOptions.StartRebind(action, binding, () =>
            {
                overlay.style.display = DisplayStyle.None;
                RefreshControls();
            });
        }
        #endregion
    }
}
