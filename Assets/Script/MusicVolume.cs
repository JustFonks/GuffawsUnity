using UnityEngine;

// Põe no mesmo objeto do AudioSource da música
[RequireComponent(typeof(AudioSource))]
public class MusicVolume : MonoBehaviour
{
    private AudioSource source;
    private float volumeBase;    // o volume que puseste no Inspector

    void Awake()
    {
        source = GetComponent<AudioSource>();
        volumeBase = source.volume;
    }

    void Update()
    {
        source.volume = volumeBase * GameSettings.Musica;
    }
}
