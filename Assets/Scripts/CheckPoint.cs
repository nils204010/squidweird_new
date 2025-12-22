using UnityEngine;

public class CheckPoint : MonoBehaviour
{
    private bool activated = false;

    private void Update()
    {
        if (activated) return;

        if (GameManager.Instance == null) return;
        if (GameManager.Instance.player == null) return;

        Transform player = GameManager.Instance.player;

        if (player.position.x >= transform.position.x)
        {
            activated = true;
            GameManager.Instance.SetCheckpoint(transform.position);
            Debug.Log("Checkpoint aktiviert!");
        }
    }
}
