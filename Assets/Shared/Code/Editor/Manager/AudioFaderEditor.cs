using UnityEditor;
using UnityEngine;
using CoreEngine;


namespace CoreEditor
{
    [CustomEditor(typeof(AudioFader))]
    public class AudioFaderEditor : Editor
    {
        private AudioFader m_target;
        private Color oldColor;

        private void OnEnable()
        {
            m_target = target as AudioFader;

            oldColor = GUI.color;
        }

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();


            GUILayout.Space(10);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Prev", GUILayout.MinHeight(25)))
                m_target.Prev(m_target.startTime);
            var snap = m_target.current;
            if (snap != null)
            {
                GUIStyle style = new GUIStyle(GUI.skin.label);
                style.alignment = TextAnchor.MiddleCenter;

                GUI.color = Color.green;
                GUILayout.Label($"[{snap.name}]", style);
                GUI.color = oldColor;
            }
            if (GUILayout.Button("Next", GUILayout.MinHeight(25)))
                m_target.Next(m_target.startTime);
            EditorGUILayout.EndHorizontal();
        }
    }
}