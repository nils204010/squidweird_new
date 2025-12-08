using UnityEngine;

public class CameraScaling : MonoBehaviour
{
    public float stepAmount = 1f;     // Change when key is tapped
    public float holdSpeed = 2f;      // Speed when key is held down
    public float minSize = 1f;
    public float maxSize = 20f;

    void Update()
    {
        Camera cam = Camera.main;

        // --- STEP CHANGES (Key pressed once) ---
        if (Input.GetKeyDown(KeyCode.X))   // Tap X → zoom out step
        {
            cam.orthographicSize += stepAmount;
        }

        if (Input.GetKeyDown(KeyCode.Y))   // Tap Y → zoom in step
        {
            cam.orthographicSize -= stepAmount;
        }

        // --- HOLD BEHAVIOR (Key held down) ---
        if (Input.GetKey(KeyCode.X))       // Hold X → zoom out continuously
        {
            cam.orthographicSize += holdSpeed * Time.deltaTime;
        }

        if (Input.GetKey(KeyCode.Y))       // Hold Y → zoom in continuously
        {
            cam.orthographicSize -= holdSpeed * Time.deltaTime;
        }

        // Clamp final value
        cam.orthographicSize = Mathf.Clamp(cam.orthographicSize, minSize, maxSize);
    }
}