using System;
using System.Collections.Generic;
using System.Text;
using Steamworks;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Achievements, stats, leaderboards and cloud saves.
    /// The names must exist in the Steamworks page of the game. Without Steam it does nothing.
    /// </summary>
    public static class SteamProgress
    {
        // Steam does not keep these objects alive: if the GC frees them, the response never arrives.
        private static readonly HashSet<object> pending = new HashSet<object>();

        private static bool Available => !LocalMode.Enabled && SteamManager.initialized;

        #region Achievements & Stats
        public static void Unlock(string achievement)
        {
            if (!Available) return;
            if (SteamUserStats.SetAchievement(achievement)) SteamUserStats.StoreStats();
            else Debug.LogWarning($"Steam achievement '{achievement}' does not exist");
        }

        public static int GetStat(string stat) => Available && SteamUserStats.GetStat(stat, out int value) ? value : 0;

        public static void AddStat(string stat, int amount = 1)
        {
            if (!Available) return;
            if (SteamUserStats.SetStat(stat, GetStat(stat) + amount)) SteamUserStats.StoreStats();
            else Debug.LogWarning($"Steam stat '{stat}' does not exist");
        }
        #endregion

        #region Leaderboards
        /// <summary>Saves the score if it beats the player's record.</summary>
        public static void SubmitScore(string leaderboard, int score)
        {
            FindLeaderboard(leaderboard, board => SteamUserStats.UploadLeaderboardScore(
                board, ELeaderboardUploadScoreMethod.k_ELeaderboardUploadScoreMethodKeepBest, score, null, 0));
        }

        public static void GetTopScores(string leaderboard, int count, Action<List<(int rank, string name, int score)>> onResult)
        {
            FindLeaderboard(leaderboard, board => Call<LeaderboardScoresDownloaded_t>(
                SteamUserStats.DownloadLeaderboardEntries(board, ELeaderboardDataRequest.k_ELeaderboardDataRequestGlobal, 1, count),
                result =>
                {
                    var scores = new List<(int, string, int)>();
                    for (int i = 0; i < result.m_cEntryCount; i++)
                    {
                        SteamUserStats.GetDownloadedLeaderboardEntry(result.m_hSteamLeaderboardEntries, i, out LeaderboardEntry_t entry, null, 0);
                        scores.Add((entry.m_nGlobalRank, SteamFriends.GetFriendPersonaName(entry.m_steamIDUser), entry.m_nScore));
                    }
                    onResult(scores);
                }));
        }

        private static void FindLeaderboard(string name, Action<SteamLeaderboard_t> onFound)
        {
            if (!Available) return;
            Call<LeaderboardFindResult_t>(SteamUserStats.FindLeaderboard(name), result =>
            {
                if (result.m_bLeaderboardFound != 0) onFound(result.m_hSteamLeaderboard);
                else Debug.LogWarning($"Steam leaderboard '{name}' does not exist");
            });
        }

        private static void Call<T>(SteamAPICall_t call, Action<T> onResult)
        {
            CallResult<T> callResult = null;
            callResult = CallResult<T>.Create((result, failed) =>
            {
                pending.Remove(callResult);
                if (failed) Debug.LogWarning($"Steam request failed: {typeof(T).Name}");
                else onResult(result);
            });
            pending.Add(callResult);
            callResult.Set(call);
        }
        #endregion

        #region Cloud
        /// <summary>Saves any serializable class to Steam Cloud.</summary>
        public static bool SaveToCloud<T>(string file, T data)
        {
            if (!Available) return false;
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data));
            return SteamRemoteStorage.FileWrite(file, bytes, bytes.Length);
        }

        public static bool TryLoadFromCloud<T>(string file, out T data)
        {
            data = default;
            if (!Available || !SteamRemoteStorage.FileExists(file)) return false;
            var bytes = new byte[SteamRemoteStorage.GetFileSize(file)];
            int read = SteamRemoteStorage.FileRead(file, bytes, bytes.Length);
            data = JsonUtility.FromJson<T>(Encoding.UTF8.GetString(bytes, 0, read));
            return true;
        }
        #endregion
    }
}
