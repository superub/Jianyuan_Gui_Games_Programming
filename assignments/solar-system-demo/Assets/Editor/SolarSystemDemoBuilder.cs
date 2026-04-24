using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SolarSystemDemoBuilder
{
    private const string RootName = "SolarSystemDemo";
    private const string CanvasName = "SolarSystemCanvas";
    private const string BuiltInFontName = "LegacyRuntime.ttf";

    private struct BodyDefinition
    {
        public string Name;
        public Transform OrbitCenter;
        public float OrbitRadius;
        public float Scale;
        public float OrbitSpeed;
        public float SelfRotationSpeed;
        public float StartAngle;
        public Vector3 OrbitAxis;
        public Vector3 SelfRotationAxis;
        public PlanetArtStyle ArtStyle;
        public Color Color;
        public Color Emission;
        public float Smoothness;
        public float Metallic;
        public string Fact;
        public Vector3 FocusOffset;
        public bool CreateOrbitPath;
        public bool IsMoon;
        public bool AddAtmosphere;
        public float AtmosphereScale;
        public Color AtmosphereColor;
        public Color AtmosphereEmission;
    }

    [MenuItem("Tools/Solar System/Build Interactive Demo")]
    public static void BuildInteractiveDemo()
    {
        Scene scene = SceneManager.GetActiveScene();

        if (!EditorUtility.DisplayDialog(
                "Build Solar System Demo",
                "This will replace the previously generated solar system demo objects in the current scene. Continue?",
                "Build",
                "Cancel"))
        {
            return;
        }

        RemoveExistingGeneratedObjects(scene);
        SetupSceneRenderSettings();

        GameObject root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Create Solar System Demo");

        Camera mainCamera = SetupCamera();
        SetupLighting(root.transform);
        CreateDeepSpaceBackdrop(root.transform);
        CreateStars(root.transform);

        SolarSystemInteractionController interactionController = root.AddComponent<SolarSystemInteractionController>();
        ConfigureUi(root.transform, interactionController);

        Dictionary<string, Transform> bodies = CreateSolarSystemBodies(root.transform);
        CreateInstructionLabel(root.transform);
        CreateAsteroidBelt(root.transform);

        interactionController.targetCamera = mainCamera;

        mainCamera.transform.position = new Vector3(0f, 32f, -78f);
        mainCamera.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
        mainCamera.fieldOfView = 60f;

        if (bodies.TryGetValue("Sun", out Transform sun))
        {
            Selection.activeGameObject = sun.gameObject;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void RemoveExistingGeneratedObjects(Scene scene)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            if (rootObject.name == RootName || rootObject.name == CanvasName || rootObject.name == "EventSystem")
            {
                Undo.DestroyObjectImmediate(rootObject);
            }
        }
    }

    private static void SetupSceneRenderSettings()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.16f);
        RenderSettings.reflectionIntensity = 0.2f;
        RenderSettings.fog = false;
    }

    private static Camera SetupCamera()
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            Undo.RegisterCreatedObjectUndo(cameraObject, "Create Main Camera");
        }

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.01f, 0.015f, 0.05f);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 600f;
        camera.allowHDR = true;
        return camera;
    }

    private static void SetupLighting(Transform parent)
    {
        Light directionalLight = Object.FindObjectOfType<Light>();

        if (directionalLight == null || directionalLight.type != LightType.Directional)
        {
            GameObject lightObject = new GameObject("Directional Light");
            directionalLight = lightObject.AddComponent<Light>();
            directionalLight.type = LightType.Directional;
            Undo.RegisterCreatedObjectUndo(lightObject, "Create Directional Light");
        }

        directionalLight.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
        directionalLight.intensity = 0.55f;
        directionalLight.color = new Color(0.77f, 0.84f, 1f);

        GameObject sunLightObject = new GameObject("Sun Glow");
        sunLightObject.transform.SetParent(parent);
        Light sunLight = sunLightObject.AddComponent<Light>();
        sunLight.type = LightType.Point;
        sunLight.range = 120f;
        sunLight.intensity = 4.2f;
        sunLight.color = new Color(1f, 0.72f, 0.34f);
    }

    private static Dictionary<string, Transform> CreateSolarSystemBodies(Transform parent)
    {
        Dictionary<string, Transform> bodies = new Dictionary<string, Transform>();
        List<BodyDefinition> planets = new List<BodyDefinition>();

        BodyDefinition sunDefinition = new BodyDefinition
        {
            Name = "Sun",
            OrbitCenter = null,
            OrbitRadius = 0f,
            Scale = 6f,
            OrbitSpeed = 0f,
            SelfRotationSpeed = 10f,
            StartAngle = 0f,
            OrbitAxis = Vector3.up,
            SelfRotationAxis = Vector3.up,
            ArtStyle = PlanetArtStyle.Sun,
            Color = new Color(1f, 0.74f, 0.2f),
            Emission = new Color(1.15f, 0.62f, 0.16f) * 1.8f,
            Smoothness = 0.15f,
            Metallic = 0f,
            Fact = "The Sun is a giant star. It gives light and warmth to every planet in our solar system!",
            FocusOffset = new Vector3(0f, 6f, -16f),
            CreateOrbitPath = false,
            IsMoon = false,
            AddAtmosphere = true,
            AtmosphereScale = 1.32f,
            AtmosphereColor = new Color(1f, 0.65f, 0.22f, 0.26f),
            AtmosphereEmission = new Color(1f, 0.45f, 0.1f) * 1.5f
        };

        GameObject sun = CreateBodyObject(parent, sunDefinition);
        bodies.Add("Sun", sun.transform);

        planets.Add(CreatePlanet(
            "Mercury", sun.transform, 10f, 0.75f, 42f, 8f, 10f, 0f,
            PlanetArtStyle.Mercury, new Color(0.7f, 0.67f, 0.63f),
            "Mercury is the closest planet to the Sun. It gets very hot in the daytime!",
            new Vector3(0f, 1.6f, -5.8f), 0.2f, 0f));
        planets.Add(CreatePlanet(
            "Venus", sun.transform, 14f, 1.05f, 32f, -6f, 60f, 177f,
            PlanetArtStyle.Venus, new Color(0.86f, 0.7f, 0.42f),
            "Venus is covered by thick clouds. It shines brightly in the sky.",
            new Vector3(0f, 1.8f, -6.4f), 0.36f, 0f,
            true, 1.06f, new Color(1f, 0.86f, 0.58f, 0.16f), new Color(0.95f, 0.7f, 0.35f) * 0.2f));
        planets.Add(CreatePlanet(
            "Earth", sun.transform, 19f, 1.15f, 24f, 35f, 110f, 23.5f,
            PlanetArtStyle.Earth, new Color(0.18f, 0.54f, 0.94f),
            "Earth is our home planet. It has oceans, clouds, plants, animals, and us!",
            new Vector3(0f, 2f, -6.8f), 0.45f, 0f,
            true, 1.08f, new Color(0.44f, 0.7f, 1f, 0.16f), new Color(0.2f, 0.48f, 1f) * 0.3f));
        planets.Add(CreatePlanet(
            "Mars", sun.transform, 24f, 0.95f, 18f, 26f, 160f, 25f,
            PlanetArtStyle.Mars, new Color(0.84f, 0.42f, 0.24f),
            "Mars is called the red planet. It has giant volcanoes and dusty land.",
            new Vector3(0f, 1.8f, -6.2f), 0.22f, 0f));
        planets.Add(CreatePlanet(
            "Jupiter", sun.transform, 33f, 3f, 10f, 38f, 215f, 3f,
            PlanetArtStyle.Jupiter, new Color(0.9f, 0.72f, 0.52f),
            "Jupiter is the biggest planet. It is so huge that many Earths could fit inside!",
            new Vector3(0f, 4f, -12f), 0.5f, 0f));
        planets.Add(CreatePlanet(
            "Saturn", sun.transform, 43f, 2.6f, 7.5f, 32f, 260f, 26.7f,
            PlanetArtStyle.Saturn, new Color(0.92f, 0.84f, 0.62f),
            "Saturn is famous for its beautiful rings made of ice and rock.",
            new Vector3(0f, 3.6f, -11f), 0.48f, 0f));
        planets.Add(CreatePlanet(
            "Uranus", sun.transform, 53f, 2.1f, 5.5f, 20f, 305f, 98f,
            PlanetArtStyle.Uranus, new Color(0.62f, 0.9f, 0.95f),
            "Uranus is an icy giant. It spins in a very unusual tilted way.",
            new Vector3(0f, 3.2f, -10f), 0.42f, 0f,
            true, 1.05f, new Color(0.75f, 0.96f, 1f, 0.12f), new Color(0.5f, 0.8f, 1f) * 0.15f));
        planets.Add(CreatePlanet(
            "Neptune", sun.transform, 63f, 2.05f, 4.5f, 18f, 340f, 28f,
            PlanetArtStyle.Neptune, new Color(0.28f, 0.45f, 0.98f),
            "Neptune is a windy blue world far away from the Sun.",
            new Vector3(0f, 3.2f, -10f), 0.46f, 0f,
            true, 1.05f, new Color(0.42f, 0.66f, 1f, 0.13f), new Color(0.2f, 0.38f, 1f) * 0.2f));

        foreach (BodyDefinition definition in planets)
        {
            GameObject body = CreateBodyObject(parent, definition);
            bodies.Add(definition.Name, body.transform);
        }

        CreateMoon(parent, bodies["Earth"], "Moon", 2.5f, 0.34f, 95f, 12f, 45f, 5f,
            PlanetArtStyle.Moon, new Color(0.8f, 0.8f, 0.82f),
            "The Moon travels around Earth. It looks bright because it reflects sunlight!",
            new Vector3(0f, 0.8f, -3.6f), 0.18f);
        CreateMoon(parent, bodies["Mars"], "Phobos", 1.8f, 0.18f, 120f, 15f, 140f, 2f,
            PlanetArtStyle.RockyMoon, new Color(0.58f, 0.52f, 0.48f),
            "Phobos is a tiny moon of Mars. It races around Mars very quickly.",
            new Vector3(0f, 0.6f, -2.8f), 0.12f);
        CreateMoon(parent, bodies["Jupiter"], "Europa", 4.3f, 0.42f, 62f, 18f, 240f, 1f,
            PlanetArtStyle.IcyMoon, new Color(0.9f, 0.86f, 0.78f),
            "Europa is one of Jupiter's moons. Scientists think an ocean may hide under its ice.",
            new Vector3(0f, 0.9f, -4.2f), 0.2f);
        CreateMoon(parent, bodies["Saturn"], "Titan", 4.8f, 0.46f, 45f, 16f, 120f, 0f,
            PlanetArtStyle.RockyMoon, new Color(0.89f, 0.72f, 0.42f),
            "Titan is a moon of Saturn. It has thick air and is one of the biggest moons around!",
            new Vector3(0f, 0.9f, -4.2f), 0.22f);
        CreateMoon(parent, bodies["Uranus"], "Titania", 3.9f, 0.36f, 40f, 14f, 200f, 3f,
            PlanetArtStyle.IcyMoon, new Color(0.78f, 0.82f, 0.88f),
            "Titania is a moon of Uranus. It is cold, quiet, and very far from the Sun.",
            new Vector3(0f, 0.9f, -4f), 0.2f);
        CreateMoon(parent, bodies["Neptune"], "Triton", 4.1f, 0.38f, -36f, 12f, 20f, 157f,
            PlanetArtStyle.IcyMoon, new Color(0.8f, 0.86f, 0.92f),
            "Triton is a moon of Neptune. It moves in a special backward path around its planet.",
            new Vector3(0f, 0.9f, -4f), 0.2f);

        if (bodies.TryGetValue("Saturn", out Transform saturn))
        {
            CreateRing(saturn, 3.4f, 5.4f, new Color(0.94f, 0.87f, 0.68f, 0.76f));
        }

        return bodies;
    }

    private static BodyDefinition CreatePlanet(
        string name,
        Transform center,
        float radius,
        float scale,
        float orbitSpeed,
        float selfRotationSpeed,
        float startAngle,
        float axialTilt,
        PlanetArtStyle artStyle,
        Color color,
        string fact,
        Vector3 focusOffset,
        float smoothness,
        float metallic,
        bool addAtmosphere = false,
        float atmosphereScale = 1.05f,
        Color atmosphereColor = default,
        Color atmosphereEmission = default)
    {
        return new BodyDefinition
        {
            Name = name,
            OrbitCenter = center,
            OrbitRadius = radius,
            Scale = scale,
            OrbitSpeed = orbitSpeed,
            SelfRotationSpeed = selfRotationSpeed,
            StartAngle = startAngle,
            OrbitAxis = Vector3.up,
            SelfRotationAxis = Quaternion.Euler(0f, 0f, axialTilt) * Vector3.up,
            ArtStyle = artStyle,
            Color = color,
            Emission = color * 0.05f,
            Smoothness = smoothness,
            Metallic = metallic,
            Fact = fact,
            FocusOffset = focusOffset,
            CreateOrbitPath = true,
            IsMoon = false,
            AddAtmosphere = addAtmosphere,
            AtmosphereScale = atmosphereScale,
            AtmosphereColor = atmosphereColor,
            AtmosphereEmission = atmosphereEmission
        };
    }

    private static void CreateMoon(
        Transform parent,
        Transform center,
        string name,
        float radius,
        float scale,
        float orbitSpeed,
        float selfRotationSpeed,
        float startAngle,
        float orbitalTilt,
        PlanetArtStyle artStyle,
        Color color,
        string fact,
        Vector3 focusOffset,
        float smoothness)
    {
        CreateBodyObject(parent, new BodyDefinition
        {
            Name = name,
            OrbitCenter = center,
            OrbitRadius = radius,
            Scale = scale,
            OrbitSpeed = orbitSpeed,
            SelfRotationSpeed = selfRotationSpeed,
            StartAngle = startAngle,
            OrbitAxis = Quaternion.Euler(0f, 0f, orbitalTilt) * Vector3.up,
            SelfRotationAxis = Vector3.up,
            ArtStyle = artStyle,
            Color = color,
            Emission = color * 0.02f,
            Smoothness = smoothness,
            Metallic = 0f,
            Fact = fact,
            FocusOffset = focusOffset,
            CreateOrbitPath = true,
            IsMoon = true,
            AddAtmosphere = false,
            AtmosphereScale = 1f,
            AtmosphereColor = Color.clear,
            AtmosphereEmission = Color.clear
        });
    }

    private static GameObject CreateBodyObject(Transform parent, BodyDefinition definition)
    {
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = definition.Name;
        body.transform.SetParent(parent);
        body.transform.localScale = Vector3.one * definition.Scale;

        if (definition.OrbitCenter == null)
        {
            body.transform.position = Vector3.zero;
        }
        else
        {
            body.transform.position = definition.OrbitCenter.position + (Vector3.right * definition.OrbitRadius);
        }

        OrbitalMotion motion = body.AddComponent<OrbitalMotion>();
        motion.orbitCenter = definition.OrbitCenter;
        motion.orbitSpeed = definition.OrbitSpeed;
        motion.selfRotationSpeed = definition.SelfRotationSpeed;
        motion.startOrbitAngle = definition.StartAngle;
        motion.orbitAxis = definition.OrbitAxis;
        motion.selfRotationAxis = definition.SelfRotationAxis;

        CelestialBodyInteractable interactable = body.AddComponent<CelestialBodyInteractable>();
        interactable.displayName = definition.Name;
        interactable.description = definition.Fact;
        interactable.focusOffset = definition.FocusOffset;
        interactable.pulseScaleMultiplier = definition.IsMoon ? 1.26f : 1.14f;

        Renderer renderer = body.GetComponent<Renderer>();
        renderer.sharedMaterial = ProceduralSolarSystemArt.GetBodyMaterial(
            definition.Name,
            definition.ArtStyle,
            definition.Color,
            definition.Emission,
            definition.Smoothness,
            definition.Metallic);

        if (definition.CreateOrbitPath && definition.OrbitCenter != null)
        {
            CreateOrbitPath(definition.Name, definition.OrbitCenter, definition.OrbitRadius, definition.IsMoon);
        }

        if (definition.AddAtmosphere)
        {
            CreateAtmosphereShell(
                body.transform,
                definition.Name + " Atmosphere",
                definition.AtmosphereScale,
                definition.AtmosphereColor,
                definition.AtmosphereEmission);
        }

        return body;
    }

    private static void CreateAtmosphereShell(
        Transform body,
        string shellName,
        float scaleMultiplier,
        Color shellColor,
        Color shellEmission)
    {
        GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shell.name = shellName;
        shell.transform.SetParent(body, false);
        shell.transform.localPosition = Vector3.zero;
        shell.transform.localRotation = Quaternion.identity;
        shell.transform.localScale = Vector3.one * scaleMultiplier;

        Collider collider = shell.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        Renderer renderer = shell.GetComponent<Renderer>();
        renderer.sharedMaterial = ProceduralSolarSystemArt.GetTransparentMaterial(shellName, shellColor, shellEmission);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void CreateOrbitPath(string bodyName, Transform center, float radius, bool isMoon)
    {
        GameObject orbitObject = new GameObject(bodyName + " Orbit");
        orbitObject.transform.SetParent(center);
        orbitObject.transform.localPosition = Vector3.zero;
        orbitObject.transform.localRotation = Quaternion.identity;

        LineRenderer line = orbitObject.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = isMoon ? 0.035f : 0.08f;
        line.positionCount = 128;
        line.sharedMaterial = ProceduralSolarSystemArt.GetOrbitMaterial(
            bodyName,
            isMoon ? new Color(1f, 1f, 1f, 0.14f) : new Color(0.42f, 0.72f, 1f, 0.2f));
        line.startColor = Color.white;
        line.endColor = Color.white;
        line.textureMode = LineTextureMode.Stretch;

        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = (i / (float)line.positionCount) * Mathf.PI * 2f;
            Vector3 point = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            line.SetPosition(i, point);
        }
    }

    private static void CreateRing(Transform saturn, float innerRadius, float outerRadius, Color color)
    {
        GameObject ringObject = new GameObject("Saturn Ring");
        ringObject.transform.SetParent(saturn);
        ringObject.transform.localPosition = Vector3.zero;
        ringObject.transform.localRotation = Quaternion.Euler(73f, 0f, 0f);
        ringObject.transform.localScale = Vector3.one;

        MeshFilter filter = ringObject.AddComponent<MeshFilter>();
        MeshRenderer renderer = ringObject.AddComponent<MeshRenderer>();
        filter.sharedMesh = BuildRingMesh(innerRadius, outerRadius, 128);
        renderer.sharedMaterial = ProceduralSolarSystemArt.GetRingMaterial("Saturn", color);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static Mesh BuildRingMesh(float innerRadius, float outerRadius, int segments)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Saturn Ring Mesh";

        Vector3[] vertices = new Vector3[segments * 2];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[segments * 6];

        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)segments;
            float angle = t * Mathf.PI * 2f;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);

            int innerIndex = i * 2;
            int outerIndex = innerIndex + 1;

            vertices[innerIndex] = new Vector3(x * innerRadius, 0f, z * innerRadius);
            vertices[outerIndex] = new Vector3(x * outerRadius, 0f, z * outerRadius);

            uvs[innerIndex] = new Vector2(0f, t);
            uvs[outerIndex] = new Vector2(1f, t);

            int nextInner = ((i + 1) % segments) * 2;
            int nextOuter = nextInner + 1;

            int triangleIndex = i * 6;
            triangles[triangleIndex] = innerIndex;
            triangles[triangleIndex + 1] = nextOuter;
            triangles[triangleIndex + 2] = outerIndex;
            triangles[triangleIndex + 3] = innerIndex;
            triangles[triangleIndex + 4] = nextInner;
            triangles[triangleIndex + 5] = nextOuter;
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void CreateStars(Transform parent)
    {
        GameObject stars = new GameObject("Stars");
        stars.transform.SetParent(parent);

        ParticleSystem particleSystem = stars.AddComponent<ParticleSystem>();
        ParticleSystemRenderer renderer = stars.GetComponent<ParticleSystemRenderer>();

        var main = particleSystem.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = Mathf.Infinity;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.52f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.7f, 0.82f, 1f, 0.9f),
            new Color(1f, 1f, 1f, 1f));
        main.maxParticles = 1400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particleSystem.emission;
        emission.enabled = false;

        var shape = particleSystem.shape;
        shape.enabled = false;

        renderer.material = ProceduralSolarSystemArt.GetOrbitMaterial("Stars", Color.white);

        ParticleSystem.Particle[] particles = new ParticleSystem.Particle[1400];
        Random.InitState(8127);

        for (int i = 0; i < particles.Length; i++)
        {
            Vector3 position = Random.onUnitSphere * Random.Range(155f, 250f);
            particles[i].position = position;
            particles[i].startColor = Color.Lerp(
                new Color(0.68f, 0.82f, 1f, 0.82f),
                Color.white,
                Random.value);
            particles[i].startSize = Random.Range(0.08f, 0.32f);
            particles[i].remainingLifetime = Mathf.Infinity;
            particles[i].startLifetime = Mathf.Infinity;
        }

        particleSystem.SetParticles(particles, particles.Length);
        particleSystem.Play();

        GameObject brightStars = new GameObject("Bright Stars");
        brightStars.transform.SetParent(parent);

        ParticleSystem brightParticleSystem = brightStars.AddComponent<ParticleSystem>();
        ParticleSystemRenderer brightRenderer = brightStars.GetComponent<ParticleSystemRenderer>();

        var brightMain = brightParticleSystem.main;
        brightMain.loop = false;
        brightMain.playOnAwake = false;
        brightMain.startLifetime = Mathf.Infinity;
        brightMain.startSpeed = 0f;
        brightMain.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
        brightMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.75f, 0.86f, 1f, 0.95f),
            Color.white);
        brightMain.maxParticles = 90;
        brightMain.simulationSpace = ParticleSystemSimulationSpace.World;

        var brightEmission = brightParticleSystem.emission;
        brightEmission.enabled = false;

        var brightShape = brightParticleSystem.shape;
        brightShape.enabled = false;

        brightRenderer.material = ProceduralSolarSystemArt.GetOrbitMaterial("BrightStars", Color.white);

        ParticleSystem.Particle[] brightParticles = new ParticleSystem.Particle[90];
        Random.InitState(19991);

        for (int i = 0; i < brightParticles.Length; i++)
        {
            Vector3 position = Random.onUnitSphere * Random.Range(175f, 255f);
            brightParticles[i].position = position;
            brightParticles[i].startColor = Color.Lerp(
                new Color(0.72f, 0.86f, 1f, 0.95f),
                Color.white,
                Random.value);
            brightParticles[i].startSize = Random.Range(0.34f, 0.85f);
            brightParticles[i].remainingLifetime = Mathf.Infinity;
            brightParticles[i].startLifetime = Mathf.Infinity;
        }

        brightParticleSystem.SetParticles(brightParticles, brightParticles.Length);
        brightParticleSystem.Play();
    }

    private static void CreateDeepSpaceBackdrop(Transform parent)
    {
        GameObject backdrop = new GameObject("Deep Space Backdrop");
        backdrop.transform.SetParent(parent);

        CreateNebulaQuad(
            backdrop.transform,
            "Nebula Back",
            new Vector3(0f, 24f, 275f),
            Quaternion.Euler(0f, 180f, 0f),
            new Vector3(520f, 300f, 1f),
            new Color(0.1f, 0.16f, 0.42f, 0.9f),
            new Color(0.62f, 0.18f, 0.58f, 0.92f));
        CreateNebulaQuad(
            backdrop.transform,
            "Nebula Left",
            new Vector3(-255f, 18f, 20f),
            Quaternion.Euler(0f, 90f, 0f),
            new Vector3(460f, 260f, 1f),
            new Color(0.08f, 0.34f, 0.42f, 0.86f),
            new Color(0.16f, 0.62f, 0.78f, 0.9f));
        CreateNebulaQuad(
            backdrop.transform,
            "Nebula Front",
            new Vector3(0f, -10f, -275f),
            Quaternion.identity,
            new Vector3(500f, 280f, 1f),
            new Color(0.12f, 0.08f, 0.22f, 0.78f),
            new Color(0.44f, 0.26f, 0.7f, 0.84f));
        CreateNebulaQuad(
            backdrop.transform,
            "Nebula Right",
            new Vector3(255f, -6f, -40f),
            Quaternion.Euler(0f, -90f, 0f),
            new Vector3(420f, 240f, 1f),
            new Color(0.22f, 0.12f, 0.42f, 0.84f),
            new Color(0.74f, 0.28f, 0.38f, 0.88f));
        CreateNebulaQuad(
            backdrop.transform,
            "Nebula Top",
            new Vector3(0f, 205f, 0f),
            Quaternion.Euler(90f, 180f, 0f),
            new Vector3(520f, 520f, 1f),
            new Color(0.08f, 0.1f, 0.28f, 0.72f),
            new Color(0.44f, 0.24f, 0.66f, 0.82f));
        CreateNebulaQuad(
            backdrop.transform,
            "Nebula Bottom",
            new Vector3(0f, -205f, 0f),
            Quaternion.Euler(-90f, 180f, 0f),
            new Vector3(520f, 520f, 1f),
            new Color(0.06f, 0.08f, 0.18f, 0.46f),
            new Color(0.22f, 0.14f, 0.32f, 0.56f));
    }

    private static void CreateNebulaQuad(
        Transform parent,
        string quadName,
        Vector3 localPosition,
        Quaternion localRotation,
        Vector3 localScale,
        Color primary,
        Color secondary)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = quadName;
        quad.transform.SetParent(parent, false);
        quad.transform.localPosition = localPosition;
        quad.transform.localRotation = localRotation;
        quad.transform.localScale = localScale;

        Collider collider = quad.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        Renderer renderer = quad.GetComponent<Renderer>();
        renderer.sharedMaterial = ProceduralSolarSystemArt.GetNebulaMaterial(quadName, primary, secondary);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static void CreateAsteroidBelt(Transform parent)
    {
        GameObject belt = new GameObject("Asteroid Belt");
        belt.transform.SetParent(parent);

        ParticleSystem particleSystem = belt.AddComponent<ParticleSystem>();
        ParticleSystemRenderer renderer = belt.GetComponent<ParticleSystemRenderer>();

        var main = particleSystem.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = Mathf.Infinity;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.86f, 0.76f, 0.62f, 0.72f),
            new Color(0.55f, 0.5f, 0.44f, 0.68f));
        main.maxParticles = 220;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particleSystem.emission;
        emission.enabled = false;

        var shape = particleSystem.shape;
        shape.enabled = false;

        renderer.material = ProceduralSolarSystemArt.GetOrbitMaterial("AsteroidBelt", new Color(1f, 1f, 1f, 0.85f));

        ParticleSystem.Particle[] particles = new ParticleSystem.Particle[220];
        Random.InitState(30031);

        for (int i = 0; i < particles.Length; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            float radius = Random.Range(27.5f, 31.5f);
            float height = Random.Range(-0.55f, 0.55f);
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            particles[i].position = position;
            particles[i].startColor = Color.Lerp(
                new Color(0.87f, 0.75f, 0.6f, 0.75f),
                new Color(0.48f, 0.44f, 0.4f, 0.7f),
                Random.value);
            particles[i].startSize = Random.Range(0.08f, 0.22f);
            particles[i].remainingLifetime = Mathf.Infinity;
            particles[i].startLifetime = Mathf.Infinity;
        }

        particleSystem.SetParticles(particles, particles.Length);
        particleSystem.Play();
    }

    private static void ConfigureUi(Transform parent, SolarSystemInteractionController interactionController)
    {
        GameObject canvasObject = new GameObject(CanvasName);
        canvasObject.transform.SetParent(parent);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();

        GameObject titlePanel = CreatePanel(canvasObject.transform, "TitlePanel", new Color(0.03f, 0.06f, 0.14f, 0.72f));
        RectTransform titlePanelRect = titlePanel.GetComponent<RectTransform>();
        titlePanelRect.anchorMin = new Vector2(0.32f, 0.91f);
        titlePanelRect.anchorMax = new Vector2(0.68f, 0.985f);
        titlePanelRect.offsetMin = Vector2.zero;
        titlePanelRect.offsetMax = Vector2.zero;

        Text sceneTitle = CreateText(titlePanel.transform, "SceneTitle", 28, FontStyle.Bold, TextAnchor.MiddleCenter);
        sceneTitle.text = "Interactive Solar System";
        RectTransform sceneTitleRect = sceneTitle.GetComponent<RectTransform>();
        sceneTitleRect.anchorMin = Vector2.zero;
        sceneTitleRect.anchorMax = Vector2.one;
        sceneTitleRect.offsetMin = Vector2.zero;
        sceneTitleRect.offsetMax = Vector2.zero;

        GameObject infoPanel = CreatePanel(canvasObject.transform, "InfoPanel", new Color(0.03f, 0.08f, 0.18f, 0.86f));
        RectTransform infoRect = infoPanel.GetComponent<RectTransform>();
        infoRect.anchorMin = new Vector2(0.03f, 0.03f);
        infoRect.anchorMax = new Vector2(0.38f, 0.27f);
        infoRect.offsetMin = Vector2.zero;
        infoRect.offsetMax = Vector2.zero;

        Text titleText = CreateText(infoPanel.transform, "Title", 29, FontStyle.Bold, TextAnchor.UpperLeft);
        RectTransform titleRect = titleText.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.05f, 0.63f);
        titleRect.anchorMax = new Vector2(0.95f, 0.92f);
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;

        Text descriptionText = CreateText(infoPanel.transform, "Description", 20, FontStyle.Normal, TextAnchor.UpperLeft);
        RectTransform descriptionRect = descriptionText.GetComponent<RectTransform>();
        descriptionRect.anchorMin = new Vector2(0.05f, 0.12f);
        descriptionRect.anchorMax = new Vector2(0.95f, 0.65f);
        descriptionRect.offsetMin = Vector2.zero;
        descriptionRect.offsetMax = Vector2.zero;

        GameObject backButtonObject = CreateButton(canvasObject.transform, "BackButton", "Back To Space");
        RectTransform buttonRect = backButtonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.6f, 0.055f);
        buttonRect.anchorMax = new Vector2(0.78f, 0.125f);
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;

        GameObject exitButtonObject = CreateButton(canvasObject.transform, "ExitButton", "Exit");
        RectTransform exitButtonRect = exitButtonObject.GetComponent<RectTransform>();
        exitButtonRect.anchorMin = new Vector2(0.8f, 0.055f);
        exitButtonRect.anchorMax = new Vector2(0.95f, 0.125f);
        exitButtonRect.offsetMin = Vector2.zero;
        exitButtonRect.offsetMax = Vector2.zero;

        Image exitImage = exitButtonObject.GetComponent<Image>();
        exitImage.color = new Color(0.84f, 0.22f, 0.22f, 0.94f);

        GameObject controlsPanel = CreatePanel(canvasObject.transform, "ControlsPanel", new Color(0.02f, 0.04f, 0.11f, 0.75f));
        RectTransform controlsRect = controlsPanel.GetComponent<RectTransform>();
        controlsRect.anchorMin = new Vector2(0.02f, 0.87f);
        controlsRect.anchorMax = new Vector2(0.28f, 0.98f);
        controlsRect.offsetMin = Vector2.zero;
        controlsRect.offsetMax = Vector2.zero;

        Text controlsText = CreateText(controlsPanel.transform, "ControlsText", 18, FontStyle.Bold, TextAnchor.MiddleLeft);
        controlsText.text = "Left click: focus body\nRight drag: rotate camera\nMouse wheel: zoom";
        RectTransform controlsTextRect = controlsText.GetComponent<RectTransform>();
        controlsTextRect.anchorMin = new Vector2(0.06f, 0.12f);
        controlsTextRect.anchorMax = new Vector2(0.96f, 0.88f);
        controlsTextRect.offsetMin = Vector2.zero;
        controlsTextRect.offsetMax = Vector2.zero;

        interactionController.infoPanel = infoPanel;
        interactionController.titleText = titleText;
        interactionController.descriptionText = descriptionText;
        interactionController.backButton = backButtonObject.GetComponent<Button>();
        interactionController.exitButton = exitButtonObject.GetComponent<Button>();
    }

    private static void CreateInstructionLabel(Transform parent)
    {
        GameObject worldLabel = new GameObject("SceneLabel");
        worldLabel.transform.SetParent(parent);
        worldLabel.transform.position = new Vector3(0f, 12f, 0f);

        TextMesh textMesh = worldLabel.AddComponent<TextMesh>();
        Font font = GetBuiltInFont();
        textMesh.font = font;
        textMesh.text = "Explore Our Solar System";
        textMesh.characterSize = 0.75f;
        textMesh.fontSize = 64;
        textMesh.anchor = TextAnchor.MiddleCenter;
        textMesh.alignment = TextAlignment.Center;
        textMesh.color = new Color(0.88f, 0.93f, 1f);

        MeshRenderer renderer = worldLabel.GetComponent<MeshRenderer>();
        if (renderer != null && font != null)
        {
            renderer.sharedMaterial = font.material;
        }
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private static Text CreateText(Transform parent, string name, int fontSize, FontStyle style, TextAnchor anchor)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.GetComponent<Text>();
        text.font = GetBuiltInFont();
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = anchor;
        text.color = new Color(0.93f, 0.96f, 1f);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static GameObject CreateButton(Transform parent, string name, string label)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.42f, 0.94f, 0.94f);

        Button button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(0.22f, 0.55f, 1f, 1f);
        colors.pressedColor = new Color(0.08f, 0.25f, 0.58f, 1f);
        button.colors = colors;

        Text buttonText = CreateText(buttonObject.transform, "Label", 22, FontStyle.Bold, TextAnchor.MiddleCenter);
        buttonText.text = label;
        RectTransform textRect = buttonText.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        return buttonObject;
    }

    private static Font GetBuiltInFont()
    {
        Font font = Resources.GetBuiltinResource<Font>(BuiltInFontName);

        if (font == null)
        {
            Debug.LogError("Could not load built-in font: " + BuiltInFontName);
        }

        return font;
    }
}
