using UnityEngine;
using System.Collections.Generic;

public class SquidBiomass : MonoBehaviour
{
    [Header("Settings")]
    public float currentBiomass = 10f;
    public float minBiomass = 2f;
    public float maxBiomass = 100f;

    [Header("References")]
    [Tooltip("Zieh hier das Kind-Objekt 'BodyVisuals' rein")]
    public Transform visualBody; 

    [Tooltip("CircleCollider2D vom Kind-Objekt 'Head'")]
    public CircleCollider2D headCollider;
    
    [Header("Scaling")]
    public float massScaleFactor = 0.05f; 

    [Header("Eating")]
    public string foodTag = "Consumable";
    public float nutritionPerFood = 5f;
    public float suckRadius = 2.0f; 
    public float suckSpeed = 10f;

    // Private vars
    private Rigidbody2D rb;
    private CircleCollider2D col; 
    private List<GameObject> currentTargets = new List<GameObject>();
    
    // Speicher für Originalwerte
    private Vector3 initialVisualScale; 
    private float initialColliderRadius;
    private float initialMass; // <--- NEU: Speichert die Masse aus dem Rigidbody
    private float startBiomass;   
    private float initialHeadColliderRadius;
    private Vector2 initialHeadColliderOffset;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<CircleCollider2D>();

        if (visualBody == null)
        {
            Debug.LogError("Bitte weise 'visualBody' im Inspector zu!");
            return;
        }
        
        // 1. Speichern der Startwerte
        initialVisualScale = visualBody.localScale;
        startBiomass = currentBiomass;
        
        if (col != null) initialColliderRadius = col.radius;
        if (rb != null)  initialMass = rb.mass; // <--- NEU: Wir merken uns, was im Inspector stand
        
        if (headCollider == null)
            headCollider = transform.Find("Head").GetComponent<CircleCollider2D>();
        if (headCollider != null)
            initialHeadColliderRadius = headCollider.radius;
            initialHeadColliderOffset = headCollider.offset;

        

        UpdateBodySize();
    }

    private void Update()
    {
        ScanForFood();
        ProcessSuction();
    }

    // =================================================================
    // PUBLIC METHODS
    // =================================================================
    public bool HasEnoughBiomass(float cost) => (currentBiomass - cost >= minBiomass);

    public void SpendBiomass(float amount) {
        currentBiomass -= amount;
        UpdateBodySize();
    }
    public void GainBiomass(float amount) {
        currentBiomass += amount;
        if (currentBiomass > maxBiomass) currentBiomass = maxBiomass;
        UpdateBodySize();
    }
    public void ResetBiomass(float resetAmount) {
        currentBiomass = resetAmount;
        currentTargets.Clear(); 
        UpdateBodySize();
    }

    // =================================================================
    // SIZE & MASS CALCULATION
    // =================================================================

    private void UpdateBodySize()
    {
        // 1. Berechnung der Differenz (Wie viel haben wir zugenommen/abgenommen?)
        float biomassDiff = currentBiomass - startBiomass;
        
        // ---------------------------------------------------------
        // A) VISUALS & COLLIDER (Skalierung)
        // ---------------------------------------------------------
        float scaleChange = biomassDiff * massScaleFactor;

        Vector3 newVisualScale = initialVisualScale + new Vector3(scaleChange, scaleChange, 0f);
        
        // Limitieren (nicht negativ werden)
        newVisualScale.x = Mathf.Max(0.1f, newVisualScale.x);
        newVisualScale.y = Mathf.Max(0.1f, newVisualScale.y);

        if (visualBody != null)
        {
            visualBody.localScale = newVisualScale;
        }

        if (col != null)
        {
            // Verhältnis berechnen für den Radius
            float ratio = newVisualScale.x / initialVisualScale.x;
            col.radius = initialColliderRadius * ratio;
        }

        if (headCollider != null)
        {
            float ratio = newVisualScale.x / initialVisualScale.x;
            float newRadius = initialHeadColliderRadius * ratio;
            float radiusDiff = newRadius - initialHeadColliderRadius;

            headCollider.radius = newRadius;

            // Offset kompensieren (unten fixieren)
            headCollider.offset = initialHeadColliderOffset + Vector2.up * radiusDiff;

            Debug.Log(headCollider.offset);
            Debug.Log(headCollider.radius);
        }

        // ---------------------------------------------------------
        // B) MASSE (Additiv)
        // ---------------------------------------------------------
        if (rb != null)
        {
            // Neue Masse = Die Masse aus dem Inspector + Die Veränderung der Biomasse
            float newMass = initialMass + biomassDiff;
            
            // Sicherheitscheck: Masse darf nicht 0 oder negativ sein
            rb.mass = Mathf.Max(0.1f, newMass);
        }
    }

    // =================================================================
    // SUCTION LOGIC (Unverändert)
    // =================================================================
    private void ScanForFood()
    {
        float scaleRef = (visualBody != null) ? visualBody.localScale.x : 1f;
        float currentRealRadius = suckRadius * scaleRef;

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, currentRealRadius);

        foreach (var hit in hits)
        {
            if (hit.CompareTag(foodTag) && !currentTargets.Contains(hit.gameObject))
            {
                StartSucking(hit.gameObject);
            }
        }
    }
    
    private void StartSucking(GameObject food) { 
        currentTargets.Add(food);
        var foodCol = food.GetComponent<Collider2D>();
        var foodRb = food.GetComponent<Rigidbody2D>();
        if (foodCol != null) foodCol.enabled = false; 
        if (foodRb != null) { foodRb.bodyType = RigidbodyType2D.Kinematic; foodRb.linearVelocity = Vector2.zero; foodRb.angularVelocity = 0f; }
    }
    
    private void ProcessSuction() { 
        for (int i = currentTargets.Count - 1; i >= 0; i--) {
            GameObject food = currentTargets[i];
            if (food == null) { currentTargets.RemoveAt(i); continue; }
            float dist = Vector2.Distance(transform.position, food.transform.position);
            if (dist < 0.2f) { Eat(food); currentTargets.RemoveAt(i); }
            else { 
                food.transform.position = Vector2.MoveTowards(food.transform.position, transform.position, suckSpeed * Time.deltaTime);
                food.transform.localScale = Vector3.Lerp(food.transform.localScale, Vector3.zero, Time.deltaTime * 5f);
            }
        }
    }
    
    private void Eat(GameObject food) {
        SFXManager.instance.PlayMunchSound(food.transform, .5f);
        GainBiomass(nutritionPerFood);
        Destroy(food);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        float scaleRef = (visualBody != null) ? visualBody.localScale.x : transform.localScale.x;
        Gizmos.DrawWireSphere(transform.position, suckRadius * scaleRef);
    }
}