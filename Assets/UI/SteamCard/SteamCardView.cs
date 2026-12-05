using UnityEngine;
using UnityEngine.UIElements;
using Steamworks;
using System.Collections;
using System.Threading.Tasks;

namespace UI
{
    public class BaseChildView : MonoBehaviour, ISwitch
    {
        public bool isEnabled => gameObject.activeInHierarchy;

        protected Child child => GetComponent<Child>();

        protected VisualElement root => child.root;

        public void Disable()
        {
            gameObject.SetActive(false);
        }

        public void Enable()
        {
            gameObject.SetActive(true);
        }
    }

    public class SteamCardView : BaseChildView
    {
        private Label nameLabel;
        private Label friendsLabel;
        private Label levelLabel;
        private VisualElement avatarElement;
        private VisualElement xpFill;

        [SerializeField] private Sprite defaultAvatar;

        private void OnEnable()
        {
            StartCoroutine(OnEnableCoroutine());
        }

        private IEnumerator OnEnableCoroutine()
        {
            yield return new WaitForSecondsRealtime(0.1f);

            nameLabel = root.Q<Label>("SteamName");
            friendsLabel = root.Q<Label>("SteamFriends");
            levelLabel = root.Q<Label>("SteamLevel");
            avatarElement = root.Q<VisualElement>("SteamAvatar");
            xpFill = root.Q<VisualElement>("XPFill");

            // Load the data if Steam is running
            if (SteamManager.initialized)
            {
                UpdateSteamData();
            }
            else
            {
                Debug.LogWarning("Steamworks is not initialized.");
                nameLabel.text = L10n.Get("MainMenu", "OFFLINE MODE");
                friendsLabel.text = L10n.Get("MainMenu", "FRIENDS ONLINE: {0}", 0);
                levelLabel.text = "1";
                xpFill.style.width = Length.Percent(100);
                avatarElement.style.backgroundImage = new StyleBackground(defaultAvatar);
            }
        }

        private void UpdateSteamData()
        {
            // Get the user name
            string personaName = SteamFriends.GetPersonaName();
            nameLabel.text = personaName.ToUpper();

            // Get the Steam level (requires a Steam API call)
            int level = SteamUser.GetPlayerSteamLevel();
            if (levelLabel != null) levelLabel.text = level.ToString();

            // Get the online friends
            int friendCount = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            int onlineFriends = 0;
            for (int i = 0; i < friendCount; i++)
            {
                CSteamID friendId = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                if (SteamFriends.GetFriendPersonaState(friendId) != EPersonaState.k_EPersonaStateOffline)
                    onlineFriends++;
            }
            friendsLabel.text = L10n.Get("MainMenu", "FRIENDS ONLINE: {0}", onlineFriends);

            // Load the avatar
            StartCoroutine(FetchSteamAvatar());

            // Sample XP: ideally this comes from your own database
            // Set to 65% here as a test
            if (xpFill != null) xpFill.style.width = Length.Percent(65);
        }

        private IEnumerator FetchSteamAvatar()
        {
            // Get the image handle (medium or large)
            int iImage = SteamFriends.GetMediumFriendAvatar(SteamUser.GetSteamID());

            // Wait until Steam processes the image
            while (iImage == -1) yield return null;

            uint width, height;
            if (SteamUtils.GetImageSize(iImage, out width, out height))
            {
                byte[] imageRGBA = new byte[width * height * 4];
                if (SteamUtils.GetImageRGBA(iImage, imageRGBA, (int)(width * height * 4)))
                {
                    Texture2D texture = new Texture2D((int)width, (int)height, TextureFormat.RGBA32, false);
                    texture.LoadRawTextureData(imageRGBA);

                    // Flip vertically because the Steam texture is upside down
                    texture = FlipTexture(texture);
                    texture.Apply();

                    avatarElement.style.backgroundImage = new StyleBackground(texture);
                }
            }
        }

        private Texture2D FlipTexture(Texture2D original)
        {
            Texture2D flipped = new Texture2D(original.width, original.height);
            int xN = original.width;
            int yN = original.height;

            for (int i = 0; i < xN; i++)
            {
                for (int j = 0; j < yN; j++)
                {
                    flipped.SetPixel(i, yN - j - 1, original.GetPixel(i, j));
                }
            }
            return flipped;
        }

    }
}