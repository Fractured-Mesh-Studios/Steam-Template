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
            StartCoroutine(OnEnableCouroutine());
        }

        private IEnumerator OnEnableCouroutine()
        {
            yield return new WaitForSecondsRealtime(0.1f);

            nameLabel = root.Q<Label>("SteamName");
            friendsLabel = root.Q<Label>("SteamFriends");
            levelLabel = root.Q<Label>("SteamLevel");
            avatarElement = root.Q<VisualElement>("SteamAvatar");
            xpFill = root.Q<VisualElement>("XPFill");

            // 2. Cargar datos si Steam está activo
            if (SteamManager.initialized)
            {
                UpdateSteamData();
            }
            else
            {
                Debug.LogWarning("Steamworks no está inicializado.");
                nameLabel.text = "OFFLINE MODE";
                friendsLabel.text = "0 FRIENDS ONLINE";
                levelLabel.text = "1";
                xpFill.style.width = Length.Percent(100);
                avatarElement.style.backgroundImage = new StyleBackground(defaultAvatar);
            }
        }

        private void UpdateSteamData()
        {
            // Obtener nombre del usuario
            string personaName = SteamFriends.GetPersonaName();
            nameLabel.text = personaName.ToUpper();

            // Obtener nivel de Steam (Requiere llamar a la API de Steam)
            int level = SteamUser.GetPlayerSteamLevel();
            if (levelLabel != null) levelLabel.text = level.ToString();

            // Obtener amigos online
            int friendCount = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            int onlineFriends = 0;
            for (int i = 0; i < friendCount; i++)
            {
                CSteamID friendId = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                if (SteamFriends.GetFriendPersonaState(friendId) != EPersonaState.k_EPersonaStateOffline)
                    onlineFriends++;
            }
            friendsLabel.text = $"{onlineFriends} FRIENDS ONLINE";

            // Cargar Avatar
            StartCoroutine(FetchSteamAvatar());

            // Ejemplo de XP: lo ideal es que esto venga de tu propia base de datos
            // Aquí lo seteamos al 65% como prueba
            if (xpFill != null) xpFill.style.width = Length.Percent(65);
        }

        private IEnumerator FetchSteamAvatar()
        {
            // Obtener el handle de la imagen (medium o large)
            int iImage = SteamFriends.GetMediumFriendAvatar(SteamUser.GetSteamID());

            // Esperar a que Steam procese la imagen
            while (iImage == -1) yield return null;

            uint width, height;
            if (SteamUtils.GetImageSize(iImage, out width, out height))
            {
                byte[] imageRGBA = new byte[width * height * 4];
                if (SteamUtils.GetImageRGBA(iImage, imageRGBA, (int)(width * height * 4)))
                {
                    Texture2D texture = new Texture2D((int)width, (int)height, TextureFormat.RGBA32, false);
                    texture.LoadRawTextureData(imageRGBA);

                    // Flip vertical porque la textura de Steam viene invertida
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