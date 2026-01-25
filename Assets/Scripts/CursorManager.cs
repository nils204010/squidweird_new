using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CursorManager : MonoBehaviour
{
    [Header("Cursor Sprites")]
    public Texture2D normalSprite;
    public Texture2D clickedSprite;

    private Vector2 cursorHotspot;

    void Start()
    {
        cursorHotspot = new Vector2(normalSprite.width / 2, normalSprite.height / 2);
        Cursor.SetCursor(normalSprite, cursorHotspot, CursorMode.Auto);
    }


}
