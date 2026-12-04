using Steamworks;
using UnityEngine;

namespace UI
{
    [System.Serializable]
    public class Lobby
    {
        public readonly CSteamID id;
        public readonly string name;
        public string map;

        public string address;
        public string owner;
        public string mode;
        public string version;
        public string password;


        public ushort players;
        public ushort maxPlayers;

        public int ping;

        public Lobby(CSteamID lobbyID, string name)
        {
            this.id = lobbyID;
            this.name = name;
        }
    }
}