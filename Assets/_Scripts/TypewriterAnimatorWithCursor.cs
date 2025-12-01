using System.Collections;
using UnityEngine;
using TMPro;

public class TypewriterAnimatorWithCursor : MonoBehaviour
{
    [Header("References")]
    public TMP_Text textField;

    [Header("Text Settings")]
    [TextArea]
    public string fullText;
    public float typingSpeed = 0.05f;

    [Header("Cursor Settings")]
    public string cursorChar = "_";
    public float cursorBlinkSpeed = 0.5f;
    public bool blinkDuringTyping = true;
    public bool blinkAfterTyping = true;

    private Coroutine typingCoroutine;
    private Coroutine cursorCoroutine;
    private bool cursorVisible = false;

    void Start()
    {
        // Does NOT auto-start because canvas is disabled at runtime.
        // Call Play() manually from DroneOfflineOverlay.
    }

    /// <summary>
    /// Public method to start the typewriter from another script.
    /// </summary>
    public void Play()
    {
        Animate();
    }

    public void Animate()
    {
        if (textField == null)
        {
            Debug.LogError("[TypewriterAnimatorWithCursor] No textField assigned!");
            return;
        }

        textField.text = "";

        // Stop previous coroutines
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        if (cursorCoroutine != null) StopCoroutine(cursorCoroutine);

        typingCoroutine = StartCoroutine(TypeText());
    }

    private IEnumerator TypeText()
    {
        if (blinkDuringTyping)
            cursorCoroutine = StartCoroutine(CursorBlink());

        for (int i = 0; i < fullText.Length; i++)
        {
            textField.text = fullText.Substring(0, i + 1) + (cursorVisible ? cursorChar : "");
            yield return new WaitForSeconds(typingSpeed);
        }

        // If blinking should stop after typing
        if (!blinkAfterTyping)
        {
            if (cursorCoroutine != null)
            {
                StopCoroutine(cursorCoroutine);
                cursorCoroutine = null;
            }

            cursorVisible = false;
            textField.text = fullText;
            yield break;
        }

        // Continue blinking cursor forever
        if (cursorCoroutine == null)
            cursorCoroutine = StartCoroutine(CursorBlink());

        while (true)
        {
            textField.text = fullText + (cursorVisible ? cursorChar : "");
            yield return null;
        }
    }

    private IEnumerator CursorBlink()
    {
        while (true)
        {
            cursorVisible = !cursorVisible;
            yield return new WaitForSeconds(cursorBlinkSpeed);
        }
    }
}
