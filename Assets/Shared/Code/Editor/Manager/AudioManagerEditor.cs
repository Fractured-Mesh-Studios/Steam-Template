using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using System;
using System.Collections.Generic;
using System.Linq;
using CoreEngine;

namespace CoreEditor
{
    [CustomEditor(typeof(AudioManager))]
    public class AudioManagerEditor : Editor
    {
        AudioManager manager;

        private const float MIN_DB = -80f;
        private const float LOW_DB = -30f;

        //Variables
        private bool validated;
        private int validatedCount;
        private bool validationRan;

        //Collections
        private readonly Dictionary<AudioCategory, float> volumes = new Dictionary<AudioCategory, float>();
        private readonly Dictionary<AudioCategory, bool> validVolumes = new Dictionary<AudioCategory, bool>();
        private readonly Dictionary<AudioCategory, string> categoryParam = new Dictionary<AudioCategory, string>();

        private readonly List<AudioCategory> missingCategories = new List<AudioCategory>();
        private readonly List<string> extraGroups = new List<string>();

        private void OnEnable()
        {
            manager = (AudioManager)target;

            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
            {
                volumes[category] = manager.GetVolume(category);
            }
        }

        private void OnDestroy()
        {
            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
            {
                manager.SetVolume(category, volumes[category], true);
            }
        }

        //private void OnPlayModeStateChanged(PlayModeStateChange state)
        //{
        //    DebugClient.Log($"Play Mode Changed To: {state}");

        //    switch (state)
        //    {
        //        case PlayModeStateChange.EnteredEditMode:
        //            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
        //            {
        //                volumes[category] = manager.GetVolume(category);
        //                DebugClient.Log("Entered");
        //            }
        //            break;

        //        case PlayModeStateChange.ExitingEditMode:
        //            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
        //            {
        //                manager.SetVolume(category, volumes[category]);
        //                DebugClient.Log("Exitied");
        //            }
        //            break;

        //        default: break;
        //    }
        //}

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            DrawVolumeControls();

            GUILayout.Space(10);

            if (GUILayout.Button("Validate Audio Mixer"))
            {
                ValidateMixer();
                ValidateVolumes();
            }
            if (GUILayout.Button("Open Audio Category Window"))
            {
                AudioCategoryEditorWindow.ShowWindow();
            }

            DrawValidationResult();
            DrawVolumeBars();

            serializedObject.ApplyModifiedProperties();
        }

        private void ValidateMixer()
        {
            missingCategories.Clear();
            extraGroups.Clear();
            validationRan = true;

            AudioManager manager = (AudioManager)target;
            SerializedObject so = new SerializedObject(manager);
            SerializedProperty mixerProp = so.FindProperty("mixer");

            if (mixerProp.objectReferenceValue == null)
            {
                missingCategories.AddRange(
                    (AudioCategory[])Enum.GetValues(typeof(AudioCategory))
                );
                return;
            }

            AudioMixer mixer = (AudioMixer)mixerProp.objectReferenceValue;
            AudioMixerGroup[] groups = mixer.FindMatchingGroups("");

            // --- ENUM -> MIXER (faltantes)
            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
            {
                bool found = groups.Any(g =>
                    g.name.Equals(category.ToString(), StringComparison.OrdinalIgnoreCase));

                if (!found)
                    missingCategories.Add(category);
            }

            // --- MIXER -> ENUM (sobrantes)
            foreach (var group in groups)
            {
                bool existsInEnum = Enum.GetNames(typeof(AudioCategory))
                    .Any(e => e.Equals(group.name, StringComparison.OrdinalIgnoreCase));

                if (!existsInEnum)
                    extraGroups.Add(group.name);
            }
        }

        private void ValidateVolumes()
        {
            validated = true;
            volumes.Clear();

            AudioManager manager = (AudioManager)target;
            SerializedObject so = new SerializedObject(manager);
            SerializedProperty mixerProp = so.FindProperty("mixer");

            if (mixerProp.objectReferenceValue == null)
                return;

            AudioMixer mixer = (AudioMixer)mixerProp.objectReferenceValue;

            validatedCount = 0;

            categoryParam.Clear();

            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
            {
                string param = $"{category}_Vol";

                if (mixer.GetFloat(param, out float dB))
                {
                    volumes[category] = dB;
                    validatedCount++;

                    validVolumes[category] = true;
                }
                else
                {
                    validVolumes[category] = false;
                }

                categoryParam[category] = param;

            }
        }

