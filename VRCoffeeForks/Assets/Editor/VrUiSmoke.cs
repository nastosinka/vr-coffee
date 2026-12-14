using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VRCoffee.UI;

[InitializeOnLoad]
public static class VrUiSmoke
{
    static VrUiSmoke() { EditorApplication.delayCall+=Request; EditorApplication.playModeStateChanged+=Changed; }
    static void Request()
    {
        if(!File.Exists("Library/VrUi32.test"))return;
        if(EditorApplication.isUpdating || EditorApplication.isCompiling || File.Exists("Library/VrUi32.setup")){EditorApplication.delayCall+=Request;return;}
        File.Delete("Library/VrUi32.test");Run();
    }
    [MenuItem("Tools/Coffee/Test XR UI (#32)")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Save scene changes before testing.");
        SessionState.SetString("VrUi32.Scene",SceneManager.GetActiveScene().path);
        SessionState.SetBool("VrUi32.Test",true);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");EditorApplication.EnterPlaymode();
    }
    static void Changed(PlayModeStateChange state)
    {
        if(!SessionState.GetBool("VrUi32.Test",false))return;
        if(state==PlayModeStateChange.EnteredPlayMode)new GameObject("XR UI integration test").AddComponent<VrUiSmokeDriver>();
        if(state==PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool("VrUi32.Test",false);
            string previous=SessionState.GetString("VrUi32.Scene","");if(File.Exists(previous))EditorSceneManager.OpenScene(previous);
        }
    }
}
public sealed class VrUiSmokeDriver : MonoBehaviour, IUIInteractor
{
    Vector3 from,to;
    bool pressed;
    XRUIInputModule module;
    bool hadMusic;
    float savedMusic;
    void Awake() { hadMusic=PlayerPrefs.HasKey("Coffee.MusicVolume");savedMusic=PlayerPrefs.GetFloat("Coffee.MusicVolume",1); }
    void OnDestroy() { if(hadMusic)PlayerPrefs.SetFloat("Coffee.MusicVolume",savedMusic);else PlayerPrefs.DeleteKey("Coffee.MusicVolume");PlayerPrefs.Save(); }
    readonly List<string> checks=new List<string>();
    const string Report="Library/VrUi32-test.txt";
    public void UpdateUIModel(ref TrackedDeviceModel model)
    {
        model.position=from;model.orientation=Quaternion.LookRotation((to-from).normalized);
        model.raycastPoints=new List<Vector3>{from,to+(to-from).normalized*.05f};
        model.raycastLayerMask=~0;model.select=pressed;model.interactionType=UIInteractionType.Ray;
    }
    public bool TryGetUIModel(out TrackedDeviceModel model)
    { if(module)return module.GetTrackedDeviceModel(this,out model);model=default;return false; }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        var stack=new Stack<IEnumerator>();stack.Push(Check());
        bool failed=false;
        while(stack.Count>0)
        {
            object current=null;bool moved=false;
            try{moved=stack.Peek().MoveNext();if(moved)current=stack.Peek().Current;}
            catch(Exception e){checks.Add("FAIL: "+e);failed=true;break;}
            if(!moved){stack.Pop();continue;}
            if(current is IEnumerator nested)stack.Push(nested);else yield return null;
        }
        if(module)module.UnregisterInteractor(this);
        File.WriteAllText(Report,(failed?"FAIL":"PASS")+"\n"+string.Join("\n",checks)+"\nPhysical headset/controller test: NOT RUN. XR loader is not configured in current project.\n");
        Debug.Log("Coffee #32 XR input test: "+(failed?"FAIL":"PASS"));
        EditorApplication.ExitPlaymode();
    }
    IEnumerator Frames(int count=12){for(int i=0;i<count;i++)yield return null;}
    void Require(bool pass,string message){if(!pass)throw new Exception(message);checks.Add(message);}
    void CheckCanvas()
    {
        Canvas.ForceUpdateCanvases();
        var adapter=FindFirstObjectByType<VrUiCanvas>();
        var canvas=adapter ? adapter.GetComponent<Canvas>() : null;
        Require(canvas && canvas.renderMode==RenderMode.WorldSpace,"Canvas uses World Space");
        Require(canvas.worldCamera && canvas.worldCamera.enabled,"Canvas uses active XR camera");
        Require(canvas.GetComponent<TrackedDeviceGraphicRaycaster>(),"TrackedDeviceGraphicRaycaster present");
        Require(Mathf.Abs(((RectTransform)canvas.transform).rect.width*canvas.transform.lossyScale.x-1.5f)<.01f,"Panel width is 1.5 metres");
        module=EventSystem.current.GetComponent<XRUIInputModule>();
        Require(module && module.enabled && module.enableXRInput,"XR UI input enabled");
        Require(EventSystem.current.GetComponents<BaseInputModule>().Length>0,"EventSystem exists");
        foreach(var other in EventSystem.current.GetComponents<BaseInputModule>())Require(other==module || !other.enabled,"No competing active input modules");
    }
    IEnumerator Click(string name)
    {
        module=EventSystem.current.GetComponent<XRUIInputModule>();module.RegisterInteractor(this);
        var obj=GameObject.Find(name);Require(obj,"Target exists: "+name);
        var rect=obj.GetComponent<RectTransform>();to=rect.TransformPoint(rect.rect.center);
        from=FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>().Camera.transform.position;
        pressed=false;yield return Frames(6);
        Require(module.GetTrackedDeviceModel(this,out var model) && model.currentRaycast.isValid,"XR ray hits UI: "+name);
        Require(ExecuteEvents.GetEventHandler<IPointerDownHandler>(model.currentRaycast.gameObject)==obj,"XR ray hits correct button: "+name);
        pressed=true;yield return Frames(4);pressed=false;yield return Frames(12);
    }
    IEnumerator Check()
    {
        yield return Frames(30);CheckCanvas();ScreenCapture.CaptureScreenshot("Library/VrUi32-menu.png");yield return Frames(8);yield return Click("Settings");
        Require(SceneManager.GetActiveScene().name=="Settings","XR press opens Settings");CheckCanvas();
        yield return Click("Music");Require(Mathf.Abs(ShiftScreenController.MusicVolume-.5f)<.1f,"XR input adjusts slider");
        yield return Click("MainMenu");Require(SceneManager.GetActiveScene().name=="MainMenu","XR press returns to menu");
        yield return Click("StartShift");Require(SceneManager.GetActiveScene().name=="SampleScene","XR press starts shift");
        var session=FindFirstObjectByType<GameSessionManager>();if(session)session.enabled=false; // isolate UI from the ten-second test shift
        yield return Frames(20);CheckCanvas();
        var hud=GameplayHud.Instance;Require(hud,"HUD is spawned in the coffee scene");
        hud.SetOrder("Латте «Кожа убийцы»","Чизкейк");hud.SetCoins(67);hud.SetRemainingTime(83);
        Require(hud.coinsText.text=="67" && hud.timerText.text=="1:23","Live HUD bindings preserved");
        yield return Frames(8);ScreenCapture.CaptureScreenshot("Library/VrUi32-hud.png");yield return Frames(8);
        yield return Click("OpenRecipeBook");Require(hud.recipePanel.activeSelf,"XR press opens recipe book");
        ScreenCapture.CaptureScreenshot("Library/VrUi32-book.png");yield return Frames(8);
        yield return Click("NextPage");Require(hud.pageText.text=="2/5","XR press turns page");
        yield return Click("PreviousPage");Require(hud.pageText.text=="1/5","XR press turns page back");
        yield return Click("CloseBook");Require(!hud.recipePanel.activeSelf && Time.timeScale==1,"XR press closes book and resumes");
        yield return Click("OpenSettings");Require(hud.settingsPanel.activeSelf,"XR press opens pause settings");
        yield return Click("ResumeGame");Require(!hud.settingsPanel.activeSelf,"XR press resumes game");
        ShiftScreenController.SetResults(67,10,2);SceneManager.LoadScene("ShiftResults");yield return Frames(20);CheckCanvas();
        yield return Click("RepeatShift");Require(SceneManager.GetActiveScene().name=="SampleScene","XR press repeats shift");
    }
}
