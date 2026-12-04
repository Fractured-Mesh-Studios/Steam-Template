using LoggerEngine;
using Steamworks;
using UnityEngine;

namespace UI
{
    public class SteamScript : MonoBehaviour
    {
        protected Callback<GameOverlayActivated_t> m_GameOverlayActivated;

        private void OnEnable()
        {
            if (SteamManager.initialized)
            {
                m_GameOverlayActivated = Callback<GameOverlayActivated_t>.Create(OnGameOverlayActivated);
            }
        }

        private void OnGameOverlayActivated(GameOverlayActivated_t pCallback)
        {
            if (pCallback.m_bActive != 0)
            {
                Debug.Log("Steam Overlay has been activated");
            }
            else
            {
                Debug.Log("Steam Overlay has been closed");
            }
        }

        void Start()
        {
            if (SteamManager.initialized)
            {
                string name = SteamFriends.GetPersonaName();
                DebugClient.Log(name);
            }
        }

        private void Update()
        {
            if(Input.GetKeyDown(KeyCode.Space))
            {
                SteamFriends.ActivateGameOverlay("friends");
            }
        }
    }
}
