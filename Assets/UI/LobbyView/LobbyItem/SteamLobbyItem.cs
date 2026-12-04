using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public abstract class BaseElement 
    {
        public abstract void SetVisualElements(VisualElement root);
    }

    public class SteamLobbyItem : BaseElement
    {
        // Referencias a los elementos del UI
        private VisualElement _icon;
        private Label _nameLabel;
        private Label _gameModeLabel;
        private Label _mapNameLabel;
        private Label _playersLabel;
        private Label _pingLabel;
        private Button _joinButton;

        // Constructor: Aquí "enlazamos" el C# con el UXML
        public override void SetVisualElements(VisualElement root)
        {
            _icon = root.Q<VisualElement>("Icon");
            _nameLabel = root.Q<Label>("Name");
            _gameModeLabel = root.Q<Label>("GameMode");
            _mapNameLabel = root.Q<Label>("MapName");
            _playersLabel = root.Q<Label>("Players");
            _pingLabel = root.Q<Label>("Ping");
            _joinButton = root.Q<Button>("Join");
        }

        // Método para actualizar todos los datos a la vez
        public void UpdateData(string serverName, string mode, string map, int currentPlayers, int maxPlayers, int pingValue, Sprite mapIcon)
        {
            // Textos básicos
            _nameLabel.text = serverName;
            _gameModeLabel.text = mode;
            _mapNameLabel.text = $"Map: {map}";
            _playersLabel.text = $"{currentPlayers} / {maxPlayers}";

            // Actualizar Ping con color dinámico
            _pingLabel.text = $"{pingValue}ms";
            _pingLabel.style.color = GetPingColor(pingValue);

            // Actualizar Icono (si usas Sprites)
            if (mapIcon != null)
            {
                _icon.style.backgroundImage = new StyleBackground(mapIcon);
            }

            // Configurar el botón (puedes pasar un callback aquí)
            _joinButton.clicked += () => {
                Debug.Log($"Intentando unir al servidor: {serverName}");
                // Lógica de Steam para unirse aquí
            };
        }

        // Lógica visual extra: Color del ping según latencia
        private Color GetPingColor(int ping)
        {
            if (ping < 80) return Color.green;      // Buena conexión
            if (ping < 150) return Color.yellow;    // Conexión regular
            return new Color(1f, 0.3f, 0.3f);       // Conexión mala (Rojo suave)
        }
    }
}