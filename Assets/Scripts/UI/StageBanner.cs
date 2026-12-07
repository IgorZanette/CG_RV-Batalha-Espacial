using System.Collections;
using TMPro;
using UnityEngine;

// Mostra o nome da fase por alguns segundos no começo da partida.
public class StageBanner : MonoBehaviour
{
    [SerializeField] TMP_Text text;
    [SerializeField] float fadeTime = 0.4f;
    [SerializeField] float holdTime = 1.8f;

    Coroutine routine;

    void Awake()
    {
        if (text != null) text.alpha = 0f;
    }

    public void Show(StageDefinition stage, int index)
    {
        if (text == null || stage == null) return;
        text.text = $"{stage.displayName.ToUpperInvariant()}\n<size=55%>{stage.subtitle}</size>";
        gameObject.SetActive(true);
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Run());
    }

    public void Hide()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (text != null) text.alpha = 0f;
    }

    IEnumerator Run()
    {
        yield return Fade(0f, 1f);
        float t = 0f;
        while (t < holdTime) { t += Time.unscaledDeltaTime; yield return null; }
        yield return Fade(1f, 0f);
        routine = null;
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            text.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        text.alpha = to;
    }
}
