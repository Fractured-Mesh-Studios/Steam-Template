using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class CreateLobbyView : BaseModal
    {
        private const int MIN_PLAYERS = 2;
        private const int MAX_PLAYERS = 100;

        private TextField lobbyNameField;
        private TextField lobbyPassField;
        private DropdownField lobbyTypeField;
        private DropdownField gameModeField;
        private IntegerField maxPlayersField;
        private Button createBtn;
        private Button cancelBtn;

        public override void OnEnableSafe()
        {
            lobbyNameField = GetElement<TextField>("LobbyName");
            lobbyPassField = GetElement<TextField>("LobbyPass");
            lobbyTypeField = GetElement<DropdownField>("LobbyType");
            gameModeField = GetElement<DropdownField>("GameMode");
            maxPlayersField = GetElement<IntegerField>("MaxPlayers");
            createBtn = GetElement<Button>("CreateBtn");
            cancelBtn = GetElement<Button>("CancelBtn");

            // Placeholders cannot be bound from UXML.
            foreach (TextField field in new[] { lobbyNameField, lobbyPassField })
                field.textEdition.placeholder = L10n.Get("Lobby", field.textEdition.placeholder);

            lobbyTypeField.choices = Enum.GetNames(typeof(SteamLobby.LobbyType)).Select(t => L10n.Get("Lobby", t)).ToList();
            lobbyTypeField.index = (int)SteamLobby.LobbyType.Public;
            gameModeField.choices = GameNetworkManager.instance.gameModes.Select(m => L10n.Get("Lobby", m)).ToList();
            gameModeField.index = 0;

            createBtn.clicked += OnCreateLobbyPressed;
            cancelBtn.clicked += Disable;
        }

        public override void OnDisableSafe()
        {
            if (createBtn != null) createBtn.clicked -= OnCreateLobbyPressed;
            if (cancelBtn != null) cancelBtn.clicked -= Disable;
        }

        private void OnCreateLobbyPressed()
        {
            createBtn.SetEnabled(false); // Prevents double clicks

            SteamLobby.instance.CreateLobby(
                (SteamLobby.LobbyType)lobbyTypeField.index,
                lobbyNameField.value,
                lobbyPassField.value,
                Mathf.Clamp(maxPlayersField.value, MIN_PLAYERS, MAX_PLAYERS),
                GameNetworkManager.instance.gameModes[gameModeField.index]);

            Disable();
        }
    }
}
