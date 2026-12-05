using System;
using System.Collections.Generic;
using System.Globalization;
using Mirror;
using Steamworks;
using UI;
using UnityEngine;

/// <summary>State of the current connection: ping, packet loss and Steam region.</summary>
public static class NetworkStats
{
    private static HSteamNetConnection connection;

    public static void Initialize(List<IDisposable> callbacks)
    {
        callbacks.Add(Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnStatusChanged));
    }

    public static int Ping => NetworkServer.active ? 0 : Mathf.RoundToInt((float)NetworkTime.rtt * 1000f);

    /// <summary>Percentage of lost packets, or -1 if unknown (host, local mode or no data yet).</summary>
    public static int PacketLoss
    {
        get
        {
            if (connection == HSteamNetConnection.Invalid || !NetworkClient.isConnected || NetworkServer.active) return -1;

            var status = new SteamNetConnectionRealTimeStatus_t();
            var lanes = new SteamNetConnectionRealTimeLaneStatus_t();
            EResult result = SteamNetworkingSockets.GetConnectionRealTimeStatus(connection, ref status, 0, ref lanes);
            if (result != EResult.k_EResultOK || status.m_flConnectionQualityLocal < 0f) return -1;
            return Mathf.RoundToInt((1f - status.m_flConnectionQualityLocal) * 100f);
        }
    }

    /// <summary>Nearest Steam data center, for example "GRU (35 ms)".</summary>
    public static string Region
    {
        get
        {
            if (LocalMode.Enabled) return L10n.Get("Options", "Local");
            if (!SteamManager.initialized) return L10n.Get("Options", "Steam is not running");
            if (SteamNetworkingUtils.GetLocalPingLocation(out SteamNetworkPingLocation_t location) < 0f) return L10n.Get("Options", "Measuring...");

            SteamNetworkingUtils.ConvertPingLocationToString(ref location, out string text, 1024);
            return GetNearest(text) ?? L10n.Get("Options", "Unknown");
        }
    }

    public static string Summary
    {
        get
        {
            if (NetworkServer.active) return L10n.Get("Room", "HOST");
            int loss = PacketLoss;
            return L10n.Get("Room", "PING {0} ms", Ping) + (loss < 0 ? "" : "   " + L10n.Get("Room", "LOSS {0}%", loss));
        }
    }

    // Steam returns something like "gru=35+3,eze=12+1/13+1": code, direct ping and, after the slash, ping through a relay.
    public static string GetNearest(string location)
    {
        string region = null;
        int best = int.MaxValue;
        foreach (string entry in location.Split(','))
        {
            string[] parts = entry.Split('=');
            if (parts.Length != 2) continue;
            string ping = parts[1].Split('+', '/')[0];
            if (!int.TryParse(ping, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) || value >= best) continue;
            best = value;
            region = parts[0];
        }
        return region == null ? null : $"{region.ToUpperInvariant()} ({best} ms)";
    }

    private static void OnStatusChanged(SteamNetConnectionStatusChangedCallback_t callback)
    {
        if (callback.m_info.m_eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected)
            connection = callback.m_hConn;
        else if (callback.m_hConn == connection)
            connection = HSteamNetConnection.Invalid;
    }
}
