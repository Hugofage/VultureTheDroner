using UnityEngine;

public class OLD_AudioManager : MonoBehaviour {
    public AudioSource ambientSource;
    
    private void Awake() {
        DontDestroyOnLoad(gameObject); // Persist across scenes
        PlayAmbient(); // Start ambient track
    }

    public void PlayAmbient() {
        if (ambientSource != null && !ambientSource.isPlaying) {
            ambientSource.Play();
        }
    }
}
