using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VRCoffee.UI
{
    [RequireComponent(typeof(Canvas))]
    public class VrMenuCanvas : MonoBehaviour
    {
        [SerializeField] private GameObject xrRigPrefab;

        [SerializeField] private float distance = 1.6f;
        [SerializeField] private float width = 2.2f;

        private Camera view;

        private void Awake()
        {

            ConfigureInput();
            Camera oldCamera = Camera.main;

            XROrigin origin =
                FindFirstObjectByType<XROrigin>();

            if (origin == null && xrRigPrefab != null)
            {
                GameObject rig = Instantiate(xrRigPrefab);

                rig.name = "Menu XR Origin";

                origin = rig.GetComponent<XROrigin>();
            }

            if (origin == null || origin.Camera == null)
            {
                Debug.LogError("Menu XR Origin not found");
                return;
            }

            view = origin.Camera;

            // Disable movement and gravity in menus.
            Transform locomotion =
                origin.transform.Find("Locomotion");

            if (locomotion != null)
                locomotion.gameObject.SetActive(false);

            if (oldCamera != null && oldCamera != view)
            {
                view.clearFlags = oldCamera.clearFlags;
                view.backgroundColor = oldCamera.backgroundColor;

                oldCamera.gameObject.SetActive(false);
            }
        }

        private IEnumerator Start()
        {
            yield return null;

            if (view == null)
                yield break;

            ConfigureCanvas();
            ConfigureInput();

            Debug.Log("VR menu configured!");
        }

        private void ConfigureCanvas()
        {
            Canvas canvas = GetComponent<Canvas>();

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;

            RectTransform rect = GetComponent<RectTransform>();

            rect.sizeDelta = new Vector2(1440, 900);
            rect.pivot = new Vector2(0.5f, 0.5f);

            Vector3 forward = Vector3.ProjectOnPlane(
                view.transform.forward,
                Vector3.up
            ).normalized;

            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.forward;

            rect.SetPositionAndRotation(
                view.transform.position + forward * distance,
                Quaternion.LookRotation(forward, Vector3.up)
            );

            rect.localScale =
                Vector3.one * (width / 1440f);

            CanvasScaler scaler =
                GetComponent<CanvasScaler>();

            if (scaler != null)
            {
                scaler.uiScaleMode =
                    CanvasScaler.ScaleMode.ConstantPixelSize;

                scaler.dynamicPixelsPerUnit = 2f;
            }

            var raycaster =
                GetComponent<TrackedDeviceGraphicRaycaster>();

            if (raycaster == null)
            {
                raycaster = gameObject
                    .AddComponent<TrackedDeviceGraphicRaycaster>();
            }

            raycaster.checkFor3DOcclusion = false;
        }

        private void ConfigureInput()
        {
            GameObject eventObject =
                GameObject.Find("GameplayEventSystem");

            EventSystem events = eventObject != null
                ? eventObject.GetComponent<EventSystem>()
                : EventSystem.current;

            if (events == null)
            {
                events = new GameObject("GameplayEventSystem")
                    .AddComponent<EventSystem>();
            }

            foreach (var other in
                FindObjectsByType<EventSystem>(
                    FindObjectsSortMode.None))
            {
                if (other != events)
                {
                    other.enabled = false;

                    foreach (var module in
                        other.GetComponents<BaseInputModule>())
                    {
                        module.enabled = false;
                    }
                }
            }

            events.enabled = true;
            EventSystem.current = events;

            foreach (var module in
                events.GetComponents<BaseInputModule>())
            {
                if (!(module is XRUIInputModule))
                    module.enabled = false;
            }

            var xrModule =
                events.GetComponent<XRUIInputModule>();

            if (xrModule == null)
            {
                xrModule = events.gameObject
                    .AddComponent<XRUIInputModule>();
            }

            xrModule.enabled = true;
            xrModule.enableXRInput = true;
            xrModule.enableMouseInput = true;
            xrModule.enableBuiltinActionsAsFallback = true;

            foreach (var ray in
                FindObjectsByType<NearFarInteractor>(
                    FindObjectsSortMode.None))
            {
                ray.enableUIInteraction = false;
                ray.enableUIInteraction = true;

                if (ray.isActiveAndEnabled)
                {
                    xrModule.UnregisterInteractor(ray);
                    xrModule.RegisterInteractor(ray);
                }
            }

            Debug.Log("Gameplay XR input configured!");
        }
    }
}