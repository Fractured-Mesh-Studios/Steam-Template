using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    /// <summary>Row of the room list.</summary>
    public static class SteamLobbyItem
    {
        public static void Bind(VisualElement root, Lobby lobby, Action onJoin)
        {
            root.Q<Label>("Name").text = lobby.locked ? L10n.Get("Lobby", "{0} [LOCKED]", lobby.name) : lobby.name;
            root.Q<Label>("GameMode").text = L10n.Get("Lobby", lobby.mode);
            root.Q<Label>("MapName").text = lobby.map;
            root.Q<Label>("Players").text = lobby.maxPlayers > 0 ? $"{lobby.players}/{lobby.maxPlayers}" : "-";

            var ping = root.Q<Label>("Ping");
            ping.text = lobby.ping < 0 ? "-" : $"{lobby.ping}ms";
            ping.style.color = GetPingColor(lobby.ping);

            root.Q<Button>("Join").clicked += onJoin;
        }

        private static Color GetPingColor(int ping)
        {
            if (ping < 80) return Color.green;
            if (ping < 150) return Color.yellow;
            return new Color(1f, 0.3f, 0.3f);
        }
    }
}
