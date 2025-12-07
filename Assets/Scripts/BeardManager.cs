using System;
using UnityEngine;

public class BeardManager : MonoBehaviour
{
    // ==============================
    // Settings
    // ==============================
    [Header("Settings")]
    public int StrandCount = 5;
    public int segmentCountPerStrand = 15;
    public static float segmentSpacing = 0.3f;
    public static float dampingRatio = 0.7f;
    public static float frequency = 5f;
    public int initActSeg = 3;
    public float pullForce = 15f;

    [Header("Segment Settings")]
    public static Vector2 segmentSize = new Vector2(0.2f, 0.2f);
    public static Color segmentColor = Color.saddleBrown;
    public Color actStrandColor = Color.brown;
    public Color actSegColor = Color.red;
    public static Color invisibleColor = Color.clear;
    public static float segmentMass = 1f;
    public static float segmentGravityScale = 1f;
    public LayerMask beardLayer;

    [Header("Anchor Settings")]
    public LayerMask anchorLayer;
    public LayerMask transportBoxLayer;

    [Header("Breaking Settings")]
    public float maxStretch = 3f;
    public float jointOverloadDuration = 2f;

    // ==============================
    // Private Fields
    // ==============================
    private Strand[] strands;
    private Rigidbody2D playerRb;
    private int activeStrandIndex = 0;

    // ==============================
    // Unity Lifecycle
    // ==============================
    private void Start()
    {
        playerRb = GetComponent<Rigidbody2D>();
        if (!playerRb)
        {
            Debug.LogError("Fehlender Rigidbody2D am Player-Objekt.");
            return;
        }

        GenerateBeard();
        UpdateStrands();
    }

    private void Update()
    {
        UpdateInvisibleSegments();
        HandleStrandSwitch();
        HandleSegmentSwitch();
        HandleSegmentSwitchWithKeepingAnchor();
        HandlePullForce();
        HandleDetachInput();
        HandleDetachAllInput();

        foreach (var strand in strands)
        {
            for (int i = 0; i < strand.segments.Length; i++)
            {
                if (i > 0 && i < strand.activeSegmentIndex)
                {
                    strand.segments[i].UpdateJointForce(
                        Time.deltaTime,
                        segmentSpacing * maxStretch,
                        jointOverloadDuration
                    );
                }

                strand.segments[i].UpdateLine(segmentSpacing * maxStretch);
            }
        }
    }


    // ==============================
    // Beard Generation
    // ==============================
    private void GenerateBeard()
    {
        strands = new Strand[StrandCount];
        Sprite circleSprite = GenerateCircleSprite();

        for (int i = 0; i < StrandCount; i++)
        {
            Strand strand = new Strand();
            strand.segments = new BeardSegment[segmentCountPerStrand];
            strands[i] = strand;
            strand.activeSegmentIndex = 0;

            Vector2 startPos = (Vector2)transform.position + new Vector2(i * 0.1f, -0.1f);
            Rigidbody2D previous = playerRb;

            for (int j = 0; j < segmentCountPerStrand; j++)
            {
                Vector2 spawnPos = startPos + Vector2.down * (j * segmentSpacing);
                BeardSegment segment = new BeardSegment(
                    position: spawnPos,
                    previous: previous,
                    strandIndex: i,
                    segmentIndex: j,
                    sprite: circleSprite,
                    visible: true,
                    beardLayer: beardLayer,
                    manager: this
                );

                strand.segments[j] = segment;
                previous = segment.rb;
                segment.HideSeg();
            }

            strand.segments[0].ShowSeg();
            for (int t = 0; t < initActSeg; t++)
            {
                strand.segments[t + 1].ShowSeg();
                strand.activeSegmentIndex = t + 1;
            }
        }
    }

    private Sprite GenerateCircleSprite(int pixels = 32)
    {
        Texture2D tex = new Texture2D(pixels, pixels, TextureFormat.ARGB32, false);
        Color clear = new Color(0, 0, 0, 0);
        Vector2 center = new Vector2(pixels / 2f, pixels / 2f);
        float radius = pixels / 2f;

        for (int y = 0; y < pixels; y++)
        {
            for (int x = 0; x < pixels; x++)
            {
                Vector2 p = new Vector2(x, y);
                tex.SetPixel(x, y, Vector2.Distance(p, center) <= radius ? Color.white : clear);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, pixels, pixels), new Vector2(0.5f, 0.5f), pixels);
    }


