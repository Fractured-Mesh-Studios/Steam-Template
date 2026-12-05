using Mirror;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LoggerEngine;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Steam lobbies: create, list, find a match, invite and join. Lives for the whole game.
    /// In local mode (see LocalMode) the same actions use localhost instead of Steam.
    /// </summary>
    public class SteamLobby : MonoBehaviour
    {
        public enum LobbyType
        {
            Public,
            Private,
            FriendsOnly
        }

        private const float SEARCH_SECONDS = 60f;

        public static SteamLobby instance { get; private set; }
        public static CSteamID LobbyId { get; private set; }

        /// <summary>The room password on the host; the one typed by the player on a joining client.</summary>
        public static string Password { get; private set; } = string.Empty;

        public event Action<Lobby[]> OnLobbysUpdate;
        public event Action OnSearchChanged;

        public bool IsSearching => search != null;

        private static GameNetworkManager manager => GameNetworkManager.instance;

        private readonly List<IDisposable> callbacks = new List<IDisposable>();
        private Lobby[] lobbies = Array.Empty<Lobby>();
        private bool listReceived;
        private Coroutine search;

        private string lobbyName;
        private string lobbyMode;

        #region Unity
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            LobbyId = CSteamID.Nil;
            Password = string.Empty;
            instance = new GameObject(nameof(SteamLobby)).AddComponent<SteamLobby>();
            DontDestroyOnLoad(instance.gameObject);
        }

        private void Start()
        {
            if (LocalMode.Enabled || !SteamManager.initialized) return;

            SteamNetworkingUtils.InitRelayNetworkAccess();

            callbacks.Add(Callback<LobbyMatchList_t>.Create(OnLobbyMatchList));
            callbacks.Add(Callback<LobbyCreated_t>.Create(OnLobbyCreated));
            callbacks.Add(Callback<LobbyEnter_t>.Create(OnLobbyEntered));
            callbacks.Add(Callback<GameLobbyJoinRequested_t>.Create(c => StartCoroutine(JoinInvitation(c.m_steamIDLobby))));
            callbacks.Add(Callback<AvatarImageLoaded_t>.Create(_ => RoomPlayer.NotifyChange()));
            callbacks.Add(Callback<PersonaStateChange_t>.Create(_ => RoomPlayer.NotifyChange()));
            NetworkStats.Initialize(callbacks);

            // Steam launches the game with this argument when an invitation is accepted while the game is closed.
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "+connect_lobby");
            if (index >= 0 && index + 1 < args.Length && ulong.TryParse(args[index + 1], out ulong id))
                StartCoroutine(JoinInvitation(new CSteamID(id)));
        }

        private void OnDestroy()
        {
            foreach (IDisposable callback in callbacks) callback.Dispose();
        }
        #endregion

        #region Actions
        public void CreateLobby(LobbyType type, string name, string password, int maxPlayers, string mode)
        {
            if (!CanConnect()) return;

            Password = password ?? string.Empty;
            lobbyName = name;
            lobbyMode = mode;
            manager.maxConnections = maxPlayers;

            if (LocalMode.Enabled)
            {
                manager.StartHost();
                return;
            }

            ELobbyType steamType = type switch
            {
                LobbyType.Public => ELobbyType.k_ELobbyTypePublic,
                LobbyType.FriendsOnly => ELobbyType.k_ELobbyTypeFriendsOnly,
                _ => ELobbyType.k_ELobbyTypePrivate
            };
            SteamMatchmaking.CreateLobby(steamType, maxPlayers);
            DebugClient.Log("Creating Lobby...");
        }

        public void JoinLobby(Lobby lobby, string password = "")
        {
            if (!CanConnect()) return;

            Password = password ?? string.Empty;
            Notify("Connecting", "Joining {0}", lobby.name);

            if (LocalMode.Enabled)
            {
                manager.networkAddress = "localhost";
                manager.StartClient();
            }
            else SteamMatchmaking.JoinLobby(lobby.id);
        }

        /// <param name="mode">Game mode to show; empty shows all of them.</param>
        public void ReloadLobbyList(string mode = "")
        {
            listReceived = false;

            if (LocalMode.Enabled)
            {
                SetLobbies(new[] { new Lobby(CSteamID.Nil, L10n.Get("Lobby", "Local game")) { owner = "localhost", mode = "Local", map = "-" } });
                return;
            }
            if (!SteamManager.initialized) return;

            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            AddFilter("game", Application.productName);
            AddFilter("version", Application.version);
            if (!string.IsNullOrEmpty(mode)) AddFilter("mode", mode);
            SteamMatchmaking.RequestLobbyList();
        }

        /// <summary>Finds the best public room without a password and joins it.</summary>
        public void FindMatch(string mode = "")
        {
            if (IsSearching || !CanConnect()) return;
            search = StartCoroutine(FindMatchRoutine(mode));
            OnSearchChanged?.Invoke();
        }

        public void CancelSearch()
        {
            if (!IsSearching) return;
            StopCoroutine(search);
            search = null;
            OnSearchChanged?.Invoke();
        }

        public void OpenInviteOverlay()
        {
            if (LobbyId != CSteamID.Nil) SteamFriends.ActivateGameOverlayInviteDialog(LobbyId);
        }

        /// <summary>Leaves the Steam lobby. To leave the match use GameNetworkManager.Leave.</summary>
        public void LeaveLobby()
        {
            if (LobbyId == CSteamID.Nil) return;

            if (IsOwner) SteamMatchmaking.SetLobbyJoinable(LobbyId, false);
            SteamMatchmaking.LeaveLobby(LobbyId);
            SteamFriends.ClearRichPresence();
            LobbyId = CSteamID.Nil;
        }

        /// <summary>Publishes the room data. During a match the room is hidden and cannot be joined.</summary>
        public void UpdateLobbyData()
        {
            if (LobbyId == CSteamID.Nil || !NetworkServer.active) return;

            SetData("game", Application.productName);
            SetData("version", Application.version);
            SetData("address", SteamUser.GetSteamID().ToString());
            SetData("owner", SteamFriends.GetPersonaName());
            SetData("name", string.IsNullOrWhiteSpace(lobbyName) ? L10n.Get("Lobby", "{0}'s room", SteamFriends.GetPersonaName()) : lobbyName);
            SetData("mode", lobbyMode);
            SetData("map", RoomSettings.GetMapName(manager.GameplayScene));
            SetData("locked", string.IsNullOrEmpty(Password) ? "" : "1");

            SteamNetworkingUtils.GetLocalPingLocation(out SteamNetworkPingLocation_t location);
            SteamNetworkingUtils.ConvertPingLocationToString(ref location, out string text, 1024);
            SetData("location", text);

            SteamMatchmaking.SetLobbyJoinable(LobbyId, manager.InRoom);
        }

        /// <summary>Shows a translated notification in the menu; if another scene is loading, waits for it to appear.</summary>
        public static void Notify(string title, string message, params object[] args)
        {
            DebugClient.Log($"{title}: {(args.Length == 0 ? message : string.Format(message, args))}");
            if (instance) instance.StartCoroutine(NotifyRoutine(title, message, args));
        }

        public static bool IsMember(ulong steamId)
        {
            int count = SteamMatchmaking.GetNumLobbyMembers(LobbyId);
            for (int i = 0; i < count; i++)
                if (SteamMatchmaking.GetLobbyMemberByIndex(LobbyId, i).m_SteamID == steamId) return true;
            return false;
        }
        #endregion

        #region Callbacks
        private void OnLobbyMatchList(LobbyMatchList_t param)
        {
            var found = new List<Lobby>();
            for (int i = 0; i < param.m_nLobbiesMatching; i++)
            {
                CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                found.Add(new Lobby(id, SteamMatchmaking.GetLobbyData(id, "name"))
                {
                    owner = SteamMatchmaking.GetLobbyData(id, "owner"),
                    mode = SteamMatchmaking.GetLobbyData(id, "mode"),
                    map = SteamMatchmaking.GetLobbyData(id, "map"),
                    locked = SteamMatchmaking.GetLobbyData(id, "locked") == "1",
                    players = SteamMatchmaking.GetNumLobbyMembers(id),
                    maxPlayers = SteamMatchmaking.GetLobbyMemberLimit(id),
                    ping = GetPing(id)
                });
            }

            int maxPing = NetworkOptions.MaxPing;
            SetLobbies(found.Where(l => maxPing == 0 || l.ping <= maxPing).OrderBy(l => l.ping < 0 ? int.MaxValue : l.ping).ToArray());
        }

        private void OnLobbyCreated(LobbyCreated_t callback)
        {
            if (callback.m_eResult != EResult.k_EResultOK)
            {
                Notify("Could not create the room", GetFriendlyMessage(callback.m_eResult));
                return;
            }

            // The room data is published when the Room scene finishes loading.
            LobbyId = new CSteamID(callback.m_ulSteamIDLobby);
            manager.StartHost();
        }

        private void OnLobbyEntered(LobbyEnter_t callback)
        {
            var id = new CSteamID(callback.m_ulSteamIDLobby);
            if (NetworkServer.active || SteamMatchmaking.GetLobbyOwner(id) == SteamUser.GetSteamID()) return;

            var response = (EChatRoomEnterResponse)callback.m_EChatRoomEnterResponse;
            if (response != EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                Notify("Could not join", response switch
                {
                    EChatRoomEnterResponse.k_EChatRoomEnterResponseFull => "The room is full",
                    EChatRoomEnterResponse.k_EChatRoomEnterResponseDoesntExist => "The room no longer exists",
                    _ => "The room is not accepting players"
                });
                return;
            }

            LobbyId = id;
            manager.networkAddress = SteamMatchmaking.GetLobbyData(id, "address");
            if (string.IsNullOrEmpty(manager.networkAddress))
            {
                LeaveLobby();
                Notify("Could not join", "The room is not ready yet, try again");
                return;
            }
            manager.StartClient();
        }
        #endregion

        #region Internal Methods
        private static bool IsOwner => SteamMatchmaking.GetLobbyOwner(LobbyId) == SteamUser.GetSteamID();

        private static bool CanConnect()
        {
            if (NetworkServer.active || NetworkClient.active) return false;
            if (LocalMode.Enabled || SteamManager.initialized) return true;
            Notify("Steam is not running", "Open Steam and restart the game");
            return false;
        }

        private static void AddFilter(string key, string value) =>
            SteamMatchmaking.AddRequestLobbyListStringFilter(key, value, ELobbyComparison.k_ELobbyComparisonEqual);

        private static void SetData(string key, string value) => SteamMatchmaking.SetLobbyData(LobbyId, key, value ?? "");

        private void SetLobbies(Lobby[] found)
        {
            lobbies = found;
            listReceived = true;
            OnLobbysUpdate?.Invoke(lobbies);
        }

        private IEnumerator FindMatchRoutine(string mode)
        {
            Lobby match = null;
            float end = Time.realtimeSinceStartup + SEARCH_SECONDS;

            while (match == null && Time.realtimeSinceStartup < end)
            {
                ReloadLobbyList(mode);
                float retry = Time.realtimeSinceStartup + 3f;
                yield return new WaitUntil(() => listReceived || Time.realtimeSinceStartup > retry);

                if (listReceived) match = lobbies.FirstOrDefault(l => !l.locked && (LocalMode.Enabled || l.players < l.maxPlayers));
                if (match == null) yield return new WaitForSecondsRealtime(2f);
            }

            search = null;
            OnSearchChanged?.Invoke();

            if (match != null) JoinLobby(match);
            else Notify("No matches found", "Try again later or create your own room");
        }

        private static IEnumerator JoinInvitation(CSteamID lobby)
        {
            if (NetworkServer.active || NetworkClient.active) manager.Leave();
            yield return new WaitUntil(() => manager && !NetworkServer.active && !NetworkClient.active && Utils.IsSceneActive(manager.offlineScene));

            Password = string.Empty;
            SteamMatchmaking.JoinLobby(lobby);
        }

        private static IEnumerator NotifyRoutine(string title, string message, object[] args)
        {
            NotificationService service = null;
            yield return new WaitUntil(() => service = FindAnyObjectByType<NotificationService>());
            yield return null;
            if (service) service.ShowNotification(L10n.Get("Messages", title), L10n.Get("Messages", message, args), 4f);
        }

        private static int GetPing(CSteamID lobby)
        {
            string text = SteamMatchmaking.GetLobbyData(lobby, "location");
            return SteamNetworkingUtils.ParsePingLocationString(text, out SteamNetworkPingLocation_t location)
                ? SteamNetworkingUtils.EstimatePingTimeFromLocalHost(ref location)
                : -1;
        }

        private static string GetFriendlyMessage(EResult result)
        {
            return result switch
            {
                EResult.k_EResultOK => "Success.",
                EResult.k_EResultFail => "Generic failure.",
                EResult.k_EResultNoConnection => "No network connection.",
                EResult.k_EResultInvalidPassword => "Invalid password/session.",
                EResult.k_EResultLoggedInElsewhere => "Account logged in elsewhere.",
                EResult.k_EResultInvalidProtocolVer => "Protocol version mismatch.",
                EResult.k_EResultInvalidParam => "A parameter is incorrect.",
                EResult.k_EResultFileNotFound => "File was not found.",
                EResult.k_EResultBusy => "The server or resource is busy.",
                EResult.k_EResultInvalidState => "Invalid state for this operation.",
                EResult.k_EResultInvalidName => "The name provided is invalid.",
                EResult.k_EResultInvalidEmail => "The email provided is invalid.",
                EResult.k_EResultDuplicateName => "Name is already taken.",
                EResult.k_EResultAccessDenied => "Access is denied.",
                EResult.k_EResultTimeout => "Operation timed out.",
                EResult.k_EResultBanned => "The user is VAC banned.",
                EResult.k_EResultAccountNotFound => "Steam account not found.",
                EResult.k_EResultInvalidSteamID => "The Steam ID is invalid.",
                EResult.k_EResultServiceUnavailable => "The Steam service is down.",
                EResult.k_EResultNotLoggedOn => "The user is not logged on.",
                EResult.k_EResultPending => "Operation is pending.",
                EResult.k_EResultEncryptionFailure => "Encryption/Decryption failed.",
                EResult.k_EResultInsufficientPrivilege => "Insufficient privileges.",
                EResult.k_EResultLimitExceeded => "Quota or limit exceeded.",
                EResult.k_EResultRevoked => "Access has been revoked.",
                EResult.k_EResultExpired => "License or session has expired.",
                EResult.k_EResultAlreadyRedeemed => "The item/code was already redeemed.",
                EResult.k_EResultDuplicateRequest => "Duplicate request already in progress.",
                EResult.k_EResultAlreadyOwned => "User already owns this item.",
                EResult.k_EResultIPNotFound => "IP address not found.",
                EResult.k_EResultPersistFailed => "Failed to write data to disk.",
                EResult.k_EResultLockingFailed => "Failed to acquire a lock.",
                EResult.k_EResultLogonSessionReplaced => "Session replaced by new login.",
                EResult.k_EResultConnectFailed => "Failed to connect.",
                EResult.k_EResultHandshakeFailed => "Handshake failed.",
                EResult.k_EResultIOFailure => "Input/Output failure.",
                EResult.k_EResultRemoteDisconnect => "Remote host closed the connection.",
                EResult.k_EResultShoppingCartNotFound => "Shopping cart not found.",
                EResult.k_EResultBlocked => "Operation blocked.",
                EResult.k_EResultIgnored => "Operation ignored.",
                EResult.k_EResultNoMatch => "No match found.",
                EResult.k_EResultAccountDisabled => "Account is disabled.",
                EResult.k_EResultServiceReadOnly => "Service is in read-only mode.",
                EResult.k_EResultAccountNotFeatured => "Account is not featured.",
                EResult.k_EResultAdministratorOK => "Success (Administrator).",
                EResult.k_EResultContentVersion => "Content version mismatch.",
                EResult.k_EResultTryAnotherCM => "Try another Connection Manager.",
                //EResult.k_EResultPasswordRequiredToLogon => "Password required.",
                //EResult.k_EResultNewDevice => "New device, authentication needed.",
                EResult.k_EResultTwoFactorCodeMismatch => "2FA code mismatch.",
                EResult.k_EResultTwoFactorActivationCodeMismatch => "2FA activation code mismatch.",
                //EResult.k_EResultAccountAssociatedToMultiplePlayers => "Account linked to multiple players.",
                //EResult.k_EResultDelegatedAuthTimeout => "Delegated auth timed out.",
                //EResult.k_EResultDelegatedAuthUsageLimitExceeded => "Delegated auth limit reached.",
                //EResult.k_EResultDelegatedAuthResourceInsufficienct => "Delegated auth resource insufficient.",
                //EResult.k_EResultDelegatedAuthExternalCanel => "Delegated auth cancelled externally.",
                //EResult.k_EResultDelegatedAuthNeedApproval => "Delegated auth needs approval.",
                EResult.k_EResultAccountLogonDeniedVerifiedEmailRequired => "Email verification required.",
                //EResult.k_EResultExternalLogonFailed => "External login failed.",
                //EResult.k_EResultExternalServiceUnavailable => "External service unavailable.",
                //EResult.k_EResultLoggedInElsewhere_Social => "Social login elsewhere.",
                EResult.k_EResultIPLoginRestrictionFailed => "IP login restriction failed.",
                //EResult.k_EResultRemoteDeviceNotConnected => "Remote device not connected.",
                //EResult.k_EResultBadVerifyGoldUserPrompt => "Verification prompt failed.",
                EResult.k_EResultRegionLocked => "Content is region locked.",
                EResult.k_EResultRateLimitExceeded => "Rate limit exceeded. Slow down.",
                EResult.k_EResultAccountLoginDeniedNeedTwoFactor => "Two-factor auth required.",
                EResult.k_EResultItemDeleted => "The item has been deleted.",
                EResult.k_EResultAccountLoginDeniedThrottle => "Login denied due to throttling.",
                //EResult.k_EResultTwoFactorCodeConfirmed => "Two-factor code confirmed.",
                //EResult.k_EResultAccountLogonDeniedNoMailSent => "Logon denied, no email sent.",
                EResult.k_EResultHardwareNotCapableOfIPT => "Hardware not capable of IPT.",
                EResult.k_EResultIPTInitError => "IPT initialization error.",
                EResult.k_EResultParentalControlRestricted => "Restricted by parental controls.",
                EResult.k_EResultFacebookQueryError => "Facebook query error.",
                EResult.k_EResultExpiredLoginAuthCode => "Login auth code expired.",
                //EResult.k_EResultIPLoginRestrictionExceeded => "IP login restriction exceeded.",
                EResult.k_EResultAccountLockedDown => "Account is locked down.",
                //EResult.k_EResultAccountLogonDeniedVerifiedEmailRequired_Legacy => "Email verification required (Legacy).",
                EResult.k_EResultNoMatchingURL => "No matching URL.",
                EResult.k_EResultBadResponse => "Bad response from server.",
                EResult.k_EResultRequirePasswordReEntry => "Password re-entry required.",
                EResult.k_EResultValueOutOfRange => "Value out of range.",
                EResult.k_EResultUnexpectedError => "An unexpected error occurred.",
                EResult.k_EResultDisabled => "Feature is disabled.",
                EResult.k_EResultInvalidCEGSubmission => "Invalid CEG submission.",
                EResult.k_EResultRestrictedDevice => "Using a restricted device.",
                //EResult.k_EResultRegionMaxUsersRestricted => "Region max users reached.",
                //EResult.k_EResultAccountLoginDeniedNeedVerifiedEmail => "Verified email required for login.",
                //EResult.k_EResultOtherSessionMessage => "Other session message.",
                //EResult.k_EResultTwoFactorActivationCodeNetError => "2FA Net error.",
                //EResult.k_EResultAckTimeout => "Acknowledgement timed out.",
                //EResult.k_EResultAsyncCallPending => "Async call is pending.",
                //EResult.k_EResultDeniedDueToCommunityBan => "Denied due to community ban.",
                EResult.k_EResultNoSiteLicensesFound => "No site licenses found.",
                EResult.k_EResultWGNetworkSendExceeded => "Network send limit exceeded.",
                EResult.k_EResultAccountNotFriends => "Users are not friends.",
                EResult.k_EResultLimitedUserAccount => "Account is limited.",
                //EResult.k_EResultCantVerifyEmail => "Cannot verify email address.",
                // Fallback for any code not explicitly handled or added in future SDK updates
                _ => $"Unknown or unhandled error: {result} ({(int)result})"
            };
        }
        #endregion
    }
}
