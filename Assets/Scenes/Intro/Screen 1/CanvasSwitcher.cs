using UnityEngine;
using UnityEngine.UI; // For UI elements like Button and Image
using System.Collections; // For IEnumerator

public class CanvasSwitcher : MonoBehaviour
{
    public GameObject[] canvases; // Array of canvases to switch between
    public GameObject[] secondBranchCanvases; // Array for the second branch of canvases
    public Image blackOverlay; // Reference to the black overlay
    private int currentCanvasIndex = 0; // Index of the currently active canvas
    private int lastMainCanvasIndex = 0; // Index of the last viewed canvas in the main branch
    private bool isInSecondBranch = false; // Flag to check if we are in the second branch

    // New fields for the additional canvases
    public GameObject[] additionalCanvases; // Array for the additional canvases (1, 2, 3)

    private void Start()
    {
        // Ensure all canvases are initially inactive except the first one
        for (int i = 0; i < canvases.Length; i++)
        {
            canvases[i].SetActive(i == 0); // Only activate the first canvas
        }

        // Ensure all additional canvases are initially inactive
        for (int i = 0; i < additionalCanvases.Length; i++)
        {
            additionalCanvases[i].SetActive(false); // Deactivate all additional canvases
        }

        // Ensure the black overlay is fully transparent at the start
        Color overlayColor = blackOverlay.color;
        overlayColor.a = 0;
        blackOverlay.color = overlayColor;
    }

    public void OnNextButtonClick()
    {
        Debug.Log("Next button clicked. Starting coroutine.");
        StartCoroutine(FadeToNextCanvas());
    }

    public void OnPreviousButtonClick()
    {
        Debug.Log("Previous button clicked. Starting coroutine.");
        StartCoroutine(FadeToPreviousCanvas());
    }

    public void OnBranchButtonClick()
    {
        Debug.Log("Branch button clicked. Switching to second branch.");
        // Store the current index before switching branches
        lastMainCanvasIndex = currentCanvasIndex;
        StartCoroutine(SwitchToSecondBranch());
    }

    public void OnReturnButtonClick()
    {
        Debug.Log("Return button clicked. Returning to main branch.");
        StartCoroutine(ReturnToMainBranch());
    }

    // New methods to enable additional canvases
    public void EnableCanvas1()
    {
        EnableAdditionalCanvas(0);
    }

    public void EnableCanvas2()
    {
        EnableAdditionalCanvas(1);
    }

    public void EnableCanvas3()
    {
        EnableAdditionalCanvas(2);
    }

    private void EnableAdditionalCanvas(int index)
    {
        // Deactivate all additional canvases first
        foreach (var canvas in additionalCanvases)
        {
            canvas.SetActive(false);
        }

        // Activate the selected additional canvas
        if (index >= 0 && index < additionalCanvases.Length)
        {
            additionalCanvases[index].SetActive(true);

            // Set the activated canvas as the last child to ensure it is on top
            additionalCanvases[index].transform.SetAsLastSibling();

            // Debug message to indicate which additional canvas is activated
            Debug.Log($"Additional Canvas {index + 1} activated.");
        }
    }

    private IEnumerator SwitchToSecondBranch()
    {
        yield return StartCoroutine(SwitchCanvas(canvases[currentCanvasIndex], secondBranchCanvases[0]));
        isInSecondBranch = true;
        currentCanvasIndex = 0; // Reset index for the second branch
    }

    private IEnumerator ReturnToMainBranch()
    {
        yield return StartCoroutine(SwitchCanvas(secondBranchCanvases[currentCanvasIndex], canvases[lastMainCanvasIndex]));
        isInSecondBranch = false;
        currentCanvasIndex = lastMainCanvasIndex; // Use the last viewed index for the main branch
    }

    private IEnumerator SwitchCanvas(GameObject currentCanvas, GameObject newCanvas)
    {
        // Fade to black
        yield return StartCoroutine(Fade(1)); // Fade to black (alpha = 1)

        // Hide the current canvas
        currentCanvas.SetActive(false);

        // Show the new canvas
        newCanvas.SetActive(true);

        // Set the new canvas as the last child to ensure it is on top
        newCanvas.transform.SetAsLastSibling();

        // Fade back from black
        yield return StartCoroutine(Fade(0)); // Fade back to transparent (alpha = 0)
    }

    private IEnumerator FadeToNextCanvas()
    {
        // Fade to black
        yield return StartCoroutine(Fade(1)); // Fade to black (alpha = 1)

        // Hide the current canvas
        if (isInSecondBranch)
        {
            secondBranchCanvases[currentCanvasIndex].SetActive(false);

            // Increment the index
            currentCanvasIndex++;
            if (currentCanvasIndex >= secondBranchCanvases.Length)
            {
                currentCanvasIndex = 0; // Loop back to the first canvas if needed
            }

            // Show the new canvas
            secondBranchCanvases[currentCanvasIndex].SetActive(true);
            secondBranchCanvases[currentCanvasIndex].transform.SetAsLastSibling(); // Ensure it's on top
        }
        else
        {
            canvases[currentCanvasIndex].SetActive(false);
            lastMainCanvasIndex = currentCanvasIndex; // Update last viewed index

            // Increment the index
            currentCanvasIndex++;
            if (currentCanvasIndex >= canvases.Length)
            {
                currentCanvasIndex = 0; // Loop back to the first canvas if needed
            }

            // Show the new canvas
            canvases[currentCanvasIndex].SetActive(true);
            canvases[currentCanvasIndex].transform.SetAsLastSibling(); // Ensure it's on top
        }

        // Fade back from black
        yield return StartCoroutine(Fade(0)); // Fade back to transparent (alpha = 0)
    }

    private IEnumerator FadeToPreviousCanvas()
    {
        // Fade to black
        yield return StartCoroutine(Fade(1)); // Fade to black (alpha = 1)

        // Hide the current canvas
        if (isInSecondBranch)
        {
            secondBranchCanvases[currentCanvasIndex].SetActive(false);
            currentCanvasIndex--;
            if (currentCanvasIndex < 0)
            {
                currentCanvasIndex = secondBranchCanvases.Length - 1; // Loop back to the last canvas if needed
            }
            secondBranchCanvases[currentCanvasIndex].SetActive(true);
            secondBranchCanvases[currentCanvasIndex].transform.SetAsLastSibling(); // Ensure it's on top
        }
        else
        {
            canvases[currentCanvasIndex].SetActive(false);
            lastMainCanvasIndex = currentCanvasIndex; // Update last viewed index
            currentCanvasIndex--;
            if (currentCanvasIndex < 0)
            {
                currentCanvasIndex = canvases.Length - 1; // Loop back to the last canvas if needed
            }
            canvases[currentCanvasIndex].SetActive(true);
            canvases[currentCanvasIndex].transform.SetAsLastSibling(); // Ensure it's on top
        }

        // Fade back from black
        yield return StartCoroutine(Fade(0)); // Fade back to transparent (alpha = 0)
    }

    private IEnumerator Fade(float targetAlpha)
    {
        float duration = 1f; // Duration of the fade
        float startAlpha = blackOverlay.color.a;
        float time = 0;

        while (time < duration)
        {
            time += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, time / duration);
            Color overlayColor = blackOverlay.color;
            overlayColor.a = alpha;
            blackOverlay.color = overlayColor;
            yield return null; // Wait for the next frame
        }

        // Ensure the final alpha is set
        Color finalColor = blackOverlay.color;
        finalColor.a = targetAlpha;
        blackOverlay.color = finalColor;
    }
}