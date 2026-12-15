using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = System.Random;

public static class ClawbonkBuilder
{
    const string Root = "Assets/Clawbonk", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Beach.unity";

    static readonly Color Coral = new(1f, 0.38f, 0.3f), Gold = new(1f, 0.78f, 0.2f), Ink = new(0.1f, 0.12f, 0.16f),
        Cream = new(1f, 0.97f, 0.9f), Sand = new(0.96f, 0.86f, 0.64f), WetSand = new(0.82f, 0.68f, 0.48f), Leaf = new(0.3f, 0.66f, 0.3f),
        Bark = new(0.62f, 0.45f, 0.3f), Rock = new(0.6f, 0.62f, 0.66f), Pink = new(1f, 0.55f, 0.82f), Teal = new(0.1f, 0.68f, 0.78f);

    static Shader lit;
    static readonly Dictionary<string, Material> mats = new();
    static readonly Random rng = new(5);

    [MenuItem("Clawbonk/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root);
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        lit = Shader.Find("Universal Render Pipeline/Lit");
        mats.Clear();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Textures();
        ParticleMaterials();
        Environment();
        Beach();
        var critters = Burrows();
        var mallet = BuildMallet();

        var rig = new GameObject("Camera Rig").transform;
        rig.position = new Vector3(0f, 12.8f, -9.8f);
        rig.LookAt(new Vector3(0f, 0f, 0.9f));
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetParent(rig, false);
        cam.fieldOfView = 40f;
        cam.farClipPlane = 400f;
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var game = new GameObject("Clawbonk").AddComponent<ClawGame>();
        game.critters = critters;
        game.mallet = mallet;
        game.shakeRoot = cam.transform;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Clawbonk";
        PlayerSettings.bundleVersion = "1.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Clawbonk: beach built. Press Play.");
    }

