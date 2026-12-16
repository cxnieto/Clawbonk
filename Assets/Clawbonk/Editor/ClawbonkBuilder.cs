using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class ClawbonkBuilder
{
    const string Root = "Assets/Clawbonk", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Toybox.unity";
    const float FloorY = -1.62f, CritterScale = 1.2f;

    static readonly float[] HoleX = { -2.5f, 0f, 2.5f }, HoleZ = { -2.2f, 0f, 2.2f };

    static Material plastic, bulbOn, bulbOff, aim;

    [MenuItem("Clawbonk/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        Materials();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Environment();
        Playroom();
        var board = new GameObject("Board").transform;
        Put("Board", board, Vector3.zero);

        var rig = new GameObject("Camera Rig").transform;
        rig.position = new Vector3(0f, 12.8f, -9.8f);
        rig.LookAt(new Vector3(0f, 0f, 0.9f));
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetParent(rig, false);
        cam.fieldOfView = 40f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.1f, 0.6f, 0.72f);
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var game = new GameObject("Clawbonk").AddComponent<ClawGame>();
        game.critters = Critters(board);
        game.bulbs = Bulbs(board);
        game.mallet = BuildMallet();
        game.rig = rig;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Clawbonk";
        PlayerSettings.bundleVersion = "2.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Clawbonk: toybox built. Press Play.");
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
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources", Root + "/Art", Root + "/Models" }))
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter importer) continue;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = importer.assetPath.Contains("/Models/") ? FilterMode.Point : FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "/Models" }))
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importCameras = importer.importLights = importer.importAnimation = false;
            importer.SaveAndReimport();
        }
    }

    static Material Lit(string name, Color color, float smoothness, Texture2D tex = null)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smoothness);
        if (tex) m.SetTexture("_BaseMap", tex);
        AssetDatabase.CreateAsset(m, $"{Gen}/{name}.mat");
        return m;
    }

    static void Materials()
    {
        plastic = Lit("M_Plastic", Color.white, 0.84f, AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Models/palette.png"));
        bulbOff = Lit("M_BulbOff", new Color(0.86f, 0.82f, 0.74f), 0.92f);
        bulbOn = Lit("M_BulbOn", new Color(1f, 0.86f, 0.4f), 0.92f);
        bulbOn.EnableKeyword("_EMISSION");
        bulbOn.SetColor("_EmissionColor", new Color(1f, 0.66f, 0.16f) * 2.6f);
        bulbOn.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        Particle("M_Soft", "soft_dot");
        Particle("M_Star", "star");
        aim = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_Aim" };
        aim.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/FX/aim.png"));
        Transparent(aim);
        AssetDatabase.CreateAsset(aim, Gen + "/M_Aim.mat");
    }

    static void Transparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    static void Particle(string name, string tex)
    {
        string path = $"{Root}/Resources/FX/{name}.mat";
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png"));
        Transparent(m);
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
    }

    static Transform Put(string model, Transform parent, Vector3 at, float yaw = 0f, float scale = 1f, Material material = null)
    {
        var root = new GameObject(model).transform;
        root.SetParent(parent, false);
        var mesh = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{model}.fbx"));
        mesh.transform.SetParent(root, false);
        mesh.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * mesh.transform.localRotation;
        foreach (var r in mesh.GetComponentsInChildren<Renderer>()) r.sharedMaterial = material ? material : plastic;
        root.localPosition = at;
        root.localRotation = Quaternion.Euler(0f, yaw, 0f);
        root.localScale = Vector3.one * scale;
        return root;
    }

    static void Environment()
    {
        var sun = new GameObject("Key Light").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.87f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.62f;
        sun.transform.rotation = Quaternion.Euler(56f, 34f, 0f);

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.8f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.56f, 0.6f);
        RenderSettings.ambientGroundColor = new Color(0.26f, 0.42f, 0.48f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = Studio();
        RenderSettings.reflectionIntensity = 1f;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Gen + "/ToyboxProfile.asset");
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(0.45f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.12f);
        color.saturation.Override(12f);
        color.contrast.Override(8f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.24f);
        vignette.smoothness.Override(0.5f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        var volume = new GameObject("Global Volume").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    static Cubemap Studio()
    {
        const int size = 128;
        var cube = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = "Studio" };
        Color ceiling = new(0.5f, 0.58f, 0.66f), horizon = new(0.72f, 0.76f, 0.78f), floor = new(0.08f, 0.4f, 0.48f);
        Vector3 key = new Vector3(-0.5f, 1f, -0.45f).normalized, fill = new Vector3(0.9f, 0.55f, 0.35f).normalized;
        for (int face = 0; face < 6; face++)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Vector3 d = Direction(face, (x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                    Color c = Color.Lerp(horizon, d.y > 0f ? ceiling : floor, Mathf.SmoothStep(0f, 1f, Mathf.Abs(d.y) * 2.2f));
                    c += Color.white * (Softbox(d, key, 0.3f, 0.2f) * 5f + Softbox(d, fill, 0.16f, 0.34f) * 2f);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            cube.SetPixels(pixels, (CubemapFace)face);
        }
        cube.Apply(true);
        cube.SmoothEdges(2);
        cube.Apply(true);
        AssetDatabase.CreateAsset(cube, Gen + "/Studio.asset");
        return cube;
    }

    static Vector3 Direction(int face, float u, float v) => (face switch
    {
        0 => new Vector3(1f, -v, -u),
        1 => new Vector3(-1f, -v, u),
        2 => new Vector3(u, 1f, v),
        3 => new Vector3(u, -1f, -v),
        4 => new Vector3(u, -v, 1f),
        _ => new Vector3(-u, -v, -1f)
    }).normalized;

    static float Softbox(Vector3 d, Vector3 center, float halfWidth, float halfHeight)
    {
        if (Vector3.Dot(d, center) <= 0f) return 0f;
        Vector3 right = Vector3.Cross(Vector3.up, center).normalized, up = Vector3.Cross(center, right);
        float x = Mathf.Abs(Vector3.Dot(d, right)) - halfWidth, y = Mathf.Abs(Vector3.Dot(d, up)) - halfHeight;
        return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(-0.03f, 0.03f, Mathf.Max(x, y)));
    }

    static void Playroom()
    {
        var room = new GameObject("Playroom").transform;
        for (int x = -7; x <= 6; x++)
            for (int z = -2; z <= 6; z++)
                Put((x + z) % 2 == 0 ? "MatB" : "MatA", room, new Vector3(x * 4f + 2f, FloorY, z * 4f));
        Put("Stacker", room, new Vector3(-7f, FloorY, 4f), 0f, 1.15f);
        Put("BeachBall", room, new Vector3(-8.6f, FloorY, 1.5f));
        Put("Battery", room, new Vector3(-7f, FloorY, -0.6f), -34f);
        Put("Battery", room, new Vector3(-6.4f, FloorY, -1.9f), -12f);
        Put("BlockStar", room, new Vector3(6.8f, FloorY, 4.3f), -14f, 1.2f);
        Put("BlockDot", room, new Vector3(8.7f, FloorY, 4.1f), 9f, 1.2f);
        Put("BlockSquare", room, new Vector3(7.75f, FloorY + 1.6f, 4.2f), -6f, 1.2f);
        Put("Bucket", room, new Vector3(7.5f, FloorY, 0.4f), 0f, 1.1f);
        Put("Shovel", room, new Vector3(7.3f, FloorY, -2.6f), -28f, 1.2f);
    }

    static Critter[] Critters(Transform board)
    {
        var result = new List<Critter>();
        foreach (float z in HoleZ)
            foreach (float x in HoleX)
            {
                var hole = Group($"Hole {result.Count + 1}", board, new Vector3(x, 0f, z));
                var rig = Group("Rig", hole, Vector3.zero);
                var critter = hole.gameObject.AddComponent<Critter>();
                critter.rig = rig;
                var hermit = Look("Hermit", rig);
                critter.shell = Put("HermitShell", hermit, Vector3.zero);
                critter.looks = new[] { Crab("Crab", rig), Crab("Gold", rig), hermit, Look("Jelly", rig) };
                rig.gameObject.SetActive(false);
                result.Add(critter);
            }
        return result.ToArray();
    }

    static Transform Look(string model, Transform rig) => Put(model, rig, Vector3.zero, 0f, CritterScale);

    static Transform Crab(string model, Transform rig)
    {
        var body = Look(model, rig);
        Put(model + "ClawL", body, new Vector3(-0.62f, 0.22f, -0.1f)).gameObject.AddComponent<ClawWiggle>();
        Put(model + "ClawR", body, new Vector3(0.62f, 0.22f, -0.1f)).gameObject.AddComponent<ClawWiggle>();
        return body;
    }

    static BulbRing Bulbs(Transform board)
    {
        var spots = new List<Vector3>();
        for (int i = 0; i < 6; i++) spots.Add(new Vector3(-2.75f + i * 1.1f, 0.02f, 3.62f));
        for (int i = 0; i < 4; i++) spots.Add(new Vector3(4.06f, 0.02f, 2.1f - i * 1.4f));
        for (int i = 0; i < 6; i++) spots.Add(new Vector3(2.75f - i * 1.1f, 0.02f, -3.62f));
        for (int i = 0; i < 4; i++) spots.Add(new Vector3(-4.06f, 0.02f, -2.1f + i * 1.4f));
        var root = Group("Bulbs", board, Vector3.zero);
        var ring = root.gameObject.AddComponent<BulbRing>();
        ring.on = bulbOn;
        ring.off = bulbOff;
        ring.bulbs = spots.Select(at =>
        {
            Put("BulbBase", root, at);
            return Put("Bulb", root, at, 0f, 1f, bulbOff).GetComponentInChildren<Renderer>();
        }).ToArray();
        return ring;
    }

    static Mallet BuildMallet()
    {
        var mallet = new GameObject("Mallet").AddComponent<Mallet>();
        mallet.transform.rotation = Quaternion.Euler(0f, -53f, 0f);
        mallet.pivot = Group("Pivot", mallet.transform, new Vector3(0f, 0.75f, -2.4f));
        Put("Mallet", mallet.pivot, Vector3.zero);
        var dot = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(dot.GetComponent<Collider>());
        dot.name = "Aim";
        dot.transform.SetParent(mallet.transform, false);
        dot.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.2f, 0f), Quaternion.Euler(90f, 0f, 0f));
        var renderer = dot.GetComponent<Renderer>();
        renderer.sharedMaterial = aim;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        dot.transform.localScale = Vector3.one * 1.5f;
        mallet.aim = dot.transform;
        return mallet;
    }

    static Transform Group(string name, Transform parent, Vector3 at)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }
}
