using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CameraPanZoom : MonoBehaviour
{
    public Camera cam;
    public float zoomSpeed = 5f;   // колесо мыши
    public float panSpeed  = 10f;  // ПКМ/средняя кнопка

    public float minOrthoSize = 5f;
    public float maxOrthoSize = 80f;

    private Vector3 dragOrigin;
    private bool dragging = false;

    void Start()
    {
        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        if (cam == null) return;

        // Scroll (New Input System)
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y; // обычно ±120
            if (Mathf.Abs(scroll) > 1e-6f)
                cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - Mathf.Sign(scroll) * zoomSpeed, minOrthoSize, maxOrthoSize);
        }

        // Pan (RMB/MMB)
        bool rmbDown  = Mouse.current?.rightButton.wasPressedThisFrame  ?? false;
        bool rmbHeld  = Mouse.current?.rightButton.isPressed            ?? false;
        bool rmbUp    = Mouse.current?.rightButton.wasReleasedThisFrame ?? false;

        bool mmbDown  = Mouse.current?.middleButton.wasPressedThisFrame  ?? false;
        bool mmbHeld  = Mouse.current?.middleButton.isPressed            ?? false;
        bool mmbUp    = Mouse.current?.middleButton.wasReleasedThisFrame ?? false;

        if (rmbDown || mmbDown)
        {
            dragOrigin = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            dragging = true;
        }
        if (dragging && (rmbHeld || mmbHeld))
        {
            Vector3 now = cam.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Vector3 diff = dragOrigin - now;
            cam.transform.position += diff;
        }
        if (rmbUp || mmbUp) dragging = false;
    }

}

