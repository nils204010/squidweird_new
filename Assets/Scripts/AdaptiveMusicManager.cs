using UnityEngine;

public class AdaptiveMusicManager : MonoBehaviour
{
    public AudioSource audioA;
    public AudioSource audioB;

    public AudioClip[] tensionMotifs; // 0–7

    [Header("Music Settings")]
    public float bpm = 120f;
    public int beatsPerBar = 4;
    public int barsPerMotif = 4;

    private AudioSource currentSource;
    private AudioSource nextSource;

    private int currentTension = 0;
    private int targetTension = 0;

    private double barDuration;
    private double motifDuration;

    private double nextMotifTime;

    void Start()
    {
        barDuration = 60.0 / bpm * beatsPerBar;
        motifDuration = barDuration * barsPerMotif;

        currentSource = audioA;
        nextSource = audioB;

        ScheduleMotif(currentSource, currentTension, AudioSettings.dspTime);
        nextMotifTime = AudioSettings.dspTime + motifDuration;
    }

    void Update()
    {
        double dsp = AudioSettings.dspTime;

        // Zeit, den nächsten Loop / Wechsel zu planen
        if (dsp >= nextMotifTime - barDuration)
        {
            int tensionToPlay = targetTension;

            ScheduleMotif(nextSource, tensionToPlay, nextMotifTime);

            SwapSources();
            currentTension = tensionToPlay;

            nextMotifTime += motifDuration;
        }
    }

    void ScheduleMotif(AudioSource source, int tension, double dspTime)
    {
        source.clip = tensionMotifs[tension];
        source.PlayScheduled(dspTime);
    }

    void SwapSources()
    {
        var temp = currentSource;
        currentSource = nextSource;
        nextSource = temp;
    }

    // Wird von BeardManager aufgerufen
    public void SetTension(int tension)
    {
        targetTension = Mathf.Clamp(tension, 0, tensionMotifs.Length - 1);
    }
}