using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VRCoffee.UI
{
    [Serializable]
    public class CoffeeRecipe
    {
        public string title, button, syrup, topping;
        public Sprite buttonIcon, syrupIcon, toppingIcon;
    }

    public sealed class GameplayHud : MonoBehaviour
    {
        public static GameplayHud Instance { get; private set; }
        public CoffeeRecipe[] recipes;
        public Text drinkText, dessertText, coinsText, timerText;
        public GameObject recipePanel, settingsPanel, completedPanel;
        public GameObject dimBackground;
        public Text recipeTitle, buttonText, syrupText, toppingText, pageText;
        public Image buttonIcon, syrupIcon, toppingIcon, recipePicture;
        public Slider musicSlider, effectsSlider;
        public Text musicPercent, effectsPercent;
        int page;
        float previousTimeScale=1f, completionUntil;
        bool modalOpen;
        CursorLockMode previousCursor;
        bool previousCursorVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Instance=null; SceneManager.sceneLoaded-=SceneLoaded; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded-=SceneLoaded;
            SceneManager.sceneLoaded+=SceneLoaded;
            Spawn(SceneManager.GetActiveScene());
        }
        static void SceneLoaded(Scene scene,LoadSceneMode mode) => Spawn(scene);
        static void Spawn(Scene scene)
        {
            if(scene.name!=ShiftScreenController.CoffeeScene || Instance) return;
            var prefab=Resources.Load<GameObject>("UI/GameplayHud");
            if(!prefab) { Debug.LogError("Missing UI/GameplayHud prefab. Run the gameplay UI builder."); return; }
            var existingEventSystem=EventSystem.current;
            var hud=Instantiate(prefab);
            hud.name="GameplayHud";
            if(existingEventSystem)
            {
                var duplicate=hud.GetComponentInChildren<EventSystem>();
                if(duplicate) Destroy(duplicate.gameObject);
            }
        }
        void Awake() { Instance=this; SetOrder(null,null); SetCoins(0); SetRemainingTime(0); }
        void Start()
        {
            recipePanel.SetActive(false); settingsPanel.SetActive(false); completedPanel.SetActive(false);
            RefreshRecipe();
        }
        void Update()
        {
            if(Keyboard.current!=null)
            {
                if(Keyboard.current.escapeKey.wasPressedThisFrame)
                { if(modalOpen) ClosePanels(); else OpenSettings(); }
                if(Keyboard.current.rKey.wasPressedThisFrame)
                { if(recipePanel.activeSelf) ClosePanels(); else OpenRecipeBook(); }
                if(recipePanel.activeSelf)
                {
                    if(Keyboard.current.leftArrowKey.wasPressedThisFrame) PreviousRecipe();
                    if(Keyboard.current.rightArrowKey.wasPressedThisFrame) NextRecipe();
                }
            }
            if(completedPanel.activeSelf && Time.unscaledTime>=completionUntil) completedPanel.SetActive(false);
        }
        public void SetOrder(string drink,string dessert)
        {
            drinkText.text=string.IsNullOrWhiteSpace(drink)?"Ожидание заказа":drink;
            dessertText.text=string.IsNullOrWhiteSpace(dessert)?"—":dessert;
        }
        public void SetCoins(int value) => coinsText.text=Mathf.Max(0,value).ToString();
        public void SetRemainingTime(float seconds)
        {
            int value=Mathf.CeilToInt(Mathf.Max(0,seconds));
            timerText.text=(value/60)+":"+(value%60).ToString("00");
        }
        // Call after gameplay accepts an order. No score or order generation happens here.
        public void ShowOrderCompleted()
        {
            completedPanel.SetActive(true); completionUntil=Time.unscaledTime+2.5f;
        }
        public void OpenRecipeBook() { OpenModal(); settingsPanel.SetActive(false); recipePanel.SetActive(true); RefreshRecipe(); }
        public void OpenSettings()
        {
            OpenModal(); recipePanel.SetActive(false); settingsPanel.SetActive(true);
            musicSlider.SetValueWithoutNotify(ShiftScreenController.MusicVolume);
            effectsSlider.SetValueWithoutNotify(ShiftScreenController.EffectsVolume);
            RefreshVolume();
        }
        void OpenModal()
        {
            if (modalOpen)
                return;

            modalOpen = true;

            var vrCanvas = GetComponent<VrUiCanvas>();

            if (vrCanvas != null)
                vrCanvas.SetModal(true);

            if (dimBackground != null)
                dimBackground.SetActive(vrCanvas == null);

            previousTimeScale = Time.timeScale;
            previousCursor = Cursor.lockState;
            previousCursorVisible = Cursor.visible;

            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        public void ClosePanels()
        {
            recipePanel.SetActive(false);
            settingsPanel.SetActive(false);

            if (dimBackground != null)
                dimBackground.SetActive(false);

            var vrCanvas = GetComponent<VrUiCanvas>();

            if (vrCanvas != null)
                vrCanvas.SetModal(false);

            RestoreGame();
        }
        void RestoreGame()
        {
            if(!modalOpen) return;
            Time.timeScale=previousTimeScale; Cursor.lockState=previousCursor; Cursor.visible=previousCursorVisible;
            modalOpen=false;
        }
        public void MainMenu() { RestoreGame(); SceneManager.LoadScene(ShiftScreenController.MenuScene); }
        public void PreviousRecipe() { if(recipes!=null && recipes.Length>0) { page=(page+recipes.Length-1)%recipes.Length; RefreshRecipe(); } }
        public void NextRecipe() { if(recipes!=null && recipes.Length>0) { page=(page+1)%recipes.Length; RefreshRecipe(); } }
        void RefreshRecipe()
        {
            if(recipes==null || recipes.Length==0) { pageText.text="0/0"; return; }
            page=Mathf.Clamp(page,0,recipes.Length-1);
            var recipe=recipes[page];
            recipeTitle.text=recipe.title; buttonText.text=recipe.button;
            syrupText.text=recipe.syrup; toppingText.text=recipe.topping;
            pageText.text=(page+1)+"/"+recipes.Length;
            SetIcon(buttonIcon,recipe.buttonIcon); SetIcon(syrupIcon,recipe.syrupIcon); SetIcon(toppingIcon,recipe.toppingIcon);
            SetIcon(recipePicture,recipe.buttonIcon);
        }
        static void SetIcon(Image image,Sprite sprite) { image.sprite=sprite; image.enabled=sprite!=null; }
        public void ChangeMusic(float value) { PlayerPrefs.SetFloat("Coffee.MusicVolume",Mathf.Clamp01(value)); RefreshVolume(); }
        public void ChangeEffects(float value) { PlayerPrefs.SetFloat("Coffee.EffectsVolume",Mathf.Clamp01(value)); RefreshVolume(); }
        void RefreshVolume()
        {
            musicPercent.text=Mathf.RoundToInt(ShiftScreenController.MusicVolume*100)+"%";
            effectsPercent.text=Mathf.RoundToInt(ShiftScreenController.EffectsVolume*100)+"%";
        }
        void OnDestroy() { RestoreGame(); if(Instance==this) Instance=null; PlayerPrefs.Save(); }
    }
}
