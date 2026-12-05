using System;
using System.Linq;

/// <summary>
/// Testing mode without Steam: uses KCP on localhost to open several windows on one PC.
/// In the editor it is enabled from Tools/Multiplayer/Local Mode; in a build, with the -local argument.
/// </summary>
public static class LocalMode
{
    public static bool Enabled
    {
        get
        {
#if UNITY_EDITOR
            if (EnabledInEditor) return true;
#endif
            return FromCommandLine;
        }
    }

    private static readonly bool FromCommandLine = Environment.GetCommandLineArgs().Contains("-local");

#if UNITY_EDITOR
    private const string Key = "Multiplayer.LocalMode";

    public static bool EnabledInEditor
    {
        get => UnityEditor.EditorUserSettings.GetConfigValue(Key) == "1";
        set => UnityEditor.EditorUserSettings.SetConfigValue(Key, value ? "1" : "0");
    }
#endif
}
