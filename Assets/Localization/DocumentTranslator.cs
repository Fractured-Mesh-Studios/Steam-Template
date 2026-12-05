using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace UI
{
    /// <summary>Translates a window whose UXML or code belongs to a package and cannot have its own bindings.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class DocumentTranslator : MonoBehaviour
    {
        [Tooltip("String table with the texts of this window.")]
        [SerializeField] private string table;

        private readonly Dictionary<TextElement, string> originals = new Dictionary<TextElement, string>();
        private VisualElement root;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.RegisterCallback<ChangeEvent<string>>(OnTextChanged);
            root.Query<TextElement>().ForEach(Translate);
            LocalizationSettings.SelectedLocaleChanged += OnLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationSettings.SelectedLocaleChanged -= OnLanguageChanged;
            root.UnregisterCallback<ChangeEvent<string>>(OnTextChanged);
            originals.Clear();
        }

        private void OnTextChanged(ChangeEvent<string> change)
        {
            if (change.target is TextElement element) Translate(element);
        }

        private void OnLanguageChanged(Locale language)
        {
            foreach (var pair in new Dictionary<TextElement, string>(originals)) SetText(pair.Key, L10n.Get(table, pair.Value));
        }

        private void Translate(TextElement element)
        {
            string translated = L10n.Get(table, element.text);
            if (translated == element.text) return;
            originals[element] = element.text;
            SetText(element, translated);
        }

        private static void SetText(TextElement element, string text) => ((INotifyValueChanged<string>)element).SetValueWithoutNotify(text);
    }
}
