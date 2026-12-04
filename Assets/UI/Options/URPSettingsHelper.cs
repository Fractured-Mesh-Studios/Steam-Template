using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Helper class para configuraciones avanzadas de URP
/// </summary>
public static class URPSettingsHelper
{
    private const string PREFS_POST_PROCESSING = "Options.PostProcessing";
    private const string PREFS_HDR = "Options.HDR";
    private const string PREFS_RENDER_SCALE = "Options.RenderScale";

    /// <summary>
    /// Aplica la escala de renderizado (útil para performance)
    /// </summary>
    public static void SetRenderScale(float scale)
    {
        PlayerPrefs.SetFloat(PREFS_RENDER_SCALE, Mathf.Clamp(scale, 0.1f, 2f));
    }

    /// <summary>
    /// Obtiene la escala de renderizado actual
    /// </summary>
    public static float GetRenderScale()
    {
        return PlayerPrefs.GetFloat(PREFS_RENDER_SCALE, 1f);
    }

    /// <summary>
    /// Habilita o deshabilita HDR
    /// </summary>
    public static void SetHDR(bool enabled)
    {
        PlayerPrefs.SetInt(PREFS_HDR, enabled ? 1 : 0);
    }

    /// <summary>
    /// Obtiene el estado de HDR
    /// </summary>
    public static bool GetHDR()
    {
        return PlayerPrefs.GetInt(PREFS_HDR, 1) == 1;
    }

    /// <summary>
    /// Configura la distancia de sombras
    /// </summary>
    public static void SetShadowDistance(float distance)
    {
        QualitySettings.shadowDistance = distance;
    }

    /// <summary>
    /// Obtiene la distancia de sombras
    /// </summary>
    public static float GetShadowDistance()
    {
        return QualitySettings.shadowDistance;
    }

    /// <summary>
    /// Configura la cantidad de cascadas de sombras
    /// </summary>
    public static void SetShadowCascades(int cascades)
    {
        QualitySettings.shadowCascades = cascades;
    }

    /// <summary>
    /// Obtiene la cantidad de cascadas de sombras
    /// </summary>
    public static int GetShadowCascades()
    {
        return QualitySettings.shadowCascades;
    }

    /// <summary>
    /// Resetea todas las opciones gráficas a los valores por defecto
    /// </summary>
    public static void ResetToDefaults()
    {
        QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1);
        Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, true);
        QualitySettings.vSyncCount = 1;
        
        PlayerPrefs.DeleteKey("Options.Quality");
        PlayerPrefs.DeleteKey("Options.Resolution");
        PlayerPrefs.DeleteKey("Options.Fullscreen");
        PlayerPrefs.DeleteKey("Options.VSync");
        PlayerPrefs.DeleteKey("Options.AntiAliasing");
        PlayerPrefs.DeleteKey("Options.Shadows");
        PlayerPrefs.DeleteKey(PREFS_POST_PROCESSING);
        PlayerPrefs.DeleteKey(PREFS_HDR);
        PlayerPrefs.DeleteKey(PREFS_RENDER_SCALE);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Detecta el nivel de calidad recomendado basado en el hardware
    /// </summary>
    public static int DetectRecommendedQuality()
    {
        int vram = SystemInfo.graphicsMemorySize;
        int processorCount = SystemInfo.processorCount;

        if (vram >= 6000 && processorCount >= 8)
        {
            return QualitySettings.names.Length - 1; // Ultra/Very High
        }
        else if (vram >= 4000 && processorCount >= 6)
        {
            return Mathf.Max(0, QualitySettings.names.Length - 2); // High
        }
        else if (vram >= 2000 && processorCount >= 4)
        {
            return Mathf.Max(0, QualitySettings.names.Length - 3); // Medium
        }
        else
        {
            return 0; // Low
        }
    }

    /// <summary>
    /// Obtiene información del sistema para debug
    /// </summary>
    public static string GetSystemInfo()
    {
        return $"GPU: {SystemInfo.graphicsDeviceName}\n" +
               $"VRAM: {SystemInfo.graphicsMemorySize} MB\n" +
               $"CPU: {SystemInfo.processorType}\n" +
               $"Cores: {SystemInfo.processorCount}\n" +
               $"RAM: {SystemInfo.systemMemorySize} MB\n" +
               $"OS: {SystemInfo.operatingSystem}";
    }
}
