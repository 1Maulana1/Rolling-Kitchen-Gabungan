using System.Collections;
using UnityEngine;

/// <summary>
/// Snappy Persona-5-style entrance: every time the object is enabled it slides in from an offset,
/// scales up slightly and fades in. Uses unscaled time, so it still plays while Time.timeScale is 0.
/// </summary>
[RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
[AddComponentMenu("UI/Rolling Kitchen/UI Pop Animator")]
public class UIPopAnimator : MonoBehaviour
{
    [SerializeField] private float duration = 0.14f;
    [SerializeField] private Vector2 fromOffset = new Vector2(90f, 0f);
    [SerializeField] private float fromScale = 0.92f;

    private RectTransform rt;
    private CanvasGroup group;
    private Vector2 restPosition;
    private bool restCaptured;
    private Coroutine routine;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        group = GetComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        if (!restCaptured)
        {
            restPosition = rt.anchoredPosition;
            restCaptured = true;
        }
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Play());
    }

    void OnDisable()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        if (restCaptured) Apply(1f);
    }

    private IEnumerator Play()
    {
        float t = 0f;
        Apply(0f);
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / duration), 3f);   // ease-out cubic
            Apply(k);
            yield return null;
        }
        Apply(1f);
        routine = null;
    }

    private void Apply(float k)
    {
        rt.anchoredPosition = Vector2.LerpUnclamped(restPosition + fromOffset, restPosition, k);
        rt.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, k);
        group.alpha = k;
    }
}
