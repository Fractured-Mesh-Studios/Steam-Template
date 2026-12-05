using System.Linq;
using Mirror;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    /// <summary>Waiting room: players, teams, ready state, map and match start.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class RoomView : BaseFrameworkComponent
    {
        [SerializeField] private RoomSettings settings;

        private static GameNetworkManager manager => GameNetworkManager.instance;

        private VisualElement players;
        private Label playerCount;
        private Label stats;
        private Button ready;
        private DropdownField map;
        private bool dirty;

        public override void OnEnableSafe()
        {
            players = GetElement<ScrollView>("Players").contentContainer;
            playerCount = GetElement<Label>("PlayerCount");
            stats = GetElement<Label>("Stats");
            ready = GetElement<Button>("Ready");
            map = GetElement<DropdownField>("Map");

            map.choices = manager.maps.Select(RoomSettings.GetMapName).ToList();
            map.SetEnabled(NetworkServer.active);
            map.RegisterValueChangedCallback(_ => settings.SetMap(map.index));

            GetElement<Button>("Leave").clicked += () => manager.Leave();
            var invite = GetElement<Button>("Invite");
            invite.clicked += () => SteamLobby.instance.OpenInviteOverlay();
            invite.style.display = LocalMode.Enabled ? DisplayStyle.None : DisplayStyle.Flex;
            ready.clicked += OnReadyClick;

            stats.schedule.Execute(() => stats.text = NetworkOptions.ShowStats ? NetworkStats.Summary : "").Every(500);

            RoomPlayer.OnRoomChanged += MarkDirty;
            dirty = true;
        }

        public override void OnDisableSafe() => RoomPlayer.OnRoomChanged -= MarkDirty;

        private void MarkDirty() => dirty = true;

        private void Update()
        {
            // Redrawn once per frame even if several things change together.
            if (!dirty || players == null || !manager) return;
            dirty = false;
            Refresh();
        }

        private void Refresh()
        {
            players.Clear();
            var slots = manager.roomSlots.Where(p => p).Cast<RoomPlayer>().OrderBy(p => p.index).ToList();
            foreach (RoomPlayer player in slots) players.Add(CreateRow(player));

            playerCount.text = L10n.Get("Room", "PLAYERS: {0}", slots.Count);
            map.SetValueWithoutNotify(map.choices[settings.Map]);

            RoomPlayer local = slots.FirstOrDefault(p => p.isLocalPlayer);
            ready.text = L10n.Get("Room", NetworkServer.active ? "START MATCH" : local && local.readyToBegin ? "NOT READY" : "READY");
            ready.SetEnabled(NetworkServer.active ? manager.CanStartMatch : local);
        }

        private VisualElement CreateRow(RoomPlayer player)
        {
            var row = new VisualElement();
            row.AddToClassList("item-container");

            var avatar = new VisualElement();
            avatar.AddToClassList("item-icon");
            avatar.style.backgroundImage = SteamAvatar.Get(player.steamId);
            row.Add(avatar);

            row.Add(CreateLabel(player.isLocalPlayer ? L10n.Get("Room", "{0} (YOU)", player.DisplayName) : player.DisplayName, "item-title", 3));
            row.Add(CreateLabel(L10n.Get("Room", player.isHost ? "HOST" : player.readyToBegin ? "READY" : "NOT READY"), "item-subtitle", 1));

            Button team = CreateButton(L10n.Get("Room", "TEAM {0}", player.team + 1), player.CmdNextTeam);
            team.SetEnabled(player.isLocalPlayer);
            row.Add(team);

            if (NetworkServer.active && !player.isHost) row.Add(CreateButton(L10n.Get("Room", "KICK"), () => manager.Kick(player)));
            return row;
        }

        private static Label CreateLabel(string text, string className, float grow)
        {
            var label = new Label(text) { style = { flexGrow = grow, flexBasis = 0, marginLeft = 12 } };
            label.AddToClassList(className);
            return label;
        }

        private static Button CreateButton(string text, System.Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("btn-flat");
            button.AddToClassList("btn-outline");
            button.AddToClassList("btn-text");
            return button;
        }

        private void OnReadyClick()
        {
            if (NetworkServer.active)
            {
                manager.StartMatch();
                return;
            }

            RoomPlayer local = manager.roomSlots.Cast<RoomPlayer>().FirstOrDefault(p => p && p.isLocalPlayer);
            if (local) local.CmdChangeReadyState(!local.readyToBegin);
        }
    }
}
