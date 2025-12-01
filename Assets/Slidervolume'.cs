using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class MixerVolumeSlider : MonoBehaviour
{
    public AudioMixer mixer;
    public string parameterName;  // EXACT exposed parameter name
    public Slider slider;

    private void Awake()
    {
        // Awake runs even if the object starts disabled
        slider.onValueChanged.AddListener(SetVolumeLinear);
    }

    private void OnEnable()
    {
        // Refresh volume whenever the panel opens
        SetVolumeLinear(slider.value);
    }

    public void SetVolumeLinear(float value)
    {
        // Convert 0-1 slider value to decibels
        float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20;
        mixer.SetFloat(parameterName, dB);

        Debug.Log($"{parameterName} set to {value} ({dB} dB)");
    }
}
