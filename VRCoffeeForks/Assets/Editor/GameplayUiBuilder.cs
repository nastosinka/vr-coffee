using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VRCoffee.UI;

[InitializeOnLoad]
public static class GameplayUiBuilder
{
    const string Figma="Assets/UI/Figma/";
    const string Prefab="Assets/Resources/UI/GameplayHud.prefab";
    static readonly Color Cream=new Color32(232,222,208,255), Green=new Color32(47,67,60,255), Beige=new Color32(196,171,132,255), Paper=new Color32(231,215,189,255);
    static GameplayUiBuilder() { EditorApplication.delayCall+=EnsureBuilt; }
    static void EnsureBuilt()
    {
        if(File.Exists(Prefab) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall+=EnsureBuilt; return; }
        Build();
    }
    [MenuItem("Tools/Coffee/Build gameplay UI (#23)")]
    public static void Build()
    {
        foreach(var path in AssetDatabase.FindAssets("t:Texture2D",new[]{Figma+"Icons"}).Select(AssetDatabase.GUIDToAssetPath))
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite; importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false; importer.alphaIsTransparency=true; importer.SaveAndReimport();
        }
        Directory.CreateDirectory("Assets/Resources/UI"); AssetDatabase.Refresh();
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var canvas=new GameObject("GameplayHud",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.sortingOrder=20;
        var scaler=canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1440,900); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var root=Rect(canvas.transform,"DesignFrame",0,0,1440,900);
        root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f); root.anchoredPosition=Vector2.zero;
        var controller=canvas.gameObject.AddComponent<GameplayHud>();
        var events=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)); events.transform.SetParent(canvas.transform,false);
        // Crop the real Figma HUD artwork with UVs. The 3D view remains visible between panels.
        Crop(root,"OrderCard","Окно пользователя",939,45,448,288);
        controller.drinkText=CoverText(root,"Drink",958,176,405,59,Green,24,Cream,"Ожидание заказа");
        controller.dessertText=CoverText(root,"Dessert",958,286,405,42,Green,24,Cream,"—");
        Crop(root,"CoinsCard","Окно пользователя",50,764,188,88);
        controller.coinsText=CoverText(root,"Coins",145,777,88,62,Green,44,Beige,"0");
        Crop(root,"TimeCard","Окно пользователя",1199,764,188,88);
        controller.timerText=CoverText(root,"Time",1266,777,118,62,Green,40,Beige,"0:00");
        NativeButton(root,"OpenRecipeBook",50,676,215,62,"Книга рецептов",controller.OpenRecipeBook);
        NativeButton(root,"OpenSettings",50,598,215,62,"Настройки",controller.OpenSettings);
        // The dimmer fills the actual canvas, not the fixed Figma frame.
        var dim = Rect(canvas.transform,"DimBackground",0,0,0,0);
        dim.anchorMin=Vector2.zero; dim.anchorMax=Vector2.one;
        dim.pivot=new Vector2(.5f,.5f); dim.offsetMin=dim.offsetMax=Vector2.zero;
        dim.gameObject.AddComponent<Image>().color=new Color32(0,0,0,128);
        controller.dimBackground=dim.gameObject;
        controller.dimBackground.SetActive(false);
        // Modal artwork keeps its original coordinates and is drawn above the dimmer.
        var modal=Rect(canvas.transform,"ModalFrame",0,0,1440,900);
        modal.anchorMin=modal.anchorMax=modal.pivot=new Vector2(.5f,.5f);
        modal.anchoredPosition=Vector2.zero;
        controller.recipePanel=FullArtwork(modal,"RecipeBook","RecipeBook_NoBackdrop");
        var book=controller.recipePanel.transform;
        controller.recipeTitle=CoverText(book,"RecipeTitle",395,304,300,91,new Color32(200,173,133,255),25,Green,"");
        // The source mockup contains a grey image placeholder; show the provided coffee icon here.
        var illustration=Rect(book,"RecipePicture",445,414,193,206).gameObject.AddComponent<Image>();
        illustration.preserveAspect=true; illustration.raycastTarget=false; controller.recipePicture=illustration;
        controller.buttonText=CoverText(book,"CoffeeButton",811,427,218,29,Paper,16,Green,"");
        controller.syrupText=CoverText(book,"Syrup",811,491,218,29,Paper,16,Green,"");
        controller.toppingText=CoverText(book,"Topping",811,556,218,30,Paper,16,Green,"");
        controller.buttonIcon=IngredientIcon(book,"ButtonIcon",771,410,36,36);
        controller.syrupIcon=IngredientIcon(book,"SyrupIcon",771,473,36,42);
        controller.toppingIcon=IngredientIcon(book,"ToppingIcon",767,535,42,42);
        controller.pageText=CoverText(book,"PageNumber",683,691,74,35,Green,24,Cream,"1/5");
        HitButton(book,"PreviousPage",377,627,61,55,controller.PreviousRecipe);
        HitButton(book,"NextPage",1004,627,61,55,controller.NextRecipe);
        HitButton(book,"CloseBook",1100,170,63,58,controller.ClosePanels);
        controller.recipes=new[]{
            Recipe("Латте «Кожа убийцы»","Жёлтая (латте)","Мята","Блёстки","latte_yellow","syrup_mint_blue","glitter"),
            Recipe("Капучино «Сумерки»","Коричневая (капучино)","Яблоко","Полевые цветы","cappuccino_brown","syrup_apple_green","wildflowers"),
            Recipe("Любимый напиток Беллы","Розовая (раф)","Лаванда","Блёстки","raf_pink","syrup_lavender_purple","glitter"),
            Recipe("Любимый напиток Джейкоба","Синяя (американо)","Не используется","Кокосовая стружка","americano_blue",null,"coconut"),
            Recipe("Любимый напиток Чарли","Чёрная (эспрессо)","Не используется","Не используется","espresso_red",null,null)
        };
        controller.settingsPanel=FullArtwork(modal,"SettingsPanel","Settings_NoBackdrop");
        var settings=controller.settingsPanel.transform;
        controller.musicSlider=Volume(settings,"Music",399,controller.ChangeMusic);
        controller.effectsSlider=Volume(settings,"Effects",471,controller.ChangeEffects);
        controller.musicPercent=CoverText(settings,"MusicPercent",1030,391,88,44,new Color32(59,81,73,255),30,Cream,"100%");
        controller.effectsPercent=CoverText(settings,"EffectsPercent",1030,463,88,44,new Color32(59,81,73,255),30,Cream,"100%");
        HitButton(settings,"MainMenu",320,595,239,73,controller.MainMenu);
        HitButton(settings,"ResumeGame",881,595,239,73,controller.ClosePanels);
        controller.completedPanel=Rect(root,"OrderCompleted",50,420,380,130).gameObject;
        controller.completedPanel.AddComponent<Image>().color=Green;
        Label(controller.completedPanel.transform,"Message",12,25,356,75,"Заказ выполнен!",32,Cream);
        // Simple festive confetti accompanies the message without blocking the view or input.
        for(int i=0;i<12;i++)
        {
            var dot=Rect(controller.completedPanel.transform,"Confetti"+i,15+i*30,8+(i%3)*5,8,8).gameObject.AddComponent<Image>();
            dot.color=i%2==0?Beige:Cream; dot.raycastTarget=false;
        }
        controller.completedPanel.GetComponent<Image>().raycastTarget=false;
        controller.recipePanel.SetActive(false); controller.settingsPanel.SetActive(false); controller.completedPanel.SetActive(false);
        VrUiSetup.Configure(canvas.gameObject);
        PrefabUtility.SaveAsPrefabAsset(canvas.gameObject,Prefab);
        // Review scene for the UI only; no edits to the team's coffee shop scene.
        var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color32(16,27,25,255);
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/GameplayUiPreview.unity");
        EditorSceneManager.CloseScene(scene,true); SceneManager.SetActiveScene(previous);
        AssetDatabase.SaveAssets(); Verify();
        File.WriteAllText("Library/GameplayUi23.ready","Built and verified "+DateTime.UtcNow.ToString("O"));
        Debug.Log("Coffee #23: gameplay HUD, recipe book and settings prefab built and verified.");
    }
    static CoffeeRecipe Recipe(string title,string button,string syrup,string topping,string coffee,string syrupIcon,string toppingIcon)
        =>new CoffeeRecipe {title=title,button=button,syrup=syrup,topping=topping,buttonIcon=Icon(coffee),syrupIcon=Icon(syrupIcon),toppingIcon=Icon(toppingIcon)};
    static Sprite Icon(string name) =>name==null?null:AssetDatabase.LoadAssetAtPath<Sprite>(Figma+"Icons/"+name+".png");
    static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=new Vector2(0,1); rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,-y); rect.sizeDelta=new Vector2(w,h); return rect;
    }
    static void Crop(Transform parent,string name,string source,float x,float y,float w,float h)
    {
        var image=Rect(parent,name,x,y,w,h).gameObject.AddComponent<RawImage>();
        image.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Figma+source+".png"); image.raycastTarget=false;
        image.uvRect=new Rect(x/1440,1-(y+h)/900,w/1440,h/900);
    }
    static GameObject FullArtwork(Transform parent,string name,string source)
    {
        var obj=Rect(parent,name,0,0,1440,900).gameObject; var image=obj.AddComponent<RawImage>();
        image.texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Figma+source+".png"); image.raycastTarget=true; return obj;
    }
    static Text Label(Transform parent,string name,float x,float y,float w,float h,string value,int size,Color color)
    {
        var text=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Text>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.text=value; text.fontSize=size; text.color=color;
        text.alignment=TextAnchor.MiddleCenter; text.raycastTarget=false;
        text.resizeTextForBestFit=true; text.resizeTextMinSize=14; text.resizeTextMaxSize=size; return text;
    }
    static Text CoverText(Transform parent,string name,float x,float y,float w,float h,Color background,int size,Color color,string value)
    {
        var cover=Rect(parent,name,x,y,w,h); var image=cover.gameObject.AddComponent<Image>(); image.color=background; image.raycastTarget=false;
        return Label(cover,"Value",0,0,w,h,value,size,color);
    }
    static Image IngredientIcon(Transform parent,string name,float x,float y,float w,float h)
    {
        var rect=Rect(parent,name+"Cover",x-2,y-2,w+4,h+4); var cover=rect.gameObject.AddComponent<Image>();cover.color=Paper;cover.raycastTarget=false;
        var image=Rect(rect,name,2,2,w,h).gameObject.AddComponent<Image>(); image.preserveAspect=true;image.raycastTarget=false;return image;
    }
    static Button HitButton(Transform parent,string name,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
    {
        var rect=Rect(parent,name,x,y,w,h); var image=rect.gameObject.AddComponent<Image>(); image.color=Color.white;
        var button=rect.gameObject.AddComponent<Button>(); button.targetGraphic=image;
        var colors=button.colors;colors.normalColor=Color.clear;colors.highlightedColor=new Color(1,1,1,.12f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(0,0,0,.2f);button.colors=colors;
        UnityEventTools.AddPersistentListener(button.onClick,action);return button;
    }
    static void NativeButton(Transform parent,string name,float x,float y,float w,float h,string caption,UnityEngine.Events.UnityAction action)
    {
        var button=HitButton(parent,name,x,y,w,h,action);var colors=button.colors;colors.normalColor=Green;colors.highlightedColor=new Color32(59,81,73,255);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color32(35,54,46,255);button.colors=colors;
        Label(button.transform,"Label",4,4,w-8,h-8,caption,24,Cream);
    }
    static Slider Volume(Transform parent,string name,float y,UnityEngine.Events.UnityAction<float> action)
    {
        var rect=Rect(parent,name,477,y,550,30);rect.gameObject.AddComponent<Image>().color=new Color32(59,81,73,255);
        var track=Rect(rect,"Track",0,12,550,6).gameObject.AddComponent<Image>();track.color=Beige;track.raycastTarget=false;
        var area=Rect(rect,"HandleArea",15,0,520,30);var handle=Rect(area,"Handle",0,0,30,30);handle.pivot=new Vector2(.5f,.5f);
        var image=handle.gameObject.AddComponent<Image>();image.color=Cream;
        var slider=rect.gameObject.AddComponent<Slider>();slider.handleRect=handle;slider.targetGraphic=image;slider.minValue=0;slider.maxValue=1;slider.value=1;
        UnityEventTools.AddPersistentListener(slider.onValueChanged,action);return slider;
    }
    [MenuItem("Tools/Coffee/Verify gameplay UI (#23)")]
    public static void Verify()
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);if(!prefab)throw new Exception("HUD prefab missing");
        var hud=prefab.GetComponent<GameplayHud>();
        if(hud.recipes.Length!=5 || hud.recipes.Any(r=>string.IsNullOrEmpty(r.title)))throw new Exception("Recipe catalog invalid");
        if(!hud.drinkText || !hud.dessertText || !hud.timerText || !hud.coinsText || !hud.recipePanel || !hud.settingsPanel || !hud.completedPanel)throw new Exception("HUD bindings missing");
        foreach(var button in prefab.GetComponentsInChildren<Button>(true))
            if(button.onClick.GetPersistentEventCount()!=1 || !button.onClick.GetPersistentTarget(0))throw new Exception("Unwired HUD button: "+button.name);
        Debug.Log("Coffee #23: five recipes and all HUD references and buttons verified.");
    }
}
