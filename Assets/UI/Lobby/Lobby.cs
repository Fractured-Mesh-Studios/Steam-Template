using Steamworks;

namespace UI
{
    public class Lobby
    {
        public readonly CSteamID id;
        public readonly string name;

        public string owner;
        public string mode;
        public string map;
        public bool locked;

        public int players;
        public int maxPlayers;

        /// <summary>Estimated milliseconds; -1 if not known yet.</summary>
        public int ping;

        public Lobby(CSteamID id, string name)
        {
            this.id = id;
            this.name = name;
        }
    }
}
