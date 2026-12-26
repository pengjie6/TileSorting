using System;
using System.Collections.Generic;
using System.ComponentModel;
using DG.Tweening;
using TheVayuputra.Core;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace JewelPuzzleGame
{
    public class PlayerInputManager : MonoBehaviour
    {

        public bool isInputBlocked
        {
            private set;
            get;
        }

        [Header("Target Camera")]
        public Camera mainCamera;
        public Camera slotCamera;
        public Camera screenshotCamera;

        public static int gridLayer { get; private set; }
        public static int slotLayer { get; private set; }
        [Header("Reset To Center")]
        [SerializeField, Range(0f, 1f)] private float showResetButtonAtPercent = 0.25f;

        [Header("Movement")]
        public float moveCameraSensitivity = 2f;
        public float dragThreshold = 10f;
        public float zoomCameraSensitivity = 2f;
        public float smoothTime = 0.05f;

        public float minCameraZoom = 5f;

        private float maxCameraZoom = 10;
        private float minCameraX = -50f;
        private float maxCameraX = 50f;
        private float minCameraY = -50f;
        private float maxCameraY = 50f;

        private Vector3 targetCameraPosition;
        private Vector3 velocityCamera;
        private float targetCameraZoom;

        private Vector2 dragStartPos;
        private Vector2 lastPointerPos;
        private bool isCameraDragging;

        float dpi => Screen.dpi > 0 ? Screen.dpi : 160f;

        public ObservableValue<bool> enableResetCameraUI = new ObservableValue<bool>(false);

        private Slider zoomSlider;
        private bool ignoreSliderCallback;
        private bool isUIDragging;
        private RenderTexture renderTexture;
        private int screenshotSize = 1024;
        private int screenshotCameraEmptySpace = 3;

        private void Awake()
        {
            targetCameraPosition = mainCamera.transform.position;
            targetCameraZoom = mainCamera.orthographicSize;

            gridLayer = LayerMask.NameToLayer("Default");
            slotLayer = LayerMask.NameToLayer("Slot");
            SetupLevelScreenshotCamera();
        }

        public void UpdateItemToGridCamera(GridItem item)
        {
            if (item == null) return;

            if (item.gameObject.layer == gridLayer) return; // ✅ already correct           
            UpdatePosAdnScaleByCamera(item.transform, slotCamera, mainCamera);
            SetLayerRecursively(item.gameObject, gridLayer);
        }
        public void UpdateItemToSlotCamera(GridItem item)
        {
            if (item == null) return;

            if (item.gameObject.layer == slotLayer) return; // ✅ already correct

            UpdatePosAdnScaleByCamera(item.transform, mainCamera, slotCamera);
            SetLayerRecursively(item.gameObject, slotLayer);
        }
        void UpdatePosAdnScaleByCamera(Transform t, Camera fromCam, Camera toCam)
        {
            Vector3 viewportPos = fromCam.WorldToViewportPoint(t.position);
            Vector3 newWorldPos = toCam.ViewportToWorldPoint(viewportPos);
            newWorldPos.z = 0f;
            t.position = newWorldPos;
            float scaleFactor = toCam.orthographicSize / fromCam.orthographicSize;
            t.localScale *= scaleFactor;
        }
        void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            for (int i = 0; i < obj.transform.childCount; i++)
            {
                SetLayerRecursively(obj.transform.GetChild(i).gameObject, layer);                
            }
        }

        public void SetInputBlocked(bool blocked)
        {
            Debug.Log("Input Blocked: " + blocked);
            isInputBlocked = blocked;
            if (zoomSlider != null)
                zoomSlider.interactable = !blocked;
        }
        public void SetSlotCamera(bool enable)
        {
            slotCamera.enabled = enable;
        }

        void Update()
        {
            if (isInputBlocked) return;

            HandleCellClick();

            HandleCameraMovement();
            HandleCameraZoom();
            ClampCameraPosition();
            ApplyCameraSmoothing();
            UpdateResetCameraObservable();
            UpdateZoomSlider();
        }
        void HandleCellClick()
        {
            if (IsPointerOverUI()) return;

            if (!TryGetPointer(out var pos, out var down, out var held, out var up))
                return;

            if (!down) return;

            Vector3 worldPos = slotCamera.ScreenToWorldPoint(pos);
            worldPos.z = 0f;
            GridCell cell = LevelManager.Instance.slotManager.GetCellFromWorldPosition(worldPos);
            if (cell != null)
            {
                LevelManager.Instance.gameplayManager.OnCellClicked(cell);
                return;
            }
            worldPos = mainCamera.ScreenToWorldPoint(pos);
            worldPos.z = 0f;
            cell = LevelManager.Instance.gridManager.GetCellFromWorldPosition(worldPos);
            if (cell != null)
            {
                LevelManager.Instance.gameplayManager.OnCellClicked(cell);
            }
        }

        private bool TryGetPointer(out Vector2 pos, out bool down, out bool held, out bool up)
        {
            pos = Vector2.zero;
            down = false;
            held = false;
            up = false;

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                var touch = Touchscreen.current.primaryTouch;
                pos = touch.position.ReadValue();
                down = touch.press.wasPressedThisFrame;
                held = touch.press.isPressed;
                up = touch.press.wasReleasedThisFrame;
                return true;
            }

            if (Mouse.current != null)
            {
                pos = Mouse.current.position.ReadValue();
                down = Mouse.current.leftButton.wasPressedThisFrame;
                held = Mouse.current.leftButton.isPressed;
                up = Mouse.current.leftButton.wasReleasedThisFrame;
                return true;
            }

            return false;
        }

        bool IsPointerOverUI()
        {
            if (isUIDragging) return true;
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        void HandleCameraMovement()
        {
            if (IsPointerOverUI()) return;

            if (!TryGetPointer(out var pos, out var down, out var held, out var up))
                return;

            if (down)
            {
                dragStartPos = pos;
                lastPointerPos = pos;
                isCameraDragging = false;
            }

            if (held)
            {
                float dist = Vector2.Distance(pos, dragStartPos);

                if (!isCameraDragging && dist >= dragThreshold)
                    isCameraDragging = true;

                if (isCameraDragging)
                {
                    Vector3 delta =
                        mainCamera.ScreenToViewportPoint(lastPointerPos) -
                        mainCamera.ScreenToViewportPoint(pos);

                    float zoomScale = mainCamera.orthographicSize * 2f;

                    Vector3 move = new Vector3(
                        delta.x * zoomScale,
                        delta.y * zoomScale,
                        0f
                    );

                    targetCameraPosition += move * moveCameraSensitivity;
                    lastPointerPos = pos;
                }
            }

            if (up)
                isCameraDragging = false;
        }

        void HandleCameraZoom()
        {
            if (IsPointerOverUI()) return;

            float zoomDelta = 0f;

            // Mouse Zoom
            if (Mouse.current != null)
                zoomDelta = Mouse.current.scroll.ReadValue().y;

            // Touch Zoom (Pinch)
            if (Touchscreen.current != null)
            {
                var activeTouches = new List<TouchControl>();

                var touches = Touchscreen.current.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    var touch = touches[i];

                    if (touch.press.isPressed)
                    {
                        activeTouches.Add(touch);
                    }
                }

                if (activeTouches.Count >= 2)
                {
                    var t0 = activeTouches[0];
                    var t1 = activeTouches[1];

                    Vector2 prev0 = t0.position.ReadValue() - t0.delta.ReadValue();
                    Vector2 prev1 = t1.position.ReadValue() - t1.delta.ReadValue();

                    float prevDist = (prev0 - prev1).magnitude;
                    float currDist = (t0.position.ReadValue() - t1.position.ReadValue()).magnitude;

                    zoomDelta = (currDist - prevDist) / dpi;

                    Debug.Log("Zooming (Touch)");
                }
            }

            // Apply Zoom
            if (Mathf.Abs(zoomDelta) > 0.0001f)
            {
                float previousZoom = targetCameraZoom;

                float zoomScale = Mathf.Clamp(targetCameraZoom, 1f, 8f);

                targetCameraZoom -= zoomDelta * zoomCameraSensitivity * zoomScale;
                targetCameraZoom = Mathf.Clamp(targetCameraZoom, minCameraZoom, maxCameraZoom);

                ZoomTowardsPoint(previousZoom);
            }
        }

        void ZoomTowardsPoint(float previousZoom)
        {
            Vector3 focusPoint = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());

            float zoomFactor = targetCameraZoom / previousZoom;
            Vector3 dir = focusPoint - targetCameraPosition;

            targetCameraPosition += dir * (1f - zoomFactor);
        }

        void ZoomFromCenter(float previousZoom)
        {
            Vector3 focusPoint = mainCamera.transform.position;

            float zoomFactor = targetCameraZoom / previousZoom;
            Vector3 dir = focusPoint - targetCameraPosition;

            targetCameraPosition += dir * (1f - zoomFactor);
        }

        void ClampCameraPosition()
        {
            float camHeight = targetCameraZoom;
            float camWidth = camHeight * mainCamera.aspect;

            targetCameraPosition.x = Mathf.Clamp(targetCameraPosition.x, minCameraX + camWidth, maxCameraX - camWidth);
            targetCameraPosition.y = Mathf.Clamp(targetCameraPosition.y, minCameraY + camHeight, maxCameraY - camHeight);
        }

        void ApplyCameraSmoothing()
        {
            mainCamera.transform.position = Vector3.SmoothDamp(
                mainCamera.transform.position,
                new Vector3(targetCameraPosition.x, targetCameraPosition.y, mainCamera.transform.position.z),
                ref velocityCamera,
                smoothTime
            );

            mainCamera.orthographicSize = Mathf.Lerp(
                mainCamera.orthographicSize,
                targetCameraZoom,
                Time.deltaTime * 10f
            );
        }

        void RecalculateMaxZoom()
        {
            float halfWidth = (maxCameraX - minCameraX) * 0.5f;
            float halfHeight = (maxCameraY - minCameraY) * 0.5f;

            float maxZoomX = halfWidth / mainCamera.aspect;
            float maxZoomY = halfHeight;

            maxCameraZoom = Mathf.Max(minCameraZoom, Mathf.Min(maxZoomX, maxZoomY));
            targetCameraZoom = Mathf.Clamp(targetCameraZoom, minCameraZoom, maxCameraZoom);
        }

