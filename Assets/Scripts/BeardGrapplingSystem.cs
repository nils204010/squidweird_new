using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Collections;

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
    [SerializeField] private Color overForceColor = Color.magenta; // Signal bei kritischer Kraft
    [SerializeField] private float glowPulseSpeed = 4f;
    [SerializeField] private float glowScaleAmplitude = 0.08f;
    [SerializeField] private float glowIntensity = 0.5f;

    [Header("Player Settings")]
    public float playerRadius = 0.5f;
    public Vector2 offsetDirection = Vector2.down;
    public float extraOffset = 0.05f;

    [Header("Physics Settings")]
    public float gravityScale = 1f;
    public float springFrequency = 5f;
    public float springDamping = 0.8f;

    [Header("Force Break Settings")]
    public float breakForceThreshold = 10f;
    public float breakTimeThreshold = 2f;
    private Dictionary<BeardStrand, float> overForceTimers = new Dictionary<BeardStrand, float>();

    [Header("Grapple Settings")]
    public LayerMask anchorLayer;
    public float shootForce = 20f;
    public float attachThreshold = 0.15f;

    private List<BeardStrand> strands = new List<BeardStrand>();
    private BeardStrand activeStrand = null;
    private Rigidbody2D playerRb;

    [Header ("Q-Hinweis UI")]
    public GameObject qHintText;

    [Header ("Q Feature")]
    public GameObject platformPrefab;

    [Header ("Q Feature Settings")]
    public float maxExtraLengthFactor = 1.1f;  
    public int requiredAttachedStrands = 2;

    [Header("Q Feature Boost Settings")]
    public float qBoostUpward = 6f;
    public float qBoostForward = 2f;

    [Header("Q Feature Delay Settings")]
    [Tooltip("Sekunden bis der Collider der erzeugten Plattform aktiviert wird")]
    public float qPlatformColliderDelay = 0.1f;


    [Header("SFX Array")]
    [SerializeField] private AudioClip[] soundClips;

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
        }

        if (playerRb.bodyType != RigidbodyType2D.Dynamic)
            playerRb.bodyType = RigidbodyType2D.Dynamic;

        InitializeStrands();

        if (strands.Count > 0)
            SetActiveStrand(strands[0]);
    }

    void Update()
    {
        HandleMouseInput();
        HandleMouseWheel();
        HandleKeyboardInput();
        UpdateQHint();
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

    void LateUpdate()
    {
        UpdateStrandColors();
    }

    void UpdateQHint()
    {
        if (qHintText == null) return;

        var attached = strands.Where(s => s.isAttached && s.targetAnchor != null).ToList();

        bool showHint = AreStrandsValidForQ(attached);

        qHintText.SetActive(showHint);
    }

    #endregion

    #region Input Handling

    void HandleMouseInput()
    {
        if (activeStrand != null)
        {
            activeStrand.isShooting = Input.GetMouseButton(0);

            if (Input.GetMouseButtonDown(1))
                DetachActiveStrand();
        }
    }

    void HandleMouseWheel()
    {
        if (strands.Count == 0) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll == 0f) return;

        int currentIndex = activeStrand != null ? strands.IndexOf(activeStrand) : -1;
        currentIndex += scroll > 0 ? 1 : -1;
        if (currentIndex >= strands.Count) currentIndex = 0;
        if (currentIndex < 0) currentIndex = strands.Count - 1;

        SetActiveStrand(strands[currentIndex]);
    }

    void HandleKeyboardInput()
    {
        if (activeStrand == null) return;

        HandleKey(KeyCode.W, ref wTimer, () => AddSegmentToStrand(activeStrand));
        HandleKey(KeyCode.S, ref sTimer, () => RemoveSegmentFromStrand(activeStrand));
        //if (Input.GetKeyDown(KeyCode.W)) AddSegmentToStrand(activeStrand);
        //if (Input.GetKeyDown(KeyCode.S)) RemoveSegmentFromStrand(activeStrand);
        if (Input.GetKeyDown(KeyCode.E)) DetachAllStrands();
        if (Input.GetKeyDown(KeyCode.Q)) HandleStrandShortCut();
    }

    float wTimer = 0f;
    float sTimer = 0f;

    void HandleKey(KeyCode key, ref float timer, System.Action action)
    {
        float repeatDelay = 0.3f;   
        float repeatRate  = 0.1f;
        
        if (Input.GetKeyDown(key))
        {
            action();
            timer = Time.time + repeatDelay;  
        }
        else if (Input.GetKey(key))
        {
            if (Time.time >= timer)
            {
                action();
                timer = Time.time + repeatRate;  
            }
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
                SpringJoint2D sj = seg.gameObject.AddComponent<SpringJoint2D>();
                sj.connectedBody = playerRb;
                sj.autoConfigureDistance = false;
                sj.distance = segmentLength;
                sj.dampingRatio = springDamping;
                sj.frequency = springFrequency;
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
                if (sj.connectedBody != null && sj.connectedBody.transform == strand.targetAnchor)
                    Destroy(sj);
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

        if (strand == activeStrand) HighlightStrand(strand, true);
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

        if (strand == activeStrand) HighlightStrand(strand, true);
    }

    void HandleStrandShortCut() 
    {
        if (!Input.GetKeyDown(KeyCode.Q)) return;

        // gather all strands that are attached
        var attached = strands.Where(s => s.isAttached && s.targetAnchor != null).ToList();

        // Have to be exactly 2
        if (attached.Count != 2) return;

        BeardStrand s1 = attached[0];
        BeardStrand s2 = attached[1];

        Transform a1 = s1.targetAnchor;
        Transform a2 = s2.targetAnchor;

        // both strands have to be as short as possible
        if (!AreStrandsValidForQ(attached)) return;

        // Detach both strands
        DetachStrandForQFeature(s1);
        DetachStrandForQFeature(s2);
        
        // Create fixed connection between anchors
        StartCoroutine(CreateQPlatformDelayed(a1.position, a2.position));
    }

    bool AreStrandsValidForQ(List<BeardStrand> attachedStrands)
    {
        if (attachedStrands.Count != requiredAttachedStrands) return false;

        for (int i = 0; i < attachedStrands.Count; i++)
        {
            BeardStrand s = attachedStrands[i];
            float currentLength = StrandCurrentLength(s);
            float directDistance = Vector2.Distance(playerRb.position, s.targetAnchor.position);

            if (currentLength > directDistance * maxExtraLengthFactor)
                return false; 
        }

        if (attachedStrands[0].targetAnchor == attachedStrands[1].targetAnchor)
            return false;

        return true;
    }


    float StrandCurrentLength(BeardStrand s)
    {
        float sum = 0f;
        for (int i = 1; i < s.segments.Count; i++)
            sum += Vector2.Distance(
                s.segments[i - 1].rigidbody.position,
                s.segments[i].rigidbody.position
            );
        return sum;
    }

    void CreateQPlatform(Vector2 posA, Vector2 posB)
    {
        StartCoroutine(CreateQPlatformDelayed(posA, posB));
    }

    GameObject CreateQPlatformInternal(Vector2 posA, Vector2 posB)
    {
        if (platformPrefab == null) return null;

        Vector2 center = (posA + posB) / 2f;
        Vector2 dir = posB - posA;
        float length = dir.magnitude;

        GameObject platform = Instantiate(platformPrefab, center, Quaternion.identity);

        SpriteRenderer sr = platform.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Vector3 localScale = platform.transform.localScale;
            platform.transform.localScale = new Vector3(length, localScale.y, localScale.z);
        }

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        platform.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Debug.Log("Q-Plattform erstellt zwischen den Ankerpunkten");

        return platform;
    }

    void ApplyQBoost(Vector2 posA, Vector2 posB)
    {
        if (playerRb == null) return;

        Vector2 dir = (posB - posA).normalized;
        Vector2 boost = Vector2.up * qBoostUpward + dir * qBoostForward;

        Vector2 center = (posA + posB) / 2f;
        bool playerBelowPlatform = playerRb.position.y + 0.1f < center.y;

        if (!playerBelowPlatform)
        {
            return;
        }

        playerRb.linearVelocity = new Vector2(playerRb.linearVelocity.x, 0f);
        playerRb.AddForce(boost, ForceMode2D.Impulse);
    }

    IEnumerator CreateQPlatformDelayed(Vector2 posA, Vector2 posB)
    {
        GameObject platform = CreateQPlatformInternal(posA, posB);
        if (platform == null) yield break;

        Collider2D col = platform.GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        ApplyQBoost(posA, posB);

        yield return new WaitForSeconds(qPlatformColliderDelay);

        if (col != null) col.enabled = true;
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
            AttachStrand(strand, last, hit.collider.transform);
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
                if (sj.connectedBody != null && sj.connectedBody.transform == activeStrand.targetAnchor)
                    Destroy(sj);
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
                    if (sj.connectedBody != null && sj.connectedBody.transform == strand.targetAnchor)
                        Destroy(sj);
            }

            strand.isAttached = false;
            strand.targetAnchor = null;
        }
    }

    void DetachStrand(BeardStrand s)
    {
        if (s == null || s.targetAnchor == null) return;

        BeardSegment last = GetLastSegment(s);
        if (last != null)
        {
            SpringJoint2D[] joints = last.gameObject.GetComponents<SpringJoint2D>();
            foreach (var sj in joints)
                if (sj.connectedBody != null && sj.connectedBody.transform == s.targetAnchor)
                    Destroy(sj);
        }

        s.isAttached = false;
        s.targetAnchor = null;

        SFXManager.instance.PlaySoundFXClip(soundClips[0], s.targetAnchor, 0.5f);
    }

    void DetachStrandForQFeature(BeardStrand s)
    {
        DetachStrand(s);
        StartCoroutine(RetractStrandToMinimum(s));
    }

    IEnumerator RetractStrandToMinimum(BeardStrand s)
    {
        float retractSpeed = 5f;
        float minDistance = 0.05f;

        for (int i = 1; i < s.segments.Count; i++)
        {
            BeardSegment prev = s.segments[i - 1];
            BeardSegment curr = s.segments[i];

            while (Vector2.Distance(prev.rigidbody.position, curr.rigidbody.position) > minDistance)
            {
                curr.rigidbody.position = Vector2.Lerp(
                    curr.rigidbody.position,
                    prev.rigidbody.position,
                    retractSpeed * Time.fixedDeltaTime
                );
                yield return null;
            }
        }
    }

    #endregion

    #region Force & Break Logic

    // Returns a list of forces for all spring joints of a strand
    // Returns a list of forces for all spring joints of a strand
    public List<float> GetSpringForces(BeardStrand strand)
    {
        List<float> forces = new List<float>();

        foreach (var seg in strand.segments)
        {
            if (seg == null || seg.gameObject == null) 
            {
                forces.Add(0f);
                continue;
            }

            SpringJoint2D[] joints = seg.gameObject.GetComponents<SpringJoint2D>();
            float maxForce = 0f;

            foreach (var sj in joints)
            {
                if (sj.connectedBody == null) continue;

                // Approximate force: F = k * (currentDistance - restDistance)
                float currentDist = Vector2.Distance(seg.rigidbody.position, sj.connectedBody.position);
                float stretch = Mathf.Abs(currentDist - sj.distance);

                // Convert frequency to approximate spring constant k
                float k = sj.frequency * 50f; // empirischer Skalierungsfaktor
                float force = k * stretch;

                if (force > maxForce) maxForce = force;
            }

            forces.Add(maxForce);
        }

        return forces;
    }



    void CheckForceBreaks()
{
    foreach (var strand in strands)
    {
        List<float> forces = GetSpringForces(strand);

        if (!overForceTimers.ContainsKey(strand))
            overForceTimers[strand] = 0f;

        // Prüfe nur ab Segment 3 (Index 2) auf Break
        float maxForce = 0f;
        for (int i = 2; i < forces.Count; i++)
            if (forces[i] > maxForce) maxForce = forces[i];

        if (maxForce > breakForceThreshold)
            overForceTimers[strand] += Time.fixedDeltaTime;
        else
            overForceTimers[strand] = 0f;

        if (overForceTimers[strand] >= breakTimeThreshold)
        {
            BreakStrand(strand);
            overForceTimers[strand] = 0f;
        }
    }
}

