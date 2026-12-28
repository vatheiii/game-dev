using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SceneMusic : MonoBehaviour
{
    private static AudioSource activeMusicSource;

    [SerializeField] private AudioClip originalMusic;
    [SerializeField] private AudioClip christmasMusic;
    [SerializeField] private MapType defaultMap;
    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogError($"No AudioSource is attached to {gameObject.name}.", this);
            return;
        }

        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f;
    }

    private void Start()
    {
        if (defaultMap != MapType.None)
        {
            PlayMapMusic(defaultMap);
        }
    }

    public void PlayMapMusic(MapType map)
    {
        AudioClip music;
        switch (map)
        {
            case MapType.Forest:
                music = originalMusic;
                break;
            case MapType.Christmas:
                music = christmasMusic;
                break;
            default:
                Debug.LogError($"No music is configured for the {map} map.", this);
                return;
        }

        if (music == null)
        {
            Debug.LogError($"No music clip is assigned for the {map} map.", this);
            return;
        }

        if (audioSource == null)
        {
            Debug.LogError($"No AudioSource is attached to {gameObject.name}.", this);
            return;
        }

        if (activeMusicSource != null && activeMusicSource != audioSource)
        {
            activeMusicSource.Stop();
        }

        activeMusicSource = audioSource;
        if (audioSource.clip == music && audioSource.isPlaying)
        {
            return;
        }

        audioSource.Stop();
        audioSource.clip = music;
        audioSource.Play();
    }

    private void OnDestroy()
    {
        if (activeMusicSource == GetComponent<AudioSource>())
        {
            activeMusicSource = null;
        }
    }
}
