using Unity.VisualScripting;
using UnityEngine;

public class AddStrandPickup : MonoBehaviour
{
    public GameObject playerObject;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject == playerObject)
        {
            BeardManager beardManager = playerObject.GetComponent<BeardManager>();
            beardManager.HandleGrow();
            this.gameObject.SetActive(false);
        }
    }

}
