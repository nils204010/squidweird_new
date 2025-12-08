using UnityEngine;

public class BoxManager : MonoBehaviour
{
    public GameObject boxObject;
    public GameObject boxLock;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject == boxObject)
        {
            boxLock.SetActive(false);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject == boxObject)
        {
            boxLock.SetActive(true);
        }
    }
}
