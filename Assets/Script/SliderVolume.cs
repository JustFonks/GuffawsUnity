using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class SliderVolume : MonoBehaviour
{
    void Start()
    {
        Slider slider = GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(VolumeMusica.VolumeGuardado);
        slider.onValueChanged.AddListener(VolumeMusica.DefinirVolume);
    }
}