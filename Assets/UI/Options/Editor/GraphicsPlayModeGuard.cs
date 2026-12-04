using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

/// <summary>
/// Las opciones gráficas modifican los assets de URP y QualitySettings. En un build no importa, pero en
/// el editor esos cambios quedarían guardados: acá se restauran al salir de Play Mode.
/// </summary>
[InitializeOnLoad]
public static class GraphicsPlayModeGuard
{
    private const string KEY = "GraphicsPlayModeGuard";

    [Serializable]
    private class Snapshot
    {
        public List<string> json = new List<string>();
    }

    static GraphicsPlayModeGuard()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            var snapshot = new Snapshot { json = GetTargets().Select(o => EditorJsonUtility.ToJson(o)).ToList() };
            SessionState.SetString(KEY, JsonUtility.ToJson(snapshot));
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            string saved = SessionState.GetString(KEY, string.Empty);
            if (string.IsNullOrEmpty(saved)) return;
            SessionState.EraseString(KEY);

            List<string> json = JsonUtility.FromJson<Snapshot>(saved).json;
            List<Object> targets = GetTargets();
            if (json.Count != targets.Count) return;

            for (int i = 0; i < targets.Count; i++)
            {
                if (EditorJsonUtility.ToJson(targets[i]) == json[i]) continue;
                EditorJsonUtility.FromJsonOverwrite(json[i], targets[i]);
                EditorUtility.SetDirty(targets[i]);
            }
        }
    }

    private static List<Object> GetTargets()
    {
        var targets = new List<Object> { AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0] };
        for (int i = 0; i < QualitySettings.count; i++)
        {
            if (!(QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset asset) || targets.Contains(asset)) continue;
            targets.Add(asset);
            foreach (ScriptableRendererData data in asset.rendererDataList)
            {
                if (data != null) targets.AddRange(data.rendererFeatures.Where(f => f != null && !targets.Contains(f)));
            }
        }
        return targets;
    }
}
