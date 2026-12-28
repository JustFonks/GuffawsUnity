using System;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class VolumeMusica : MonoBehaviour
{
    private static event Action<float> VolumeMudou;

    private AudioSource audioSource;
    private float volumeOriginal;

    public static float VolumeGuardado => PlayerPrefs.GetFloat("VolumeMusica", 1f);

    public static void DefinirVolume(float valor)
    {
        PlayerPrefs.SetFloat("VolumeMusica", valor);
        VolumeMudou?.Invoke(valor);   // avisa os sons que já existem
    }

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        volumeOriginal = audioSource.volume;
        Aplicar(VolumeGuardado);
        VolumeMudou += Aplicar;
    }

    void OnDestroy()
    {
        VolumeMudou -= Aplicar;
    }

    void Aplicar(float valor)
    {
        audioSource.volume = volumeOriginal * valor;
    }
}