using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

[RequireComponent(typeof(RawImage))]
public class QuestMapGestureInput : MonoBehaviour,
    IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler, IPointerClickHandler
{
    public QuestMapController MapController;

    [SerializeField] float zoomSpeed = 0.12f;
    [SerializeField] float pinchZoomDivisor = 700f;
    [SerializeField] float pinchDeadZonePixels = 0.75f;
    [SerializeField] float maximumPinchZoomPerFrame = 0.05f;
    [SerializeField] float clickMaxPixels = 18f;

    RawImage rawImage;
    RectTransform rectTransform;

    Vector2 pointerDownScreen;
    bool dragging;
    Vector3 dragOriginHit;
    bool hasDragOrigin;
    bool pinchActive;
    Vector2 pinchFocusScreen;
    float lastPinchTime = -10f;

    readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    void Awake()
    {
        rawImage = GetComponent<RawImage>();
        rectTransform = transform as RectTransform;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (MapController == null || !MapController.IsMapReady)
            return;

        pointerDownScreen = eventData.position;
        dragging = true;
        hasDragOrigin = TryGetMapHit(eventData.position, out dragOriginHit);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || MapController == null || !MapController.IsMapReady || !hasDragOrigin)
            return;

        // Don't pan while pinching.
        if (Touch.activeTouches.Count >= 2)
        {
            dragging = false;
            hasDragOrigin = false;
            return;
        }

        if (!TryGetMapHit(eventData.position, out Vector3 cursorHit))
            return;

        MapController.PanByWorldHits(dragOriginHit, cursorHit);
        hasDragOrigin = TryGetMapHit(eventData.position, out dragOriginHit);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        dragging = false;
        hasDragOrigin = false;
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (MapController == null || !MapController.IsMapReady)
            return;

        float delta = eventData.scrollDelta.y;
        if (Mathf.Abs(delta) < 0.01f)
            return;

        MapController.ZoomAtScreenPoint(eventData.position, delta * zoomSpeed);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (MapController == null || !MapController.IsMapReady)
            return;

        if (Time.unscaledTime - lastPinchTime < 0.25f)
            return;

        if (Vector2.Distance(pointerDownScreen, eventData.position) > clickMaxPixels)
            return;

        MapController.TrySelectPinAtScreenPoint(eventData.position);
    }

    void OnEnable()
    {
        if (!EnhancedTouchSupport.enabled)
            EnhancedTouchSupport.Enable();
    }

    void Update()
    {
        if (MapController == null || !MapController.IsMapReady)
            return;

        if (Touch.activeTouches.Count != 2)
        {
            pinchActive = false;
            return;
        }

        Touch t0 = Touch.activeTouches[0];
        Touch t1 = Touch.activeTouches[1];

        if (!IsScreenPointOverThis(t0.screenPosition) || !IsScreenPointOverThis(t1.screenPosition))
            return;

        Vector2 prev0 = t0.screenPosition - t0.delta;
        Vector2 prev1 = t1.screenPosition - t1.delta;
        float prevDist = Vector2.Distance(prev0, prev1);
        float currDist = Vector2.Distance(t0.screenPosition, t1.screenPosition);
        if (prevDist < 1f)
            return;

        Vector2 currentMid = (t0.screenPosition + t1.screenPosition) * 0.5f;
        if (!pinchActive)
        {
            pinchActive = true;
            pinchFocusScreen = currentMid;
            dragging = false;
            hasDragOrigin = false;
        }

        lastPinchTime = Time.unscaledTime;
        float distanceDelta = currDist - prevDist;
        if (Mathf.Abs(distanceDelta) < pinchDeadZonePixels)
            return;

        float zoomDelta = Mathf.Clamp(
            distanceDelta / Mathf.Max(1f, pinchZoomDivisor),
            -maximumPinchZoomPerFrame,
            maximumPinchZoomPerFrame);

        MapController.ZoomAtScreenPoint(pinchFocusScreen, zoomDelta);
    }

    bool IsScreenPointOverThis(Vector2 screen)
    {
        if (EventSystem.current == null)
            return RectTransformUtility.RectangleContainsScreenPoint(rectTransform, screen, null);

        var eventData = new PointerEventData(EventSystem.current) { position = screen };
        uiHits.Clear();
        EventSystem.current.RaycastAll(eventData, uiHits);
        for (int i = 0; i < uiHits.Count; i++)
        {
            if (uiHits[i].gameObject == gameObject)
                return true;
        }

        return false;
    }

    bool TryGetMapHit(Vector2 screenPosition, out Vector3 worldHit)
    {
        worldHit = Vector3.zero;
        if (!TryGetViewportPoint(screenPosition, out Vector3 viewport))
            return false;

        return MapController.TryRaycastMapPlane(viewport, out worldHit);
    }

    public bool TryGetViewportPoint(Vector2 screenPosition, out Vector3 viewport)
    {
        viewport = Vector3.zero;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, null, out Vector2 local))
            return false;

        Rect r = rectTransform.rect;
        if (r.width < 1f || r.height < 1f)
            return false;

        float u = (local.x - r.xMin) / r.width;
        float v = (local.y - r.yMin) / r.height;
        if (u < 0f || u > 1f || v < 0f || v > 1f)
            return false;

        viewport = new Vector3(u, v, 0f);
        return true;
    }
}
