using System.Collections.Generic;
using UnityEngine;

public class RopeManager : MonoBehaviour
{
    public static RopeManager Instance;

    [Header("References")]
    public Transform player;
    public List<Rope> activeRopes = new List<Rope>();

    [Header("Selection Settings")]
    public float maxSelectionDist = 1.0f;

    private Rope highlightedRope;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (player == null)
            player = GameObject.FindWithTag("Player")?.transform;
    }

    void Update()
    {
        Rope closest = FindClosestRopeToMouse();

        // Highlight only if changed
        if (closest != highlightedRope)
        {
            if (highlightedRope != null)
                highlightedRope.SetHighlight(false);

            highlightedRope = closest;

            if (highlightedRope != null)
                highlightedRope.SetHighlight(true);
        }

        // Detach on right-click
        if (Input.GetMouseButtonDown(1) && highlightedRope != null)
        {
            highlightedRope.Detach();
            highlightedRope.SetHighlight(false);
            highlightedRope = null;
        }
    }

    Rope FindClosestRopeToMouse()
    {
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorld.z = 0;

        Rope closest = null;
        float minDist = maxSelectionDist;

        foreach (var rope in activeRopes)
        {
            if (rope == null || !rope.IsAttached()) continue;
            if (rope.player == null) continue;

            Vector3 tipPos = rope.GetAnchor() != null ? rope.GetAnchor().position : rope.player.position;
            tipPos.z = 0;

            float d = Vector3.Distance(mouseWorld, tipPos);
            if (d <= minDist)
            {
                minDist = d;
                closest = rope;
            }
        }

        return closest;
    }

    public void RegisterRope(Rope rope)
    {
        if (rope != null && !activeRopes.Contains(rope))
            activeRopes.Add(rope);
    }

    public void UnregisterRope(Rope rope)
    {
        if (rope != null)
            activeRopes.Remove(rope);
    }
}
