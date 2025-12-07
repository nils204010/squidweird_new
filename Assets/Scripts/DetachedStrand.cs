using UnityEngine;

public class DetachedStrand : MonoBehaviour
{
    public BeardManager.BeardSegment[] segments;

    public void Initialize(BeardManager.BeardSegment[] copiedSegments, Vector2 startPos)
    {
        segments = copiedSegments;

        if (segments == null || segments.Length == 0)
            return;

        segments[0].rb.position = startPos;

        foreach (var seg in segments)
        {
            seg.rb.mass = 30f;                 
            seg.rb.gravityScale = 5f;         
            seg.rb.linearDamping = 10f;               
            seg.rb.angularDamping = 20f;          
        }

        for (int i = 1; i < segments.Length; i++)
        {
            Rigidbody2D prev = segments[i - 1].rb;

            segments[i].ReconnectTo(prev);

            segments[i].SetJointDamping(0.6f, 2.0f);
        }

        segments[0].rb.linearDamping = 3f;
        segments[0].rb.angularDamping = 3f;
    }



}
