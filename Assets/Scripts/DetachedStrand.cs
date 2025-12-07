using UnityEngine;

public class DetachedStrand : MonoBehaviour
{
    public BeardManager.BeardSegment[] segments;

    public void Initialize(BeardManager.BeardSegment[] copiedSegments, Vector2 anchorPos, GameObject anchor = null)
    {
        if (copiedSegments == null || copiedSegments.Length == 0) return;
        segments = copiedSegments;

        // 1) Anchor-Rigidbody vorbereiten
        Rigidbody2D anchorRb = null;
        if (anchor != null)
        {
            anchorRb = anchor.GetComponent<Rigidbody2D>();
            if (anchorRb == null)
            {
                anchorRb = anchor.AddComponent<Rigidbody2D>();
                anchorRb.bodyType = RigidbodyType2D.Kinematic;
            }
        }
        else
        {
            // temporäres kinematisches Objekt
            GameObject tempAnchor = new GameObject("DetachedAnchor");
            tempAnchor.transform.position = anchorPos;
            anchorRb = tempAnchor.AddComponent<Rigidbody2D>();
            anchorRb.bodyType = RigidbodyType2D.Kinematic;
        }

        // 2) Erstes Segment am Anchor befestigen
        BeardManager.BeardSegment firstSeg = segments[0];
        firstSeg.rb.position = anchorPos;
        firstSeg.rb.bodyType = RigidbodyType2D.Dynamic;

        SpringJoint2D firstJoint = firstSeg.rb.gameObject.AddComponent<SpringJoint2D>();
        firstJoint.connectedBody = anchorRb;
        firstJoint.autoConfigureConnectedAnchor = true;
        firstJoint.distance = 0f;
        firstJoint.dampingRatio = 0.8f;
        firstJoint.frequency = 3f;

        // 3) Restliche Segmente hintereinander verbinden
        for (int i = 1; i < segments.Length; i++)
        {
            segments[i].ReconnectTo(segments[i - 1].rb);
            segments[i].SetJointDamping(0.6f, 2.0f);
        }

        // 4) Masse, Gravitation und Drag setzen
        foreach (var seg in segments)
        {
            seg.rb.mass = 2f;
            seg.rb.gravityScale = 1f;
            seg.rb.linearDamping = 1.5f;
            seg.rb.angularDamping = 2f;
        }
    }
}
