using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class SteamLobbyView : BaseView
    {
        private const string ALL_MODES = "All modes";

        [SerializeField]
        private VisualTreeAsset lobbyItem;

        private static SteamLobby steamLobby => SteamLobby.instance;

        private ScrollView scroll;
        private Button findMatch;
        private DropdownField modeFilter;
        private VisualElement passwordPrompt;
        private TextField passwordField;
        private Lobby selected;

        private string SelectedMode => modeFilter.index <= 0 ? "" : GameNetworkManager.instance.gameModes[modeFilter.index - 1];

        public override void OnEnableSafe()
        {
            scroll = GetElement<ScrollView>("LobbyList");
            findMatch = GetElement<Button>("FindMatch");
            modeFilter = GetElement<DropdownField>("ModeFilter");
            passwordPrompt = GetElement<VisualElement>("PasswordPrompt");
            passwordField = GetElement<TextField>("PasswordField");

            modeFilter.choices = GameNetworkManager.instance.gameModes.Prepend(ALL_MODES).Select(m => L10n.Get("Lobby", m)).ToList();
            modeFilter.SetValueWithoutNotify(modeFilter.choices[0]);
            modeFilter.RegisterValueChangedCallback(_ => Refresh());

            // The elements are created again every time the window opens, so there is no need to unsubscribe.
            GetElement<Button>("Create").clicked += () => modalController.Open<CreateLobbyView>();
            GetElement<Button>("Refresh").clicked += Refresh;
            GetElement<Button>("Close").clicked += () => controller.Prev();
            GetElement<Button>("PasswordCancel").clicked += () => ShowPasswordPrompt(false);
            GetElement<Button>("PasswordJoin").clicked += () =>
            {
                ShowPasswordPrompt(false);
                steamLobby.JoinLobby(selected, passwordField.value);
            };
            findMatch.clicked += () =>
            {
                if (steamLobby.IsSearching) steamLobby.CancelSearch();
                else steamLobby.FindMatch(SelectedMode);
            };

            steamLobby.OnLobbysUpdate += UpdateLobbies;
            steamLobby.OnSearchChanged += RefreshSearch;
            RefreshSearch();
            Refresh();
        }

        public override void OnDisableSafe()
        {
            if (!steamLobby) return;
            steamLobby.OnLobbysUpdate -= UpdateLobbies;
            steamLobby.OnSearchChanged -= RefreshSearch;
            steamLobby.CancelSearch();
        }

        private void Refresh() => steamLobby.ReloadLobbyList(SelectedMode);

        private void RefreshSearch() => findMatch.text = L10n.Get("Lobby", steamLobby.IsSearching ? "CANCEL SEARCH" : "FIND MATCH");

        private void UpdateLobbies(Lobby[] lobbies)
        {
            scroll.Clear();
            foreach (Lobby lobby in lobbies)
            {
                VisualElement item = lobbyItem.Instantiate();
                SteamLobbyItem.Bind(item, lobby, () => Join(lobby));
                scroll.Add(item);
            }
        }

        private void Join(Lobby lobby)
        {
            selected = lobby;
            if (lobby.locked) ShowPasswordPrompt(true);
            else steamLobby.JoinLobby(lobby);
        }

        private void ShowPasswordPrompt(bool show)
        {
            passwordPrompt.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            passwordField.value = string.Empty;
            passwordField.Focus();
        }
    }
}
