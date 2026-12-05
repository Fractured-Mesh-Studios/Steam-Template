using System;
using System.IO;
using Mirror;
using UI;

/// <summary>Room settings chosen by the host. It is an object in the Room scene.</summary>
public class RoomSettings : NetworkBehaviour
{
    [SyncVar(hook = nameof(OnMapChanged))] private int map;

    public int Map => map;

    public static string GetMapName(string scenePath) => Path.GetFileNameWithoutExtension(scenePath);

    public override void OnStartServer()
    {
        map = Math.Max(0, Array.IndexOf(GameNetworkManager.instance.maps, GameNetworkManager.instance.GameplayScene));
    }

    [Server]
    public void SetMap(int index)
    {
        map = index;
        GameNetworkManager.instance.GameplayScene = GameNetworkManager.instance.maps[index];
        SteamLobby.instance.UpdateLobbyData();
    }

    private void OnMapChanged(int oldMap, int newMap) => RoomPlayer.NotifyChange();
}
