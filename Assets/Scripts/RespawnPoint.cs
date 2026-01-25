using UnityEngine;

public class RespawnPoint : MonoBehaviour
{
    private LevelManager levelManager;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    // 🔹 Wird true, sobald der Punkt aktiviert wurde
    public bool PointActivated { get; private set; } = false;

    private void Start()
    {
        levelManager = FindFirstObjectByType<LevelManager>();

        // Fallback falls nicht im Inspector gesetzt
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    public void SetActive(bool isActive)
    {
        if (isActive && !PointActivated)
        {
            PointActivated = true;
            animator.SetTrigger("Activate");
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (PointActivated)
            return;

        if (collision.CompareTag("Player"))
        {
            PointActivated = true;

            animator.SetTrigger("Activate");
            levelManager.ActivateRespawnPoint(this);

            SFXManager.instance.PlayRaiseFlagSound(collision.transform, 0.5f);
        }
    }
}
