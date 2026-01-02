using UnityEngine;

public class BeardSegmentProxy : MonoBehaviour
{
    private BeardManager.BeardSegment segment;

    // Initialisierung mit dem Segment
    public void Init(BeardManager.BeardSegment seg)
    {
        segment = seg;
    }

    // Wird vom Bird aufgerufen
    public void Break()
    {
        segment?.BreakFromExternalHit();
    }
}
