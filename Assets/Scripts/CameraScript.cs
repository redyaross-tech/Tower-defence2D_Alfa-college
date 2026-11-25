
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraScript : MonoBehaviour
{
    [SerializeField] private Camera MainCamera;
    [SerializeField] private float dragSpeed = 0.5f;
    [SerializeField] private float zoomSpeed = 0.5f;

    private Vector3 DragOrigin;

    void Update()
    {
        CameraDrag();
        ZoomOut();
    }

    void CameraDrag()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            DragOrigin = MainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        }

        if (Mouse.current.leftButton.isPressed)
        {
            Vector3 difference = DragOrigin - MainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            transform.position += difference * dragSpeed;
        }

        if (Keyboard.current.bKey.wasPressedThisFrame)
        {
            transform.position = new Vector3(0, 0, -10);
        }
    }

    void ZoomOut()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;

        if (scroll != 0.0f)
        {
            MainCamera.orthographicSize -= scroll * zoomSpeed;
            MainCamera.orthographicSize = Mathf.Clamp(MainCamera.orthographicSize, 2, 20);
        }
    }
}
