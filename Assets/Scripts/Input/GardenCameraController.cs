using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;


[RequireComponent(typeof(Camera))]

public class GardenCameraController : MonoBehaviour
{

    [SerializeField] private SpriteRenderer ground;
    [SerializeField] private WorldMapBounds worldBounds;
    [SerializeField] private float minSize = 3f;
    [SerializeField] private float maxSize = 14f;
    [SerializeField] private float zoomStep = 0.75f;

    private Camera viewCamera;
    private int touchId;
    private bool touchAccepted;
    private float pinchDistance;
    private Vector2 pinchCenter;

    public int DistrictAt(Vector3 point)
    {
        Bounds bounds = ground.bounds;
        return point.y >= bounds.max.y ? 1 : point.y < bounds.min.y ? 2 : 0;
    }

    public void FocusOn(Transform target)
    {
        if (target == null || !isActiveAndEnabled) return;
        Vector3 point = target.position;
        point.z = transform.position.z;
        transform.position = point;
        GetSizeLimits(out float smallest, out float largest);
        viewCamera.orthographicSize = Mathf.Lerp(smallest, largest, 0.65f);
        dragging = touchAccepted = false;
        pinchDistance = 0;
        ClampToGround();
    }
    private bool dragging;
    private Vector2 previousPointer;
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
    private PointerEventData uiPointer;
    private EventSystem pointerEventSystem;


    private void Awake()
    {
        viewCamera = GetComponent<Camera>();

        if (ground == null)
        {
            Debug.LogError(
                "Chưa gán Ground cho GardenCameraController.",
                this
            );

            enabled = false;
            return;
        }

        if (!viewCamera.orthographic)
        {
            Debug.LogError("Camera phải dùng Orthographic.", this);
            enabled = false;
        }
    }

    private void LateUpdate()
    {
        // Giới hạn góc nhìn cả khi không có chuột.
        ClampToGround();
        if (Time.timeScale <= 0f)
        {
            dragging = touchAccepted = false;
            pinchDistance = 0;
            return;
        }
        if (HandleTouch())
        {
            ClampToGround();
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        Vector2 pointer = mouse.position.ReadValue();

        bool overUI = IsPointerOverCanvasUI(pointer);

        if (mouse.rightButton.wasPressedThisFrame && !overUI)
        {
            dragging = true;
            previousPointer = pointer;
        }

        if (!mouse.rightButton.isPressed)
            dragging = false;

        if (dragging)
        {
            Vector3 previousWorld = ScreenToWorld(previousPointer);
            Vector3 currentWorld = ScreenToWorld(pointer);

            // Dịch camera để cảnh đi theo hướng kéo chuột.
            transform.position += previousWorld - currentWorld;
            previousPointer = pointer;
        }

        float scroll = mouse.scroll.ReadValue().y;

        if (!overUI && Mathf.Abs(scroll) > 0.01f)
        {
            Vector3 beforeZoom = ScreenToWorld(pointer);

            GetSizeLimits(out float smallest, out float largest);

            viewCamera.orthographicSize = Mathf.Clamp(
                viewCamera.orthographicSize
                    - Mathf.Sign(scroll) * zoomStep,
                smallest,
                largest
            );

            Vector3 afterZoom = ScreenToWorld(pointer);

            // Giữ vùng dưới con trỏ ổn định khi zoom.
            transform.position += beforeZoom - afterZoom;
        }

        ClampToGround();
    }

    private bool HandleTouch()
    {
        var screen = Touchscreen.current;
        if (screen == null) return false;
        var primary = screen.primaryTouch;
        if (!primary.press.isPressed)
        {
            touchAccepted = false;
            pinchDistance = 0;
            return false;
        }
        Vector2 pointer = primary.position.ReadValue();
        int id = primary.touchId.ReadValue();
        if (primary.press.wasPressedThisFrame || id != touchId)
        {
            touchId = id;
            touchAccepted = !IsPointerOverCanvasUI(pointer);
            previousPointer = pointer;
        }

        Vector2 second = default;
        bool twoFingers = false;
        foreach (var touch in screen.touches)
        {
            if (!touch.press.isPressed || touch.touchId.ReadValue() == id) continue;
            second = touch.position.ReadValue();
            twoFingers = !IsPointerOverCanvasUI(second);
            break;
        }
        if (touchAccepted && twoFingers)
        {
            Vector2 center = (pointer + second) * 0.5f;
            float distance = Vector2.Distance(pointer, second);
            if (pinchDistance > 1f && distance > 1f)
            {
                Vector3 anchor = ScreenToWorld(pinchCenter);
                GetSizeLimits(out float smallest, out float largest);
                viewCamera.orthographicSize = Mathf.Clamp(
                    viewCamera.orthographicSize * pinchDistance / distance, smallest, largest);
                transform.position += anchor - ScreenToWorld(center);
            }
            pinchCenter = center;
            pinchDistance = distance;
        }
        else
        {
            if (touchAccepted && pinchDistance == 0f && primary.delta.ReadValue().sqrMagnitude > 0f
                && !BuildingMoveController.TouchCameraBlocked)
                transform.position += ScreenToWorld(previousPointer) - ScreenToWorld(pointer);
            pinchDistance = 0f;
        }
        previousPointer = pointer;
        return true;
    }

    public bool IsPointerOverCanvasUI(Vector2 screenPosition)
    {
        EventSystem current = EventSystem.current;
        if (current == null) return false;
        if (uiPointer == null || pointerEventSystem != current)
        {
            pointerEventSystem = current;
            uiPointer = new PointerEventData(current);
        }
        uiPointer.Reset();
        uiPointer.position = screenPosition;
        pointerHits.Clear();
        current.RaycastAll(uiPointer, pointerHits);
        foreach (RaycastResult hit in pointerHits)
        {
            // Chỉ Canvas UI chặn camera; collider ô xây/công trình không chặn.
            if (hit.module is GraphicRaycaster) return true;
        }
        return false;
    }

    private Vector3 ScreenToWorld(Vector2 pointer)
    {
        float distance = ground.bounds.center.z - transform.position.z;

        return viewCamera.ScreenToWorldPoint(
            new Vector3(pointer.x, pointer.y, distance)
        );
    }

    private Bounds GetWorldBounds()
    {
        if (worldBounds != null && worldBounds.TryGetBounds(out Bounds bounds)) return bounds;
        return ground.bounds;
    }

    private void GetSizeLimits(out float smallest, out float largest)
    {
        Bounds bounds = GetWorldBounds();

        float fitSize = Mathf.Min(
            bounds.extents.y,
            bounds.extents.x / viewCamera.aspect
        );

        largest = Mathf.Min(maxSize, fitSize);
        smallest = Mathf.Min(minSize, largest);
    }

    private void ClampToGround()
    {
        GetSizeLimits(out float smallest, out float largest);

        viewCamera.orthographicSize = Mathf.Clamp(
            viewCamera.orthographicSize,
            smallest,
            largest
        );

        Bounds bounds = GetWorldBounds();
        float halfHeight = viewCamera.orthographicSize;
        float halfWidth = halfHeight * viewCamera.aspect;

        Vector3 position = transform.position;

        position.x = Mathf.Clamp(
            position.x,
            bounds.min.x + halfWidth,
            bounds.max.x - halfWidth
        );

        position.y = Mathf.Clamp(
            position.y,
            bounds.min.y + halfHeight,
            bounds.max.y - halfHeight
        );

        transform.position = position;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
            dragging = false;
    }

    private void OnDisable()
    {
        dragging = false;
    }
}
