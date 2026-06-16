using UnityEngine;
using UnityEngine.SceneManagement;

[ExecuteAlways]
[DisallowMultipleComponent]
public class GlobalAshfallEffect : MonoBehaviour
{
    private const string EffectObjectName = "Global Ashfall Effect";
    private const string MaterialResourcePath = "GlobalAshfallMaterial";
    private const string ShaderName = "AshenSpire/Particles/GlobalAshfall";

    [Header("Ashfall")]
    public bool effectEnabled = true;
    public float emissionRate = 24f;
    public int maxParticles = 260;
    public Vector2 lifetimeRange = new Vector2(7f, 13f);
    public Vector2 sizeRange = new Vector2(0.025f, 0.085f);
    public Vector2 fallSpeedRange = new Vector2(-0.72f, -0.32f);
    public Vector2 horizontalDriftRange = new Vector2(-0.18f, 0.18f);
    public Color ashColorA = new Color(0.86f, 0.84f, 0.78f, 0.26f);
    public Color ashColorB = new Color(0.55f, 0.55f, 0.52f, 0.14f);

    [Header("Placement")]
    public float zDistanceFromCamera = 10f;
    public float extraScreenPadding = 1.5f;
    public int sortingOrder = 32000;

    private static bool bootstrapRegistered;

