using System.Collections;
using System.Collections.Generic;
using System.Linq;
using kcp2k;
using Mirror;
using Mirror.FizzySteam;
using Steamworks;
using UI;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Match flow: Menu -> Room -> map -> Room or Menu.
/// It creates itself from Resources/NetworkManager, so no scene needs to contain it.
/// </summary>
public class GameNetworkManager : NetworkRoomManager
{
    [Header("Game")]
    [Scene] public string[] maps;
    public string[] gameModes = { "Normal Match" };
    public int teams = 2;

    public static GameNetworkManager instance => singleton as GameNetworkManager;

    /// <summary>Reason sent by the host before closing the connection.</summary>
    public string DisconnectReason { private get; set; }

    private readonly HashSet<ulong> kicked = new HashSet<ulong>();
    private bool connected;
    private bool leaving;

    #region Startup
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // Mirror destroys the manager when returning to the menu: a new one is created in every scene without one.
        SceneManager.sceneLoaded -= CreateIfMissing;
        SceneManager.sceneLoaded += CreateIfMissing;
    }

    private static void CreateIfMissing(Scene scene, LoadSceneMode mode)
    {
        if (singleton == null) Instantiate(Resources.Load<GameObject>("NetworkManager")).name = "NetworkManager";
    }

    public override void Awake()
    {
        var steam = GetComponent<FizzySteamworks>();
        steam.enabled = !LocalMode.Enabled;
        transport = LocalMode.Enabled ? GetComponent<KcpTransport>() : steam;
        base.Awake();
    }
    #endregion

    #region Session
    public bool InRoom => networkSceneName == RoomScene;

    /// <summary>Leaves the room or match and returns to the menu. If the host leaves, the room closes for everyone.</summary>
    public void Leave()
    {
        leaving = true;
        if (NetworkServer.active) StopHost();
        else StopClient();
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        connected = leaving = false;
        DisconnectReason = null;
    }

    public override void OnClientConnect()
    {
        base.OnClientConnect();
        connected = true;
    }

    public override void OnClientDisconnect()
    {
        base.OnClientDisconnect();
        if (leaving || NetworkServer.active) return;

        SteamLobby.Notify("Disconnected", DisconnectReason ??
            (connected ? "The host closed the room or the connection was lost" : "Could not connect to the host"));
    }

    public override void OnStopClient()
    {
        base.OnStopClient();
        if (SteamLobby.instance) SteamLobby.instance.LeaveLobby();
    }

    public override void OnRoomClientSceneChanged()
    {
        if (!LocalMode.Enabled) SteamFriends.SetRichPresence("status", InRoom ? "In a room" : "In a match");
    }

    public override void OnApplicationQuit()
    {
        leaving = true;
        base.OnApplicationQuit();
    }
    #endregion

    #region Server
    public override void OnRoomStartServer()
    {
        // Extra slots so that a player over the limit gets "The room is full" instead of an unexplained disconnection.
        NetworkServer.maxConnections = maxConnections + 4;
        GameplayScene = maps[0];
        kicked.Clear();
    }

    public override void OnRoomServerSceneChanged(string sceneName)
    {
        if (SteamLobby.instance) SteamLobby.instance.UpdateLobbyData();
    }

    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        // A rejected player never joined the room, so the others must keep their ready state.
        if (conn.isAuthenticated) base.OnServerDisconnect(conn);
        else NetworkServer.DestroyPlayerForConnection(conn);
    }

    // The host starts the match with StartMatch, not as soon as everyone is ready.
    public override void OnRoomServerPlayersReady() { }

    public bool CanStartMatch => NetworkServer.active && InRoom && roomSlots.Count >= minPlayers &&
        roomSlots.All(p => p.isLocalPlayer || p.readyToBegin);

    public void StartMatch()
    {
        if (!CanStartMatch) return;
        pendingPlayers.Clear();
        ServerChangeScene(GameplayScene);
    }

    public void ReturnToRoom()
    {
        if (NetworkServer.active && !InRoom) ServerChangeScene(RoomScene);
    }

    public override GameObject OnRoomServerCreateRoomPlayer(NetworkConnectionToClient conn)
    {
        var player = (RoomPlayer)Instantiate(roomPlayerPrefab);
        player.steamId = GetSteamId(conn);
        player.isHost = conn is LocalConnectionToClient;
        player.team = Enumerable.Range(0, teams).OrderBy(t => roomSlots.Count(p => ((RoomPlayer)p).team == t)).First();
        return player.gameObject;
    }

    /// <summary>The SteamID comes from the Steam transport, not from the client, so it cannot be faked.</summary>
    public static ulong GetSteamId(NetworkConnectionToClient conn)
    {
        if (LocalMode.Enabled) return 0;
        return conn is LocalConnectionToClient ? SteamUser.GetSteamID().m_SteamID : ulong.Parse(conn.address);
    }

    public bool IsKicked(ulong steamId) => kicked.Contains(steamId);

    public void Kick(RoomPlayer player)
    {
        if (!NetworkServer.active || player.isHost) return;
        if (player.steamId != 0) kicked.Add(player.steamId);
        Disconnect(player.connectionToClient, "You were kicked from this room");
    }

    public void Disconnect(NetworkConnectionToClient conn, string reason)
    {
        conn.Send(new DisconnectReasonMessage { text = reason, hostVersion = Application.version });
        StartCoroutine(DisconnectLater(conn));
    }

    private static IEnumerator DisconnectLater(NetworkConnectionToClient conn)
    {
        // Gives the reason time to arrive; the client normally disconnects by itself when it receives it.
        yield return new WaitForSecondsRealtime(1f);
        if (NetworkServer.connections.TryGetValue(conn.connectionId, out var current) && current == conn) conn.Disconnect();
    }
    #endregion
}
