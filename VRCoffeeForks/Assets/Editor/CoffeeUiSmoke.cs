using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VRCoffee.UI;

// Opt-in Play Mode integration check. It does not modify or save gameplay scenes.
[InitializeOnLoad]
public static class CoffeeUiSmoke
{
    const string Request="Library/CoffeeUiSmoke.request", State="CoffeeUiSmoke.State";
    static double next, deadline;
    static Action afterCapture;
    static string pendingCapture;
    static CoffeeUiSmoke() { EditorApplication.update+=Tick; EditorApplication.delayCall+=CheckRequest; }
    static void CheckRequest()
    {
        if(!File.Exists(Request) || SessionState.GetInt(State,0)!=0) return;
        if(EditorApplication.isUpdating || EditorApplication.isCompiling) { EditorApplication.delayCall+=CheckRequest;return; }
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        SessionState.SetString("CoffeeUiSmoke.Output",File.ReadAllText(Request).Trim());
        File.Delete(Request); GameplayUiBuilder.Build(); ShiftScreensBuilder.Verify(); Begin();
    }
    [MenuItem("Tools/Coffee/Run UI smoke check (#22, #23)")]
    public static void Run()
    {
        SessionState.SetString("CoffeeUiSmoke.Output",Path.GetFullPath("Library/CoffeeUiQA")); Begin();
    }
    static void Begin()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before testing.");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save modified scenes before testing.");
        Directory.CreateDirectory(Output);
        foreach(string key in new[]{"Music","Effects"})
        {
            string name="Coffee."+key+"Volume";
            SessionState.SetBool("CoffeeUiSmoke.Has"+key,PlayerPrefs.HasKey(name));
            SessionState.SetFloat("CoffeeUiSmoke."+key,PlayerPrefs.GetFloat(name,1));
        }
        SessionState.SetString("CoffeeUiSmoke.Error","");
        SessionState.SetInt(State,1);
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        EditorApplication.EnterPlaymode();
    }
    static string Output=>SessionState.GetString("CoffeeUiSmoke.Output",Path.GetFullPath("Library/CoffeeUiQA"));
    static void Tick()
    {
        int state=SessionState.GetInt(State,0); if(state==0)return;
        if(deadline==0)deadline=EditorApplication.timeSinceStartup+120;
        if(EditorApplication.timeSinceStartup>deadline) { Fail(new Exception("UI test timed out at step "+state));return; }
        if(state==12 && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            foreach(string key in new[]{"Music","Effects"})
            {
                string name="Coffee."+key+"Volume";
                if(SessionState.GetBool("CoffeeUiSmoke.Has"+key,false)) PlayerPrefs.SetFloat(name,SessionState.GetFloat("CoffeeUiSmoke."+key,1));
                else PlayerPrefs.DeleteKey(name);
            }
            PlayerPrefs.Save(); EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            string error=SessionState.GetString("CoffeeUiSmoke.Error","");
            File.WriteAllText(Path.Combine(Output,"ui-check.txt"),error==""?
                "PASS\nMainMenu > Settings > MainMenu > SampleScene\nHUD loads automatically in SampleScene\nOrder, coins and timer setters update UI\nFive recipe pages; wrap in both directions\nBook and settings restore pause state\nOrder completion feedback\nShift results display 67 coins, 10 orders, 2 mistakes\nResults > MainMenu; RepeatShift > SampleScene\nAudio preferences restored\nHeadset and VR controller interaction not tested\n":"FAIL\n"+error);
            SessionState.SetInt(State,0); deadline=0;
            Debug.Log(error==""?"Coffee UI smoke check PASS":"Coffee UI smoke check FAIL: "+error);return;
        }
        if(afterCapture!=null)
        {
            if(!File.Exists(pendingCapture))return;
            var action=afterCapture;afterCapture=null;action();next=EditorApplication.timeSinceStartup+1;return;
        }
        if(!EditorApplication.isPlaying || EditorApplication.timeSinceStartup<next)return;
        next=EditorApplication.timeSinceStartup+1;
        try
        {
            string scene=SceneManager.GetActiveScene().name;
            switch(state)
            {
                case 1:
                    Require(scene=="MainMenu","initial scene"); Capture("main-menu.png",()=>Click("Settings"));break;
                case 2:
                    Require(scene=="Settings","settings navigation");
                    GameObject.Find("Music").GetComponent<Slider>().value=.25f;
                    Require(Mathf.Abs(ShiftScreenController.MusicVolume-.25f)<.01f,"music preference");Click("MainMenu");break;
                case 3: Require(scene=="MainMenu","settings return");Click("StartShift");break;
                case 4:
                    Require(scene=="SampleScene","start shift");var hud=GameplayHud.Instance;Require(hud!=null,"HUD bootstrap");
                    hud.SetOrder("Латте «Кожа убийцы»","Чизкейк");hud.SetCoins(67);hud.SetRemainingTime(83);
                    Require(hud.drinkText.text=="Латте «Кожа убийцы»" && hud.coinsText.text=="67" && hud.timerText.text=="1:23","HUD data");break;
                case 5: Capture("gameplay-hud.png",()=>GameplayHud.Instance.OpenRecipeBook());break;
                case 6:
                    var book=GameplayHud.Instance;Require(book.recipePanel.activeSelf && Time.timeScale==0,"book pause");
                    Require(book.recipes.Length==5,"recipe count");
                    for(int i=0;i<5;i++)book.NextRecipe();Require(book.pageText.text=="1/5","forward wrap");
                    book.PreviousRecipe();Require(book.pageText.text=="5/5","backward wrap");book.NextRecipe();break;
                case 7:
                    Capture("recipe-book.png",()=>{
                        GameplayHud.Instance.ClosePanels();Require(Time.timeScale==1,"book resume");
                        GameplayHud.Instance.OpenSettings();Require(Time.timeScale==0,"settings pause");GameplayHud.Instance.ClosePanels();Require(Time.timeScale==1,"settings resume");
                        GameplayHud.Instance.ShowOrderCompleted();Require(GameplayHud.Instance.completedPanel.activeSelf,"completion feedback");
                    });break;
                case 8:
                    Capture("order-completed.png",()=>{ShiftScreenController.SetResults(67,10,2);SceneManager.LoadScene("ShiftResults");});break;
                case 9:
                    Require(scene=="ShiftResults","results scene");
                    Require(GameObject.Find("Coins").GetComponentInChildren<Text>().text=="67","result coins");
                    Require(GameObject.Find("Orders").GetComponentInChildren<Text>().text=="10","result orders");
                    Require(GameObject.Find("Mistakes").GetComponentInChildren<Text>().text=="2","result mistakes");Capture("shift-results.png",()=>Click("MainMenu"));break;
                case 10: Require(scene=="MainMenu","results return");SceneManager.LoadScene("ShiftResults");break;
                case 11: Click("RepeatShift");break;
                case 13: Require(scene=="SampleScene","repeat shift");SessionState.SetInt(State,12);EditorApplication.ExitPlaymode();return;
            }
            SessionState.SetInt(State,state==11?13:state+1);
        }
        catch(Exception e) { Fail(e); }
    }
    static void Click(string name) { var obj=GameObject.Find(name);Require(obj!=null,"button "+name);obj.GetComponent<Button>().onClick.Invoke(); }
    static void Require(bool condition,string reason) { if(!condition)throw new Exception("UI check failed: "+reason); }
    static void Capture(string name,Action after)
    {
        pendingCapture=Path.Combine(Output,name);if(File.Exists(pendingCapture))File.Delete(pendingCapture);
        afterCapture=()=>{try { after(); } catch(Exception e) { Fail(e); }};
        ScreenCapture.CaptureScreenshot(pendingCapture);
    }
    static void Fail(Exception error)
    {
        SessionState.SetString("CoffeeUiSmoke.Error",error.ToString());SessionState.SetInt(State,12);
        deadline=EditorApplication.timeSinceStartup+30;
        if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();
        Debug.LogException(error);
    }
}
