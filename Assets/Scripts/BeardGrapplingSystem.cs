using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Serialization;

public class BeardVisualizer2D_GrapplePhysics : MonoBehaviour
{
    [Header("Strand Settings")]
    public int strandCount = 3;
    public int segmentsPerStrand = 8;
    public float segmentLength = 0.2f;
    public GameObject segmentPrefab;
    
    [Header("Visual Debug")]
    [SerializeField] private float maxStretchForColor = 1f;
    [SerializeField] private float outlineBaseScale = 2f;  
    [SerializeField] private Color outlineColor = Color.yellow;
    [SerializeField] private Color lowForceColor = Color.green;
    [SerializeField] private Color highForceColor = Color.red;
    [SerializeField] private float glowPulseSpeed = 4f;       
    [SerializeField] private float glowScaleAmplitude = 0.08f; 
    [SerializeField] private float glowIntensity = 0.5f;      
    [SerializeField] private Color overForceColor = Color.magenta; // Signalfarbe

    [Header("Player Settings")]
    public float playerRadius = 0.5f;
    public Vector2 offsetDirection = Vector2.down;
    public float extraOffset = 0.05f;

    [Header("Physics Settings")]
    public float gravityScale = 1f;
    public float springFrequency = 5f;
    public float springDamping = 0.8f;
    
    [Header("Force Break Settings")]
    public float breakForceThreshold = 10f;  // Kraft, ab der gezählt wird
    public float breakTimeThreshold = 2f;    // Sekunden, die Kraft über dem Limit sein muss

    private Dictionary<BeardStrand, float> overForceTimers = new Dictionary<BeardStrand, float>();

    [Header("Grapple Settings")]
    public LayerMask anchorLayer;
    public float shootForce = 20f;
    public float attachThreshold = 0.15f;

    private List<BeardStrand> strands = new List<BeardStrand>();
    private BeardStrand activeStrand = null;
    private Rigidbody2D playerRb;

    #region Unity Methods

    void Start()
    {
        if (segmentPrefab == null)
        {
            Debug.LogError("Segment prefab is not assigned!");
            return;
        }

        playerRb = GetComponent<Rigidbody2D>();
        if (playerRb == null)
        {
            playerRb = gameObject.AddComponent<Rigidbody2D>();
            playerRb.gravityScale = 1f;
            Debug.LogWarning("Kein Rigidbody2D gefunden – einer wurde hinzugefügt.");
        }

        if (playerRb.bodyType != RigidbodyType2D.Dynamic)
        {
            Debug.LogWarning("Spieler Rigidbody2D war nicht Dynamic – wurde angepasst, damit Kräfte wirken.");
            playerRb.bodyType = RigidbodyType2D.Dynamic;
        }

        InitializeStrands();

        if (strands.Count > 0)
            SetActiveStrand(strands[0]);
    }

    void Update()
    {
        HandleMouseInput();
        HandleMouseWheel();
        HandleKeyboardInput();
    }

    void FixedUpdate()
    {
        foreach (var strand in strands)
        {
            UpdateStrandBase(strand);      
            UpdateShooting(strand);        
        }

        CheckForceBreaks();
    }

    #endregion

    #region Input Handling

    void HandleMouseInput()
    {
        if (activeStrand != null)
        {
            activeStrand.isShooting = Input.GetMouseButton(0);

            if (Input.GetMouseButtonDown(1))
            {
                DetachActiveStrand();
            }
        }
    }

    void HandleMouseWheel()
    {
        if (strands.Count == 0) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll == 0f) return;

        int currentIndex = activeStrand != null ? strands.IndexOf(activeStrand) : -1;

        if (scroll > 0f) currentIndex++;
        else if (scroll < 0f) currentIndex--;

        if (currentIndex >= strands.Count) currentIndex = 0;
        if (currentIndex < 0) currentIndex = strands.Count - 1;

