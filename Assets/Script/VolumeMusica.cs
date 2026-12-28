using UnityEngine;

// Põe no mesmo objeto do AudioSource da música
[RequireComponent(typeof(AudioSource))]
public class VolumeMusica : MonoBehaviour
{
    public float fadeIn = 0f;    // segundos (0 = sem fade)

    private AudioSource source;
    private float volumeBase;    // o volume que puseste no Inspector
    private float tempo;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        volumeBase = source.volume;
        Update();
    }

    void Update()
    {
        float fade = 1f;
        if (fadeIn > 0f)
        {
            tempo += Mathf.Min(Time.unscaledDeltaTime, 0.05f);   // o 1º frame pode ser muito longo
            fade = Mathf.Clamp01(tempo / fadeIn);
        }
        source.volume = volumeBase * GameSettings.Musica * fade;
    }
}
