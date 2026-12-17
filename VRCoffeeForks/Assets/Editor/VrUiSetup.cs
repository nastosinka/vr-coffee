using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using VRCoffee.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

[InitializeOnLoad]
public static class VrUiSetup
{
    const string Flag="Library/VrUi32.setup";
    static VrUiSetup() { EditorApplication.delayCall+=Requested; }
    static void Requested()
    {
        if(!File.Exists(Flag)) return;
        if(EditorApplication.isCompiling || EditorApplication.isUpdating) {EditorApplication.delayCall+=Requested;return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Apply();File.Delete(Flag);
    }
    [MenuItem("Tools/Coffee/Adapt UI for VR (#32)")]
    public static void Apply()
    {
        for(int i=0;i<SceneManager.sceneCount;i++)
            if(SceneManager.GetSceneAt(i).isDirty)throw new Exception("Save scene changes before adapting VR UI.");
        var previous=EditorSceneManager.GetSceneManagerSetup();
        Directory.CreateDirectory("Assets/Resources/UI");AssetDatabase.Refresh();
        // Reuse the team's configured XRI Starter rig and its input action references.
        const string rig="Assets/Resources/UI/VrUiRig.prefab";
        if(!File.Exists(rig) && !AssetDatabase.CopyAsset("Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab",rig))
            throw new Exception("Configured XR rig prefab was not found.");
        var root=PrefabUtility.LoadPrefabContents("Assets/Resources/UI/GameplayHud.prefab");
        try { Configure(root);PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/UI/GameplayHud.prefab"); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        try
        {
            foreach(var name in new[]{"MainMenu","Settings","ShiftResults","GameplayUiPreview"})
            {
                string path="Assets/Scenes/"+name+".unity";if(!File.Exists(path))continue;
                var scene=EditorSceneManager.OpenScene(path);
                foreach(var obj in scene.GetRootGameObjects())Configure(obj);
                EditorSceneManager.SaveScene(scene);
            }
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
        AssetDatabase.SaveAssets();
        File.WriteAllText("Library/VrUi32.ready","World-space UI and XRI input configured.");
        Debug.Log("Coffee #32: VR canvases and XR input configured. Headset test still required.");
    }
    public static void Configure(GameObject root)
    {
        foreach(var canvas in root.GetComponentsInChildren<Canvas>(true)) VrUiCanvas.Configure(canvas);
        foreach(var events in root.GetComponentsInChildren<EventSystem>(true))
        {
            foreach(var module in events.GetComponents<BaseInputModule>())
                if(!(module is XRUIInputModule)) module.enabled=false;
            var xr=events.GetComponent<XRUIInputModule>();
            if(!xr)xr=events.gameObject.AddComponent<XRUIInputModule>();xr.enableXRInput=true;
        }
    }
}