    [MenuItem("Clawbonk/Build Windows", priority = 20)]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Clawbonk.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Clawbonk build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path[..i], path[(i + 1)..]);
    }

    static void ImportArt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources", Root + "/Art" }))
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter importer) continue;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    static Texture2D Tex(string name, int w, int h, Func<int, int, Color> f)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.Apply(true);
        AssetDatabase.CreateAsset(t, $"{Gen}/{name}.asset");
        return t;
    }

    static Texture2D sandTex, waterTex, stripeTex, shellTex;

    static void Textures()
    {
        sandTex = Tex("T_Sand", 256, 256, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.06f + Mathf.PerlinNoise(x * 0.3f, y * 0.3f) * 0.04f + (float)rng.NextDouble() * 0.05f;
            return new Color(1f - n, 1f - n * 1.1f, 1f - n * 1.3f);
        });
        waterTex = Tex("T_Water", 128, 128, (x, y) =>
        {
            float a = Mathf.Sin((x + Mathf.Sin(y * 0.098f) * 6f) * 0.098f) * Mathf.Sin((y + Mathf.Sin(x * 0.049f) * 9f) * 0.098f);
            return Color.Lerp(new Color(0.1f, 0.62f, 0.78f), new Color(0.75f, 0.96f, 1f), Mathf.SmoothStep(0.6f, 0.95f, a) * 0.6f);
        });
        stripeTex = Tex("T_Stripes", 64, 64, (x, y) => (x / 16) % 2 == 0 ? Coral : Cream);
        shellTex = Tex("T_Shell", 64, 64, (x, y) => (y / 10) % 2 == 0 ? new Color(0.98f, 0.9f, 0.78f) : new Color(0.86f, 0.62f, 0.5f));
    }

    static Material Mat(string name, Color color, float smooth = 0.3f, Texture2D tex = null, Vector2? tiling = null, Color? emission = null, float metallic = 0f, bool transparent = false)
    {
        if (mats.TryGetValue(name, out var existing)) return existing;
        var m = new Material(lit) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metallic);
        if (tex)
        {
            m.SetTexture("_BaseMap", tex);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (transparent)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(m, $"{Gen}/M_{name}.mat");
        mats[name] = m;
        return m;
    }

    static Material Solid(string name, Color c, float smooth = 0.35f) => Mat(name, c, smooth);

    static void ParticleMaterials()
    {
        Folder(Root + "/Resources/FX");
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        foreach (var (name, tex) in new[] { ("M_Soft", "soft_dot"), ("M_Star", "star") })
        {
            var m = new Material(shader) { name = name };
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            string path = $"{Root}/Resources/FX/{name}.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(m, path);
        }
    }

    static void Environment()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.94f, 0.82f);
        sun.intensity = 1.4f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.7f;
        sun.transform.rotation = Quaternion.Euler(52f, -28f, 0f);
        RenderSettings.sun = sun;

        var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "M_Sky" };
        sky.SetFloat("_SunSize", 0.03f);
        sky.SetFloat("_AtmosphereThickness", 0.6f);
        sky.SetColor("_SkyTint", new Color(0.5f, 0.72f, 1f));
        sky.SetColor("_GroundColor", new Color(0.5f, 0.78f, 0.88f));
        sky.SetFloat("_Exposure", 1.3f);
        AssetDatabase.CreateAsset(sky, $"{Gen}/M_Sky.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.66f, 0.78f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.85f, 0.78f, 0.7f);
        RenderSettings.ambientGroundColor = new Color(0.55f, 0.48f, 0.4f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 40f;
        RenderSettings.fogEndDistance = 160f;
        RenderSettings.fogColor = new Color(0.72f, 0.88f, 0.98f);

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        string path = Gen + "/ClawbonkProfile.asset";
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.5f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.1f);
        color.saturation.Override(16f);
        color.contrast.Override(8f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.22f);
        vignette.smoothness.Override(0.5f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        vol.sharedProfile = profile;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Transform Group(string name, Transform parent, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static void Beach()
    {
        var world = new GameObject("Beach").transform;
        var ground = Part(PrimitiveType.Plane, "Sand", world, new Vector3(0f, 0f, -10f), new Vector3(8f, 1f, 3.6f), Mat("Sand", Sand, 0.1f, sandTex, new Vector2(16f, 7f)));
        ground.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        var wet = Part(PrimitiveType.Plane, "Wet Sand", world, new Vector3(0f, -0.02f, 9.5f), new Vector3(8f, 1f, 0.6f), Mat("WetSand", WetSand, 0.6f, sandTex, new Vector2(16f, 1.2f)));
        wet.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        Part(PrimitiveType.Cube, "Foam", world, new Vector3(0f, -0.03f, 12.4f), new Vector3(80f, 0.02f, 0.5f), Mat("Foam", Color.white, 0.6f, null, null, new Color(0.25f, 0.25f, 0.25f)))
            .AddComponent<Drift>().bob = 0.04f;
        var sea = Part(PrimitiveType.Plane, "Sea", world, new Vector3(0f, -0.08f, 50f), new Vector3(30f, 1f, 8f), Mat("Water", Color.white, 0.9f, waterTex, new Vector2(36f, 10f)));
        sea.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        sea.AddComponent<Drift>().speed = new Vector2(0.006f, -0.01f);

        var field = Part(PrimitiveType.Cylinder, "Play Mound", world, new Vector3(0f, -0.08f, 0f), new Vector3(9.6f, 0.1f, 8.4f), Mat("Mound", new Color(0.98f, 0.89f, 0.68f), 0.15f, sandTex, new Vector2(3f, 3f)));
        field.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        Palm(world, new Vector3(-7.4f, 0f, 3.5f), 15f, 5.4f);
        Palm(world, new Vector3(7.8f, 0f, 2.2f), -12f, 6.2f);
        Palm(world, new Vector3(-9.5f, 0f, 9f), 8f, 4.6f);
        Palm(world, new Vector3(10.5f, 0f, 8.5f), -20f, 5f);
        Umbrella(world, new Vector3(8.2f, 0f, -1.4f));
        Bucket(world, new Vector3(-6.2f, 0f, -3.3f));
        foreach (var (pos, size) in new[] { (new Vector3(-5.8f, 0f, 1.2f), 1.1f), (new Vector3(-6.6f, 0f, 0.4f), 0.7f), (new Vector3(5.6f, 0f, 4.4f), 1.3f), (new Vector3(6.4f, 0f, 5f), 0.8f), (new Vector3(-4.6f, 0f, 6.6f), 0.9f) })
            Part(PrimitiveType.Sphere, "Rock", world, pos, new Vector3(size * 1.4f, size * 0.8f, size * 1.1f), Solid("Rock", Rock, 0.2f), new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
        Starfish(world, new Vector3(-4.7f, 0.03f, -3.6f), 30f);
        Starfish(world, new Vector3(4.6f, 0.03f, 5.6f), -10f);
        for (int i = 0; i < 14; i++)
        {
            float x = (float)(rng.NextDouble() * 18.0 - 9.0), z = (float)(rng.NextDouble() * 6.0 - 6.0);
            if (Mathf.Abs(x) < 4.8f) continue;
            Part(PrimitiveType.Sphere, "Pebble", world, new Vector3(x, 0.02f, z), new Vector3(0.3f, 0.12f, 0.22f), i % 3 == 0 ? Solid("ShellPink", new Color(1f, 0.8f, 0.78f)) : Solid("Pebble", new Color(0.85f, 0.8f, 0.74f)));
        }
        for (int i = 0; i < 3; i++)
        {
            var boat = Group($"Sailboat {i}", world, new Vector3(-30f + i * 28f, -0.05f, 60f + i * 18f));
            Part(PrimitiveType.Cube, "Hull", boat, new Vector3(0f, 0.3f, 0f), new Vector3(3.2f, 0.6f, 1.1f), Solid("White", Cream, 0.5f));
            Part(PrimitiveType.Cube, "Sail", boat, new Vector3(0.2f, 2.2f, 0f), new Vector3(0.06f, 3.2f, 1.8f), Mat("Sail", Color.white, 0.2f, stripeTex), new Vector3(0f, 90f, 0f));
            boat.gameObject.AddComponent<Drift>().bob = 0.15f;
            boat.GetComponent<Drift>().speed = Vector2.zero;
        }
    }

    static void Palm(Transform parent, Vector3 at, float lean, float height)
    {
        var palm = Group("Palm", parent, at);
        int segments = 7;
        Vector3 p = Vector3.zero;
        for (int i = 0; i < segments; i++)
        {
            float t = i / (float)segments;
            Vector3 dir = Quaternion.Euler(0f, 0f, -lean * (0.4f + t)) * Vector3.up;
            float seg = height / segments;
            Part(PrimitiveType.Cylinder, "Trunk", palm, p + dir * seg * 0.5f, new Vector3(0.55f - t * 0.2f, seg * 0.55f, 0.55f - t * 0.2f), Solid("Bark", Bark, 0.15f),
                Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
            p += dir * seg;
        }
        for (int i = 0; i < 7; i++)
        {
            float yaw = i * 360f / 7f + (float)rng.NextDouble() * 20f;
            var frond = Group("Frond", palm, p);
            frond.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Part(PrimitiveType.Sphere, "Leaf", frond, new Vector3(0f, -0.25f, 1.4f), new Vector3(0.9f, 0.12f, 3f), Solid("Leaf", Leaf, 0.3f), new Vector3(22f, 0f, 0f));
        }
        for (int i = 0; i < 3; i++)
            Part(PrimitiveType.Sphere, "Coconut", palm, p + new Vector3(Mathf.Cos(i * 2.1f) * 0.35f, -0.35f, Mathf.Sin(i * 2.1f) * 0.35f), Vector3.one * 0.42f, Solid("Coconut", new Color(0.4f, 0.28f, 0.18f), 0.3f));
        Part(PrimitiveType.Sphere, "Shadow Mound", palm, new Vector3(0f, -0.1f, 0f), new Vector3(1.6f, 0.3f, 1.6f), Mat("Sand", Sand));
    }

    static void Umbrella(Transform parent, Vector3 at)
    {
        var u = Group("Umbrella", parent, at);
        u.localRotation = Quaternion.Euler(0f, 0f, -8f);
        Part(PrimitiveType.Cylinder, "Pole", u, new Vector3(0f, 1.6f, 0f), new Vector3(0.12f, 1.6f, 0.12f), Solid("White", Cream, 0.5f));
        var top = Part(PrimitiveType.Sphere, "Canopy", u, new Vector3(0f, 3.1f, 0f), new Vector3(3.6f, 0.9f, 3.6f), Mat("Canopy", Color.white, 0.3f, stripeTex, new Vector2(4f, 1f)));
        top.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        top.transform.localScale = new Vector3(3.6f, 3.6f, 0.9f);
        Part(PrimitiveType.Cube, "Towel", parent, at + new Vector3(-1.2f, 0.01f, -0.6f), new Vector3(1.5f, 0.02f, 2.6f), Mat("Towel", Color.white, 0.1f, stripeTex, new Vector2(1f, 2f)), new Vector3(0f, 20f, 0f));
    }

    static void Bucket(Transform parent, Vector3 at)
    {
        var b = Group("Bucket", parent, at);
        Part(PrimitiveType.Cylinder, "Pail", b, new Vector3(0f, 0.35f, 0f), new Vector3(0.75f, 0.35f, 0.75f), Solid("Teal", Teal, 0.6f));
        Part(PrimitiveType.Cylinder, "Sand In", b, new Vector3(0f, 0.68f, 0f), new Vector3(0.68f, 0.02f, 0.68f), Mat("WetSand", WetSand));
        Part(PrimitiveType.Cube, "Spade", b, new Vector3(0.7f, 0.25f, 0.4f), new Vector3(0.08f, 0.9f, 0.3f), Solid("Coral", Coral, 0.6f), new Vector3(10f, 20f, 60f));
        for (int i = 0; i < 3; i++)
            Part(PrimitiveType.Cylinder, "Castle", b, new Vector3(-0.9f - i * 0.1f, 0.25f + i * 0.0f, 0.6f - i * 0.45f), new Vector3(0.55f, 0.25f + i * 0.08f, 0.55f), Mat("WetSand", WetSand));
    }

    static void Starfish(Transform parent, Vector3 at, float yaw)
    {
        var s = Group("Starfish", parent, at);
        s.localRotation = Quaternion.Euler(0f, yaw, 0f);
        for (int i = 0; i < 5; i++)
        {
            var arm = Group("Arm", s, Vector3.zero);
            arm.localRotation = Quaternion.Euler(0f, i * 72f, 0f);
            Part(PrimitiveType.Sphere, "Ray", arm, new Vector3(0f, 0f, 0.28f), new Vector3(0.22f, 0.08f, 0.6f), Solid("Starfish", new Color(1f, 0.58f, 0.32f)));
        }
    }

    static Critter[] Burrows()
    {
        var root = new GameObject("Burrows").transform;
        var result = new List<Critter>();
        float[] xs = { -2.5f, 0f, 2.5f }, zs = { -2.2f, 0f, 2.2f };
        foreach (float z in zs)
            foreach (float x in xs)
            {
                var hole = Group($"Hole {result.Count + 1}", root, new Vector3(x, 0f, z));
                Part(PrimitiveType.Cylinder, "Rim", hole, new Vector3(0f, -0.02f, 0f), new Vector3(2.1f, 0.08f, 2.1f), Mat("WetSand", WetSand));
                Part(PrimitiveType.Cylinder, "Pit", hole, new Vector3(0f, 0f, 0f), new Vector3(1.6f, 0.07f, 1.6f), Solid("Pit", new Color(0.28f, 0.2f, 0.14f), 0.05f));
                var critter = hole.gameObject.AddComponent<Critter>();
                var rig = Group("Rig", hole, Vector3.zero);
                critter.rig = rig;
                critter.looks = new[]
                {
                    Crab(rig, "Crab", Solid("Crab", Coral, 0.45f)),
                    Crab(rig, "Gold", Mat("GoldCrab", Gold, 0.85f, null, null, Gold * 0.45f, 0.6f)),
                    Hermit(rig),
                    Jelly(rig)
                };
                foreach (var look in critter.looks) look.localScale *= 1.3f;
                rig.localPosition = new Vector3(0f, -1.2f, 0f);
                rig.gameObject.SetActive(false);
                result.Add(critter);
            }
        return result.ToArray();
    }

    static void Eyes(Transform parent, float spread, float y, float z)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cylinder, "Stalk", parent, new Vector3(side * spread, y - 0.12f, z), new Vector3(0.07f, 0.14f, 0.07f), Solid("Ink", Ink));
            Part(PrimitiveType.Sphere, "Eye", parent, new Vector3(side * spread, y + 0.05f, z), Vector3.one * 0.24f, Solid("Eye", Color.white, 0.8f));
            Part(PrimitiveType.Sphere, "Pupil", parent, new Vector3(side * spread, y + 0.07f, z - 0.1f), Vector3.one * 0.11f, Solid("Ink", Ink, 0.9f));
        }
    }

    static Transform Crab(Transform rig, string name, Material shellMat, bool legs = true)
    {
        var g = Group(name, rig, Vector3.zero);
        Part(PrimitiveType.Sphere, "Body", g, new Vector3(0f, 0.42f, 0f), new Vector3(1.15f, 0.55f, 0.85f), shellMat);
        Eyes(g, 0.2f, 0.82f, -0.1f);
        Part(PrimitiveType.Sphere, "Smile", g, new Vector3(0f, 0.36f, -0.4f), new Vector3(0.24f, 0.06f, 0.06f), Solid("Ink", Ink));
        foreach (float side in new[] { -1f, 1f })
        {
            var claw = Group("Claw", g, new Vector3(side * 0.55f, 0.45f, -0.2f));
            Part(PrimitiveType.Cube, "Arm", claw, new Vector3(side * 0.15f, 0.08f, 0f), new Vector3(0.32f, 0.1f, 0.1f), shellMat, new Vector3(0f, 0f, side * 35f));
            Part(PrimitiveType.Sphere, "Pincer", claw, new Vector3(side * 0.32f, 0.3f, -0.05f), new Vector3(0.34f, 0.42f, 0.24f), shellMat, new Vector3(0f, 0f, side * -20f));
            Part(PrimitiveType.Sphere, "Notch", claw, new Vector3(side * 0.36f, 0.46f, -0.12f), new Vector3(0.1f, 0.18f, 0.08f), Solid("Ink", Ink));
            var wiggle = claw.gameObject.AddComponent<ClawWiggle>();
            wiggle.angle = side * 16f;
            if (!legs) continue;
            for (int i = 0; i < 3; i++)
                Part(PrimitiveType.Cube, "Leg", g, new Vector3(side * 0.6f, 0.2f, 0.05f + i * 0.2f), new Vector3(0.42f, 0.07f, 0.07f), shellMat, new Vector3(0f, side * -10f, side * -30f));
        }
        return g;
    }

    static Transform Hermit(Transform rig)
    {
        var g = Group("Hermit", rig, Vector3.zero);
        var shellMat = Mat("Shell", Color.white, 0.5f, shellTex, new Vector2(1f, 2f));
        Part(PrimitiveType.Sphere, "Whorl 1", g, new Vector3(0f, 0.45f, 0.15f), new Vector3(1.1f, 0.85f, 1f), shellMat);
        Part(PrimitiveType.Sphere, "Whorl 2", g, new Vector3(0.1f, 0.92f, 0.22f), new Vector3(0.75f, 0.6f, 0.7f), shellMat, new Vector3(0f, 0f, -15f));
        Part(PrimitiveType.Sphere, "Whorl 3", g, new Vector3(0.18f, 1.24f, 0.26f), new Vector3(0.42f, 0.38f, 0.4f), shellMat, new Vector3(0f, 0f, -25f));
        var body = Group("Body", g, new Vector3(0f, 0f, -0.35f));
        var purple = Solid("Hermit", new Color(0.62f, 0.48f, 0.9f), 0.45f);
        Part(PrimitiveType.Sphere, "Face", body, new Vector3(0f, 0.38f, 0f), new Vector3(0.7f, 0.45f, 0.45f), purple);
        Eyes(body, 0.16f, 0.72f, -0.05f);
        foreach (float side in new[] { -1f, 1f })
        {
            var claw = Group("Claw", body, new Vector3(side * 0.36f, 0.3f, -0.1f));
            Part(PrimitiveType.Sphere, "Pincer", claw, new Vector3(side * 0.12f, 0.12f, -0.05f), new Vector3(0.28f, 0.32f, 0.2f), purple);
            claw.gameObject.AddComponent<ClawWiggle>().angle = side * 14f;
        }
        return g;
    }

    static Transform Jelly(Transform rig)
    {
        var g = Group("Jelly", rig, new Vector3(0f, 0.25f, 0f));
        var jelly = Mat("Jelly", new Color(Pink.r, Pink.g, Pink.b, 0.72f), 0.9f, null, null, Pink * 0.35f, 0f, true);
        Part(PrimitiveType.Sphere, "Dome", g, new Vector3(0f, 0.55f, 0f), new Vector3(1.1f, 0.75f, 1.1f), jelly);
        Part(PrimitiveType.Sphere, "Inner", g, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 0.4f, 0.6f), Solid("JellyCore", new Color(1f, 0.85f, 0.95f), 0.9f));
        Eyes(g, 0.18f, 0.72f, -0.38f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f;
            var t = Part(PrimitiveType.Cylinder, "Tentacle", g, new Vector3(Mathf.Cos(a) * 0.3f, 0.05f, Mathf.Sin(a) * 0.3f), new Vector3(0.07f, 0.32f, 0.07f), jelly, new Vector3(Mathf.Sin(a) * 12f, 0f, Mathf.Cos(a) * 12f));
            var w = t.AddComponent<ClawWiggle>();
            w.angle = 10f;
            w.speed = 5f;
        }
        return g;
    }

    static Mallet BuildMallet()
    {
        var root = new GameObject("Mallet");
        var mallet = root.AddComponent<Mallet>();
        var pivot = Group("Pivot", root.transform, new Vector3(0f, 0.55f, -2.4f));
        mallet.pivot = pivot;
        var wood = Solid("Wood", new Color(0.8f, 0.58f, 0.36f), 0.35f);
        Part(PrimitiveType.Cylinder, "Handle", pivot, new Vector3(0f, 0.05f, 1.15f), new Vector3(0.18f, 1.15f, 0.18f), wood, new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cylinder, "Grip", pivot, new Vector3(0f, 0.05f, 0.25f), new Vector3(0.22f, 0.3f, 0.22f), Solid("Coral", Coral, 0.6f), new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cylinder, "Head", pivot, new Vector3(0f, 0.08f, 2.4f), new Vector3(0.8f, 0.6f, 0.8f), Solid("WoodLight", new Color(0.92f, 0.72f, 0.48f), 0.3f), new Vector3(0f, 0f, 90f));
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Cylinder, "Band", pivot, new Vector3(side * 0.42f, 0.08f, 2.4f), new Vector3(0.84f, 0.06f, 0.84f), Solid("Coral", Coral, 0.6f), new Vector3(0f, 0f, 90f));
        return mallet;
    }
}
