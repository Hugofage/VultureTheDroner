using UnityEngine;
using UnityEngine.Audio;

public class VolumeBootLoader : MonoBehaviour
{
    public AudioMixer mixer;
    public string[] parameters = { "MasterVolume", "MusicVolume", "SFXVolume" };

    private void Awake()
    {
        foreach (string param in parameters)
        {
            float value = PlayerPrefs.GetFloat(param, 1f);
            float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f;

            mixer.SetFloat(param, dB);
        }
    }
}
