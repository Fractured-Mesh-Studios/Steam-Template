using System;
using Mirror;
using Steamworks;
using UI;

/// <summary>Player in the waiting room. It stays alive during the match with its team and SteamID.</summary>
public class RoomPlayer : NetworkRoomPlayer
{
    /// <summary>Raised when something in the room changes: players, ready state, team or map.</summary>
    public static event Action OnRoomChanged;

    [SyncVar(hook = nameof(OnSteamIdChanged))] public ulong steamId;
    [SyncVar(hook = nameof(OnHostChanged))] public bool isHost;
    [SyncVar(hook = nameof(OnTeamChanged))] public int team;

    public string DisplayName => steamId == 0 ? L10n.Get("Room", "Player {0}", index + 1) : SteamFriends.GetFriendPersonaName(new CSteamID(steamId));

    public static void NotifyChange() => OnRoomChanged?.Invoke();

    [Command]
    public void CmdNextTeam()
    {
        if (GameNetworkManager.instance.InRoom) team = (team + 1) % GameNetworkManager.instance.teams;
    }

    public override void Start()
    {
        base.Start();
        NotifyChange();
    }

    public override void OnDisable()
    {
        base.OnDisable();
        NotifyChange();
    }

    public override void IndexChanged(int oldIndex, int newIndex) => NotifyChange();
    public override void ReadyStateChanged(bool oldState, bool newState) => NotifyChange();
    private void OnSteamIdChanged(ulong oldId, ulong newId) => NotifyChange();
    private void OnHostChanged(bool oldValue, bool newValue) => NotifyChange();
    private void OnTeamChanged(int oldTeam, int newTeam) => NotifyChange();
}
