using Steamworks;
using System.Collections;
using System.Collections.Generic;

using Mirror;
using UnityEngine;
using LoggerEngine;
using UnityEngine.Events;
using System;

namespace UI
{
    public class SteamLobby : MonoBehaviour
    {
        public enum LobbyType
        {
            Public,
            Private,
            FriendsOnly
        }

        private List<Lobby> allLobbies = new List<Lobby>();

        public static CSteamID LobbyId;

        private Callback<LobbyCreated_t> lobbyCreated;
        private Callback<GameLobbyJoinRequested_t> joinRequested;
        private Callback<LobbyEnter_t> lobbyEntered;
        private Callback<LobbyMatchList_t> lobbyMatchList;

        public UnityEvent<Lobby[]> OnLobbysUpdate = new UnityEvent<Lobby[]>();

        private string m_password = string.Empty;

        [SerializeField] private string m_mode = "Normal Match";

        private NetworkManager manager => NetworkManager.singleton;

        private void Start()
        {
            if (!SteamManager.initialized) return;

            SteamNetworkingUtils.InitRelayNetworkAccess();

            lobbyMatchList = Callback<LobbyMatchList_t>.Create(OnLobbyMatchList);
            lobbyCreated = Callback<LobbyCreated_t>.Create(OnLobbyCreated);
            joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequest);
            lobbyEntered = Callback<LobbyEnter_t>.Create(OnLobbyEntered);
        }

