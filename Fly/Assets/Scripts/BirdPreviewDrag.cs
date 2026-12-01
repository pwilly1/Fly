using UnityEngine;
using UnityEngine.EventSystems;

public class BirdPreviewDrag : MonoBehaviour, IDragHandler
{
    [SerializeField] private Transform birdModel;
    [SerializeField] private float degreesPerPixel = 0.45f;

    public void OnDrag(PointerEventData eventData)
    {
        if (birdModel == null || eventData.button != PointerEventData.InputButton.Left)
            return;

        birdModel.Rotate(Vector3.up, -eventData.delta.x * degreesPerPixel, Space.World);
    }
}
