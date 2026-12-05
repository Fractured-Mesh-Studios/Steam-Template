using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace UI
{
    /// <summary>
    /// Translates the texts created from code. Texts written in UXML use a LocalizedString binding instead.
    /// The key of each text is the English text itself, so a missing translation shows in English.
    /// </summary>
    public static class L10n
    {
        public static List<Locale> Languages => LocalizationSettings.AvailableLocales.Locales;

        /// <summary>Selected language. Unity Localization saves it and updates every bound text.</summary>
        public static Locale Language
        {
            get => LocalizationSettings.SelectedLocale;
            set => LocalizationSettings.SelectedLocale = value;
        }

        /// <param name="table">Table of the screen, for example "Options".</param>
        /// <param name="text">English text. It can contain {0}, {1}... for the arguments.</param>
        public static string Get(string table, string text, params object[] args)
        {
            StringTableEntry entry = string.IsNullOrEmpty(text) ? null : LocalizationSettings.StringDatabase.GetTable(table)?.GetEntry(text);
            string translated = string.IsNullOrEmpty(entry?.Value) ? text : entry.Value;
            return args.Length == 0 ? translated : string.Format(translated, args);
        }
    }
}
