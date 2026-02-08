using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;

public class SFXManager : MonoBehaviour
{
    public static SFXManager instance;

    [SerializeField] private AudioSource soundFXObject;
    [SerializeField] private AudioClip[] audioClip;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
    }


    public void PlaySoundFXClip(AudioClip audioClip, Transform spawnTransform, float volume)
    {
        //spawn in gameObject       
        AudioSource audioSource = Instantiate(soundFXObject, spawnTransform.position, Quaternion.identity);

        //assign the audioClip
        audioSource.clip = audioClip;

        //assign volume
        audioSource.volume = volume;

        //play sound
        audioSource.Play();

        //get length of soundFX clip
        float clipLength = audioSource.clip.length;

        //destroy the clip after its length
        Destroy(audioSource.gameObject, clipLength);
    }

    public void PlayAttachSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[0], spawnTransform, volume);
    }

    public void PlayDetachSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[1], spawnTransform, volume);
    }

    public void PlayDeathSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[2], spawnTransform, volume);
    }

    public void PlayButtonSound()
    {
        PlaySoundFXClip(audioClip[3], transform, 1f);
    }

    public void PlayAddSegmentSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[4], spawnTransform, volume);
    }

    public void PlayRemoveSegmentSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[5], spawnTransform, volume);
    }

    public void PlayWallBreakSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[6], spawnTransform, volume);
    }

    public void PlayGameOverSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[7], spawnTransform, volume);
    }

    public void PlayBrunFleshSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[8], spawnTransform, volume);
    }

    public void PlayAlarmSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[9], spawnTransform, volume);
    }

    public void PlaySeagullSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[10], spawnTransform, volume);
    }

    public void PlaySeagullShitSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[11], spawnTransform, volume);
    }

    public void PlayLevelFinishedSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[12], spawnTransform, volume);
    }

    public void PlayShitSplashSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[13], spawnTransform, volume);
    }

    public void PlayRaiseFlagSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[14], spawnTransform, volume);
    }

    public void PlayMunchSound(Transform spawnTransform, float volume)
    {
        PlaySoundFXClip(audioClip[15], spawnTransform, volume);
    }
}
