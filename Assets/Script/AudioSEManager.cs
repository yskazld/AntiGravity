using UnityEngine;

public class AudioSEManager : MonoBehaviour
{
    public static AudioSEManager Instance;
    public AudioSource seSource;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (!seSource) seSource = gameObject.AddComponent<AudioSource>();
        seSource.playOnAwake = false;
        seSource.loop = false;
        seSource.spatialBlend = 0f;
        seSource.ignoreListenerPause = true;
    }

    public void PlayOneShot(AudioClip clip, float vol = 1f)
    {
        if (clip) seSource.PlayOneShot(clip, vol);
    }
}
