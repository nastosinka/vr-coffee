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
    public class VrUiCanvas : MonoBehaviour
    {
        [SerializeField] private float distance = 1f;
        [SerializeField] private float width = 1.2f;
        [SerializeField] private float verticalOffset = 0f;
        [SerializeField] private float wallWidth = 0.9f;

        private Camera view;
        private Transform wallAnchor;
        private RectTransform designFrame;
        private TrackedDeviceGraphicRaycaster raycaster;
        private Canvas modalCanvas;
        private CanvasGroup wallGroup;

        private IEnumerator Start()
        {
            yield return null;

            XROrigin origin =
                FindFirstObjectByType<XROrigin>();

            view = origin != null
                ? origin.Camera
                : Camera.main;

            if (view == null)
            {
                Debug.LogError("VR camera not found");
                yield break;
            }

            var anchor = GameObject.Find("HudWallAnchor");

            if (anchor != null)
                wallAnchor = anchor.transform;

            ConfigureCanvas();
            ConfigureInput();
            ConfigureWallLayout();
            CreateModalCanvas();

            SetModal(false);

            Debug.Log("VR wall HUD configured!");
        }

        private void ConfigureCanvas()
        {
            Canvas canvas = GetComponent<Canvas>();

            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = view;
            canvas.sortingOrder = 20;

            RectTransform rect = GetComponent<RectTransform>();

            rect.sizeDelta = new Vector2(1440, 900);
            rect.pivot = new Vector2(0.5f, 0.5f);

            CanvasScaler scaler = GetComponent<CanvasScaler>();

            if (scaler != null)
            {
                scaler.uiScaleMode =
                    CanvasScaler.ScaleMode.ConstantPixelSize;

                scaler.dynamicPixelsPerUnit = 2f;
            }

            raycaster =
                GetComponent<TrackedDeviceGraphicRaycaster>();

            if (raycaster == null)
            {
                raycaster = gameObject
                    .AddComponent<TrackedDeviceGraphicRaycaster>();
            }

            designFrame =
                transform.Find("DesignFrame") as RectTransform;
        }

        private void ConfigureWallLayout()
        {
            if (designFrame == null)
                return;

            designFrame.sizeDelta = new Vector2(720, 390);
            designFrame.anchoredPosition = Vector2.zero;

            Image background =
                designFrame.GetComponent<Image>();

            if (background == null)
                background = designFrame.gameObject
                    .AddComponent<Image>();

            background.color =
                new Color32(35, 54, 46, 255);

            background.raycastTarget = false;

            // Order card
            Place("OrderCard", 24, 24);
            Place("Drink", 43, 155);
            Place("Dessert", 43, 265);

            // Coins
            Place("CoinsCard", 490, 24);
            Place("Coins", 585, 37);

            // Timer
            Place("TimeCard", 490, 126);
            Place("Time", 557, 139);

            // Buttons
            Place("OpenRecipeBook", 480, 226);
            Place("OpenSettings", 480, 302);

            // Order notification
            Place("OrderCompleted", 58, 110);

            var completed =
                designFrame.Find("OrderCompleted");

            if (completed != null)
                completed.SetAsLastSibling();
        }

        private void Place(string objectName, float x, float y)
        {
            RectTransform element =
                designFrame.Find(objectName) as RectTransform;

            if (element != null)
            {
                element.anchoredPosition =
                    new Vector2(x, -y);
            }
        }

        private void CreateModalCanvas()
        {
            if (designFrame != null)
            {
                wallGroup = designFrame.GetComponent<CanvasGroup>();

                if (wallGroup == null)
                    wallGroup = designFrame.gameObject
                        .AddComponent<CanvasGroup>();
            }

            RectTransform modalFrame =
                transform.Find("ModalFrame") as RectTransform;

            if (modalFrame == null)
                return;

            GameObject modalObject = new GameObject(
                "VR Modal Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(TrackedDeviceGraphicRaycaster)
            );

            modalCanvas = modalObject.GetComponent<Canvas>();

            modalCanvas.renderMode = RenderMode.WorldSpace;
            modalCanvas.worldCamera = view;
            modalCanvas.sortingOrder = 30;

            RectTransform rect =
                modalObject.GetComponent<RectTransform>();

            rect.SetParent(view.transform, false);

            rect.sizeDelta = new Vector2(1440, 900);
            rect.pivot = new Vector2(0.5f, 0.5f);

            rect.localPosition =
                new Vector3(0f, verticalOffset, distance);

            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * (width / 1440f);

            CanvasScaler scaler =
                modalObject.GetComponent<CanvasScaler>();

            scaler.uiScaleMode =
                CanvasScaler.ScaleMode.ConstantPixelSize;

            scaler.dynamicPixelsPerUnit = 2f;

            var modalRaycaster = modalObject
                .GetComponent<TrackedDeviceGraphicRaycaster>();

            modalRaycaster.checkFor3DOcclusion = false;

            modalFrame.SetParent(rect, false);
            modalFrame.anchoredPosition = Vector2.zero;

            modalObject.SetActive(false);
        }

        public void SetModal(bool open)
        {
            if (view == null)
                return;

            RectTransform rect = GetComponent<RectTransform>();

            if (wallAnchor != null)
            {
                rect.SetParent(wallAnchor, false);

                rect.localPosition = Vector3.zero;
                rect.localRotation = Quaternion.identity;

                if (Vector3.Dot(
                    wallAnchor.forward,
                    view.transform.position -
                    wallAnchor.position) > 0f)
                {
                    rect.localRotation =
                        Quaternion.Euler(0f, 180f, 0f);
                }

                rect.localScale =
                    Vector3.one * (wallWidth / 720f);
            }

            if (designFrame != null)
                designFrame.gameObject.SetActive(true);

            if (wallGroup != null)
            {
                wallGroup.interactable = !open;
                wallGroup.blocksRaycasts = !open;
            }

            if (modalCanvas != null)
                modalCanvas.gameObject.SetActive(open);

            if (raycaster != null)
                raycaster.checkFor3DOcclusion = true;
        }
        private void ConfigureInput()
        {
            EventSystem events = EventSystem.current;

            if (events == null)
            {
                events = new GameObject("EventSystem")
                    .AddComponent<EventSystem>();
            }

            // Keep only one active EventSystem.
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
                FindObjectsByType<XRRayInteractor>(
                    FindObjectsSortMode.None))
            {
                ray.enableUIInteraction = true;
            }

            foreach (var ray in
                FindObjectsByType<NearFarInteractor>(
                    FindObjectsSortMode.None))
            {
                ray.enableUIInteraction = true;
            }
        }
    }
}