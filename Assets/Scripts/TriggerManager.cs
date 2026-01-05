using UnityEngine;

public class TriggerManager : MonoBehaviour
{
    [SerializeField] private LevelManager levelManager;

    [SerializeField] private bool Deathzone = true;
    [SerializeField] private bool FinishLine = false;
    [SerializeField] private bool BoxPlace = false;
        
    private bool triggered = false;           // verhindert mehrfaches Auslösen


    //Deathzone
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!triggered && other.CompareTag("Player"))
        {
            triggered = true;
            Debug.Log("Player entered!");
            
            if(Deathzone)
                levelManager.GameOver();        
            if(FinishLine)
                levelManager.LevelFinished();

            resetTrigger();
        }

        if (!triggered && other.CompareTag("TransportBox"))
        {
            Debug.Log("Box entered!");
            if(BoxPlace)
                levelManager.RespawnBox();        
        }
    }

    public void resetTrigger()
    {
        triggered = false;
    }
}
