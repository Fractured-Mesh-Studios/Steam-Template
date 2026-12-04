using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UI
{
    public enum AntiAliasingOption { Off, FXAA, SMAA, TAA, MSAA2x, MSAA4x, MSAA8x }
    public enum ShadowOption { Off, Low, Medium, High, Ultra }
    public enum TextureOption { Low, Medium, High }

    /// <summary>
    /// Aplica y guarda las opciones gráficas. Cada nivel de calidad define los valores base en su
    /// asset de URP; lo que el jugador cambia a mano se guarda encima como ajuste personalizado.
    /// </summary>
    public static class GraphicsOptions
    {
        private const string PREFIX = "Graphics.";
        private const string QUALITY = PREFIX + "Quality";
        private const string ANTIALIASING = PREFIX + "AntiAliasing";
        private const string SHADOWS = PREFIX + "Shadows";
        private const string TEXTURES = PREFIX + "Textures";
        private const string RENDER_SCALE = PREFIX + "RenderScale";
        private const string AMBIENT_OCCLUSION = PREFIX + "AmbientOcclusion";
        private const string VSYNC = PREFIX + "VSync";
        private const string FRAME_LIMIT = PREFIX + "FrameLimit";

        private static readonly string[] Overrides = { ANTIALIASING, SHADOWS, TEXTURES, RENDER_SCALE, AMBIENT_OCCLUSION };

        // El antialiasing por post-proceso vive en la cámara, no en el asset de URP.
        private static readonly AntiAliasingOption[] PresetAntiAliasing =
        {
            AntiAliasingOption.FXAA, AntiAliasingOption.FXAA, AntiAliasingOption.SMAA,
            AntiAliasingOption.TAA, AntiAliasingOption.TAA, AntiAliasingOption.TAA,
        };

        // VRAM mínima (MB) para recomendar cada nivel.
        private static readonly int[] RecommendedVram = { 0, 1800, 3500, 5500, 7500, 11000 };

        private static readonly (float distance, int cascades, int mainResolution, int additionalResolution)[] ShadowLevels =
        {
            (0f, 1, 1024, 1024),
            (50f, 2, 2048, 1024),
            (80f, 3, 2048, 2048),
            (100f, 4, 4096, 2048),
            (150f, 4, 4096, 4096),
        };

        private class Preset
        {
            public float renderScale, shadowDistance;
            public int shadowCascades, mainShadows, additionalShadows, textureLimit;
            public bool ambientOcclusion;
        }

        private static readonly Dictionary<int, Preset> presets = new Dictionary<int, Preset>();
        private static Preset preset;

        #region Options
        public static int Quality
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(QUALITY, RecommendedQuality), 0, QualitySettings.count - 1);
            set
            {
                foreach (string key in Overrides) PlayerPrefs.DeleteKey(key);
                Set(QUALITY, value);
            }
        }

        public static bool IsCustom => Overrides.Any(PlayerPrefs.HasKey);

        public static AntiAliasingOption AntiAliasing
        {
            get => (AntiAliasingOption)PlayerPrefs.GetInt(ANTIALIASING, (int)PresetAntiAliasing[Mathf.Min(Quality, PresetAntiAliasing.Length - 1)]);
            set => Set(ANTIALIASING, (int)value);
        }

        public static ShadowOption Shadows
        {
            get => (ShadowOption)PlayerPrefs.GetInt(SHADOWS, (int)GetPresetShadows());
            set => Set(SHADOWS, (int)value);
        }

        public static TextureOption Textures
        {
            get => (TextureOption)PlayerPrefs.GetInt(TEXTURES, 2 - Mathf.Clamp(preset.textureLimit, 0, 2));
            set => Set(TEXTURES, (int)value);
        }

        /// <summary>Porcentaje de la resolución a la que se renderiza el 3D.</summary>
        public static int RenderScale
        {
            get => PlayerPrefs.GetInt(RENDER_SCALE, Mathf.RoundToInt(preset.renderScale * 100f));
            set => Set(RENDER_SCALE, value);
        }

        public static bool AmbientOcclusion
        {
            get => PlayerPrefs.GetInt(AMBIENT_OCCLUSION, preset.ambientOcclusion ? 1 : 0) == 1;
            set => Set(AMBIENT_OCCLUSION, value ? 1 : 0);
        }

        public static bool VSync
        {
            get => PlayerPrefs.GetInt(VSYNC, 1) == 1;
            set => Set(VSYNC, value ? 1 : 0);
        }

        /// <summary>Límite de FPS; -1 es sin límite. Unity lo ignora con VSync activo.</summary>
        public static int FrameLimit
        {
            get => PlayerPrefs.GetInt(FRAME_LIMIT, -1);
            set => Set(FRAME_LIMIT, value);
        }

        public static int RecommendedQuality
        {
            get
            {
                int level = System.Array.FindLastIndex(RecommendedVram, vram => SystemInfo.graphicsMemorySize >= vram);
                return Mathf.Clamp(level, 0, QualitySettings.count - 1);
            }
        }

        public static void ResetToDefaults()
        {
            foreach (string key in Overrides) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(QUALITY);
            PlayerPrefs.DeleteKey(VSYNC);
            PlayerPrefs.DeleteKey(FRAME_LIMIT);
            Apply();
        }
        #endregion

        #region Apply
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (Application.isBatchMode) return;

            RenderPipelineManager.beginContextRendering -= ApplyToCameras;
            RenderPipelineManager.beginContextRendering += ApplyToCameras;
            Apply();
        }

        private static void Set(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            Apply();
        }

        private static void Apply()
        {
            int level = Quality;
            if (QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);

            var asset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (asset == null)
            {
                Debug.LogError($"Quality level '{QualitySettings.names[level]}' has no URP asset assigned.");
                preset ??= new Preset { renderScale = 1f };
                return;
            }

            if (!presets.TryGetValue(level, out preset))
                presets[level] = preset = ReadPreset(asset);

            ApplyShadows(asset);

            AntiAliasingOption aa = AntiAliasing;
            asset.msaaSampleCount = aa switch
            {
                AntiAliasingOption.MSAA2x => 2,
                AntiAliasingOption.MSAA4x => 4,
                AntiAliasingOption.MSAA8x => 8,
                _ => 1
            };

            asset.renderScale = RenderScale / 100f;
            asset.upscalingFilter = RenderScale >= 100 ? UpscalingFilterSelection.Auto
                : aa == AntiAliasingOption.TAA ? UpscalingFilterSelection.STP
                : UpscalingFilterSelection.FSR;

            foreach (var feature in GetAmbientOcclusion(asset)) feature.SetActive(AmbientOcclusion);

            QualitySettings.globalTextureMipmapLimit = 2 - (int)Textures;
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FrameLimit;
        }

        private static void ApplyShadows(UniversalRenderPipelineAsset asset)
        {
            var shadows = PlayerPrefs.HasKey(SHADOWS)
                ? ShadowLevels[Mathf.Clamp((int)Shadows, 0, ShadowLevels.Length - 1)]
                : (preset.shadowDistance, preset.shadowCascades, preset.mainShadows, preset.additionalShadows);

            asset.shadowDistance = shadows.Item1;
            asset.shadowCascadeCount = shadows.Item2;
            asset.mainLightShadowmapResolution = shadows.Item3;
            asset.additionalLightsShadowmapResolution = shadows.Item4;
        }

        private static void ApplyToCameras(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (!Application.isPlaying) return;

            AntialiasingMode mode = AntiAliasing switch
            {
                AntiAliasingOption.FXAA => AntialiasingMode.FastApproximateAntialiasing,
                AntiAliasingOption.SMAA => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                AntiAliasingOption.TAA => AntialiasingMode.TemporalAntiAliasing,
                _ => AntialiasingMode.None
            };

            foreach (Camera camera in cameras)
            {
                if (camera.cameraType != CameraType.Game || camera.targetTexture != null) continue;

                var data = camera.GetUniversalAdditionalCameraData();
                if (data.renderType == CameraRenderType.Overlay) continue;

                // Tonemapping, FXAA, SMAA y TAA sólo funcionan con el post-proceso activo.
                data.renderPostProcessing = true;
                data.antialiasing = mode;
            }
        }

        private static Preset ReadPreset(UniversalRenderPipelineAsset asset) => new Preset
        {
            renderScale = asset.renderScale,
            shadowDistance = asset.shadowDistance,
            shadowCascades = asset.shadowCascadeCount,
            mainShadows = asset.mainLightShadowmapResolution,
            additionalShadows = asset.additionalLightsShadowmapResolution,
            textureLimit = QualitySettings.globalTextureMipmapLimit,
            ambientOcclusion = GetAmbientOcclusion(asset).Any(feature => feature.isActive),
        };

        private static ShadowOption GetPresetShadows()
        {
            if (preset.shadowDistance <= 0f) return ShadowOption.Off;
            int index = System.Array.FindLastIndex(ShadowLevels, s => preset.shadowDistance >= s.distance);
            return (ShadowOption)Mathf.Max(index, (int)ShadowOption.Low);
        }

        private static List<ScreenSpaceAmbientOcclusion> GetAmbientOcclusion(UniversalRenderPipelineAsset asset)
        {
            var features = new List<ScreenSpaceAmbientOcclusion>();
            foreach (ScriptableRendererData data in asset.rendererDataList)
            {
                if (data != null) features.AddRange(data.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>());
            }
            return features;
        }
        #endregion
    }
}
