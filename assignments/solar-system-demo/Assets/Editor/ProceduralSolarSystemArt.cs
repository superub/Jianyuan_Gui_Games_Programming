using UnityEditor;
using UnityEngine;

public enum PlanetArtStyle
{
    Sun,
    Mercury,
    Venus,
    Earth,
    Moon,
    Mars,
    Jupiter,
    Saturn,
    Uranus,
    Neptune,
    RockyMoon,
    IcyMoon
}

public static class ProceduralSolarSystemArt
{
    private const string RootFolder = "Assets/Generated";
    private const string SolarFolder = "Assets/Generated/SolarSystem";
    private const string ExternalTextureFolder = "Assets/Textures/NASA";
    private const int BodyTextureWidth = 512;
    private const int BodyTextureHeight = 256;

    public static Material GetBodyMaterial(
        string assetName,
        PlanetArtStyle style,
        Color baseColor,
        Color emission,
        float smoothness,
        float metallic = 0f)
    {
        EnsureFolders();

        Texture2D texture = GetOrCreateTexture(
            SolarFolder + "/" + assetName + "_Albedo.asset",
            BodyTextureWidth,
            BodyTextureHeight);

        FillBodyTexture(texture, style, baseColor);

        Material material = GetOrCreateMaterial(
            SolarFolder + "/" + assetName + "_Material.mat",
            ShouldUseUnlitSun(assetName)
                ? Shader.Find("Unlit/Texture")
                : Shader.Find("Standard"));

        Texture textureToUse = LoadExternalTexture(assetName);
        bool useUnlitSun = ShouldUseUnlitSun(assetName);

        material.name = assetName + " Material";
        material.mainTexture = textureToUse != null ? textureToUse : texture;
        material.color = Color.white;

        if (useUnlitSun)
        {
            material.SetColor("_Color", new Color(1.15f, 1.05f, 0.95f, 1f));
        }
        else
        {
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Glossiness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }

        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    public static Material GetTransparentMaterial(string assetName, Color color, Color emission)
    {
        EnsureFolders();

        Material material = GetOrCreateMaterial(
            SolarFolder + "/" + assetName + "_Transparent.mat",
            Shader.Find("Standard"));

        SetupStandardTransparent(material);
        material.color = color;
        material.SetColor("_Color", color);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emission);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    public static Material GetOrbitMaterial(string assetName, Color color)
    {
        EnsureFolders();

        Material material = GetOrCreateMaterial(
            SolarFolder + "/" + assetName + "_Orbit.mat",
            Shader.Find("Sprites/Default"));

        material.color = color;
        material.SetColor("_Color", color);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    public static Material GetRingMaterial(string assetName, Color color)
    {
        EnsureFolders();

        Texture2D texture = GetOrCreateTexture(
            SolarFolder + "/" + assetName + "_Ring.asset",
            256,
            1);

        Color[] pixels = new Color[256];
        for (int x = 0; x < pixels.Length; x++)
        {
            float t = x / 255f;
            float stripe = 0.65f + (0.35f * Mathf.Sin(t * 40f));
            float fade = Mathf.SmoothStep(0f, 0.16f, t) * (1f - Mathf.SmoothStep(0.84f, 1f, t));
            Color pixel = Color.Lerp(color * 0.8f, color * 1.12f, stripe);
            pixel.a = color.a * fade;
            pixels[x] = pixel;
        }

        texture.SetPixels(pixels);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.Apply();
        EditorUtility.SetDirty(texture);

        Material material = GetOrCreateMaterial(
            SolarFolder + "/" + assetName + "_Ring.mat",
            Shader.Find("Sprites/Default"));

        material.mainTexture = texture;
        material.color = Color.white;
        material.SetColor("_Color", Color.white);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    public static Material GetNebulaMaterial(string assetName, Color primary, Color secondary)
    {
        EnsureFolders();

        Texture2D texture = GetOrCreateTexture(
            SolarFolder + "/" + assetName + "_Nebula.asset",
            1024,
            1024);

        FillNebulaTexture(texture, primary, secondary);

        Material material = GetOrCreateMaterial(
            SolarFolder + "/" + assetName + "_Nebula.mat",
            Shader.Find("Sprites/Default"));

        material.mainTexture = texture;
        material.color = Color.white;
        material.SetColor("_Color", Color.white);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();
        return material;
    }

    private static void FillBodyTexture(Texture2D texture, PlanetArtStyle style, Color baseColor)
    {
        Color[] pixels = new Color[texture.width * texture.height];

        for (int y = 0; y < texture.height; y++)
        {
            float v = y / (float)(texture.height - 1);
            float latitude = Mathf.Abs((v - 0.5f) * 2f);

            for (int x = 0; x < texture.width; x++)
            {
                float u = x / (float)(texture.width - 1);
                Color pixel = SampleBodyColor(style, baseColor, u, v, latitude);
                pixels[(y * texture.width) + x] = pixel;
            }
        }

        texture.SetPixels(pixels);
        texture.wrapMode = TextureWrapMode.Repeat;
        texture.filterMode = FilterMode.Bilinear;
        texture.Apply();
        EditorUtility.SetDirty(texture);
    }

    private static Color SampleBodyColor(PlanetArtStyle style, Color baseColor, float u, float v, float latitude)
    {
        switch (style)
        {
            case PlanetArtStyle.Sun:
                return SampleSun(baseColor, u, v);
            case PlanetArtStyle.Mercury:
                return SampleRocky(baseColor, u, v, 0.18f, 0.32f);
            case PlanetArtStyle.Venus:
                return SampleVenus(baseColor, u, v);
            case PlanetArtStyle.Earth:
                return SampleEarth(baseColor, u, v, latitude);
            case PlanetArtStyle.Moon:
                return SampleRocky(baseColor, u, v, 0.14f, 0.38f);
            case PlanetArtStyle.Mars:
                return SampleMars(baseColor, u, v, latitude);
            case PlanetArtStyle.Jupiter:
                return SampleGasGiant(baseColor, u, v, new Color(0.72f, 0.44f, 0.28f), true);
            case PlanetArtStyle.Saturn:
                return SampleGasGiant(baseColor, u, v, new Color(0.76f, 0.66f, 0.42f), false);
            case PlanetArtStyle.Uranus:
                return SampleIceGiant(baseColor, u, v, new Color(0.8f, 1f, 1f));
            case PlanetArtStyle.Neptune:
                return SampleIceGiant(baseColor, u, v, new Color(0.4f, 0.6f, 1f));
            case PlanetArtStyle.RockyMoon:
                return SampleRocky(baseColor, u, v, 0.12f, 0.28f);
            case PlanetArtStyle.IcyMoon:
                return SampleIcyMoon(baseColor, u, v, latitude);
            default:
                return baseColor;
        }
    }

    private static Color SampleSun(Color baseColor, float u, float v)
    {
        float turbulence = FractalNoise(u * 5f, v * 5f, 4, 0.5f);
        float streaks = Mathf.Abs(Mathf.Sin((u * 25f) + (turbulence * 5f)));
        Color inner = Color.Lerp(new Color(1f, 0.62f, 0.1f), new Color(1f, 0.88f, 0.42f), turbulence);
        return Color.Lerp(inner, baseColor, 0.25f + (streaks * 0.15f));
    }

    private static Color SampleRocky(Color baseColor, float u, float v, float darken, float craterStrength)
    {
        float noise = FractalNoise(u * 8f, v * 8f, 4, 0.55f);
        float grain = FractalNoise(u * 18f, v * 18f, 2, 0.65f);
        float craterMask = CraterField(u, v, 18, craterStrength);
        Color rock = Color.Lerp(baseColor * (1f - darken), baseColor * 1.15f, noise);
        rock *= Mathf.Lerp(1f, 0.72f, craterMask);
        rock = Color.Lerp(rock, rock * 0.92f, grain * 0.2f);
        return rock;
    }

    private static Color SampleVenus(Color baseColor, float u, float v)
    {
        float swirl = FractalNoise((u * 3.5f) + (v * 0.9f), (v * 7f) - (u * 0.6f), 5, 0.55f);
        float bands = 0.5f + (0.5f * Mathf.Sin((v * 14f) + (swirl * 2.5f)));
        Color light = new Color(0.97f, 0.83f, 0.56f);
        Color dark = new Color(0.68f, 0.52f, 0.24f);
        return Color.Lerp(dark, light, 0.45f + (bands * 0.45f)) * new Color(baseColor.r + 0.12f, baseColor.g + 0.12f, baseColor.b + 0.12f);
    }

    private static Color SampleEarth(Color baseColor, float u, float v, float latitude)
    {
        float continent = FractalNoise(u * 4.5f, v * 4.5f, 5, 0.5f);
        float continentMask = SmoothThreshold(0.5f, 0.62f, continent);
        float forestNoise = FractalNoise(u * 9f, v * 9f, 3, 0.55f);
        Color ocean = Color.Lerp(new Color(0.03f, 0.22f, 0.56f), baseColor, 0.55f + (0.2f * forestNoise));
        Color land = Color.Lerp(new Color(0.12f, 0.45f, 0.18f), new Color(0.65f, 0.7f, 0.34f), forestNoise);
        Color color = Color.Lerp(ocean, land, continentMask);

        float cloudNoise = FractalNoise((u * 12f) + 5f, (v * 12f) + 11f, 4, 0.55f);
        float cloudMask = SmoothThreshold(0.68f, 0.82f, cloudNoise);
        color = Color.Lerp(color, Color.white, cloudMask * 0.55f);

        float iceMask = SmoothThreshold(0.68f, 0.92f, latitude);
        return Color.Lerp(color, Color.white, iceMask * 0.7f);
    }

    private static Color SampleMars(Color baseColor, float u, float v, float latitude)
    {
        float noise = FractalNoise(u * 5.5f, v * 5.5f, 4, 0.55f);
        float streak = 0.5f + (0.5f * Mathf.Sin((u * 20f) + (noise * 3f)));
        Color dark = new Color(0.46f, 0.18f, 0.1f);
        Color light = Color.Lerp(baseColor, new Color(0.96f, 0.54f, 0.31f), 0.35f);
        Color color = Color.Lerp(dark, light, 0.35f + (noise * 0.45f));
        color = Color.Lerp(color, color * 0.85f, streak * 0.18f);
        float polarIce = SmoothThreshold(0.74f, 0.95f, latitude);
        return Color.Lerp(color, new Color(0.92f, 0.86f, 0.8f), polarIce * 0.55f);
    }

    private static Color SampleGasGiant(Color baseColor, float u, float v, Color accent, bool addStorm)
    {
        float bands = 0.5f + (0.5f * Mathf.Sin((v * 28f) + (FractalNoise(u * 3f, v * 10f, 3, 0.55f) * 4f)));
        float thinBands = 0.5f + (0.5f * Mathf.Sin((v * 72f) + (u * 4f)));
        Color bandColor = Color.Lerp(baseColor * 0.8f, baseColor * 1.12f, bands);
        bandColor = Color.Lerp(bandColor, accent, thinBands * 0.2f);

        if (addStorm)
        {
            float dx = Mathf.Abs(Mathf.DeltaAngle((u * 360f), 250f)) / 40f;
            float dy = Mathf.Abs((v - 0.58f) / 0.12f);
            float storm = Mathf.Clamp01(1f - Mathf.Sqrt((dx * dx) + (dy * dy)));
            bandColor = Color.Lerp(bandColor, new Color(0.73f, 0.33f, 0.2f), storm * 0.8f);
        }

        return bandColor;
    }

    private static Color SampleIceGiant(Color baseColor, float u, float v, Color highlight)
    {
        float bands = 0.5f + (0.5f * Mathf.Sin((v * 12f) + (FractalNoise(u * 4f, v * 7f, 3, 0.55f) * 2f)));
        return Color.Lerp(baseColor * 0.85f, highlight, 0.2f + (bands * 0.35f));
    }

    private static Color SampleIcyMoon(Color baseColor, float u, float v, float latitude)
    {
        Color color = SampleRocky(baseColor, u, v, 0.08f, 0.32f);
        float frost = SmoothThreshold(0.58f, 0.9f, latitude) * 0.35f;
        return Color.Lerp(color, Color.white, frost);
    }

    private static float CraterField(float u, float v, int count, float strength)
    {
        float crater = 0f;

        for (int i = 0; i < count; i++)
        {
            float px = Hash01((i * 37) + 11);
            float py = Hash01((i * 53) + 19);
            float radius = 0.03f + (Hash01((i * 71) + 7) * 0.04f);
            float distance = Vector2.Distance(new Vector2(u, v), new Vector2(px, py));
            float ring = Mathf.Clamp01(1f - Mathf.Abs(distance - radius) / (radius * 0.45f));
            crater = Mathf.Max(crater, ring * strength);
        }

        return crater;
    }

    private static float FractalNoise(float x, float y, int octaves, float persistence)
    {
        float amplitude = 1f;
        float frequency = 1f;
        float total = 0f;
        float maxValue = 0f;

        for (int i = 0; i < octaves; i++)
        {
            total += Mathf.PerlinNoise(x * frequency, y * frequency) * amplitude;
            maxValue += amplitude;
            amplitude *= persistence;
            frequency *= 2f;
        }

        return total / Mathf.Max(0.0001f, maxValue);
    }

    private static float SmoothThreshold(float min, float max, float value)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(min, max, value));
    }

    private static float Hash01(int seed)
    {
        float value = Mathf.Sin(seed * 12.9898f) * 43758.5453f;
        return value - Mathf.Floor(value);
    }

    private static void FillNebulaTexture(Texture2D texture, Color primary, Color secondary)
    {
        Color[] pixels = new Color[texture.width * texture.height];

        for (int y = 0; y < texture.height; y++)
        {
            float v = y / (float)(texture.height - 1);

            for (int x = 0; x < texture.width; x++)
            {
                float u = x / (float)(texture.width - 1);
                float xCentered = (u - 0.5f) * 2f;
                float yCentered = (v - 0.5f) * 2f;
                float radial = Mathf.Clamp01(1f - Mathf.Sqrt((xCentered * xCentered) + (yCentered * yCentered)));

                float largeNoise = FractalNoise((u * 2.2f) + 11f, (v * 2.2f) + 23f, 5, 0.55f);
                float fineNoise = FractalNoise((u * 8f) + 41f, (v * 8f) + 13f, 3, 0.5f);
                float wisps = Mathf.Abs(Mathf.Sin((u * 9f) + (v * 6f) + (largeNoise * 4f)));
                float cloudMask = Mathf.Clamp01((largeNoise * 0.9f) + (fineNoise * 0.35f) + (wisps * 0.2f) - 0.62f);
                cloudMask *= Mathf.SmoothStep(0f, 1f, radial);

                Color nebula = Color.Lerp(primary, secondary, Mathf.Clamp01((largeNoise * 0.7f) + (fineNoise * 0.3f)));
                nebula.a = cloudMask * 0.82f;

                float starChance = FractalNoise((u * 35f) + 71f, (v * 35f) + 29f, 2, 0.5f);
                if (starChance > 0.86f)
                {
                    float starAlpha = Mathf.InverseLerp(0.86f, 1f, starChance);
                    Color star = Color.Lerp(new Color(0.72f, 0.84f, 1f, 1f), Color.white, Hash01((x * 13) + (y * 17)));
                    nebula = Color.Lerp(nebula, star, starAlpha);
                    nebula.a = Mathf.Max(nebula.a, starAlpha);
                }

                pixels[(y * texture.width) + x] = nebula;
            }
        }

        texture.SetPixels(pixels);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.Apply();
        EditorUtility.SetDirty(texture);
    }

    private static Texture2D GetOrCreateTexture(string path, int width, int height)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (texture != null)
        {
            return texture;
        }

        texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = System.IO.Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(texture, path);
        return texture;
    }

