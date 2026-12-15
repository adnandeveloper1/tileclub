using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Button dabane par halka sa chhota ho jata hai (SocialUI ke buttons).</summary>
public class SocialPressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Vector3 baseScale = Vector3.one;
    private bool down;

    public void OnPointerDown(PointerEventData e)
    {
        if (!down) baseScale = transform.localScale;
        down = true;
        transform.localScale = baseScale * 0.93f;
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (down) transform.localScale = baseScale;
        down = false;
    }

    private void OnDisable()
    {
        if (down) transform.localScale = baseScale;
        down = false;
    }
}
