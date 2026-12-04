using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public class AudioCategoryEditorWindow : EditorWindow
{
    // Default paths (can be changed in the window)
    private string GeneratedPath = "Assets/Shared/Code/Runtime/Generated/AudioCategory.Generated.cs";
    private string targetNamespace = string.Empty;
    private string lastPreview = string.Empty;
    private const string PrefKey = "AudioCategoryEditor_List_v1";
    private const string PrefGeneratedPathKey = "AudioCategoryEditor_GeneratedPath_v1";
    private const string PrefNamespaceKey = "AudioCategoryEditor_Namespace_v1";

    [Serializable]
    private class CategoryList { public List<string> items = new List<string>(); }

    private CategoryList list = new CategoryList();
    private Vector2 scroll;
    private ReorderableList reorderableList;

    [MenuItem("Window/Audio Category Editor")]
    public static void ShowWindow()
    {
        GetWindow<AudioCategoryEditorWindow>("Audio Category Editor");
    }

    private void OnEnable()
    {
        LoadFromPrefsOrDetect();
        EnsureReorderableList();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Dynamic AudioCategory Editor", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Detect from generated file"))
        {
            DetectFromGenerated();
        }
        if (GUILayout.Button("Detect from AudioManager.cs"))
        {
            LoadFromPrefsOrDetect();
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("Paths & Options", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PrefixLabel(new GUIContent("Generated file", "The .cs file where the enum will be generated."));
        GeneratedPath = EditorGUILayout.TextField(GeneratedPath);
        if (GUILayout.Button("Browse...", GUILayout.Width(100)))
        {
            var picked = EditorUtility.SaveFilePanelInProject("Select generated .cs", Path.GetFileName(GeneratedPath), "cs", "Select where to save the generated .cs", Path.GetDirectoryName(GeneratedPath));
            if (!string.IsNullOrEmpty(picked)) GeneratedPath = picked.Replace("\\", "/");
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PrefixLabel(new GUIContent("Namespace (optional)", "If set the enum will be wrapped inside this namespace."));
        targetNamespace = EditorGUILayout.TextField(targetNamespace);
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Save Settings"))
        {
            SaveToPrefs();
            EditorUtility.DisplayDialog("Audio Category", "Settings saved to EditorPrefs.", "OK");
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space();
        EnsureReorderableList();
        reorderableList.DoLayoutList();

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Generate enum and refresh"))
        {
            if (!ValidateAll(out string error))
            {
                EditorUtility.DisplayDialog("Error", error, "OK");
            }
            else
            {
                GenerateEnumFile();
                // settings persisted inside GenerateEnumFile
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Audio Category", "Enum generated and project refreshed.", "OK");
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Generated code preview", EditorStyles.boldLabel);
        if (GUILayout.Button("Refresh Preview"))
        {
            lastPreview = BuildGeneratedCodePreview();
        }
        if (!string.IsNullOrEmpty(lastPreview))
        {
            EditorGUILayout.TextArea(lastPreview, GUILayout.Height(200));
        }

        EditorGUILayout.HelpBox("After generating the enum remove the original `AudioCategory` declaration in `AudioManager.cs` to avoid duplicates.", MessageType.Info);
    }

    // old Swap removed; reordering handled by ReorderableList

    private void EnsureReorderableList()
    {
        // Only create once (or when set to null) so dragging/interaction works across frames
        if (reorderableList != null) return;
        reorderableList = new ReorderableList(list.items, typeof(string), true, true, true, true);
        reorderableList.drawHeaderCallback = (Rect rect) =>
        {
            EditorGUI.LabelField(rect, "Categories");
        };
        reorderableList.drawElementCallback = (Rect rect, int index, bool isActive, bool isFocused) =>
        {
            if (index < 0 || index >= list.items.Count) return;
            rect.y += 2;
            var fieldRect = new Rect(rect.x, rect.y, rect.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.BeginChangeCheck();
            var newVal = EditorGUI.TextField(fieldRect, list.items[index]);
            if (EditorGUI.EndChangeCheck())
            {
                newVal = newVal.Trim();
                // ensure valid and unique
                if (!IsValidIdentifier(newVal)) newVal = list.items[index];
                if (list.items.Where((s, i) => i != index).Contains(newVal)) newVal = list.items[index];
                list.items[index] = newVal;
                SaveToPrefs();
            }
        };
        reorderableList.onAddCallback = (ReorderableList rl) =>
        {
            // create a unique valid name
            string baseName = "NewCategory";
            string candidate = baseName;
            int suffix = 1;
            while (list.items.Contains(candidate))
            {
                candidate = baseName + suffix;
                suffix++;
            }
            list.items.Add(candidate);
            SaveToPrefs();
        };
        reorderableList.onRemoveCallback = (ReorderableList rl) =>
        {
            if (rl.index >= 0 && rl.index < list.items.Count)
            {
                list.items.RemoveAt(rl.index);
                SaveToPrefs();
            }
        };
        reorderableList.onChangedCallback = (ReorderableList rl) =>
        {
            SaveToPrefs();
        };
        reorderableList.elementHeight = EditorGUIUtility.singleLineHeight + 6;
    }

    // Adding items handled via ReorderableList add callback; validate in callback

    private bool IsValidIdentifier(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        // Simple C# identifier: letter or underscore, followed by letters/digits/underscore
        return Regex.IsMatch(s, @"^[_\p{L}][_\p{L}\p{N}]*$");
    }

    private bool ValidateAll(out string error)
    {
        if (list.items.Count == 0)
        {
            error = "The list is empty.";
            return false;
        }
        var duplicates = list.items.GroupBy(x => x).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
        {
            error = $"There are duplicate values: {string.Join(", ", duplicates)}";
            return false;
        }
        foreach (var item in list.items)
        {
            if (!IsValidIdentifier(item))
            {
                error = $"Invalid identifier: {item}";
                return false;
            }
        }
        error = null;
        return true;
    }

    private void GenerateEnumFile()
    {
        var dir = Path.GetDirectoryName(GeneratedPath);
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var code = BuildGeneratedCodePreview();
        File.WriteAllText(GeneratedPath, code);
        // persist settings
        SaveToPrefs();
    }

    private string BuildGeneratedCodePreview()
    {
        var nl = Environment.NewLine;
        var lines = new List<string>();
        lines.Add("// Auto-generated by AudioCategoryEditorWindow. Do not edit manually.");
        lines.Add("using System;");
        lines.Add(string.Empty);
        if (!string.IsNullOrEmpty(targetNamespace))
        {
            lines.Add($"namespace {targetNamespace}");
            lines.Add("{");
        }
        lines.Add("public enum AudioCategory");
        lines.Add("{");
        for (int i = 0; i < list.items.Count; i++)
        {
            string comma = i < list.items.Count - 1 ? "," : string.Empty;
            lines.Add($"    {list.items[i]}{comma}");
        }
        lines.Add("}");
        if (!string.IsNullOrEmpty(targetNamespace))
        {
            lines.Add("}");
        }
        return string.Join(nl, lines);
    }

    private void Save()
    {
        // no-op: JSON removed. Use EditorPrefs instead.
    }

    private void Load()
    {
        // Deprecated: JSON based load removed. Use LoadFromPrefsOrDetect instead.
    }

    private void SaveToPrefs()
    {
        // store list as a single string joined by '|', escape existing '|' characters
        var safe = list.items.Select(s => s.Replace("|", "||"));
        var joined = string.Join("|", safe);
        EditorPrefs.SetString(PrefKey, joined);
        EditorPrefs.SetString(PrefGeneratedPathKey, GeneratedPath ?? string.Empty);
        EditorPrefs.SetString(PrefNamespaceKey, targetNamespace ?? string.Empty);
    }

    private void LoadFromPrefsOrDetect()
    {
        if (EditorPrefs.HasKey(PrefKey))
        {
            var joined = EditorPrefs.GetString(PrefKey, "");
            var parts = new List<string>();
            // simple unescape
            for (int i = 0; i < joined.Length;)
            {
                int next = joined.IndexOf('|', i);
                if (next == -1)
                {
                    parts.Add(joined.Substring(i).Replace("||", "|"));
                    break;
                }
                parts.Add(joined.Substring(i, next - i).Replace("||", "|"));
                i = next + 1;
            }
            if (parts.Count == 0 && !string.IsNullOrEmpty(joined)) parts.Add(joined.Replace("||", "|"));
            list.items = parts.Count > 0 ? parts : new List<string> { "Master", "Effect", "Music", "Voice", "Interface" };
            GeneratedPath = EditorPrefs.GetString(PrefGeneratedPathKey, GeneratedPath);
            targetNamespace = EditorPrefs.GetString(PrefNamespaceKey, targetNamespace);
            reorderableList = null;
            return;
        }

        // fallback detect from generated file or AudioManager.cs
        if (File.Exists(GeneratedPath))
        {
            DetectFromGenerated();
            reorderableList = null;
            return;
        }

        string amPath = "Assets/Shared/Code/Runtime/AudioManager.cs";
        if (File.Exists(amPath))
        {
            try
            {
                var text = File.ReadAllText(amPath);
                var match = Regex.Match(text, @"public\s+enum\s+AudioCategory\s*\{([^}]*)\}", RegexOptions.Singleline);
                if (match.Success)
                {
                    var body = match.Groups[1].Value;
                    var entries = Regex.Split(body, @"[, \r\n]+").Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
                    if (entries.Count > 0)
                    {
                        list.items = entries;
                        reorderableList = null;
                        return;
                    }
                }
            }
            catch { }
        }

        list.items = new List<string> { "Master", "Effect", "Music", "Voice", "Interface" };
        reorderableList = null;
    }

    private void DetectFromGenerated()
    {
        if (!File.Exists(GeneratedPath))
        {
            EditorUtility.DisplayDialog("Detectar", $"No existe {GeneratedPath}", "OK");
            return;
        }
        var text = File.ReadAllText(GeneratedPath);
        var match = Regex.Match(text, @"public\s+enum\s+AudioCategory\s*\{([^}]*)\}", RegexOptions.Singleline);
        if (!match.Success)
        {
            EditorUtility.DisplayDialog("Detectar", "No se encontró la definición del enum en el archivo generado.", "OK");
            return;
        }
        var body = match.Groups[1].Value;
        var entries = Regex.Split(body, @"[, \r\n]+").Select(s => s.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
        list.items = entries;
    }
}