    private Camera targetCamera;
    private ParticleSystem ashParticles;
    private ParticleSystemRenderer ashRenderer;
    private Material ashMaterial;
    private Vector3 lastShapeScale = Vector3.zero;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (!bootstrapRegistered)
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            bootstrapRegistered = true;
        }

        EnsureEffectOnMainCamera();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureEffectOnMainCamera();
    }

    private static void EnsureEffectOnMainCamera()
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return;
        }

        if (mainCamera.GetComponent<GlobalAshfallEffect>() == null)
        {
            mainCamera.gameObject.AddComponent<GlobalAshfallEffect>();
        }
    }

    private void Awake()
    {
        targetCamera = GetComponent<Camera>();
        EnsureParticles();
        ApplyParticleSettings();
    }

    private void OnEnable()
    {
        targetCamera = GetComponent<Camera>();
        EnsureParticles();
        ApplyParticleSettings();
        SetPlaying(effectEnabled);
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
        {
            targetCamera = GetComponent<Camera>();
        }

        EnsureParticles();
        UpdateEmitterBounds();
        if (ashParticles != null && ashParticles.gameObject.activeSelf != effectEnabled)
        {
            ashParticles.gameObject.SetActive(effectEnabled);
        }
    }

    private void OnValidate()
    {
        emissionRate = Mathf.Max(0f, emissionRate);
        maxParticles = Mathf.Max(0, maxParticles);
        lifetimeRange = SortPositiveRange(lifetimeRange, 0.1f);
        sizeRange = SortPositiveRange(sizeRange, 0.001f);
        if (fallSpeedRange.x > fallSpeedRange.y)
        {
            float oldX = fallSpeedRange.x;
            fallSpeedRange.x = fallSpeedRange.y;
            fallSpeedRange.y = oldX;
        }

        zDistanceFromCamera = Mathf.Max(0.1f, zDistanceFromCamera);
        extraScreenPadding = Mathf.Max(0f, extraScreenPadding);
        ApplyParticleSettings();
    }

    private void EnsureParticles()
    {
        if (ashParticles != null)
        {
            return;
        }

        Transform existing = transform.Find(EffectObjectName);
        GameObject particleObject = existing != null ? existing.gameObject : new GameObject(EffectObjectName);
        particleObject.transform.SetParent(transform, false);
        particleObject.transform.localPosition = new Vector3(0f, 0f, zDistanceFromCamera);
        particleObject.transform.localRotation = Quaternion.identity;
        particleObject.transform.localScale = Vector3.one;

        ashParticles = particleObject.GetComponent<ParticleSystem>();
        if (ashParticles == null)
        {
            ashParticles = particleObject.AddComponent<ParticleSystem>();
        }

        ashRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
        if (ashRenderer == null)
        {
            ashRenderer = particleObject.AddComponent<ParticleSystemRenderer>();
        }

        ashMaterial = CreateAshMaterial();
        ashRenderer.sharedMaterial = ashMaterial;
        ashRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        ashRenderer.sortingOrder = sortingOrder;
    }

    private void ApplyParticleSettings()
    {
        if (ashParticles == null)
        {
            return;
        }

        ParticleSystem.MainModule main = ashParticles.main;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = true;
        main.maxParticles = maxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeRange.x, lifetimeRange.y);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(ashColorA, ashColorB);

        ParticleSystem.EmissionModule emission = ashParticles.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionRate;

        ParticleSystem.ShapeModule shape = ashParticles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.position = Vector3.zero;
        shape.rotation = Vector3.zero;

        ParticleSystem.VelocityOverLifetimeModule velocity = ashParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        ApplyVelocitySettings(velocity);

        ParticleSystem.RotationOverLifetimeModule rotation = ashParticles.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);

        ParticleSystem.SizeOverLifetimeModule size = ashParticles.sizeOverLifetime;
        size.enabled = true;
        AnimationCurve ashSizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.15f),
            new Keyframe(0.18f, 1f),
            new Keyframe(0.82f, 0.92f),
            new Keyframe(1f, 0f));
        size.size = new ParticleSystem.MinMaxCurve(1f, ashSizeCurve);

        ParticleSystem.ColorOverLifetimeModule color = ashParticles.colorOverLifetime;
        color.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.78f, 0.78f, 0.74f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.16f),
                new GradientAlphaKey(0.75f, 0.72f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = gradient;

        if (ashRenderer != null)
        {
            ashRenderer.sharedMaterial = ashMaterial != null ? ashMaterial : CreateAshMaterial();
            ashRenderer.sortingOrder = sortingOrder;
        }

        UpdateEmitterBounds();
        SetPlaying(effectEnabled);
    }

    private void UpdateEmitterBounds()
    {
        if (targetCamera == null || ashParticles == null)
        {
            return;
        }

        float halfHeight = targetCamera.orthographic ? targetCamera.orthographicSize : 5f;
        float halfWidth = halfHeight * targetCamera.aspect;
        float width = halfWidth * 2f + extraScreenPadding * 2f;
        float spawnHeight = Mathf.Max(0.2f, extraScreenPadding);

        ashParticles.transform.localPosition = new Vector3(0f, halfHeight + extraScreenPadding * 0.45f, zDistanceFromCamera);
        ParticleSystem.VelocityOverLifetimeModule velocity = ashParticles.velocityOverLifetime;
        ApplyVelocitySettings(velocity);

        Vector3 shapeScale = new Vector3(width, spawnHeight, 0.01f);
        if ((shapeScale - lastShapeScale).sqrMagnitude < 0.0001f)
        {
            return;
        }

        ParticleSystem.ShapeModule shape = ashParticles.shape;
        shape.scale = shapeScale;
        lastShapeScale = shapeScale;
    }

    private void ApplyVelocitySettings(ParticleSystem.VelocityOverLifetimeModule velocity)
    {
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        ParticleSystem.MinMaxCurve xCurve = new ParticleSystem.MinMaxCurve(horizontalDriftRange.x, horizontalDriftRange.y);
        ParticleSystem.MinMaxCurve yCurve = new ParticleSystem.MinMaxCurve(fallSpeedRange.x, fallSpeedRange.y);
        ParticleSystem.MinMaxCurve zCurve = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.x = xCurve;
        velocity.y = yCurve;
        velocity.z = zCurve;
    }

    private void SetPlaying(bool shouldPlay)
    {
        if (ashParticles == null)
        {
            return;
        }

        if (shouldPlay)
        {
            if (!ashParticles.isPlaying)
            {
                ashParticles.Play(true);
            }
        }
        else if (ashParticles.isPlaying)
        {
            ashParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private Material CreateAshMaterial()
    {
        Material sourceMaterial = Resources.Load<Material>(MaterialResourcePath);
        if (sourceMaterial != null)
        {
            return new Material(sourceMaterial)
            {
                name = "GlobalAshfall_Runtime"
            };
        }

        Shader shader = Shader.Find(ShaderName);
        if (shader == null)
        {
            shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        }

        if (shader == null)
        {
            shader = Shader.Find("Particles/Standard Unlit");
        }

        Material material = new Material(shader)
        {
            name = "GlobalAshfall_Runtime"
        };

        if (material.HasProperty("_Tint"))
        {
            material.SetColor("_Tint", Color.white);
        }

        return material;
    }

    private static Vector2 SortPositiveRange(Vector2 range, float minimum)
    {
        range.x = Mathf.Max(minimum, range.x);
        range.y = Mathf.Max(minimum, range.y);
        if (range.x > range.y)
        {
            float oldX = range.x;
            range.x = range.y;
            range.y = oldX;
        }

        return range;
    }

}
