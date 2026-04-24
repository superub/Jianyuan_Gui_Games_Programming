using System.Collections;
using UnityEngine;

public class CelestialBodyInteractable : MonoBehaviour
{
    public string displayName;

    [TextArea(2, 5)]
    public string description;

    public Vector3 focusOffset = new Vector3(0f, 2f, -6f);
    public float pulseScaleMultiplier = 1.18f;
    public float pulseDuration = 0.22f;
    public float hoverEmissionMultiplier = 1.35f;

    private Vector3 initialScale;
    private Coroutine pulseRoutine;
    private Renderer cachedRenderer;
    private Color baseEmissionColor = Color.black;
    private bool hasEmissionColor;

    public string DisplayName => displayName;
    public string Description => description;
    public Vector3 FocusOffset => focusOffset;

    private void Awake()
    {
        initialScale = transform.localScale;
        cachedRenderer = GetComponent<Renderer>();

        if (cachedRenderer != null && cachedRenderer.material != null && cachedRenderer.material.HasProperty("_EmissionColor"))
        {
            baseEmissionColor = cachedRenderer.material.GetColor("_EmissionColor");
            hasEmissionColor = true;
        }
    }

    private void OnMouseDown()
    {
        if (SolarSystemInteractionController.Instance == null)
        {
            return;
        }

        SolarSystemInteractionController.Instance.FocusBody(this);
    }

    public void PlaySelectionFeedback()
    {
        if (pulseRoutine != null)
        {
            StopCoroutine(pulseRoutine);
        }

        pulseRoutine = StartCoroutine(PulseRoutine());
    }

    private void OnMouseEnter()
    {
        SetHoverEmission(true);
    }

    private void OnMouseExit()
    {
        SetHoverEmission(false);
    }

    private IEnumerator PulseRoutine()
    {
        initialScale = transform.localScale;
        Vector3 targetScale = initialScale * pulseScaleMultiplier;

        yield return AnimateScale(initialScale, targetScale, pulseDuration);
        yield return AnimateScale(targetScale, initialScale, pulseDuration);

        transform.localScale = initialScale;
        pulseRoutine = null;
    }

    private IEnumerator AnimateScale(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            transform.localScale = Vector3.LerpUnclamped(from, to, eased);
            yield return null;
        }

        transform.localScale = to;
    }

    private void SetHoverEmission(bool hovering)
    {
        if (!hasEmissionColor || cachedRenderer == null)
        {
            return;
        }

        Color emissionColor = hovering
            ? baseEmissionColor * hoverEmissionMultiplier
            : baseEmissionColor;

        cachedRenderer.material.SetColor("_EmissionColor", emissionColor);
    }
}