        private void DrawValidationResult()
        {
            if (!validationRan)
                return;

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Category", EditorStyles.boldLabel);

            if (missingCategories.Count == 0 && extraGroups.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "AudioMixer and AudioCategory enum are perfectly synchronized.",
                    MessageType.Info
                );
                return;
            }

            string message = "AudioMixer validation issues detected:\n\n";

            if (missingCategories.Count > 0)
            {
                message += "Missing AudioMixerGroups (defined in enum but not in mixer):\n";
                foreach (var category in missingCategories)
                    message += $"   • {category}\n";

                message += "\n";
            }

            if (extraGroups.Count > 0)
            {
                message += "Extra AudioMixerGroups (exist in mixer but not in enum):\n";
                foreach (var group in extraGroups)
                    message += $"   • {group}\n";

                message += "\n";
            }

            message +=
                "Group names must match AudioCategory enum entries exactly.";

            EditorGUILayout.HelpBox(message, MessageType.Warning);
        }

        private void DrawVolumeBars()
        {
            if (!validationRan)
                return;

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Volume Levels", EditorStyles.boldLabel);

            foreach (var kvp in volumes)
            {
                AudioCategory category = kvp.Key;
                float dB = kvp.Value;

                float normalized = Mathf.InverseLerp(MIN_DB, 0f, dB);
                normalized = Mathf.Clamp01(normalized);

                string label = $"{category}  ({dB:0.0} dB)";

                Rect rect = GUILayoutUtility.GetRect(18, 18);
                EditorGUI.ProgressBar(rect, normalized, label);

                GUILayout.Space(4);
            }

            DrawWarnings();
        }

        private void DrawVolumeControls()
        {
            if (!Application.isPlaying) return;

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Volume Controls", EditorStyles.boldLabel);

            EditorGUILayout.BeginVertical();
            foreach (AudioCategory category in Enum.GetValues(typeof(AudioCategory)))
            {
                volumes[category] = EditorGUILayout.Slider(category.ToString(), volumes[category], 0f, 1f);

                manager.SetVolume(category, volumes[category]);
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawWarnings()
        {
            List<AudioCategory> muted = new List<AudioCategory>();
            List<AudioCategory> low = new List<AudioCategory>();

            //

            EditorGUILayout.BeginVertical("Box");
            EditorGUILayout.LabelField("Requiered Exposed Parameters: ");
            foreach (var param in categoryParam)
            {
                var key = param.Key;
                var value = param.Value;

                if (!validVolumes.ContainsKey(key) || !validVolumes[key])
                {
                    var c = EditorGUIUtility.IconContent("console.erroricon");
                    c.text = value;
                    c.tooltip = $"Exactly this name [{value}]";

                    EditorGUILayout.LabelField(c);
                }
            }
            EditorGUILayout.EndVertical();

            if (validatedCount <= 0)
            {
                EditorGUILayout.HelpBox(
                    "Not Detected Exposed Parameters",
                    MessageType.Error);
                return;
            }

            //Volume Warnings
            foreach (var kvp in volumes)
            {
                if (kvp.Value <= MIN_DB + 0.1f)
                    muted.Add(kvp.Key);
                else if (kvp.Value <= LOW_DB)
                    low.Add(kvp.Key);
            }

            if (muted.Count == 0 && low.Count == 0)
            {
                EditorGUILayout.HelpBox(
                    "All categories have healthy volume levels.",
                    MessageType.Info);
                return;
            }

            string msg = "";

            if (muted.Count > 0)
            {
                msg += "Muted:\n";
                foreach (var c in muted)
                    msg += $"   • {c}\n";
                msg += "\n";
            }

            if (low.Count > 0)
            {
                msg += "Low volume:\n";
                foreach (var c in low)
                    msg += $"   • {c}\n";
            }

            EditorGUILayout.HelpBox(msg, MessageType.Warning);
        }
    }

}

