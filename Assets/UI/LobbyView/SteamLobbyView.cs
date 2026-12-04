using LoggerEngine;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    [RequireComponent(typeof(SteamLobby))]
    public class SteamLobbyView : BaseView
    {
        [SerializeField]
        private VisualTreeAsset lobbyItem;

        private SteamLobby m_steamLobby;
        protected SteamLobby steamLobby
        {
            get
            {
                if (m_steamLobby == null)
                {
                    m_steamLobby = GetComponent<SteamLobby>();
                }
                return m_steamLobby;
            }
        }

        private ScrollView scroll;
        private Button create;
        private Button refresh;
        private Button close;

        public override void OnDisableSafe()
        {
            create.clicked -= OnClickCreateLobby;
            refresh.clicked -= OnClickRefreshLobby;
            close.clicked -= OnClickCloseLobby;
        }

        public override void OnEnableSafe()
        {
            DebugClient.Log("Enabling Steam Lobby View");

            scroll = GetElement<ScrollView>("LobbyList");

            create = GetElement<Button>("Create");
            create.clicked += OnClickCreateLobby;

            refresh = GetElement<Button>("Refresh");
            refresh.clicked += OnClickRefreshLobby;

            close = GetElement<Button>("Close");
            close.clicked += OnClickCloseLobby;
        }

        protected void OnEnable()
        {
            steamLobby.OnLobbysUpdate.AddListener(UpdateLobbies);
        }

        protected void OnDisable()
        {
            steamLobby.OnLobbysUpdate.RemoveListener(UpdateLobbies);
        }

        private void UpdateLobbies(Lobby[] container)
        {
            foreach (Lobby lb in container) 
            {
                VisualElement item = lobbyItem.Instantiate();

                item.Q<Label>("Name").text = lb.name;
                item.Q<Label>("GameMode").text = lb.mode;
                item.Q<VisualElement>("Icon").style.backgroundImage = new StyleBackground();
                item.Q<Label>("MapName").text = lb.map;
                item.Q<Label>("Players").text = $"{lb.players}/{lb.maxPlayers}";
                item.Q<Label>("Ping").text = $"{lb.ping}ms";

                scroll.Add(item);
            }
        }

        #region Clicks Events
        private void OnClickCreateLobby()
        {
            DebugClient.Log("Opening Modal");

            modalController.Open<CreateLobbyView>();
        }

        private void OnClickCloseLobby()
        {
            steamLobby.LeaveLobby();

            FindObjectOfType<NotificationService>().ShowNotification("Cancel", "Cancel btn clicked", 2);

            controller.Prev();
        }

        private void OnClickRefreshLobby()
        {
            scroll.Clear();
            steamLobby.ReloadLobbyList();
        }
        #endregion
    }
}