void BreakStrand(BeardStrand strand)
{
    if (strand.segments.Count <= 2) return; // erste zwei Segmente niemals brechen

    List<float> forces = GetSpringForces(strand);

    int breakIndex = -1;
    for (int i = 1; i < forces.Count; i++) // ab Segment 3 prüfen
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
            if (sj.connectedBody == playerRb)
                Destroy(sj);
        EnsureSingleJointOnLastSegment(strand);
    }

    foreach (var seg in brokenPart)
        if (seg != null && seg.gameObject != null)
            seg.gameObject.transform.parent = null;
}

    #endregion

    #region Visual Debug

    void UpdateStrandColors()
    {
        foreach (var strand in strands)
        {
            bool isActive = (strand == activeStrand);
            List<float> forces = GetSpringForces(strand);

            for (int i = 0; i < strand.segments.Count; i++)
            {
                var seg = strand.segments[i];
                if (seg == null || seg.gameObject == null) continue;
                SpriteRenderer sr = seg.gameObject.GetComponent<SpriteRenderer>();
                if (sr == null) continue;

                float t = Mathf.Clamp01(forces[i] / maxStretchForColor);
                Color baseColor = forces[i] > breakForceThreshold ? overForceColor : Color.Lerp(lowForceColor, highForceColor, t);
                sr.color = baseColor;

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
                        outlineSr = outlineChild.GetComponent<SpriteRenderer>();

                    float pulse = Mathf.Sin(Time.time * glowPulseSpeed) * 0.5f + 0.5f;
                    float dynamicScale = outlineBaseScale + glowScaleAmplitude * t * pulse;

                    outlineSr.color = Color.Lerp(Color.clear, outlineColor, glowIntensity + t * (0.5f + 0.5f * pulse));
                    outlineSr.transform.localScale = Vector3.one * dynamicScale;
                }
                else if (outlineChild != null)
                    Destroy(outlineChild.gameObject);
            }
        }
    }

    #endregion
    void EnsureSingleJointOnLastSegment(BeardStrand strand)
    {
        BeardSegment last = GetLastSegment(strand);
        if (last == null || last.gameObject == null) return;

        SpringJoint2D[] joints = last.gameObject.GetComponents<SpringJoint2D>();
        if (joints.Length <= 1) return;

        // Behalte den ersten Joint, lösche alle weiteren
        for (int i = 1; i < joints.Length; i++)
        {
            if (joints[i] != null)
                Destroy(joints[i]);
        }

        Debug.Log($"Strang {strands.IndexOf(strand)}: Zusätzliche SpringJoints am letzten Segment entfernt. Es existiert jetzt nur noch 1 Joint.");
    }

}

[System.Serializable]
public class BeardStrand
{
    public List<BeardSegment> segments = new List<BeardSegment>();
    public bool isAttached = false;
    public bool isShooting = false;
    public Transform targetAnchor;
}

[System.Serializable]
public class BeardSegment
{
    public GameObject gameObject;
    public Rigidbody2D rigidbody;
    public BeardSegment previous;
}
