using UnityEngine;
using UnityEngine.UIElements;
using Steamworks;
using System;
using Mirror;

namespace UI
{
    public class CreateLobbyView : BaseModal
    {
        // Referencias a los campos de la UI
        private TextField lobbyNameField;
        private TextField lobbyPassField;
        private EnumField lobbyTypeField;
        private IntegerField maxPlayersField;
        private Button createBtn;
        private Button cancelBtn;

        // Guardamos el tipo de lobby de Steam para el callback
        private SteamLobby.LobbyType selectedSteamLobbyType = SteamLobby.LobbyType.Public;
        private SteamLobby steamLobby => GetComponentInParent<SteamLobby>();

        public override void OnEnableSafe()
        {
            lobbyNameField = GetElement<TextField>("LobbyName");
            lobbyPassField = GetElement<TextField>("LobbyPass");
            lobbyTypeField = GetElement<EnumField>("LobbyType");
            maxPlayersField = GetElement<IntegerField>("MaxPlayers");
            createBtn = GetElement<Button>("CreateBtn");
            cancelBtn = GetElement<Button>("CancelBtn");

            // 2. Suscribirse a eventos
            createBtn.clicked += OnCreateLobbyPressed;
            cancelBtn.clicked += Disable; // Oculta el modal

            // Escuchar cambios en el Enum para convertirlo al tipo de Steam
            lobbyTypeField.RegisterValueChangedCallback(OnLobbyTypeChanged);
        }

        public override void OnDisableSafe()
        {
            if (createBtn != null) createBtn.clicked -= OnCreateLobbyPressed;
            if (cancelBtn != null) cancelBtn.clicked -= Disable;
            lobbyTypeField?.UnregisterValueChangedCallback(OnLobbyTypeChanged);
        }

        private void OnLobbyTypeChanged(ChangeEvent<Enum> evt)
        {
            ParseLobbyType(evt.newValue);
        }

        private void ParseLobbyType(Enum selected)
        {
            // Convertimos el valor del EnumField al enum que entiende Steamworks
            // Esto depende de cómo se llame el valor en tu Enum
            //string val = selected.ToString();

            selectedSteamLobbyType = (SteamLobby.LobbyType)selected;

            //if (val == "Public") selectedSteamLobbyType = SteamLobby.LobbyType.Public;
            //else if (val == "FriendsOnly") selectedSteamLobbyType = SteamLobby.LobbyType.FriendsOnly;
            //else if (val == "Private") selectedSteamLobbyType = SteamLobby.LobbyType.Private;
        }

        private void OnCreateLobbyPressed()
        {
            if (!SteamManager.initialized)
            {
                Debug.LogError("Steam no está inicializado");
                return;
            }

            string lobbyName = lobbyNameField.value;
            int maxPlayers = maxPlayersField.value;

            Debug.Log($"Creando Lobby: {lobbyName} para {maxPlayers} jugadores...");

            // 3. Llamada a Steamworks para crear el Lobby
            // El resultado se maneja usualmente en un script de red (como Mirror o FishNet)
            // pero aquí iniciamos la petición:

            NetworkManager.singleton.maxConnections = maxPlayers;

            steamLobby.CreateLobby(selectedSteamLobbyType, lobbyName);



            // Guardamos temporalmente el nombre para setearlo cuando el lobby se cree
            PlayerPrefs.SetString("NextLobbyName", lobbyName);
            PlayerPrefs.SetString("NextLobbyPass", lobbyPassField.value);

            // Desactivamos el botón para evitar doble click
            createBtn.SetEnabled(false);

            Disable(); // Oculta el modal
        }
    }
}
