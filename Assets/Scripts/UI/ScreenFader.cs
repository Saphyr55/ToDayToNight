using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;


public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance { get; private set; }

    [SerializeField] 
    private Image fadeImage;
    
    [SerializeField] 
    private float fadeDuration = 0.3f;

    [SerializeField] 
    private float holdDuration = 0.1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public IEnumerator FadeTransition(Action duringBlackScreen)
    {
        yield return Fade(0f, 1f);

        duringBlackScreen?.Invoke();
        yield return new WaitForSeconds(holdDuration);

        yield return Fade(1f, 0f);
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        Color color = fadeImage.color;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            color.a = Mathf.Lerp(from, to, t / fadeDuration);
            fadeImage.color = color;
            yield return null;
        }

        color.a = to;
        fadeImage.color = color;
    }
    
}
