using UnityEngine;
using UnityEngine.EventSystems;

public sealed class CameraSwipeArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private Vector2 pendingDelta;
    private int activePointerId = int.MinValue;

    public Vector2 ConsumeDelta()
    {
        Vector2 delta = pendingDelta;
        pendingDelta = Vector2.zero;
        return delta;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId == int.MinValue)
        {
            activePointerId = eventData.pointerId;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointerId)
        {
            pendingDelta += eventData.delta;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointerId)
        {
            activePointerId = int.MinValue;
        }
    }

    private void OnDisable()
    {
        activePointerId = int.MinValue;
        pendingDelta = Vector2.zero;
    }
}
