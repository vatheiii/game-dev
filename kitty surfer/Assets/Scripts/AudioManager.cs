using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    public AudioSource audioSource;

    public AudioClip originalMusic;
    public AudioClip christmasMusic;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void PlayMusic(AudioClip music)
    {
        if (audioSource.clip == music && audioSource.isPlaying)
        {
            return;
        }

        audioSource.Stop();
        audioSource.clip = music;
        audioSource.Play();
    }
}
