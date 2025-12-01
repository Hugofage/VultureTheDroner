using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;  // Only if using TextMeshPro
using UnityEngine.UI; // For Button component

public class MenuArrowText : MonoBehaviour
{
    public RectTransform arrowText;          // Assign your arrow text
    public Vector3 offset = new Vector3(-50, 0, 0);

    [Header("Blinking Settings")]
    public float blinkSpeed = 2f;
    public float blinkMinAlpha = 0.2f;
    public float blinkMaxAlpha = 1f;

    [Header("Audio")]
    public AudioSource audioSource;          // Drag an AudioSource here
    public AudioClip moveSound;              // Plays when selection moves
    public AudioClip pressSound;             // Plays when button is pressed

    private TMP_Text tmpText;
    private UnityEngine.UI.Text uiText;
    private GameObject lastSelected;         // Tracks currently selected button

    void Start()
    {
        // Find text component
        tmpText = arrowText.GetComponent<TMP_Text>();
        if (tmpText == null)
            uiText = arrowText.GetComponent<UnityEngine.UI.Text>();

        // Remember initial selection
        lastSelected = EventSystem.current.currentSelectedGameObject;
    }

    void Update()
    {
        // Current selected UI element
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        // Play move sound when selection changes
        if (selected != lastSelected && selected != null)
        {
            arrowText.position = selected.transform.position + offset;
            PlayMoveSound();
            lastSelected = selected;
        }

        // Blink arrow
        float alpha = Mathf.Lerp(blinkMinAlpha, blinkMaxAlpha,
                                 (Mathf.Sin(Time.time * blinkSpeed) + 1f) / 2f);

        if (tmpText != null)
        {
            Color c = tmpText.color;
            c.a = alpha;
            tmpText.color = c;
        }
        else if (uiText != null)
        {
            Color c = uiText.color;
            c.a = alpha;
            uiText.color = c;
        }

        // Play press sound when Enter/Space is pressed
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            PlayPressSound();
        }
    }

    private void PlayMoveSound()
    {
        if (audioSource != null && moveSound != null)
            audioSource.PlayOneShot(moveSound);
    }

    private void PlayPressSound()
    {
        if (audioSource != null && pressSound != null)
            audioSource.PlayOneShot(pressSound);
    }
}
