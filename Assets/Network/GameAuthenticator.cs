using System.Collections;
using System.Linq;
using Mirror;
using Steamworks;
using UI;
using UnityEngine;

public struct JoinRequestMessage : NetworkMessage
{
    public string version;
    public string password;
}

public struct JoinAcceptedMessage : NetworkMessage { }

public struct DisconnectReasonMessage : NetworkMessage
{
    /// <summary>English text, so that each player reads it in their own language.</summary>
    public string text;
    public string hostVersion;
}

/// <summary>The host decides who can join: version, free slots, kicked players, Steam lobby and password.</summary>
public class GameAuthenticator : NetworkAuthenticator
{
    private static GameNetworkManager manager => GameNetworkManager.instance;

    public override void OnStartServer() => NetworkServer.RegisterHandler<JoinRequestMessage>(OnJoinRequest, false);
    public override void OnStopServer() => NetworkServer.UnregisterHandler<JoinRequestMessage>();

    public override void OnStartClient()
    {
        NetworkClient.RegisterHandler<JoinAcceptedMessage>(_ => ClientAccept(), false);
        NetworkClient.RegisterHandler<DisconnectReasonMessage>(OnDisconnectReason, false);
    }

    public override void OnStopClient()
    {
        NetworkClient.UnregisterHandler<JoinAcceptedMessage>();
        NetworkClient.UnregisterHandler<DisconnectReasonMessage>();
    }

    public override void OnClientAuthenticate()
    {
        NetworkClient.Send(new JoinRequestMessage { version = Application.version, password = SteamLobby.Password });
    }

    private void OnDisconnectReason(DisconnectReasonMessage message)
    {
        manager.DisconnectReason = L10n.Get("Messages", message.text, message.hostVersion, Application.version);
        manager.StopClient();
    }

    private void OnJoinRequest(NetworkConnectionToClient conn, JoinRequestMessage request)
    {
        // Only one attempt per connection.
        if (conn.authenticationData != null) return;
        conn.authenticationData = request.version ?? "";
        StartCoroutine(Validate(conn, request));
    }

    private IEnumerator Validate(NetworkConnectionToClient conn, JoinRequestMessage request)
    {
        if (conn is not LocalConnectionToClient)
        {
            ulong steamId = GameNetworkManager.GetSteamId(conn);

            // Steam can take a moment to tell the host that someone joined the lobby.
            float limit = Time.realtimeSinceStartup + 3f;
            while (!LocalMode.Enabled && !SteamLobby.IsMember(steamId) && Time.realtimeSinceStartup < limit) yield return null;
            if (!NetworkServer.connections.ContainsKey(conn.connectionId)) yield break;

            string error = GetError(request, steamId);
            if (error != null)
            {
                manager.Disconnect(conn, error);
                yield break;
            }
        }

        conn.Send(new JoinAcceptedMessage());
        ServerAccept(conn);
    }

    private static string GetError(JoinRequestMessage request, ulong steamId)
    {
        if (request.version != Application.version) return "Different game version (host {0}, you {1})";
        if (!manager.InRoom) return "The match has already started";
        if (NetworkServer.connections.Values.Count(c => c.isAuthenticated) >= manager.maxConnections) return "The room is full";
        if (manager.IsKicked(steamId)) return "You were kicked from this room";
        if (!LocalMode.Enabled && !SteamLobby.IsMember(steamId)) return "You are not in the Steam lobby of this room";

        // Friends of the host join without a password, so invitations work.
        bool invited = !LocalMode.Enabled && SteamFriends.HasFriend(new CSteamID(steamId), EFriendFlags.k_EFriendFlagImmediate);
        if (!invited && !string.IsNullOrEmpty(SteamLobby.Password) && request.password != SteamLobby.Password) return "Wrong password";
        return null;
    }
}