#if UNITY_WEBGL
            const float emptySpaceX = 1.5f;
            const float emptySpaceY = 1.5f;
#else
        const float emptySpaceX = 1.1f;
        const float emptySpaceY = 1.25f;
#endif
        public float SetCameraLimits(int levelWidth, int levelHeight, float slotReserveArea)
        {

            float aspect = mainCamera.aspect;

            float totalWidth = levelWidth * emptySpaceX;
            float totalHeight = levelHeight * emptySpaceY;

            float halfX = totalWidth * 0.5f;
            float halfY = totalHeight * 0.5f;

            float slotCamHeight = slotCamera.orthographicSize * 2f;
            float slotRatio = slotReserveArea / slotCamHeight;

            float sizeFromWidth = halfX / aspect;

            float requiredHeight = totalHeight / (1f - slotRatio);
            float sizeFromHeight = requiredHeight * 0.5f;

            float finalSize = Mathf.Max(sizeFromWidth, sizeFromHeight);

            finalSize = Mathf.Max(finalSize, minCameraZoom + 1);

            maxCameraZoom = finalSize;

            maxCameraX = maxCameraZoom * aspect;
            minCameraX = -maxCameraX;
            maxCameraY = maxCameraZoom;
            minCameraY = -maxCameraY;

            targetCameraPosition.x = 0;
            targetCameraPosition.y = 0;
            targetCameraZoom = maxCameraZoom;
            zoomSlider.gameObject.SetActive((maxCameraZoom - minCameraZoom) > 4);

            float reservedWorldHeight = finalSize * slotRatio;
            screenshotCamera.orthographicSize = (Mathf.Max(levelWidth, levelHeight) + screenshotCameraEmptySpace) * .5f;
            screenshotCamera.transform.position = new Vector3(0, reservedWorldHeight, -10);
            return -reservedWorldHeight;
        }
        public void ResetToCenterAnimation(float animTime)
        {
            bool doBlock = false;
            if (!isInputBlocked)
            {
                doBlock = true;
                SetInputBlocked(true);
            }
            mainCamera.transform.DOKill();
            DOTween.Kill(mainCamera);

            Vector3 centerPos = new Vector3(0f, 0f, mainCamera.transform.position.z);
            Sequence seq = DOTween.Sequence();
            seq.Join(mainCamera.transform.DOMove(centerPos, animTime).SetEase(Ease.OutCubic).OnUpdate(UpdateResetCameraObservable));
            seq.Join(mainCamera.DOOrthoSize(maxCameraZoom, animTime).SetEase(Ease.OutCubic).OnUpdate(UpdateZoomSlider));
            seq.OnComplete(() =>
            {

                targetCameraPosition = centerPos;
                targetCameraZoom = maxCameraZoom;
                if (doBlock)
                {
                    SetInputBlocked(false);
                }
            });
        }
        public void ResetCameraOnLevelComplete(float animTime)
        {
            bool previousInputState = isInputBlocked;
            SetInputBlocked(true);
            mainCamera.transform.DOKill();
            DOTween.Kill(mainCamera);

            Vector3 centerPos = new Vector3(0f, 0f, mainCamera.transform.position.z);

            float zoomInValue = maxCameraZoom * .7f;
            Sequence seq = DOTween.Sequence();

            seq.Join(mainCamera.transform.DOMove(centerPos, animTime).SetEase(Ease.OutCubic).OnUpdate(() =>
                    {
                        targetCameraPosition = mainCamera.transform.position;
                    })
            );
            seq.OnComplete(() =>
            {

                targetCameraPosition = centerPos;
                targetCameraZoom = zoomInValue;
                SetInputBlocked(previousInputState);
            });
        }
        public void SetupZoomSlider(Slider slider)
        {
            zoomSlider = slider;

            zoomSlider.minValue = 0f;
            zoomSlider.maxValue = 1f;

            ignoreSliderCallback = true;
            zoomSlider.value = GetNormalizedZoom(targetCameraZoom);
            ignoreSliderCallback = false;

            zoomSlider.onValueChanged.AddListener(OnZoomSliderChanged);

            var trigger = zoomSlider.gameObject.AddComponent<EventTrigger>();
            AddEvent(trigger, EventTriggerType.PointerDown, SetIsUIDraggingTrue);
            AddEvent(trigger, EventTriggerType.PointerUp, SetIsUIDraggingFalseWithDelay);
            AddEvent(trigger, EventTriggerType.EndDrag, SetIsUIDraggingFalseWithDelay);
        }

        void AddEvent(EventTrigger trigger, EventTriggerType type, Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener((_) => action());
            trigger.triggers.Add(entry);
        }

        void SetIsUIDraggingTrue()
        {
            CancelInvoke(nameof(SetIsUIDraggingFalse));
            isUIDragging = true;
        }

        void SetIsUIDraggingFalseWithDelay()
        {
            CancelInvoke(nameof(SetIsUIDraggingFalse));
            Invoke(nameof(SetIsUIDraggingFalse), .25f);
        }

        void SetIsUIDraggingFalse()
        {
            isUIDragging = false;
        }

        void OnZoomSliderChanged(float value)
        {
            if (ignoreSliderCallback || isInputBlocked) return;

            float prev = targetCameraZoom;
            targetCameraZoom = GetZoomFromNormalized(value);
            ZoomFromCenter(prev);
        }

        void UpdateZoomSlider()
        {
            if (zoomSlider == null) return;

            ignoreSliderCallback = true;
            zoomSlider.value = GetNormalizedZoom(targetCameraZoom);
            ignoreSliderCallback = false;
        }

        float GetNormalizedZoom(float zoom)
        {
            return 1 - Mathf.InverseLerp(minCameraZoom, maxCameraZoom, zoom);
        }

        float GetZoomFromNormalized(float n)
        {
            return Mathf.Lerp(minCameraZoom, maxCameraZoom, 1 - n);
        }

        void UpdateResetCameraObservable()
        {
            bool shouldEnable = IsCameraFarFromCenter();

            if (enableResetCameraUI.Value != shouldEnable)
                enableResetCameraUI.Value = shouldEnable;
        }

        bool IsCameraFarFromCenter()
        {
            Vector2 camPos = new Vector2(targetCameraPosition.x, targetCameraPosition.y);

            float currentDist = camPos.magnitude;
            float maxDist = Mathf.Sqrt(maxCameraX * maxCameraX + maxCameraY * maxCameraY);

            if (maxDist <= 0f) return false;

            float normalized = currentDist / maxDist;
            return normalized >= showResetButtonAtPercent;
        }

        void SetupLevelScreenshotCamera()
        {
            renderTexture = new RenderTexture(screenshotSize, screenshotSize, 24);
            renderTexture.antiAliasing = 1;
            screenshotCamera.targetTexture = renderTexture;
            screenshotCamera.aspect = 1f;
            screenshotCamera.gameObject.SetActive(false);
        }
        public RenderTexture GetLevelPreviewRenderTexture()
        {
            UpdateLevelPreviewRenderTexture();
            return renderTexture;
        }
        public void UpdateLevelPreviewRenderTexture()
        {
            if (renderTexture == null) return;
            screenshotCamera.gameObject.SetActive(true);
            screenshotCamera.Render();
            screenshotCamera.gameObject.SetActive(false);
        }
        private void OnDestroy()
        {
            if (renderTexture != null)
            {
                renderTexture.Release();
                Destroy(renderTexture);
            }
        }
    }
}