        SetActiveStrand(strands[currentIndex]);
    }

    void HandleKeyboardInput()
    {
        if (activeStrand == null) return;

        if (Input.GetKeyDown(KeyCode.W))
        {
            AddSegmentToStrand(activeStrand);
        }

        if (Input.GetKeyDown(KeyCode.S))
        {
            RemoveSegmentFromStrand(activeStrand);
        }
        
        if (Input.GetKeyDown(KeyCode.Space))
        {
            DetachAllStrands();
        }
    }

    #endregion

    #region Strand Management

    void InitializeStrands()
    {
        float angleStep = 360f / strandCount;
        for (int i = 0; i < strandCount; i++)
        {
            float angle = i * angleStep;
            Vector2 dir = Quaternion.Euler(0, 0, angle) * Vector2.up;
            CreateStrand(dir);
        }
    }

    void CreateStrand(Vector2 direction)
    {
        BeardStrand strand = new BeardStrand();
        Vector2 firstSegmentOffset = offsetDirection.normalized * (playerRadius + extraOffset);
        Vector2 currentPos = (Vector2)transform.position + firstSegmentOffset;

        BeardSegment previous = null;

        for (int i = 0; i < segmentsPerStrand; i++)
        {
            BeardSegment seg = new BeardSegment();
            seg.gameObject = Instantiate(segmentPrefab, currentPos, Quaternion.identity, transform);

            Rigidbody2D rb = seg.gameObject.GetComponent<Rigidbody2D>();
            if (rb == null) rb = seg.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = gravityScale;
            rb.mass = 0.1f;
            seg.rigidbody = rb;

            if (i == 0)
            {
                seg.gameObject.transform.position = (Vector2)transform.position + firstSegmentOffset;

                SpringJoint2D connectToPlayer = seg.gameObject.AddComponent<SpringJoint2D>();
                connectToPlayer.connectedBody = playerRb;
                connectToPlayer.autoConfigureDistance = false;
                connectToPlayer.distance = segmentLength;
                connectToPlayer.dampingRatio = springDamping;
                connectToPlayer.frequency = springFrequency;
            }
            else
            {
                SpringJoint2D sj = seg.gameObject.AddComponent<SpringJoint2D>();
                sj.connectedBody = previous.rigidbody;
                sj.autoConfigureDistance = false;
                sj.distance = segmentLength;
                sj.dampingRatio = springDamping;
                sj.frequency = springFrequency;
            }

            seg.previous = previous;
            strand.segments.Add(seg);
            previous = seg;

            currentPos += direction * segmentLength;
        }

        strands.Add(strand);
    }

    void SetActiveStrand(BeardStrand strand)
    {
        if (activeStrand != null) HighlightStrand(activeStrand, false);

        activeStrand = strand;
        HighlightStrand(activeStrand, true);
    }

    void HighlightStrand(BeardStrand strand, bool highlight)
    {
        Color col = highlight ? Color.red : Color.white;
        foreach (var seg in strand.segments)
        {
            SpriteRenderer sr = seg.gameObject.GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = col;
        }
    }

    void AddSegmentToStrand(BeardStrand strand)
    {
        if (strand.segments.Count == 0) return;

        BeardSegment last = GetLastSegment(strand);

        BeardSegment newSeg = new BeardSegment();
        Vector2 spawnPos = (Vector2)last.gameObject.transform.position;
        newSeg.gameObject = Instantiate(segmentPrefab, spawnPos, Quaternion.identity, transform);

        Rigidbody2D rb = newSeg.gameObject.GetComponent<Rigidbody2D>();
        if (rb == null) rb = newSeg.gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;
        rb.mass = 0.1f;
        newSeg.rigidbody = rb;

        if (strand.isAttached && strand.targetAnchor != null)
        {
            SpringJoint2D[] oldJoints = last.gameObject.GetComponents<SpringJoint2D>();
            foreach (var sj in oldJoints)
            {
                if (sj.connectedBody != null && sj.connectedBody.transform == strand.targetAnchor)
                    Destroy(sj);
            }
        }

        SpringJoint2D jointToNew = last.gameObject.AddComponent<SpringJoint2D>();
        jointToNew.connectedBody = rb;
        jointToNew.autoConfigureDistance = false;
        jointToNew.distance = segmentLength;
        jointToNew.dampingRatio = springDamping;
        jointToNew.frequency = springFrequency;

        if (strand.isAttached && strand.targetAnchor != null)
        {
            Rigidbody2D anchorRb = strand.targetAnchor.GetComponent<Rigidbody2D>();
            if (anchorRb == null)
            {
                anchorRb = strand.targetAnchor.gameObject.AddComponent<Rigidbody2D>();
                anchorRb.bodyType = RigidbodyType2D.Static;
            }

            SpringJoint2D jointToAnchor = newSeg.gameObject.AddComponent<SpringJoint2D>();
            jointToAnchor.connectedBody = anchorRb;
            jointToAnchor.autoConfigureDistance = false;
            jointToAnchor.distance = 0f;
            jointToAnchor.dampingRatio = springDamping;
            jointToAnchor.frequency = springFrequency;
        }

        strand.segments.Add(newSeg);

        if (strand == activeStrand)
            HighlightStrand(strand, true);
    }

    void RemoveSegmentFromStrand(BeardStrand strand)
    {
        if (strand.segments.Count <= 3) return;

        BeardSegment last = GetLastSegment(strand);
        Transform targetAnchor = strand.isAttached ? strand.targetAnchor : null;

        Destroy(last.gameObject);
        strand.segments.RemoveAt(strand.segments.Count - 1);

        if (strand.isAttached && targetAnchor != null)
        {
            BeardSegment newLast = GetLastSegment(strand);
            AttachStrand(strand, newLast, targetAnchor);
        }

        if (strand == activeStrand)
            HighlightStrand(strand, true);
    }

    #endregion

    #region Strand Physics

    void UpdateStrandBase(BeardStrand strand)
    {
        if (strand.segments.Count == 0) return;
        BeardSegment first = strand.segments[0];
        if (first == null || playerRb == null) return;

        SpringJoint2D joint = first.gameObject.GetComponent<SpringJoint2D>();
        if (joint == null)
        {
            SpringJoint2D connectToPlayer = first.gameObject.AddComponent<SpringJoint2D>();
            connectToPlayer.connectedBody = playerRb;
            connectToPlayer.autoConfigureDistance = false;
            connectToPlayer.distance = segmentLength;
            connectToPlayer.dampingRatio = springDamping;
            connectToPlayer.frequency = springFrequency;
        }
    }

    void UpdateShooting(BeardStrand strand)
    {
        if (strand.segments.Count == 0) return;
        if (!strand.isShooting) return;

        BeardSegment last = GetLastSegment(strand);
        if (last == null || last.rigidbody == null) return;

        Vector2 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mouseWorld - (Vector2)last.gameObject.transform.position;
        last.rigidbody.AddForce(dir.normalized * shootForce, ForceMode2D.Force);

        RaycastHit2D hit = Physics2D.Raycast(last.gameObject.transform.position, Vector2.zero, 0f, anchorLayer);
        if (hit.collider != null)
        {
            AttachStrand(strand, last, hit.collider.transform);
        }
    }

    BeardSegment GetLastSegment(BeardStrand strand)
    {
        if (strand.segments.Count == 0) return null;
        return strand.segments[strand.segments.Count - 1];
    }

    void AttachStrand(BeardStrand strand, BeardSegment last, Transform anchor)
    {
        if (last == null || anchor == null) return;

        Rigidbody2D anchorBody = anchor.GetComponent<Rigidbody2D>();
        if (anchorBody == null)
        {
            anchorBody = anchor.gameObject.AddComponent<Rigidbody2D>();
            anchorBody.bodyType = RigidbodyType2D.Static;
        }

        SpringJoint2D sjNew = last.gameObject.AddComponent<SpringJoint2D>();
        sjNew.connectedBody = anchorBody;
        sjNew.autoConfigureDistance = false;
        sjNew.distance = 0f;
        sjNew.dampingRatio = springDamping;
        sjNew.frequency = springFrequency;

        strand.isAttached = true;
        strand.isShooting = false;
        strand.targetAnchor = anchor;
    }

    void DetachActiveStrand()
    {
        if (activeStrand == null || activeStrand.targetAnchor == null) return;

        BeardSegment last = GetLastSegment(activeStrand);
        if (last != null)
        {
            SpringJoint2D[] joints = last.gameObject.GetComponents<SpringJoint2D>();
            foreach (var sj in joints)
            {
                if (sj.connectedBody != null && sj.connectedBody.transform == activeStrand.targetAnchor)
                {
                    Destroy(sj);
                }
            }
        }

        activeStrand.isAttached = false;
        activeStrand.targetAnchor = null;
    }
    
    void DetachAllStrands()
    {
        foreach (var strand in strands)
        {
            if (!strand.isAttached || strand.targetAnchor == null) continue;

            BeardSegment last = GetLastSegment(strand);
            if (last != null)
            {
                SpringJoint2D[] joints = last.gameObject.GetComponents<SpringJoint2D>();
                foreach (var sj in joints)
                {
                    if (sj.connectedBody != null && sj.connectedBody.transform == strand.targetAnchor)
                    {
                        Destroy(sj);
                    }
                }
            }

            strand.isAttached = false;
            strand.targetAnchor = null;
        }
    }

    #endregion

    #region Visual Debug
    
    void LateUpdate()
    {
        UpdateStrandColors();
    }

    void UpdateStrandColors()
    {
        foreach (var strand in strands)
        {
            bool isActive = (strand == activeStrand);
            List<float> segmentForces = GetSpringForces(strand);

            for (int i = 0; i < strand.segments.Count; i++)
            {
                var seg = strand.segments[i];
                if (seg == null || seg.gameObject == null) continue;
                SpriteRenderer sr = seg.gameObject.GetComponent<SpriteRenderer>();
                if (sr == null) continue;

                // Signalfarbe bei übermäßiger Kraft
                if (strand.isOverForceLimit)
                {
                    sr.color = overForceColor;
                }
                else
                {
                    float t = Mathf.Clamp01(segmentForces[i] / maxStretchForColor);
                    sr.color = Color.Lerp(lowForceColor, highForceColor, t);
                }

                Transform outlineChild = seg.gameObject.transform.Find("Outline");
                if (isActive)
                {
                    SpriteRenderer outlineSr;

                    if (outlineChild == null)
                    {
                        GameObject outline = new GameObject("Outline");
                        outline.transform.SetParent(seg.gameObject.transform);
                        outline.transform.localPosition = Vector3.zero;
                        outline.transform.localRotation = Quaternion.identity;

                        outlineSr = outline.AddComponent<SpriteRenderer>();
                        outlineSr.sprite = sr.sprite;
                        outlineSr.sortingOrder = sr.sortingOrder - 1; 
                    }
                    else
                    {
                        outlineSr = outlineChild.GetComponent<SpriteRenderer>();
                    }

                    float pulse = Mathf.Sin(Time.time * glowPulseSpeed) * 0.5f + 0.5f;
                    float dynamicScale = outlineBaseScale + glowScaleAmplitude * (strand.isOverForceLimit ? 1f : 0f) * pulse;

                    outlineSr.color = Color.Lerp(Color.clear, outlineColor, glowIntensity + (strand.isOverForceLimit ? 1f : 0f) * (0.5f + 0.5f * pulse));
                    outlineSr.transform.localScale = Vector3.one * dynamicScale;
                }
                else
                {
                    if (outlineChild != null)
                        Destroy(outlineChild.gameObject);
                }
            }
        }
    }

    #endregion

    #region Force Calculation

    public List<float> GetSpringForces(BeardStrand strand)
    {
        List<float> forces = new List<float>();

        foreach (var seg in strand.segments)
        {
            if (seg == null || seg.gameObject == null) continue;

            SpringJoint2D[] joints = seg.gameObject.GetComponents<SpringJoint2D>();
            float maxForce = 0f;

            foreach (var sj in joints)
            {
                if (sj.connectedBody == null) continue;

                float currentDist = Vector2.Distance(seg.rigidbody.position, sj.connectedBody.position);
                float stretch = Mathf.Abs(currentDist - sj.distance);
                float k = sj.frequency * 50f; 
                float force = k * stretch;

                if (force > maxForce) maxForce = force;
            }

            forces.Add(maxForce);
        }

        return forces;
    }

    #endregion

    #region Force Break Logic

    void CheckForceBreaks()
    {
        foreach (var strand in strands)
        {
            List<float> forces = GetSpringForces(strand);
            float maxForce = 0f;
            foreach (var f in forces)
                if (f > maxForce) maxForce = f;

            if (!overForceTimers.ContainsKey(strand))
                overForceTimers[strand] = 0f;

            if (maxForce > breakForceThreshold)
            {
                overForceTimers[strand] += Time.fixedDeltaTime;
                strand.isOverForceLimit = true;
            }
            else
            {
                overForceTimers[strand] = 0f;
                strand.isOverForceLimit = false;
            }

            if (overForceTimers[strand] >= breakTimeThreshold)
            {
                BreakStrand(strand);
                overForceTimers[strand] = 0f;
            }
        }
    }

    void BreakStrand(BeardStrand strand)
    {
        if (strand.segments.Count == 0) return;

        List<float> forces = GetSpringForces(strand);

        int breakIndex = -1;
        // Prüfe nur ab Segment 2 (Index 2), damit die ersten zwei Segmente nie brechen
        for (int i = 2; i < forces.Count; i++)
        {
            if (forces[i] > breakForceThreshold)
            {
                breakIndex = i;
                break;
            }
        }

        if (breakIndex == -1)
        {
            Debug.Log("Kein Segment über der Break-Kraft gefunden.");
            return;
        }

        Debug.Log($"Strang {strands.IndexOf(strand)} reißt am Joint des Segments {breakIndex} mit Kraft {forces[breakIndex]}");

        BeardSegment breakingSegment = strand.segments[breakIndex];
        BeardSegment previousSegment = breakingSegment.previous;

        if (previousSegment != null)
        {
            SpringJoint2D[] joints = breakingSegment.gameObject.GetComponents<SpringJoint2D>();
            foreach (var sj in joints)
            {
                if (sj.connectedBody == previousSegment.rigidbody)
                {
                    Destroy(sj);
                    break;
                }
            }
        }

        List<BeardSegment> brokenPart = strand.segments.GetRange(breakIndex, strand.segments.Count - breakIndex);
        strand.segments.RemoveRange(breakIndex, strand.segments.Count - breakIndex);

        strand.isAttached = false;
        strand.targetAnchor = null;

        if (strand.segments.Count > 0)
        {
            BeardSegment last = GetLastSegment(strand);
            SpringJoint2D[] joints = last.gameObject.GetComponents<SpringJoint2D>();
            foreach (var sj in joints)
            {
                if (sj.connectedBody == playerRb)
                    Destroy(sj);
            }
        }

        foreach (var seg in brokenPart)
        {
            if (seg == null || seg.gameObject == null) continue;
            seg.gameObject.transform.parent = null;
        }

        Debug.Log($"Abgetrenntes Teil hat {brokenPart.Count} Segmente und ist physikalisch weiterhin verbunden.");
    }


    #endregion
}

[System.Serializable]
public class BeardStrand
{
    public List<BeardSegment> segments = new List<BeardSegment>();
    public bool isAttached = false;
    public bool isShooting = false;
    public Transform targetAnchor;
    public bool isOverForceLimit = false; // neu: für Signalfarbe
}

[System.Serializable]
public class BeardSegment
{
    public GameObject gameObject;
    public Rigidbody2D rigidbody;
    public BeardSegment previous;
}
