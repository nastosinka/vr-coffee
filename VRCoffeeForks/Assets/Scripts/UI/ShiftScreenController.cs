using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VRCoffee.UI
{
    // Screen navigation only. Gameplay decides when a shift ends.
    public sealed class ShiftScreenController : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";
        public const string CoffeeScene = "SampleScene";
        public const string ResultsScene = "ShiftResults";
        public const string SettingsScene = "Settings";
        [SerializeField] private Text coinsText;
        [SerializeField] private Text ordersText;
        [SerializeField] private Text mistakesText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider effectsSlider;
        [SerializeField] private Text musicValue;
        [SerializeField] private Text effectsValue;
        private static int coins, orders, mistakes;
        private bool loading;

        public static float MusicVolume => PlayerPrefs.GetFloat("Coffee.MusicVolume", 1f);
        public static float EffectsVolume => PlayerPrefs.GetFloat("Coffee.EffectsVolume", 1f);

        public static void SetResults(int earnedCoins, int completedOrders, int madeMistakes)
        {
            coins = Mathf.Max(0, earnedCoins);
            orders = Mathf.Max(0, completedOrders);
            mistakes = Mathf.Max(0, madeMistakes);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (coinsText) coinsText.text = coins.ToString();
            if (ordersText) ordersText.text = orders.ToString();
            if (mistakesText) mistakesText.text = mistakes.ToString();
            if (musicSlider)
            {
                musicSlider.SetValueWithoutNotify(MusicVolume);
                effectsSlider.SetValueWithoutNotify(EffectsVolume);
                UpdatePercentages();
            }
        }

        public void StartShift() { SetResults(0, 0, 0); Load(CoffeeScene); }
        public void MainMenu() => Load(MenuScene);
        public void OpenSettings() => Load(SettingsScene);
        public void CloseSettings() => Load(MenuScene); // Settings entered from the main menu.
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        public void ChangeMusic(float value)
        {
            PlayerPrefs.SetFloat("Coffee.MusicVolume", Mathf.Clamp01(value));
            UpdatePercentages();
        }
        public void ChangeEffects(float value)
        {
            PlayerPrefs.SetFloat("Coffee.EffectsVolume", Mathf.Clamp01(value));
            UpdatePercentages();
        }
        private void UpdatePercentages()
        {
            if (musicValue) musicValue.text = Mathf.RoundToInt(MusicVolume * 100) + "%";
            if (effectsValue) effectsValue.text = Mathf.RoundToInt(EffectsVolume * 100) + "%";
        }
        private void OnDisable() { if (musicSlider) PlayerPrefs.Save(); }
        private void Load(string scene)
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("Scene is missing from Build Profiles: " + scene, this);
                return;
            }
            loading = true;
            SceneManager.LoadSceneAsync(scene);
        }
    }
}
