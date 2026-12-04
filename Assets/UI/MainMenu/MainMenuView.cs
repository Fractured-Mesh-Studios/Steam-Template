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
        [Header("Config")]
        [SerializeField] private string multiplayerName = "Start";
        [SerializeField] private string singleplayerName = "Lobby";

        [SerializeField][USSClassSelector] private string className = "none";

        public override void OnEnableSafe()
        {
            GetElement<Button>("PlayButton").clicked += OnPlayClicked;
            GetElement<Button>("MultiplayerButton").clicked += OnMultiplayerClicked;
            GetElement<Button>("OptionsButton").clicked += OnOptionsClicked;
            GetElement<Button>("ExitButton").clicked += OnExitClicked;

            var contextMenu = new ContextManipulator("Open", "Default");
            contextMenu.OnClick.AddListener((evt) =>
            {
                DebugClient.Log("Open Clicked");
            });

            //
            var contextMenu1 = new ContextManipulator("Close", "Default");
            contextMenu1.OnClick.AddListener((evt) =>
            {
                DebugClient.Log("Close Clicked");
            });

            //
            var contextMenu2 = new ContextManipulator("Say Hello", "Default");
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

            notification.ShowNotification("Starting", "New game is about to start", 2);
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
            popup.Show("Exit Game", "Are you sure you want to exit?", () =>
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
