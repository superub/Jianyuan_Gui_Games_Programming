using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class SpriteVisualEffects : MonoBehaviour
{
    [Header("Renderer")]
    public SpriteRenderer targetRenderer;
    public bool searchChildrenIfMissing = true;

    private Coroutine colorFlashRoutine;
    private Color baseColor = Color.white;
    private bool hasBaseColor;

    public static SpriteVisualEffects GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        var effects = owner.GetComponent<SpriteVisualEffects>();
        if (effects == null)
        {
            effects = owner.AddComponent<SpriteVisualEffects>();
        }

        return effects;
    }

    private void Awake()
    {
        EnsureRendererReference();
        CaptureBaseColor();
    }

    private void Reset()
    {
        EnsureRendererReference();
        CaptureBaseColor();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        EnsureRendererReference();
        CaptureBaseColor();
    }

    public void PlayColorFlash(Color flashColor, float duration)
    {
        if (EnsureRendererReference() == null)
        {
            return;
        }

        StopColorFlashRoutine();
        colorFlashRoutine = StartCoroutine(ColorFlashRoutine(flashColor, duration));
    }

    public void ApplyTint(Color tintColor)
    {
        if (EnsureRendererReference() == null)
        {
            return;
        }

        StopColorFlashRoutine();
        targetRenderer.color = tintColor;
    }

    public void ApplyBaseColorMultiplier(Color multiplier)
    {
        if (EnsureRendererReference() == null)
        {
            return;
        }

        StopColorFlashRoutine();
        targetRenderer.color = GetBaseColor() * multiplier;
    }

    public void RestoreBaseColor()
    {
        if (EnsureRendererReference() == null)
        {
            return;
        }

        StopColorFlashRoutine();
        targetRenderer.color = GetBaseColor();
    }

    public void CaptureBaseColor()
    {
        if (EnsureRendererReference() == null)
        {
            hasBaseColor = false;
            baseColor = Color.white;
            return;
        }

        baseColor = targetRenderer.color;
        hasBaseColor = true;
    }

    public SpriteRenderer EnsureRendererReference()
    {
        if (targetRenderer != null)
        {
            return targetRenderer;
        }

        targetRenderer = GetComponent<SpriteRenderer>();

        if (targetRenderer == null && searchChildrenIfMissing)
        {
            targetRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        return targetRenderer;
    }

    private Color GetBaseColor()
    {
        if (!hasBaseColor)
        {
            CaptureBaseColor();
        }

        return hasBaseColor ? baseColor : Color.white;
    }

    private IEnumerator ColorFlashRoutine(Color flashColor, float duration)
    {
        targetRenderer.color = flashColor;

        if (duration > 0f)
        {
            yield return new WaitForSeconds(duration);
        }

        targetRenderer.color = GetBaseColor();
        colorFlashRoutine = null;
    }

    private void StopColorFlashRoutine()
    {
        if (colorFlashRoutine == null)
        {
            return;
        }

        StopCoroutine(colorFlashRoutine);
        colorFlashRoutine = null;
    }
}
