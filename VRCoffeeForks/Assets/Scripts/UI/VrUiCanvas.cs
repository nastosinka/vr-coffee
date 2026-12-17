using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VRCoffee.UI
{
    // One stationary, eye-level world-space panel. No continuous head locking or wrist UI.
    [RequireComponent(typeof(Canvas))]
    public sealed class VrUiCanvas : MonoBehaviour
    {
        [SerializeField, Min(.5f)] float distance = 1.5f;
        [SerializeField, Min(.5f)] float width = 1.5f;
        [SerializeField] float verticalOffset;
        Camera view;
        public static void Configure(Canvas canvas)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.sizeDelta = new Vector2(1440,900);
            rect.pivot = new Vector2(.5f,.5f);
            rect.localScale = Vector3.one * (1.5f/1440f);
            var scaler = canvas.GetComponent<CanvasScaler>();
            if(scaler) { scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.dynamicPixelsPerUnit = 2; }
            var raycaster = canvas.GetComponent<TrackedDeviceGraphicRaycaster>();
            if(!raycaster) raycaster = canvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            raycaster.checkFor3DOcclusion = true;
            var adapter = canvas.GetComponent<VrUiCanvas>();
            if(!adapter) adapter = canvas.gameObject.AddComponent<VrUiCanvas>();
            adapter.verticalOffset = canvas.GetComponent<GameplayHud>() ? .35f : 0f;
        }
        IEnumerator Start()
        {
            Configure(GetComponent<Canvas>());
            EnsureRig(); EnsureInput();
            // Let the rig initialize its camera height before placing the panel.
            yield return null;
            Recenter();
        }
        static void EnsureRig()
        {
            var origin = FindFirstObjectByType<XROrigin>();
            if(!origin)
            {
                var prefab = Resources.Load<GameObject>("UI/VrUiRig");
                if(!prefab) { Debug.LogError("VR UI rig is missing. Run Tools/Coffee/Adapt UI for VR (#32)."); return; }
                var oldCamera = Camera.main;
                origin = Instantiate(prefab).GetComponent<XROrigin>();
                origin.name = "04_UI_XROrigin";
                if(oldCamera && origin.Camera)
                {
                    origin.transform.position += oldCamera.transform.position - origin.Camera.transform.position;
                    origin.Camera.clearFlags = oldCamera.clearFlags;
                    origin.Camera.backgroundColor = oldCamera.backgroundColor;
                }
            }
            if(!origin.Camera) return;
            // Avoid two Main Cameras/audio listeners competing after scene transitions.
            foreach(var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if(camera != origin.Camera && camera.CompareTag("MainCamera"))
                { camera.enabled = false; var audio = camera.GetComponent<AudioListener>(); if(audio) audio.enabled = false; }
            foreach(var ray in FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None)) ray.enableUIInteraction = true;
            foreach(var ray in FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None)) ray.enableUIInteraction = true;
        }
        public static void EnsureInput()
        {
            var events = EventSystem.current;
            if(!events) events = new GameObject("EventSystem").AddComponent<EventSystem>();
            foreach(var module in events.GetComponents<BaseInputModule>())
                if(!(module is XRUIInputModule)) module.enabled = false;
            var xr = events.GetComponent<XRUIInputModule>();
            if(!xr) xr = events.gameObject.AddComponent<XRUIInputModule>();
            xr.enabled = true; xr.enableXRInput = true; xr.enableMouseInput = true;
            xr.enableBuiltinActionsAsFallback = true;
        }
        [ContextMenu("Place UI in front of player")]
        public void Recenter()
        {
            var origin = FindFirstObjectByType<XROrigin>();
            view = origin && origin.Camera ? origin.Camera : Camera.main;
            if(!view) return;
            var forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            if(forward.sqrMagnitude < .01f) forward = Vector3.forward;
            transform.SetPositionAndRotation(view.transform.position + forward*distance + Vector3.up*verticalOffset, Quaternion.LookRotation(forward,Vector3.up));
            transform.localScale = Vector3.one * (width/1440f);
            GetComponent<Canvas>().worldCamera = view;
        }
    }
}
