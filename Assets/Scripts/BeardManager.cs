using System;
using UnityEngine;

public class BeardManager : MonoBehaviour
{
    [Header("Settings")]
    public int StrandCount = 5;
    public int segmentCountPerStrand = 10;
    public static float segmentSpacing = 0.2f;
    public static float dampingRatio = 0.7f;
    public static float frequency = 5f;
    public int initActSeg = 0;
    public float pullForce = 15f;

    [Header("Segment Settings")]
    public static Vector2 segmentSize = new Vector2(0.2f, 0.2f);
    public static Color segmentColor = Color.saddleBrown;
    public Color actStrandColor = Color.brown;
    public Color actSegColor = Color.red;
    public static Color invisibleColor = new Color(1f, 1f, 1f, 0.1f); //switch that to Color.clear if you want to hide these Segments
    public static float segmentMass = 1f;
    public static float segmentGravityScale = 1f;

    private Strand[] strands;
    private Rigidbody2D playerRb;
    private int activeStrandIndex = 0;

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
        HandlePullForce();
    }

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
                    visible: true
                );

                strand.segments[j] = segment;
                previous = segment.rb;
                segment.HideSeg();
            }

            strand.segments[0].ShowSeg();
            strand.activeSegmentIndex = 0;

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

    private void UpdateStrands()
    {
        for (int i = 0; i < strands.Length; i++)
        {
            Strand strand = strands[i];

            for (int j = 0; j < strand.segments.Length; j++)
            {
                BeardSegment seg = strand.segments[j];
                seg.sr.color = seg.visible ? segmentColor : invisibleColor;

                // Grundsortierung
                seg.sr.sortingOrder = 50 + j; // 50+ damit immer vor Player
            }
        }

        // Aktive Strähne immer noch weiter vorne
        Strand activeStrand = strands[activeStrandIndex];
        for (int j = 0; j < activeStrand.segments.Length; j++)
        {
            BeardSegment seg = activeStrand.segments[j];
            if (seg.visible)
                seg.sr.color = actStrandColor;

            seg.sr.sortingOrder = 100 + j; // noch höher, Vordergrund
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

        if (Input.GetKeyDown(KeyCode.W) && strand.activeSegmentIndex < strand.segments.Length - 1)
        {
            strand.activeSegmentIndex++;
            strand.segments[strand.activeSegmentIndex].ShowSeg();
        }
        else if (Input.GetKeyDown(KeyCode.S) && strand.activeSegmentIndex > 0)
        {
            strand.segments[strand.activeSegmentIndex].HideSeg();
            strand.activeSegmentIndex--;
        }
        else return;

        UpdateStrands();
    }

    private void HandlePullForce()
    {
        if (!Input.GetMouseButton(0)) return;

        BeardSegment seg = strands[activeStrandIndex].activeSegment;
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mousePos - seg.rb.position;

        if (dir.magnitude > 1f) dir = dir.normalized;

        seg.rb.AddForce(dir * pullForce, ForceMode2D.Force);
    }

    public class BeardSegment
    {
        public Rigidbody2D rb;
        public SpriteRenderer sr;
        public bool visible;

        private Rigidbody2D connectedBody;
        private float distance;
        private float dampingRatio;
        private float frequency;
        private SpringJoint2D joint;

        public BeardSegment(Vector2 position, Rigidbody2D previous, int strandIndex, int segmentIndex,
                            Sprite sprite, bool visible)
        {
            this.visible = visible;

            GameObject segObj = new GameObject($"BeardSegment_{strandIndex}_{segmentIndex}");
            segObj.transform.position = position;

            rb = segObj.AddComponent<Rigidbody2D>();
            rb.mass = segmentMass;
            rb.gravityScale = segmentGravityScale;
            rb.bodyType = visible ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;

            sr = segObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = visible ? segmentColor : invisibleColor;
            segObj.transform.localScale = segmentSize;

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
            AddJoint();
        }

        public void HideSeg()
        {
            if (!visible) return;

            visible = false;
            rb.bodyType = RigidbodyType2D.Kinematic;
            sr.color = invisibleColor;
            RemoveJoint();
        }
    }

    [System.Serializable]
    public class Strand
    {
        public BeardSegment[] segments;
        public int activeSegmentIndex = 0;
        public BeardSegment activeSegment => segments[activeSegmentIndex];
    }
}
