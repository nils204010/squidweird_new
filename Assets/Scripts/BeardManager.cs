using UnityEngine;

public class BeardManager : MonoBehaviour
{
    [Header("Settings")]
    public int StrandCount = 5;
    public int segmentCountPerStrand = 10;
    public float segmentSpacing = 0.2f;
    public float dampingRatio = 0.7f;
    public float frequency = 5f;
    public int initActSeg = 3;
    public float pullForce = 15f; // Kraft beim Ziehen

    [Header("Segment Settings")]
    public Vector2 segmentSize = new Vector2(0.05f, 0.05f);
    public Color segmentColor = Color.saddleBrown;
    public Color actStrandColor = Color.brown;
    public Color actSegColor = Color.red;
    public Color invisibleColor = Color.clear;
    public float segmentMass = 1f;
    public float segmentGravityScale = 1f;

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
        UpdateStrands(); // Farben initial setzen
    }

    private void Update()
    {
        HandleStrandSwitch();
        HandleSegmentSwitch();
        HandlePullForce();
    }

    // ----------------------
    // STRÄHNEN ERZEUGEN
    // ----------------------
    private void GenerateBeard()
    {
        strands = new Strand[StrandCount];

        for (int i = 0; i < StrandCount; i++)
        {
            Strand strand = new Strand();
            strand.segments = new BeardSegment[segmentCountPerStrand];
            strands[i] = strand;

            Vector2 startPos = (Vector2)transform.position + new Vector2(i * 0.1f, -0.1f);
            Rigidbody2D previous = playerRb;

            for (int j = 0; j < segmentCountPerStrand; j++)
            {
                Vector2 spawnPos = startPos + Vector2.down * (j * segmentSpacing);

                bool isVisible = j <= initActSeg;
                Color segColor = isVisible ? segmentColor : invisibleColor;
                float segMass = isVisible ? segmentMass : 0f;

                BeardSegment segment = CreateSegment(spawnPos, previous, i, j, segColor, isVisible, segMass);

                strand.segments[j] = segment;
                previous = segment.rb;
            }

            strand.activeSegmentIndex = Mathf.Clamp(initActSeg, 0, segmentCountPerStrand - 1);
        }
    }

    // ----------------------
    // HILFSFUNKTION: SEGMENT ERZEUGEN
    // ----------------------
    private BeardSegment CreateSegment(
        Vector2 position,
        Rigidbody2D connectedBody,
        int strandIndex,
        int segmentIndex,
        Color color,
        bool visible,
        float mass)
    {
        GameObject segObj = new GameObject($"BeardSegment_{strandIndex}_{segmentIndex}");
        segObj.transform.position = position;

        Rigidbody2D rb = segObj.AddComponent<Rigidbody2D>();
        rb.mass = mass;
        rb.gravityScale = segmentGravityScale;

        SpriteRenderer sr = segObj.AddComponent<SpriteRenderer>();
        sr.sprite = GenerateCircleSprite();
        sr.color = color;
        segObj.transform.localScale = segmentSize;

        SpringJoint2D joint = segObj.AddComponent<SpringJoint2D>();
        joint.connectedBody = connectedBody;
        joint.autoConfigureConnectedAnchor = true;
        joint.distance = segmentSpacing;
        joint.dampingRatio = dampingRatio;
        joint.frequency = frequency;

        BeardSegment segment = new BeardSegment(rb, sr);
        segment.SetVisible(visible);

        return segment;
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
                if (Vector2.Distance(p, center) <= radius)
                    tex.SetPixel(x, y, Color.white);
                else
                    tex.SetPixel(x, y, clear);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, pixels, pixels), new Vector2(0.5f, 0.5f), pixels);
    }


    // ----------------------
    // FARBE & SICHTBARKEIT UPDATEN
    // ----------------------
    private void UpdateStrands()
    {
        int baseOrder = 0; // Basiswert für normale Segmente

        for (int i = 0; i < strands.Length; i++)
        {
            Strand strand = strands[i];
            Vector2 activePos = strand.segments[strand.activeSegmentIndex].rb.position;

            for (int j = 0; j < strand.segments.Length; j++)
            {
                BeardSegment seg = strand.segments[j];

                // Segment sichtbar, wenn Index <= activeSegmentIndex
                bool shouldBeVisible = j <= strand.activeSegmentIndex;

                // Sichtbarkeit & Masse setzen
                // Nur unsichtbare Segmente auf activePos setzen, sichtbare bleiben physikalisch korrekt
                seg.SetVisible(shouldBeVisible, !shouldBeVisible ? activePos : (Vector2?)null);

                // Standardfarbe für unsichtbare Segmente
                seg.sr.color = shouldBeVisible ? segmentColor : invisibleColor;

                // SortingOrder setzen (normale Strähnen)
                seg.sr.sortingOrder = baseOrder + j;
            }
        }

        // Aktive Strähne gelb färben und SortingOrder hochsetzen
        Strand activeStrand = strands[activeStrandIndex];
        for (int j = 0; j < activeStrand.segments.Length; j++)
        {
            BeardSegment seg = activeStrand.segments[j];
            if (seg.visible)
                seg.sr.color = actStrandColor;

            // Aktive Strähne immer vorne
            seg.sr.sortingOrder = 100 + j; // hoher Wert für Vordergrund
        }

        // Aktives Segment der aktiven Strähne rot färben
        activeStrand.segments[activeStrand.activeSegmentIndex].sr.color = actSegColor;
    }

    // ----------------------
    // STRÄHNEN WECHSEL MIT MAUSRAD (Wrap-Around)
    // ----------------------
    private void HandleStrandSwitch()
    {
        float scroll = Input.mouseScrollDelta.y;
        if (scroll == 0) return;

        if (scroll > 0)
            activeStrandIndex = (activeStrandIndex + 1) % strands.Length;
        else
            activeStrandIndex = (activeStrandIndex - 1 + strands.Length) % strands.Length;

        UpdateStrands();
    }

    // ----------------------
    // SEGMENT WECHSEL MIT W & S
    // ----------------------
    private void HandleSegmentSwitch()
    {
        Strand strand = strands[activeStrandIndex];

        if (Input.GetKeyDown(KeyCode.W))
            strand.activeSegmentIndex++;
        else if (Input.GetKeyDown(KeyCode.S))
            strand.activeSegmentIndex--;
        else
            return;

        strand.activeSegmentIndex = Mathf.Clamp(strand.activeSegmentIndex, 0, strand.segments.Length - 1);
        UpdateStrands();
    }

    // ----------------------
    // AKTIVES SEGMENT ZUR MAUS ZIEHEN
    // ----------------------
    private void HandlePullForce()
    {
        if (!Input.GetMouseButton(0)) return;

        BeardSegment seg = strands[activeStrandIndex].activeSegment;
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        Vector2 dir = mousePos - seg.rb.position;

        if (dir.magnitude > 1f)
            dir = dir.normalized;

        seg.rb.AddForce(dir * pullForce, ForceMode2D.Force);
    }

    [System.Serializable]
    public class BeardSegment
    {
        public Rigidbody2D rb;
        public SpriteRenderer sr;
        public bool visible = true;

        public BeardSegment(Rigidbody2D rb, SpriteRenderer sr)
        {
            this.rb = rb;
            this.sr = sr;
        }

        public void SetVisible(bool isVisible, Vector2? targetPos = null)
        {
            visible = isVisible;

            if (sr != null)
                sr.enabled = isVisible;

            if (rb != null)
            {
                rb.mass = isVisible ? 1f : 0f;

                // Nur Position setzen, wenn unsichtbar und targetPos übergeben wurde
                if (!isVisible && targetPos.HasValue)
                {
                    rb.position = targetPos.Value;
                    rb.linearVelocity = Vector2.zero;
                }
                // Wenn Segment wieder sichtbar wird, Position nicht ändern
            }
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
