using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;


public class BeardManager : MonoBehaviour
{
    // ==============================
    // Settings
    // ==============================
    [Header("Settings")]
    public Rigidbody2D playerRb;
    public int StrandCount = 5;
    public int segmentCountPerStrand = 30;
    public float segmentSpacing = 0.6f;
    public float dampingRatio = 0.7f;
    public float frequency = 10f;
    public int initActSeg = 3;
    public int minimumSegs = 3;
    public float pullForce = 50f;

    [Header("Segment Settings")]
    public float lineMultiplier = 1.2f;
    public static Vector2 segmentSize = new Vector2(0.4f, 0.4f);
    public static Color segmentColor = Color.mediumPurple;
    public Color actStrandColor = Color.purple;
    public Color actSegColor = Color.red;
    public static Color invisibleColor = Color.clear;
    public static float segmentMass = 1f;
    public static float segmentGravityScale = 1f;
    public LayerMask beardLayer;

    [Header("Anchor Settings")]
    public LayerMask anchorLayer;

    [Header("Breaking Settings")]
    public float maxStretch = 3f;
    public float jointOverloadDuration = 2f;
    
    [Header("Clone Settings")]
    public LayerMask bridgeLayer;
    
    
    [Header("Custom Sprites")]
    public Sprite spriteLong;   // erstes Bild
    public Sprite spriteTip;    // zweites Bild
    public Sprite spriteNode;   // drittes Bild
    public Material squidMaterial;

    [Header("Music")]
    public AdaptiveMusicManager musicManager;

    [Header("Auto Attach")]
    public KeyCode autoAttachKey = KeyCode.Q;
    public float autoAttachRadius = 2.5f;
    
    [Header("Auto Attach Soft Pull")]
    //public KeyCode autoAttachKey = KeyCode.Q;
    //public float autoAttachRadius = 3f;
    public float softPullForce = 25f;
    public float attachDistance = 0.25f;

   [Header("Biomass Connection")]
    public SquidBiomass biomassController; // Referenz zum neuen Skript
    public float biomassCostPerSegment = 1.0f;

    // ==============================
    // Private Fields
    // ==============================
    private Strand[] strands;
    
    private int activeStrandIndex = 0;
    
    //Clones
    private List<Strand> clones;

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
        HandleResetTest();
        
        HandleCut();
        HandlePullForce();
        HandleSegmentSwitchWithKeepingAnchor();
        HandleSegmentSwitch();
        UpdateInvisibleSegments();
        HandleStrandSwitch();
        HandleDetachInput();
        HandleDetachAllInput();
        HandleAutoAttach();
        //HandleAutoAttachSoftPull();
        UpdateAnchorPulses();

        foreach (var strand in strands)
        {
            for (int i = 0; i < strand.segments.Length; i++)
            {
                
                if (i > minimumSegs && i < strand.activeSegmentIndex)
                {
                    strand.segments[i].UpdateJointForce(
                        Time.deltaTime,
                        segmentSpacing * maxStretch,
                        jointOverloadDuration
                    );
                }
                
                strand.segments[i].UpdateLine(segmentSpacing * maxStretch);
                strand.segments[i].UpdateSegmentLineWidth(segmentSize.x * lineMultiplier);

            }
        }

        if (clones != null && clones.Count > 0)
        {
            foreach (var strand in clones)
            {
                for (int i = 0; i < strand.segments.Length - 1; i++)
                {
                    if (strand.segments[i] != null && strand.segments[i + 1] != null)
                    {
                        strand.segments[i].UpdateCloneLine();
                        
                    }
                }
                
                var last = strand.segments[strand.segments.Length - 1];
                if (last != null)
                {
                    last.UpdateCloneLine();
                }
            }
        }

