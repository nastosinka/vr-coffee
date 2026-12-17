using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using VRCoffee.UI;

// Creates normal, editable Unity scene objects with persistent button callbacks.
[InitializeOnLoad]
public static class ShiftScreensBuilder
{
    const string Root = "Assets/UI/Figma/";
    const string Receipt = "Library/ShiftScreens22.ready";
    static readonly Color Cream = new Color32(232,222,208,255);
    static readonly Color Card = new Color32(59,81,73,255);
    static ShiftScreensBuilder() { EditorApplication.delayCall += FirstImport; }
    static void FirstImport()
    {
        if (File.Exists(Receipt) || (File.Exists("Assets/Scenes/ShiftResults.unity") && File.Exists("Assets/Scenes/Settings.unity")) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        { EditorApplication.delayCall += FirstImport; return; }
        if (Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
            .Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
        { Debug.LogWarning("Save your scene, then use Tools/Coffee/Build shift screens (#22)."); return; }
        Build();
    }
    [MenuItem("Tools/Coffee/Build shift screens (#22)")]
    public static void Build()
    {
        AssetDatabase.Refresh();
        foreach (string path in AssetDatabase.FindAssets("t:Texture2D", new[]{"Assets/UI/Figma"}).Select(AssetDatabase.GUIDToAssetPath))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        Create("MainMenu", "Главное меню", (parent, controller) => {
            Button(parent,"StartShift",545,325,350,100,controller.StartShift);
            Button(parent,"Settings",545,473,350,100,controller.OpenSettings);
            Button(parent,"Quit",545,621,350,100,controller.Quit);
        });
        Create("ShiftResults", "Экран результатов смены", (parent, controller) => {
            var so = new SerializedObject(controller);
            so.FindProperty("coinsText").objectReferenceValue = Number(parent,"Coins",337,335,220,72);
            so.FindProperty("ordersText").objectReferenceValue = Number(parent,"Orders",610,335,220,72);
            so.FindProperty("mistakesText").objectReferenceValue = Number(parent,"Mistakes",883,335,220,72);
            so.ApplyModifiedPropertiesWithoutUndo();
            Button(parent,"RepeatShift",600,551,239,73,controller.StartShift);
            Button(parent,"MainMenu",600,655,239,73,controller.MainMenu);
        });
        Create("Settings", "Настройки", (parent, controller) => {
            var so = new SerializedObject(controller);
            so.FindProperty("musicSlider").objectReferenceValue = Volume(parent,"Music",399,controller.ChangeMusic);
            so.FindProperty("effectsSlider").objectReferenceValue = Volume(parent,"Effects",471,controller.ChangeEffects);
            so.FindProperty("musicValue").objectReferenceValue = Number(parent,"MusicPercent",1030,391,88,44,30);
            so.FindProperty("effectsValue").objectReferenceValue = Number(parent,"EffectsPercent",1030,463,88,44,30);
            so.ApplyModifiedPropertiesWithoutUndo();
            Button(parent,"MainMenu",320,595,239,73,controller.MainMenu);
            // There is no active gameplay session when settings are opened from MainMenu.
            var backLabel = Number(parent,"BackLabel",891,607,218,48,24);
            backLabel.transform.parent.GetComponent<Image>().color = new Color32(196,171,132,255);
            backLabel.color = new Color32(16,27,25,255);
            backLabel.text = "Назад";
            Button(parent,"ReturnToMenu",881,595,239,73,controller.CloseSettings);
        });
        var paths = new[]{"Assets/Scenes/MainMenu.unity", "Assets/Scenes/SampleScene.unity", "Assets/Scenes/ShiftResults.unity", "Assets/Scenes/Settings.unity"};
        EditorBuildSettings.scenes = paths.Select(p=>new EditorBuildSettingsScene(p,true))
            .Concat(EditorBuildSettings.scenes.Where(s=>!paths.Contains(s.path))).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(paths[0]);
        Verify();
        File.WriteAllText(Receipt,"Built and verified " + DateTime.UtcNow.ToString("O"));
        Debug.Log("Coffee #22: scenes built and verified. MainMenu is ready.");
    }
    static void Create(string name,string artwork,Action<Transform,ShiftScreenController> populate)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera",typeof(Camera),typeof(AudioListener)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(16,27,25,255);
        var canvas = new GameObject("Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1440,900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var frame = Rect(canvas.transform,"DesignFrame",0,0,1440,900);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(.5f,.5f);
        frame.anchoredPosition = Vector2.zero;
        var background = Rect(frame,"FigmaArtwork",0,0,1440,900).gameObject.AddComponent<RawImage>();
        background.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root+artwork+".png");
        if (!background.texture) throw new Exception("Missing Figma artwork: "+artwork);
        background.raycastTarget = false;
        var controller = new GameObject("ScreenController").AddComponent<ShiftScreenController>();
        populate(frame,controller);
        var events = new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        events.transform.SetParent(canvas.transform,false);
        VrUiSetup.Configure(canvas.gameObject);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),"Assets/Scenes/"+name+".unity");
    }
    static RectTransform Rect(Transform parent,string name,float x,float y,float width,float height)
    {
        var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin = rect.anchorMax = new Vector2(0,1);
        rect.pivot = new Vector2(0,1);
        rect.anchoredPosition = new Vector2(x,-y);
        rect.sizeDelta = new Vector2(width,height);
        return rect;
    }
    static void Button(Transform parent,string name,float x,float y,float width,float height,UnityEngine.Events.UnityAction action)
    {
        var rect = Rect(parent,name,x,y,width,height);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = Color.clear;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        // A transparent highlight adds feedback without covering the Figma labels.
        var colors = button.colors;
        colors.normalColor = Color.clear;
        colors.highlightedColor = new Color(1,1,1,.12f);
        colors.selectedColor = new Color(1,1,1,.12f);
        colors.pressedColor = new Color(0,0,0,.2f);
        button.colors = colors;
        image.color = Color.white;
        UnityEventTools.AddPersistentListener(button.onClick,action);
    }
    static Text Number(Transform parent,string name,float x,float y,float width,float height,int size=64)
    {
        var rect = Rect(parent,name,x,y,width,height);
        var cover = rect.gameObject.AddComponent<Image>(); cover.color = Card; cover.raycastTarget = false;
        var text = Rect(rect,"Value",0,0,width,height).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.color = Cream; text.text = "0";
        text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
        return text;
    }
    static Slider Volume(Transform parent,string name,float y,UnityEngine.Events.UnityAction<float> changed)
    {
        // Cover the baked Figma slider so the thumb and value are genuinely interactive.
        var rect = Rect(parent,name,477,y,550,30);
        var image = rect.gameObject.AddComponent<Image>(); image.color = Card;
        var track = Rect(rect,"Track",0,12,550,6).gameObject.AddComponent<Image>();
        track.color = new Color32(132,161,148,255); track.raycastTarget = false;
        var area = Rect(rect,"HandleArea",15,0,520,30);
        var handle = Rect(area,"Handle",0,0,30,30);
        handle.pivot = new Vector2(.5f,.5f);
        var graphic = handle.gameObject.AddComponent<Image>(); graphic.color = Cream;
        var slider = rect.gameObject.AddComponent<Slider>();
        slider.handleRect = handle; slider.targetGraphic = graphic;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue=0; slider.maxValue=1; slider.value=1;
        UnityEventTools.AddPersistentListener(slider.onValueChanged,changed);
        return slider;
    }
    [MenuItem("Tools/Coffee/Verify shift screens (#22)")]
    public static void Verify()
    {
        string original = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        foreach(var name in new[]{"MainMenu","ShiftResults","Settings"})
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            if (buttons.Length != (name=="MainMenu"?3:2)) throw new Exception("Unexpected buttons in "+name);
            foreach(var b in buttons)
                if(b.onClick.GetPersistentEventCount()!=1 || b.onClick.GetPersistentTarget(0)==null)
                    throw new Exception("Unwired button: "+b.name);
            if (!UnityEngine.Object.FindFirstObjectByType<InputSystemUIInputModule>()) throw new Exception("Missing input module");
            if (UnityEngine.Object.FindFirstObjectByType<CanvasScaler>().referenceResolution != new Vector2(1440,900)) throw new Exception("Wrong resolution");
            if (scene.GetRootGameObjects().Any(g=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(g)>0)) throw new Exception("Missing script");
        }
        if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original);
        Debug.Log("Coffee #22: persistent button actions, scene input and UI scale verified.");
    }
}