    // ==============================
    // Strand Updates
    // ==============================
    private void UpdateStrands()
    {
        for (int i = 0; i < strands.Length; i++)
        {
            Strand strand = strands[i];

            for (int j = 0; j < strand.segments.Length; j++)
            {
                BeardSegment seg = strand.segments[j];
                seg.sr.color = seg.visible ? segmentColor : invisibleColor;
                seg.sr.sortingOrder = 50 + j;
            }
        }

        Strand activeStrand = strands[activeStrandIndex];
        for (int j = 0; j < activeStrand.segments.Length; j++)
        {
            BeardSegment seg = activeStrand.segments[j];
            if (seg.visible)
                seg.sr.color = actStrandColor;

            seg.sr.sortingOrder = 100 + j;
        }

        activeStrand.segments[activeStrand.activeSegmentIndex].sr.color = actSegColor;
    }


    private void UpdateInvisibleSegments()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);

        foreach (var strand in strands)
        {
            for (int j = 0; j < strand.segments.Length; j++)
            {
                BeardSegment seg = strand.segments[j];
                if (!seg.visible)
                {
                    Rigidbody2D prev = j == 0 ? playerRb : strand.segments[j - 1].rb;
                    Vector2 dir = (mousePos - prev.position).normalized;
                    seg.rb.position = prev.position + dir * segmentSpacing;
                    seg.rb.linearVelocity = Vector2.zero;
                }
            }
        }
    }


    // ==============================
    // BREAK SYSTEM 
    // ==============================
    private void BreakAtIndex(int strandIndex, int segmentIndex)
    {
        Strand original = strands[strandIndex];
    
        // Anchor des Segments merken
        GameObject oldAnchor = original.segments[segmentIndex].attachedAnchor;
        Vector2 spawnPos = oldAnchor != null
            ? (Vector2)oldAnchor.transform.position
            : original.segments[segmentIndex].rb.position;
    
        // Zählen, wie viele sichtbare Segmente ab dem Bruch existieren
        int visibleCount = 0;
        for (int i = segmentIndex; i < original.segments.Length; i++)
            if (original.segments[i].visible) visibleCount++;
    
        if (visibleCount == 0) return;
    
        // Segmente kopieren
        BeardSegment[] copiedSegments = new BeardSegment[visibleCount];
        int copyIndex = 0;
        for (int i = segmentIndex; i < original.segments.Length; i++)
        {
            BeardSegment seg = original.segments[i];
            if (seg.visible)
                copiedSegments[copyIndex++] = CloneSegment(seg);
    
            // Original-Segment entfernen
            seg.DetachFromAnchor();
            seg.HideSeg();
            original.activeSegmentIndex = i - 1;
        }
    
        // Neues GameObject für die abgerissene Strähne erstellen
        GameObject detachedObj = new GameObject($"DetachedStrand_{strandIndex}_{segmentIndex}");
        DetachedStrand detached = detachedObj.AddComponent<DetachedStrand>();
        detached.Initialize(copiedSegments, spawnPos, oldAnchor);
    
        UpdateStrands();
    }

    private BeardSegment CloneSegment(BeardSegment original)
    {
        BeardSegment copy = new BeardSegment(
            position: original.rb.position,
            previous: null,
            strandIndex: original.StrandIndex,
            segmentIndex: original.SegmentIndex,
            sprite: original.sr.sprite,
            visible: true,
            beardLayer: beardLayer,
            manager: this
        );

        copy.rb.mass = original.rb.mass;
        copy.rb.gravityScale = original.rb.gravityScale;

        return copy;
    }


    // ==============================
    // INPUT
    // ==============================
    private void HandleStrandSwitch()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (scroll == 0) return;

        activeStrandIndex = (activeStrandIndex + (scroll > 0 ? 1 : strands.Length - 1)) % strands.Length;
        UpdateStrands();
    }

    private void HandleSegmentSwitch()
    {
        Strand strand = strands[activeStrandIndex];
        BeardSegment oldActive = strand.activeSegment;
        bool wasAttached = oldActive.IsAttached;
        GameObject oldAnchor = oldActive.attachedAnchor;

        if (Input.GetKeyDown(KeyCode.W) && strand.activeSegmentIndex < strand.segments.Length - 1)
        {
            strand.activeSegmentIndex++;
            BeardSegment newActive = strand.activeSegment;
            newActive.ShowSeg();

            if (wasAttached && oldAnchor != null)
            {
                oldActive.DetachFromAnchor();
                newActive.AttachToAnchor(oldAnchor);
            }
        }
        else if (Input.GetKeyDown(KeyCode.S) && strand.activeSegmentIndex > 1)
        {
            strand.segments[strand.activeSegmentIndex].HideSeg();
            strand.activeSegmentIndex--;
            BeardSegment newActive = strand.activeSegment;

            if (wasAttached && oldAnchor != null)
            {
                oldActive.DetachFromAnchor();
                newActive.AttachToAnchor(oldAnchor);
            }
        }
        else return;

        UpdateStrands();
    }

    private void HandleSegmentSwitchWithKeepingAnchor()
    {
        Strand strand = strands[activeStrandIndex];
        BeardSegment oldActive = strand.activeSegment;
        bool wasAttached = oldActive.IsAttached;
        GameObject oldAnchor = oldActive.attachedAnchor;

        if (Input.GetKeyDown(KeyCode.F) && strand.activeSegmentIndex < strand.segments.Length - 1)
        {
            strand.activeSegmentIndex++;
            BeardSegment newActive = strand.activeSegment;
            newActive.ShowSeg();
        }
        else return;

        UpdateStrands();
    }

    private void HandlePullForce()
    {
        if (!Input.GetMouseButton(0)) return;

        BeardSegment seg = strands[activeStrandIndex].activeSegment;
        if (seg.IsAttached) return;

        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mousePos - seg.rb.position;

        if (dir.magnitude > 1f) dir = dir.normalized;
        seg.rb.AddForce(dir * pullForce, ForceMode2D.Force);

        RaycastHit2D anchorHit = Physics2D.Raycast(seg.rb.position, Vector2.zero, 0f, anchorLayer);
        if (anchorHit.collider != null)
        {
            seg.AttachToAnchor(anchorHit.collider.gameObject);
        }
    }

    private void HandleDetachInput()
    {
        if (Input.GetMouseButtonDown(1))
        {
            strands[activeStrandIndex].activeSegment.DetachFromAnchor();
        }
    }

    private void HandleDetachAllInput()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            foreach (var strand in strands)
            {
                foreach (var segment in strand.segments)
                {
                    segment.DetachFromAnchor();
                }
            }
        }
    }


    // ==============================
    // BeardSegment Class
    // ==============================
    public class BeardSegment
    {
        [Header("Joint Settings")]
        [SerializeField] private float defaultDampingRatio = 2.0f;
        [SerializeField] private float defaultFrequency = 4.0f;
        
        public int StrandIndex { get; private set; }
        public int SegmentIndex { get; private set; }
        private BeardManager manager;

        public Rigidbody2D rb;
        public SpriteRenderer sr;
        private LineRenderer lr;
        public bool visible;
        public bool IsAttached => attachedAnchor != null;

        private Rigidbody2D connectedBody;
        private float distance;
        private SpringJoint2D joint;
        public GameObject attachedAnchor;

        private float overloadTimer = 0f;

        public BeardSegment(Vector2 position, Rigidbody2D previous, int strandIndex, int segmentIndex,
            Sprite sprite, bool visible, LayerMask beardLayer, BeardManager manager)
        {
            this.manager = manager;
            StrandIndex = strandIndex;
            SegmentIndex = segmentIndex;
            this.visible = visible;

            GameObject segObj = new GameObject($"BeardSegment_{strandIndex}_{segmentIndex}");
            segObj.transform.position = position;

            int layer = 0;
            int maskValue = beardLayer.value;
            while (maskValue > 1)
            {
                maskValue >>= 1;
                layer++;
            }
            segObj.layer = layer;

            rb = segObj.AddComponent<Rigidbody2D>();
            rb.mass = segmentMass;
            rb.gravityScale = segmentGravityScale;
            rb.bodyType = visible ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;

            sr = segObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = visible ? segmentColor : invisibleColor;
            segObj.transform.localScale = segmentSize;

            lr = segObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.startWidth = 0.02f;
            lr.endWidth = 0.02f;
            lr.enabled = visible;
            lr.material = new Material(Shader.Find("Sprites/Default"));

            CircleCollider2D col = segObj.AddComponent<CircleCollider2D>();
            col.radius = 0.5f * Mathf.Max(segmentSize.x, segmentSize.y);

            connectedBody = previous;
            distance = segmentSpacing;

            if (visible) AddJoint();
        }

        private void AddJoint()
        {
            if (joint != null) return;

            joint = rb.gameObject.AddComponent<SpringJoint2D>();
            joint.connectedBody = connectedBody;
            joint.autoConfigureConnectedAnchor = false;
            joint.distance = distance;
            joint.dampingRatio = dampingRatio;
            joint.frequency = frequency;
        }

        private void RemoveJoint()
        {
            if (joint != null)
            {
                UnityEngine.Object.Destroy(joint);
                joint = null;
            }
        }

        public void ShowSeg()
        {
            if (visible) return;
            visible = true;
            rb.bodyType = RigidbodyType2D.Dynamic;
            sr.color = segmentColor;
            lr.enabled = true;

            AddJoint();
        }

        public void HideSeg()
        {
            if (!visible) return;
            visible = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            sr.color = invisibleColor;
            lr.enabled = false;

            RemoveJoint();
        }

        public void AttachToAnchor(GameObject anchor)
        {
            if (attachedAnchor != null) return;
            attachedAnchor = anchor;
            rb.bodyType = RigidbodyType2D.Static;
            rb.position = anchor.transform.position;
        }

        public void DetachFromAnchor()
        {
            if (attachedAnchor == null) return;
            attachedAnchor = null;
            rb.bodyType = RigidbodyType2D.Dynamic;
        }

        public void UpdateJointForce(float deltaTime, float maxDistance, float overloadDuration)
        {
            if (joint == null) return;

            float currentDistance = Vector2.Distance(rb.position, connectedBody.position);

            if (currentDistance > maxDistance)
            {
                overloadTimer += deltaTime;
                if (overloadTimer >= overloadDuration)
                {
                    BreakJoint();
                }
            }
            else
            {
                overloadTimer = 0f;
            }
        }

        private void BreakJoint()
        {
            Debug.Log($"Joint zwischen {rb.name} und {connectedBody.name} bricht!");
            manager.BreakAtIndex(StrandIndex, SegmentIndex);
        }

        public void UpdateLine(float maxDistance)
        {
            if (!lr.enabled || joint == null) return;

            lr.SetPosition(0, rb.position);
            lr.SetPosition(1, joint.connectedBody.position);

            float currentDistance = Vector2.Distance(rb.position, connectedBody.position);
            float stress = Mathf.InverseLerp(distance, maxDistance, currentDistance);
            stress = Mathf.Clamp01(stress);

            Color c = Color.Lerp(Color.green, Color.red, stress);
            lr.startColor = c;
            lr.endColor = c;
        }

        public void ReconnectTo(Rigidbody2D newParent)
        {
            connectedBody = newParent;
            AddJoint();

            if (joint != null)
            {
                joint.dampingRatio = defaultDampingRatio;  
                joint.frequency = defaultFrequency;     
            }
        }

        public void SetJointDamping(float dampingRatio, float frequency)
        {
            if (joint == null) return;
            joint.dampingRatio = dampingRatio;
            joint.frequency = frequency;
        }

    }

    // ==============================
    // Strand Class
    // ==============================
    [Serializable]
    public class Strand
    {
        public BeardSegment[] segments;
        public int activeSegmentIndex = 0;
        public BeardSegment activeSegment => segments[activeSegmentIndex];
    }
}
