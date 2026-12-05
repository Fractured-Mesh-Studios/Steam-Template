using UnityEngine;

namespace UI
{
    /// <summary>Network preferences. Saved in PlayerPrefs.</summary>
    public static class NetworkOptions
    {
        /// <summary>Maximum ping of the rooms shown; 0 means no limit.</summary>
        public static int MaxPing
        {
            get => PlayerPrefs.GetInt("Network.MaxPing", 0);
            set => PlayerPrefs.SetInt("Network.MaxPing", value);
        }

        /// <summary>Shows ping and packet loss in the room and in the match.</summary>
        public static bool ShowStats
        {
            get => PlayerPrefs.GetInt("Network.ShowStats", 1) == 1;
            set => PlayerPrefs.SetInt("Network.ShowStats", value ? 1 : 0);
        }

        public static void ResetToDefaults()
        {
            PlayerPrefs.DeleteKey("Network.MaxPing");
            PlayerPrefs.DeleteKey("Network.ShowStats");
        }
    }
}
