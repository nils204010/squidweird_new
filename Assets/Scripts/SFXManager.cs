using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public enum Sound
{
    Attach = 0,
    Detach = 1,
    Death = 2,
    Button = 3,
    AddSegment = 4,
    RemoveSegment = 5,
    WallBreak = 6,
    GameOver = 7,
    BrunFlesh = 8,
    Alarm = 9,
    Seagull = 10,
    SeagullShit = 11,
    LevelFinished = 12,
    ShitSplash = 13,
    RaiseFlag = 14,
}

public class SFXManager : MonoBehaviour
{
    private static SFXManager instance;
    private AudioSource audioSource = null;

    [SerializeField] private AudioSource soundFXObject;
    [SerializeField] private AudioClip[] audioClips;

    private void Awake()
    {
        instance ??= this;
    }

    public static void PlaySound(Sound sound, Transform spawnTransform = null, float volume = 1f)
    {
        //spawn in gameObject       
        spawnTransform ??= instance.transform;
        instance.audioSource ??= Instantiate(instance.soundFXObject, spawnTransform.position, Quaternion.identity);

        if ((int)sound >= instance.audioClips.Length)
            return;
        
        //assign volume
        instance.audioSource.volume = volume;
        //play sound
        instance.audioSource.PlayOneShot(instance.audioClips[(int)sound]);
    }
}
