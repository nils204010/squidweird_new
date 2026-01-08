using UnityEngine;

public class CameraZoom : MonoBehaviour
{
    [Header("Camera")]
    public Camera targetCamera;

    [Header("Zoom Settings")]
    public float zoomStep = 6f;      // Zoom pro Klick
    public float zoomSpeed = 7f;       // Zoom-Geschwindigkeit beim Halten
    public float minZoom = 2f;         // Untergrenze
    public float maxZoom = 20f;        // Obergrenze

    void Update()
    {
        if (targetCamera == null)
            return;

        float zoomChange = 0f;

        // Schrittweise + kontinuierlich
        if (Input.GetKey(KeyCode.O))
        {
            zoomChange -= zoomSpeed * Time.deltaTime;
        }
        else if (Input.GetKeyDown(KeyCode.O))
        {
            zoomChange -= zoomStep;
        }

        if (Input.GetKey(KeyCode.P))
        {
            zoomChange += zoomSpeed * Time.deltaTime;
        }
        else if (Input.GetKeyDown(KeyCode.P))
        {
            zoomChange += zoomStep;
        }

        // Zoom anwenden und clampen
        targetCamera.orthographicSize = Mathf.Clamp(
            targetCamera.orthographicSize + zoomChange,
            minZoom,
            maxZoom
        );
    }
}