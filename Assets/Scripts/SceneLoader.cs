using UnityEngine;
using UnityEngine.SceneManagement;

namespace SurfAndSubmerge.Scripts
{
    /// <summary>
    /// Sahne geçişleri için tek noktadan erişim: UI butonlarına doğrudan bağlanabilecek
    /// parametresiz metotlar sunar, aynı zamanda genel bir isimle de yükleme yapılabilir.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public const string MainMenu = "MainMenu";
        public const string PlayScene = "PlayScene";
        public const string ShopScene = "ShopScene";
        public const string TownScene = "TownScene";

        public void LoadMainMenu() => LoadScene(MainMenu);
        public void LoadPlayScene() => LoadScene(PlayScene);
        public void LoadShopScene() => LoadScene(ShopScene);
        public void LoadTownScene() => LoadScene(TownScene);

        public void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogWarning("[SceneLoader] Sahne adı boş olamaz.");
                return;
            }

            SceneManager.LoadScene(sceneName);
        }

        public void ReloadCurrentScene() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
