using UnityEngine;

[DisallowMultipleComponent]
public class PlayerEnchantVisual : MonoBehaviour
{
    [Header("Renderer")]
    public SpriteRenderer targetRenderer;
    public Color glowColor = new Color(0.72f, 0.42f, 1f, 1f);
    [Range(0f, 1f)] public float glowStrength = 0.42f;
    public float pulseSpeed = 4.2f;

    [Header("Particles")]
    public bool createParticlesIfMissing = true;
    public ParticleSystem enchantParticles;
    public Vector3 particleLocalOffset = new Vector3(0f, 0.18f, 0f);
    public Color particleColor = new Color(0.78f, 0.48f, 1f, 0.78f);

    private Material originalMaterial;
    private Material enchantMaterial;
    private Material particleMaterial;
    private bool isEnchanted;

    public static PlayerEnchantVisual GetOrAdd(GameObject owner)
    {
        if (owner == null)
        {
            return null;
        }

        PlayerEnchantVisual visual = owner.GetComponent<PlayerEnchantVisual>();
        if (visual == null)
        {
            visual = owner.AddComponent<PlayerEnchantVisual>();
        }

        return visual;
    }

    private void Awake()
    {
        EnsureRenderer();
        EnsureParticles();
        SetEnchanted(false);
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        EnsureRenderer();
    }

    private void OnDestroy()
    {
        RestoreOriginalMaterial();

        if (Application.isPlaying)
        {
            if (enchantMaterial != null)
            {
                Destroy(enchantMaterial);
            }

            if (particleMaterial != null)
            {
                Destroy(particleMaterial);
            }
        }
    }

    public void SetEnchanted(bool enchanted)
    {
        EnsureRenderer();
        EnsureParticles();

        if (targetRenderer == null)
        {
            return;
        }

        if (enchanted)
        {
            ApplyEnchantMaterial();
            PlayParticles();
        }
        else
        {
            RestoreOriginalMaterial();
            StopParticles();
        }

        isEnchanted = enchanted;
    }

    public void RefreshVisualState(bool enchanted)
    {
        if (isEnchanted == enchanted)
        {
            return;
        }

        SetEnchanted(enchanted);
    }

    private void ApplyEnchantMaterial()
    {
        if (targetRenderer == null)
        {
            return;
        }

        if (originalMaterial == null)
        {
            originalMaterial = targetRenderer.sharedMaterial;
        }

        if (enchantMaterial == null)
        {
            Shader glowShader = Shader.Find("AshenSpire/SpriteEnchantGlow");
            if (glowShader == null)
            {
                glowShader = Shader.Find("Sprites/Default");
            }

            if (glowShader == null)
            {
                return;
            }

            enchantMaterial = new Material(glowShader);
            enchantMaterial.name = "PlayerEnchantGlow_Runtime";
        }

        if (enchantMaterial.HasProperty("_GlowColor"))
        {
            enchantMaterial.SetColor("_GlowColor", glowColor);
        }

        if (enchantMaterial.HasProperty("_GlowStrength"))
        {
            enchantMaterial.SetFloat("_GlowStrength", glowStrength);
        }

        if (enchantMaterial.HasProperty("_PulseSpeed"))
        {
            enchantMaterial.SetFloat("_PulseSpeed", pulseSpeed);
        }

        targetRenderer.sharedMaterial = enchantMaterial;
    }

    private void RestoreOriginalMaterial()
    {
        if (targetRenderer != null && originalMaterial != null)
        {
            targetRenderer.sharedMaterial = originalMaterial;
        }
    }

    private SpriteRenderer EnsureRenderer()
    {
        if (targetRenderer != null)
        {
            return targetRenderer;
        }

        targetRenderer = GetComponent<SpriteRenderer>();
        if (targetRenderer == null)
        {
            targetRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        return targetRenderer;
    }

    private void EnsureParticles()
    {
        if (enchantParticles == null && !createParticlesIfMissing)
        {
            return;
        }

        GameObject particleObject = null;
        if (enchantParticles == null)
        {
            Transform existing = transform.Find("EnchantParticles");
            particleObject = existing != null ? existing.gameObject : new GameObject("EnchantParticles");
            if (existing == null)
            {
                particleObject.transform.SetParent(transform, false);
            }

            enchantParticles = particleObject.GetComponent<ParticleSystem>();
            if (enchantParticles == null)
            {
                enchantParticles = particleObject.AddComponent<ParticleSystem>();
            }
        }
        else
        {
            particleObject = enchantParticles.gameObject;
        }

        enchantParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        particleObject.transform.localPosition = particleLocalOffset;
        particleObject.transform.localRotation = Quaternion.identity;
        particleObject.transform.localScale = Vector3.one;

        ParticleSystem.MainModule main = enchantParticles.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.75f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
        main.startColor = particleColor;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 48;

        ParticleSystem.EmissionModule emission = enchantParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = 12f;

        ParticleSystem.ShapeModule shape = enchantParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.16f;
        shape.radiusThickness = 0.45f;

        ParticleSystem.VelocityOverLifetimeModule velocity = enchantParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.y = new ParticleSystem.MinMaxCurve(0.08f, 0.38f);

        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = enchantParticles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(particleColor, 0f),
                new GradientColorKey(glowColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(particleColor.a, 0.2f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOverLifetime.color = gradient;

        ParticleSystemRenderer renderer = enchantParticles.GetComponent<ParticleSystemRenderer>();
        Material resolvedParticleMaterial = GetParticleMaterial();
        if (resolvedParticleMaterial != null)
        {
            renderer.sharedMaterial = resolvedParticleMaterial;
        }

        renderer.sortingLayerID = targetRenderer != null ? targetRenderer.sortingLayerID : renderer.sortingLayerID;
        renderer.sortingOrder = targetRenderer != null ? targetRenderer.sortingOrder + 2 : 2;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        enchantParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private Material GetParticleMaterial()
    {
        if (particleMaterial != null)
        {
            UpdateParticleMaterialColor();
            return particleMaterial;
        }

        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null)
        {
            particleShader = Shader.Find("Particles/Standard Unlit");
        }

        if (particleShader == null)
        {
            particleShader = Shader.Find("Sprites/Default");
        }

        if (particleShader == null)
        {
            return null;
        }

        particleMaterial = new Material(particleShader)
        {
            name = "PlayerEnchantParticles_Runtime"
        };
        UpdateParticleMaterialColor();
        return particleMaterial;
    }

    private void UpdateParticleMaterialColor()
    {
        if (particleMaterial == null)
        {
            return;
        }

        if (particleMaterial.HasProperty("_BaseColor"))
        {
            particleMaterial.SetColor("_BaseColor", particleColor);
        }

        if (particleMaterial.HasProperty("_Color"))
        {
            particleMaterial.SetColor("_Color", particleColor);
        }
    }

    private void PlayParticles()
    {
        if (enchantParticles == null)
        {
            return;
        }

        if (!enchantParticles.isPlaying)
        {
            enchantParticles.Play(true);
        }
    }

    private void StopParticles()
    {
        if (enchantParticles == null)
        {
            return;
        }

        enchantParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
