using UnityEngine;

public class RespawnPoint : MonoBehaviour
{
    private LevelManager levelManager;

    private void Start()
    {
        levelManager = FindFirstObjectByType<LevelManager>();
    }

    public void SetActive(bool isActive)
    {
        transform.GetChild(1).gameObject.SetActive(isActive);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            levelManager.ActivateRespawnPoint(this);
            SFXManager.instance.PlayRaiseFlagSound(collision.transform, 0.5f);
        }
    }
}