        #region Actions
        public void ReloadLobbyList()
        {
            allLobbies.Clear();

            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.AddRequestLobbyListStringFilter("displayable", "true", ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.RequestLobbyList();
        }

        public void CreateLobby(LobbyType type, string name)
        {
            CreateLobby(type, name, string.Empty);
        }

        public void CreateLobby(LobbyType type, string name, string password)
        {
            int maxPlayers = manager.maxConnections;

            switch (type)
            {
                case LobbyType.Public:
                    SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePublic, maxPlayers);
                    break;
                case LobbyType.Private:
                    SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypePrivate, maxPlayers);
                    break;
                case LobbyType.FriendsOnly:
                    SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, maxPlayers);
                    break;
                default:
                    SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeInvisible, maxPlayers);
                    break;
            }
            DebugClient.Log("Creating Lobby...");

            m_password = password;
        }

        public void JoinLobby(CSteamID lobby)
        {
            SteamMatchmaking.JoinLobby(lobby);
        }

        public void JoinLobby(Lobby lobby, string password)
        {
            string pwd = SteamMatchmaking.GetLobbyData(lobby.id, "password");
            if (pwd == password) 
            {
                SteamMatchmaking.JoinLobby(lobby.id);

                DebugClient.LogWarning("Correct Password");
            }
            else
            {
                DebugClient.LogWarning("Incorrect Password");
            }
        }

        public void InviteFriendToLobby(CSteamID friendID)
        {
            if (!CanInviteFriend(friendID, out var reason))
            {
                DebugClient.LogWarning(reason);
                return;
            }

            SteamMatchmaking.InviteUserToLobby(LobbyId, friendID);

            DebugClient.Log($"Invitation send to: {SteamFriends.GetFriendPersonaName(friendID)}");
        }

        public void OpenInviteOverlay()
        {
            if (LobbyId == CSteamID.Nil)
                return;

            SteamFriends.ActivateGameOverlayInviteDialog(LobbyId);
        }

        public void LeaveLobby()
        {
            if (!SteamManager.initialized) 
                return;

            SteamMatchmaking.LeaveLobby(LobbyId);
        }

        public void FindMatch()
        {
            StartCoroutine(FindMatchRoutine());
        }
        #endregion

        #region Callbacks
        private void OnLobbyMatchList(LobbyMatchList_t param)
        {
            for (int i = 0; i < param.m_nLobbiesMatching; i++)
            {
                CSteamID lobbyID = SteamMatchmaking.GetLobbyByIndex(i);
                CSteamID ownerID = SteamMatchmaking.GetLobbyOwner(lobbyID);
                Lobby lobby = new Lobby(lobbyID, SteamMatchmaking.GetLobbyData(lobbyID, "name"));

                lobby.address = SteamMatchmaking.GetLobbyData(lobbyID, "address");
                lobby.version = SteamMatchmaking.GetLobbyData(lobbyID, "version");
                lobby.owner = SteamMatchmaking.GetLobbyData(lobbyID, "owner");
                lobby.mode = SteamMatchmaking.GetLobbyData(lobbyID, "mode");
                lobby.password = SteamMatchmaking.GetLobbyData(lobbyID, "password");

                lobby.players = (ushort)SteamMatchmaking.GetNumLobbyMembers(lobbyID);
                lobby.maxPlayers = (ushort)SteamMatchmaking.GetLobbyMemberLimit(lobbyID);

                lobby.ping = GetPingFromLobby(lobbyID);

                allLobbies.Add(lobby);
            }

            allLobbies.Sort((a, b) => b.players.CompareTo(a.players));

            OnLobbysUpdate.Invoke(allLobbies.ToArray()); 
        }

        private void OnLobbyCreated(LobbyCreated_t callback)
        {
            if (callback.m_eResult != EResult.k_EResultOK) {
                DebugClient.LogError($"[Steam]: {GetFriendlyMessage(callback.m_eResult)}"); 
                return;
            }

            DebugClient.Log("Created Lobby");

            string lobbyName = SteamFriends.GetFriendPersonaName(SteamUser.GetSteamID());

            LobbyId = new CSteamID(callback.m_ulSteamIDLobby);

            manager.StartHost();

            //Matchmaking Keys
            SteamMatchmaking.SetLobbyData(LobbyId, "address", SteamUser.GetSteamID().ToString());
            SteamMatchmaking.SetLobbyData(LobbyId, "name", lobbyName);
            SteamMatchmaking.SetLobbyData(LobbyId, "displayable", "true");
            SteamMatchmaking.SetLobbyData(LobbyId, "owner", SteamFriends.GetPersonaName());
            SteamMatchmaking.SetLobbyData(LobbyId, "version", Application.version);
            SteamMatchmaking.SetLobbyData(LobbyId, "mode", m_mode);
            
            SetLobbyLocation(LobbyId);
       
            if (!string.IsNullOrWhiteSpace(m_password)) 
            {
                SteamMatchmaking.SetLobbyData(LobbyId, "password", m_password);
            }

        }

        private void OnLobbyEntered(LobbyEnter_t callback)
        {
            //if lobby full leave
            if (callback.m_bLocked)
            {
                SteamMatchmaking.LeaveLobby((CSteamID)callback.m_ulSteamIDLobby);
                //PopupManager.instance.Popup_Close();
                return;
            }

            DebugClient.Log($"Entered Lobby {LobbyId}");
            LobbyId = new CSteamID(callback.m_ulSteamIDLobby);


            if (NetworkServer.active)
                return;
            
            manager.networkAddress = SteamMatchmaking.GetLobbyData(new CSteamID(LobbyId.m_SteamID), "address");
            manager.StartClient();
        }

        private void OnJoinRequest(GameLobbyJoinRequested_t callback)
        {
            //PopupManager.instance.Popup_Show("Joining Party");
            SteamMatchmaking.JoinLobby(callback.m_steamIDLobby);
        }
        #endregion

        #region Internal Methods
        private void SetLobbyLocation(CSteamID lobbyId)
        {
            string result = string.Empty;
            SteamNetworkPingLocation_t myLocation;

            SteamNetworkingUtils.GetLocalPingLocation(out myLocation);

            SteamNetworkingUtils.ConvertPingLocationToString(ref myLocation, out result, 1024);

            bool success = SteamMatchmaking.SetLobbyData(lobbyId, "location", result);
            
            DebugClient.Log($"Setup lobby location <{success}>");
        }

        private IEnumerator FindMatchRoutine()
        {
            FindObjectOfType<PopupService>().Show("[Finding Match]", "Searching Available Match To Join (...)", null);
            bool foundMatch = false;

            while (!foundMatch)
            {
                ReloadLobbyList();
                yield return new WaitForSeconds(1);

                foreach (var lobby in allLobbies)
                {
                    if (SteamMatchmaking.GetNumLobbyMembers(lobby.id) < manager.maxConnections)
                    {
                        JoinLobby(lobby.id);
                        foundMatch = true;
                    }
                }
            }

            FindObjectOfType<PopupService>().Hide();

        }

        private bool CanInviteFriend(CSteamID friendID, out string reason)
        {
            reason = string.Empty;

            if (LobbyId == CSteamID.Nil)
            {
                reason = "You are not in a lobby";
                return false;
            }

            if (SteamMatchmaking.GetNumLobbyMembers(LobbyId) >= manager.maxConnections)
            {
                reason = "The lobby is full";
                return false;
            }

            if (!SteamFriends.GetFriendGamePlayed(friendID, out _)
                && SteamFriends.GetFriendPersonaState(friendID) != EPersonaState.k_EPersonaStateOnline)
            {
                reason = "The friend is unavailable";
                return false;
            }

            return true;
        }

        private int GetPingFromLobby(CSteamID lobbyId)
        {
            string locationString = SteamMatchmaking.GetLobbyData(lobbyId, "location");

            if (string.IsNullOrEmpty(locationString))
            {
                Debug.LogWarning("El lobby no tiene datos de ubicación.");
                return -1;
            }

            SteamNetworkPingLocation_t hostLocation = new SteamNetworkPingLocation_t();

            if (SteamNetworkingUtils.ParsePingLocationString(locationString, out hostLocation))
            {
                int ping = SteamNetworkingUtils.EstimatePingTimeFromLocalHost(ref hostLocation);

                return ping;
            }

            return 999;
        }

        private string GetFriendlyMessage(EResult result)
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
