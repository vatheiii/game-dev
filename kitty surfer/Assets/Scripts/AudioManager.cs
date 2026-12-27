using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;

    [SerializeField] private AudioSource audioSource;

    [SerializeField] private AudioClip originalMusic;
    [SerializeField] private AudioClip christmasMusic;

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
