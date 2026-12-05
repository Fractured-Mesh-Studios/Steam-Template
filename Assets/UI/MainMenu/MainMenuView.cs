using LoggerEngine;
using Mirror.BouncyCastle.Asn1;
using System.Collections;
using System.Threading.Tasks;
using UI.ContextMenu;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class MainMenuView : BaseView
    {
        private const string TABLE = "MainMenu";

        [Header("Config")]
        [SerializeField] private string multiplayerName = "Start";
        [SerializeField] private string singleplayerName = "Lobby";

        [SerializeField][USSClassSelector] private string className = "none";

        public override void OnEnableSafe()
        {
            GetElement<Label>("Version").text = L10n.Get(TABLE, "VERSION {0}", Application.version);

            // The Tooltip component keeps the texts it finds when the window opens, so it has to read them again.
            root.Query().Where(e => !string.IsNullOrEmpty(e.tooltip)).ForEach(e => e.tooltip = L10n.Get(TABLE, e.tooltip));
            GetComponent<Tooltip>().OnEnableSafe();

            GetElement<Button>("PlayButton").clicked += OnPlayClicked;
            GetElement<Button>("MultiplayerButton").clicked += OnMultiplayerClicked;
            GetElement<Button>("OptionsButton").clicked += OnOptionsClicked;
            GetElement<Button>("ExitButton").clicked += OnExitClicked;

            var contextMenu = new ContextManipulator(L10n.Get(TABLE, "Open"), "Default");
            contextMenu.OnClick.AddListener((evt) =>
            {
                DebugClient.Log("Open Clicked");
            });

            //
            var contextMenu1 = new ContextManipulator(L10n.Get(TABLE, "Close"), "Default");
            contextMenu1.OnClick.AddListener((evt) =>
            {
                DebugClient.Log("Close Clicked");
            });

            //
            var contextMenu2 = new ContextManipulator(L10n.Get(TABLE, "Say Hello"), "Default");
            contextMenu2.OnClick.AddListener((evt) =>
            {
                DebugClient.Log("Say Hello Clicked");
            });

            var target = GetElement<ContextMenuTarget>();

            target.context.Add(contextMenu);
            target.context.Add(contextMenu1);
            target.context.Add(contextMenu2);

            
        }

        public override void OnDisableSafe()
        {
            GetElement<Button>("PlayButton").clicked -= OnPlayClicked;
            GetElement<Button>("MultiplayerButton").clicked -= OnMultiplayerClicked;
            GetElement<Button>("OptionsButton").clicked -= OnOptionsClicked;
            GetElement<Button>("ExitButton").clicked -= OnExitClicked;
        }

        private void OnPlayClicked()
        {
            //controller.Next();

            notification.ShowNotification(L10n.Get(TABLE, "Starting"), L10n.Get(TABLE, "New game is about to start"), 2);
        }

        private void OnMultiplayerClicked()
        {
            controller.Next("Lobby");
        }

        private async void OnOptionsClicked()
        {
            await Task.Delay(200);

            controller.Next("Options");
        }

        private void OnExitClicked()
        {
            popup.Show(L10n.Get(TABLE, "Exit Game"), L10n.Get(TABLE, "Are you sure you want to exit?"), () =>
            {
                
                #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                #else
                    Application.Quit();
                #endif
            });
        }

    }
}