    private static Material GetOrCreateMaterial(string path, Shader shader)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
        {
            if (material.shader != shader)
            {
                material.shader = shader;
                EditorUtility.SetDirty(material);
            }

            return material;
        }

        material = new Material(shader);
        material.name = System.IO.Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(RootFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Generated");
        }

        if (!AssetDatabase.IsValidFolder(SolarFolder))
        {
            AssetDatabase.CreateFolder(RootFolder, "SolarSystem");
        }

        if (!AssetDatabase.IsValidFolder("Assets/Textures"))
        {
            AssetDatabase.CreateFolder("Assets", "Textures");
        }

        if (!AssetDatabase.IsValidFolder(ExternalTextureFolder))
        {
            AssetDatabase.CreateFolder("Assets/Textures", "NASA");
        }
    }

    private static void SetupStandardTransparent(Material material)
    {
        material.SetFloat("_Mode", 3f);
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.DisableKeyword("_ALPHATEST_ON");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.renderQueue = 3000;
        material.SetFloat("_Glossiness", 0f);
        material.SetFloat("_Metallic", 0f);
    }

    private static Texture2D LoadExternalTexture(string assetName)
    {
        string[] extensions = { ".png", ".jpg", ".jpeg", ".tif", ".tiff" };

        foreach (string extension in extensions)
        {
            string path = ExternalTextureFolder + "/" + assetName + extension;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null)
            {
                ConfigureExternalTextureImporter(path);
                return texture;
            }
        }

        return null;
    }

    private static bool ShouldUseUnlitSun(string assetName)
    {
        return assetName == "Sun";
    }

    private static void ConfigureExternalTextureImporter(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            return;
        }

        bool changed = false;

        if (importer.wrapMode != TextureWrapMode.Repeat)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            changed = true;
        }

        if (importer.filterMode != FilterMode.Bilinear)
        {
            importer.filterMode = FilterMode.Bilinear;
            changed = true;
        }

        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            changed = true;
        }

        if (importer.maxTextureSize < 2048)
        {
            importer.maxTextureSize = 2048;
            changed = true;
        }

        if (changed)
        {
            importer.SaveAndReimport();
        }
    }
}