        UpdateMusicTension();
    }
    
    void FixedUpdate()
    {
        Vector2 playerPos = transform.position;

        // nächstes Segment unter dem Spieler finden
        foreach (var strand in strands)
        {
            for (int i = 0; i < strand.segments.Length - 1; i++)
            {
                var seg = strand.segments[i];
                var next = strand.segments[i + 1];
                if (playerPos.y < seg.rb.position.y && playerPos.y > next.rb.position.y)
                {
                    // Kraft auf beide Segmente verteilen
                    Vector2 downwardForce = new Vector2(0, -playerRb.mass * 9.81f / 2f);
                    seg.rb.AddForce(downwardForce);
                    next.rb.AddForce(downwardForce);
                    return;
                }
            }
        }
    }

    public enum AttachReason
    {
        UserAction,
        SegmentTransfer,
        CloneRestore
    }

    public enum DetachReason
    {
        UserAction,
        SegmentTransfer,
        Cut,
        CloneCleanup
    }


    // ==============================
    // Adaptive Music
    // ==============================

    void UpdateMusicTension()
    {
        float maxStress = 0f;

        foreach (var strand in strands)
        {
            foreach (var seg in strand.segments)
            {
                if (!seg.visible) continue;

                maxStress = Mathf.Max(maxStress, seg.CurrentStress01);
            }
        }

        // Stress (0–1) → Spannung (0–7)
        int tensionLevel = Mathf.RoundToInt(maxStress * 7f);

        musicManager.SetTension(tensionLevel);
    }

    // ==============================
    // Beard Generation
    // ==============================
    private void GenerateBeard()
    {
        strands = new Strand[StrandCount];
        //Sprite circleSprite = GenerateCircleSprite();
        // dein Sprite für normale Segmente
        Sprite segmentSprite = spriteNode;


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
                    spawnPos,
                    previous,
                    i,
                    j,
                    segmentSprite,
                    true,
                    beardLayer,
                    this
                );



                strand.segments[j] = segment;
                previous = segment.rb;
                segment.HideSeg();
            }

            // Anfangssegmente sichtbar machen
            strand.segments[0].ShowSeg();
            for (int t = 0; t < initActSeg; t++)
            {
                strand.segments[t + 1].ShowSeg();
                strand.activeSegmentIndex = t + 1;
            }
        }
    }

    /*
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
    */

    // ==============================
    // Strand & Segment Updates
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
            }
        }

        // Highlight active strand
        Strand activeStrand = strands[activeStrandIndex];
        for (int j = 0; j < activeStrand.segments.Length; j++)
        {
            BeardSegment seg = activeStrand.segments[j];
            if (seg.visible)
                seg.sr.color = actStrandColor;
        }

        BeardSegment active = activeStrand.segments[activeStrand.activeSegmentIndex];
        active.sr.color = actSegColor;
        active.sr.sprite = spriteTip;
        UpdateActiveSegmentSprite(activeStrand);

    }
    
    public void UpdateActiveSegmentSprite(Strand strand)
    {
        for (int i = 0; i < strand.segments.Length; i++)
        {
            BeardSegment seg = strand.segments[i];

            if (i == strand.activeSegmentIndex)
            {
                seg.sr.sprite = spriteTip;
            }
            else
            {
                seg.sr.sprite = spriteNode; // du musst das speichern!
            }
        }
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
                    // Vorheriges Segment
                    Rigidbody2D prev = j == 0 ? playerRb : strand.segments[j - 1].rb;

                    // Richtung zum Mauszeiger
                    Vector2 dir = (mousePos - prev.position).normalized;

                    // Zielposition berechnen
                    Vector2 targetPos = prev.position + dir * segmentSpacing;

                    // Rigidbody korrekt bewegen
                    seg.rb.MovePosition(targetPos);

                    // Velocity zurücksetzen
                    seg.rb.linearVelocity = Vector2.zero;
                    seg.rb.angularVelocity = 0f;
                }
            }
        }
    }




    // ==============================
    // *** FIXED ***
    // ==============================
    private void BreakAtIndex(int strandIndex, int segmentIndex)
    {
        Clone(strandIndex, segmentIndex);

        // Zugriff auf den gerade erzeugten Klon
        Strand clone = clones[clones.Count - 1];

        // ActiveSegmentIndex des Klons auf das letzte sichtbare Segment setzen
        clone.activeSegmentIndex = segmentIndex > 0 ? segmentIndex - 1 : 0;

        for (int i = segmentCountPerStrand - 1; i > segmentIndex; i--)
        {
            strands[strandIndex].segments[i].DetachFromAnchor(DetachReason.Cut);
            strands[strandIndex].segments[i].HideSeg(); 
            strands[strandIndex].activeSegmentIndex = i - 1;
        }
        strands[strandIndex].activeSegment.DetachFromAnchor();
        UpdateStrands();
    }


    private void Clone(int strandIndex, int breakIndex)
{
    Strand original = strands[strandIndex];
    Strand clone = new Strand();
    clone.segments = new BeardSegment[original.segments.Length];

    Sprite circleSprite = spriteNode;

    for (int i = 0; i < original.segments.Length; i++)
    {
        BeardSegment origSeg = original.segments[i];
        Rigidbody2D prevSegRb = i == 0 ? null : clone.segments[i - 1].rb;

        // Neues Segment erstellen
        BeardSegment newSeg = new BeardSegment(
            position: origSeg.rb.position,
            previous: prevSegRb,
            strandIndex: strandIndex,
            segmentIndex: i,
            sprite: circleSprite,
            visible: origSeg.visible,
            beardLayer: bridgeLayer,
            manager: this
        );

        // Sichtbarkeit übernehmen
        if (i >= breakIndex && origSeg.visible)
            newSeg.ShowSeg();
        else
            newSeg.HideSeg();

        // Layer für Brücken setzen
        int layer = 0;
        int maskValue = bridgeLayer.value;
        while (maskValue > 1)
        {
            maskValue >>= 1;
            layer++;
        }
        newSeg.rb.gameObject.layer = layer;

        // Anker übernehmen oder Rigidbody dynamisch setzen
        if (origSeg.attachedAnchor != null)
            newSeg.AttachToAnchor(origSeg.attachedAnchor, AttachReason.CloneRestore);
        else
            newSeg.rb.bodyType = RigidbodyType2D.Dynamic;

        clone.segments[i] = newSeg;
    }

    // SpringJoints zwischen Segmenten setzen (niemals zum Spieler)
    for (int i = 1; i < clone.segments.Length; i++)
    {
        if (clone.segments[i].attachedAnchor == null && clone.segments[i - 1].attachedAnchor == null)
        {
            clone.segments[i].rb.bodyType = RigidbodyType2D.Dynamic;
            clone.segments[i].AddJointToBody(clone.segments[i - 1].rb);
        }
    }

    // Erstes Segment dynamisch, wenn kein Anker
    if (clone.segments[0].attachedAnchor == null)
        clone.segments[0].rb.bodyType = RigidbodyType2D.Dynamic;

    // ActiveSegmentIndex kopieren
    clone.activeSegmentIndex = original.activeSegmentIndex;

    // Clones-Liste initialisieren
    if (clones == null)
        clones = new List<Strand>();
    clones.Add(clone);
    
    GameObject bridgeObj = new GameObject($"BridgeCollider_{strandIndex}");
    var bcg = bridgeObj.AddComponent<BridgeColliderGenerator>();

    Transform[] segs = new Transform[clone.segments.Length];
    for (int i = 0; i < clone.segments.Length; i++)
        segs[i] = clone.segments[i].rb.transform;

    var result = new List<Transform>();

    bool firstHiddenAdded = false;

    for (int i = 0; i < clone.segments.Length; i++)
    {
        var seg = clone.segments[i];

        if (seg.visible)
        {
            result.Add(seg.rb.transform);
        }
        else
        {
            if (!firstHiddenAdded)
            {
                result.Add(seg.rb.transform); 
                firstHiddenAdded = true;
            }
        }
    }

    bcg.segmentTransforms = result.ToArray();

}




    // ==============================
    // Input Handling
    // ==============================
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
    private void HandleStrandSwitch()
    {
        //float scroll = Input.mouseScrollDelta.y;
        //if (scroll == 0) return;

        //activeStrandIndex = (activeStrandIndex + (scroll > 0 ? 1 : strands.Length - 1)) % strands.Length;
        //UpdateStrands();

        bool changed = false;

        // Mouse scroll handling
        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0)
        {
            activeStrandIndex =
                (activeStrandIndex + (scroll > 0 ? 1 : strands.Length - 1)) % strands.Length;
            changed = true;
        }

        // Number key handling (1–5)
        for (int i = 0; i < Mathf.Min(5, strands.Length); i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                activeStrandIndex = i;
                changed = true;
                break;
            }
        }

        if (changed)
        {
            UpdateStrands();
        }
    }

    private float wTimer = 0f;
    private float sTimer = 0f;

    private void HandleSegmentSwitch()
    {
        Strand strand = strands[activeStrandIndex];

        // W = VERLÄNGERN (Kostet Masse)
        HandleKey(KeyCode.W, ref wTimer, () =>
        {
            // PRÜFUNG: Haben wir ein Biomass-Skript UND genug Masse?
            if (biomassController != null)
            {
                if (!biomassController.HasEnoughBiomass(biomassCostPerSegment)) 
                {
                    return; // Nicht genug Masse -> Abbruch
                }
            }

            if (strand.activeSegmentIndex < strand.segments.Length - 1)
            {
                BeardSegment oldActive = strand.activeSegment;
                bool wasAttached = oldActive.IsAttached;
                GameObject oldAnchor = oldActive.attachedAnchor;

                // BEZAHLEN
                if (biomassController != null) 
                    biomassController.SpendBiomass(biomassCostPerSegment);

                strand.activeSegmentIndex++;
                BeardSegment newActive = strand.activeSegment;
                newActive.ShowSeg();

                if (wasAttached && oldAnchor != null)
                {
                    oldActive.DetachFromAnchor(DetachReason.SegmentTransfer);
                    newActive.AttachToAnchor(oldAnchor, AttachReason.SegmentTransfer);
                }

                UpdateStrands();
            }
        });

        // S = VERKÜRZEN (Gibt Masse zurück)
        HandleKey(KeyCode.S, ref sTimer, () =>
        {
            if (strand.activeSegmentIndex > minimumSegs)
            {
                BeardSegment oldActive = strand.activeSegment;
                bool wasAttached = oldActive.IsAttached;
                GameObject oldAnchor = oldActive.attachedAnchor;

                strand.segments[strand.activeSegmentIndex].HideSeg();
                strand.activeSegmentIndex--;
                BeardSegment newActive = strand.activeSegment;

                // ZURÜCKBEKOMMEN
                if (biomassController != null) 
                    biomassController.GainBiomass(biomassCostPerSegment);

                if (wasAttached && oldAnchor != null)
                {
                    oldActive.DetachFromAnchor(DetachReason.SegmentTransfer);
                    newActive.AttachToAnchor(oldAnchor, AttachReason.SegmentTransfer);
                }

                UpdateStrands();
            }
        });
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

    private bool isResetting = false;

    private void HandlePullForce()
    {
        if (isResetting) return; // Pull während Reset deaktiviert
        if (!Input.GetMouseButton(0)) return;

        BeardSegment seg = strands[activeStrandIndex].activeSegment;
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

    public void DetachAll()
    {
        foreach (var strand in strands)
            {
                foreach (var segment in strand.segments)
                {
                    segment.DetachFromAnchor();
                }
            }
        Debug.Log("All detached");
    }
    
    
    private void HandleCut()
    {
        if (Input.GetKeyDown(KeyCode.C))
        {
            BreakAtIndex(activeStrandIndex, minimumSegs);
        }
    }

    private void HandleAutoAttach()
    {
        if (!Input.GetKeyDown(autoAttachKey))
            return;

        BeardSegment seg = strands[activeStrandIndex].activeSegment;

        // schon attached → nichts tun
        if (seg.IsAttached)
            return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            seg.rb.position,
            autoAttachRadius,
            anchorLayer
        );

        if (hits.Length == 0)
            return;

        // nächsten Anchor finden
        Collider2D nearest = null;
        float minDist = float.MaxValue;

        foreach (var h in hits)
        {
            float d = Vector2.Distance(seg.rb.position, h.transform.position);
            if (d < minDist)
            {
                minDist = d;
                nearest = h;
            }
        }

        if (nearest != null)
        {
            seg.AttachToAnchor(nearest.gameObject);
        }
    }

    private void HandleAutoAttachSoftPull()
    {
        if (!Input.GetKey(autoAttachKey))
            return;

        BeardSegment seg = strands[activeStrandIndex].activeSegment;

        if (seg.IsAttached)
            return;

        // Anchor suchen
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            seg.rb.position,
            autoAttachRadius,
            anchorLayer
        );

        if (hits.Length == 0)
            return;

        Collider2D nearest = null;
        float minDist = float.MaxValue;

        foreach (var h in hits)
        {
            float d = Vector2.Distance(seg.rb.position, h.transform.position);
            if (d < minDist)
            {
                minDist = d;
                nearest = h;
            }
        }

        if (nearest == null)
            return;

        Vector2 dir = (Vector2)nearest.transform.position - seg.rb.position;
        float dist = dir.magnitude;

        // 🎯 Soft Pull
        dir.Normalize();
        seg.rb.AddForce(dir * softPullForce, ForceMode2D.Force);

        // 🤝 Attach wenn nah genug
        if (dist <= attachDistance)
        {
            seg.AttachToAnchor(nearest.gameObject);
        }
    }

    private void UpdateAnchorPulses()
    {
        BeardSegment seg = strands[activeStrandIndex].activeSegment;
        if (seg == null) return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            seg.rb.position,
            autoAttachRadius,
            anchorLayer
        );

        // Alle AnchorPulse deaktivieren
        foreach (var pulse in FindObjectsByType<AnchorPulse>(FindObjectsSortMode.None))
        {
            pulse.SetPulsing(false);
        }

        // Nur Anchors im Radius aktivieren
        foreach (var h in hits)
        {
            AnchorPulse pulse = h.GetComponent<AnchorPulse>();
            if (pulse != null)
            {
                pulse.SetPulsing(true);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (strands == null || strands.Length == 0) return;

        Gizmos.color = Color.cyan;
        var seg = strands[activeStrandIndex]?.activeSegment;
        if (seg != null)
            Gizmos.DrawWireSphere(seg.rb.position, autoAttachRadius);
    }
    public void ResetAll()
    {
        isResetting = true;  // Pull deaktivieren

        //biomasse zurücksetzen
        if (biomassController != null)
        {
            biomassController.ResetBiomass(10f); // 10f oder dein Startwert
        }

        // --- Physics reset & detach ---
        DetachAll(); // Originale

        if (clones != null)
        {
            foreach (var clone in clones)
            {
                foreach (var seg in clone.segments)
                {
                    seg.DetachFromAnchor(DetachReason.CloneCleanup);
                    seg.rb.linearVelocity = Vector2.zero;
                    seg.rb.angularVelocity = 0f;
                    seg.rb.Sleep();
                }
            }
        }

        foreach (var rb in GetComponentsInChildren<Rigidbody2D>())
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.Sleep();
        }

        // --- GameObjects löschen ---
        foreach (Transform child in transform)
            Destroy(child.gameObject);

        foreach (var bridge in FindObjectsByType<BridgeColliderGenerator>(FindObjectsSortMode.None))
            Destroy(bridge.gameObject);

        clones?.Clear();
        clones = null;
        strands = null;
        activeStrandIndex = 0;

        // --- Beard neu generieren ---
        GenerateBeard();
        UpdateStrands();

        isResetting = false; // Pull wieder aktiv

        Debug.Log("Beard vollständig zurückgesetzt (inkl. Clones, Pull deaktiviert während Reset).");
    }

    
    private void HandleResetTest()
    {
        if (Input.GetKeyDown(KeyCode.K))
        {
            ResetAll();
        }
    }


    // ==============================
    // BeardSegment Class
    // ==============================
    public class BeardSegment
    {
        private int strandIndex;
        public int segmentIndex;
        private BeardManager manager;

        public Rigidbody2D rb;
        public SpriteRenderer sr;
        private LineRenderer lr;
        private EdgeCollider2D edgeCollider;
        public bool visible;
        public bool IsAttached => attachedAnchor != null;

        private Rigidbody2D connectedBody;
        private float distance;
        private SpringJoint2D joint;
        public GameObject attachedAnchor;
        private FixedJoint2D anchorjoint;

        private float overloadTimer = 0f;

        public BeardSegment(Vector2 position, Rigidbody2D previous, int strandIndex, int segmentIndex,
            Sprite sprite, bool visible, LayerMask beardLayer, BeardManager manager)
        {
            this.manager = manager;
            this.strandIndex = strandIndex;
            this.segmentIndex = segmentIndex;
            this.visible = visible;

            GameObject segObj = new GameObject($"BeardSegment_{strandIndex}_{segmentIndex}");
            // WICHTIG: Als Kind setzen
            segObj.transform.parent = manager.transform;
            
            segObj.transform.position = position;

            var proxy = segObj.AddComponent<BeardSegmentProxy>();
            proxy.Init(this);

            // Layer aus Mask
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
            rb.constraints &= ~RigidbodyConstraints2D.FreezeAll;

            sr = segObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = visible ? segmentColor : invisibleColor;
            segObj.transform.localScale = segmentSize;

            lr = segObj.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            float initialWidth = segmentSize.x;
            lr.startWidth = initialWidth;
            lr.endWidth = initialWidth;
            lr.enabled = visible;
            lr.material = manager.squidMaterial;
            lr.startColor = Color.black;
            lr.endColor = Color.black;
            
            sr.sortingOrder = 199;
            lr.sortingOrder = 198;

            CircleCollider2D col = segObj.AddComponent<CircleCollider2D>();
            col.radius = 2f * Mathf.Max(segmentSize.x, segmentSize.y);
            col.isTrigger = true;

            connectedBody = previous;
            distance = manager.segmentSpacing;

            // SpringJoint erstellen
            if (visible && previous != null) AddJoint();            
        }

        private void AddJoint()
        {
            if (joint != null) return;

            joint = rb.gameObject.AddComponent<SpringJoint2D>();
            joint.connectedBody = connectedBody;
            joint.autoConfigureConnectedAnchor = false;
            joint.distance = distance;
            joint.dampingRatio = manager.dampingRatio;
            joint.frequency = manager.frequency;

            Transform jointTransform = joint.transform;
            SFXManager.instance.PlayAddSegmentSound(jointTransform, 0.5f);
        }
        

        private void RemoveJoint()
        {
            if (joint != null)
            {
                Transform jointTransform = joint.transform;
                UnityEngine.Object.Destroy(joint);
                joint = null;
                SFXManager.instance.PlayRemoveSegmentSound(jointTransform, 0.5f);
            }
        }

        public void ShowSeg()
        {
            if (visible) return;
            
            rb.bodyType = RigidbodyType2D.Dynamic;
            sr.color = segmentColor;
            lr.enabled = true;
            visible = true;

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

            public void AttachToAnchor(GameObject anchor, AttachReason reason = AttachReason.UserAction)
            {
                if (attachedAnchor != null || anchor.GetComponent<Rigidbody2D>() == null) return;

                attachedAnchor = anchor;

                Transform anchorTransform = anchor.transform;

                if (anchorjoint == null)
                {
                    anchorjoint = rb.gameObject.AddComponent<FixedJoint2D>();
                    this.rb.position = anchor.transform.position;
                }
                
                anchorjoint.connectedBody = anchor.GetComponent<Rigidbody2D>();
                anchorjoint.enableCollision = false;

            
                if (reason == AttachReason.UserAction)
                {
                    SFXManager.instance.PlayAttachSound(anchor.transform, 0.5f);
                }            
                
            }

        public void DetachFromAnchor(DetachReason reason = DetachReason.UserAction)
        {
            if (attachedAnchor == null) return;

            Transform anchorTransform = attachedAnchor.transform;

            attachedAnchor = null;

            if (anchorjoint != null)
            {
                Destroy(anchorjoint); // Joint komplett entfernen
                anchorjoint = null;
            }

            if (reason == DetachReason.UserAction)
            {
                SFXManager.instance.PlayDetachSound(anchorTransform, 0.5f);
            }

            
        }

        public void UpdateJointForce(float deltaTime, float maxDistance, float overloadDuration)
        {
            if (joint == null) return;

            float currentDistance = Vector2.Distance(rb.position, connectedBody.position);

            // Überlast-Timer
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
            Debug.Log($"Joint zwischen {rb.name} und {connectedBody.name} bricht jetzt!");
            manager.BreakAtIndex(strandIndex, segmentIndex);
        }

        public void BreakFromExternalHit() 
        {
            if (joint != null)
            {
                BreakJoint();
            }
        }
        
        public void UpdateLine(float maxDistance)
        {
            if (!lr.enabled || joint == null) return;

            lr.SetPosition(0, rb.position);
            lr.SetPosition(1, joint.connectedBody.position);

            UpdateLineColor(maxDistance);
            
        }

        public void UpdateCloneLine()
        {
            if (!lr.enabled || joint == null) return;

            lr.SetPosition(0, rb.position);
            lr.SetPosition(1, joint.connectedBody.position);
            
        }

        
        private void UpdateLineColor(float maxDistance)
        {
            if (!lr.enabled || joint == null) return;

            float currentDistance = Vector2.Distance(rb.position, connectedBody.position);
            float stress = Mathf.InverseLerp(distance, maxDistance, currentDistance); 
            stress = Mathf.Clamp01(stress);

            // Grün = entspannt, Rot = stark gestresst
            Color c = Color.Lerp(Color.mediumPurple, Color.red, stress);

            lr.startColor = c;
            lr.endColor = c;
        }
        
        // In BeardSegment
        public void AddJointToBody(Rigidbody2D body)
        {
            if (joint != null) Destroy(joint);

            connectedBody = body;

            joint = rb.gameObject.AddComponent<SpringJoint2D>();
            joint.connectedBody = connectedBody;
            joint.autoConfigureConnectedAnchor = false;
            joint.distance = manager.segmentSpacing;
            joint.dampingRatio = 1;
            joint.frequency = manager.frequency * 100;
        }
        
        public void UpdateSegmentLineWidth(float initialWidth)
        {
            int active = manager.strands[strandIndex].activeSegmentIndex;
            if (active <= 0) active = 1;

            float startWidth = initialWidth - ((segmentIndex - 1) * 0.3f / active);
            float endWidth = initialWidth - (segmentIndex * 0.3f / active);

            // nicht negativ werden lassen
            if (startWidth < 0.05f) startWidth = 0.05f;
            if (endWidth < 0.05f) endWidth = 0.05f;

            lr.startWidth = endWidth;
            lr.endWidth   = startWidth;
        }

    //Adaptive Music
        public float CurrentStress01
        {
            get
            {
                if (joint == null || connectedBody == null)
                    return 0f;

                float currentDistance = Vector2.Distance(rb.position, connectedBody.position);
                float maxDistance = manager.segmentSpacing * manager.maxStretch;

                return Mathf.Clamp01(
                    Mathf.InverseLerp(distance, maxDistance, currentDistance)
                );
            }
        }    


    }

    // ==============================
    // Strand Class
    // ==============================
    [System.Serializable]
    public class Strand
    {
        public BeardSegment[] segments;
        public int activeSegmentIndex = 0;
        public BeardSegment activeSegment => segments[activeSegmentIndex];
    }
}

[RequireComponent(typeof(EdgeCollider2D))]
public class BridgeColliderGenerator : MonoBehaviour
{
    [Header("Zu befüllende Segmente (BeardSegment[])")]
    public Transform[] segmentTransforms;

    private EdgeCollider2D edge;

    void Awake()
    {
        edge = GetComponent<EdgeCollider2D>();
        edge.edgeRadius = 0.05f;        // Dicke der begehbaren Fläche
        edge.isTrigger = false;         // Muss solide sein
    }

    void LateUpdate()
    {
        if (segmentTransforms == null || segmentTransforms.Length < 2)
            return;

        // lokaler Punkt-Puffer
        Vector2[] points = new Vector2[segmentTransforms.Length];

        for (int i = 0; i < segmentTransforms.Length; i++)
        {
            // von world space → in collider-lokalen space umrechnen
            points[i] = transform.InverseTransformPoint(segmentTransforms[i].position);
        }
        
        edge.points = points;
        
    }

}