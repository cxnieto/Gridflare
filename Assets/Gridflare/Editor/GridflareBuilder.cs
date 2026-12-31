using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class GridflareBuilder
{
    const string Root = "Assets/Gridflare", Gen = Root + "/Generated", Models = Root + "/Models";
    const float RoadHalf = 8.5f, LineHalf = 7f, CutHalf = 4.6f, WallTile = 32f;

    struct District
    {
        public string music;
        public Color zenith, horizon, glow, fog, ground, neonA, neonB, sun;
        public float sunIntensity, sunPitch, fogDensity, wallGlow, groundTiling;
        public bool elevated;
    }

    static readonly District[] Districts =
    {
        new() { music = "docks", zenith = C("120A2E"), horizon = C("3B1C6B"), glow = C("FF2E88"), fog = C("1A0F33"), ground = C("0E1B2B"),
            neonA = C("19E3FF"), neonB = C("FF2E88"), sun = C("8FA8FF"), sunIntensity = 0.6f, sunPitch = 38f, fogDensity = 0.0016f, wallGlow = 0.55f, groundTiling = 1f },
        new() { music = "skyline", zenith = C("2A3D8F"), horizon = C("FF8A5B"), glow = C("FFE600"), fog = C("E98A7A"), ground = C("3A2C4A"),
            neonA = C("FFE600"), neonB = C("19E3FF"), sun = C("FFC890"), sunIntensity = 1.5f, sunPitch = 14f, fogDensity = 0.0011f, groundTiling = 0.5f, elevated = true },
        new() { music = "market", zenith = C("1B0714"), horizon = C("6B1230"), glow = C("FF5A1F"), fog = C("2A0B18"), ground = C("221318"),
            neonA = C("FF5A1F"), neonB = C("FFE600"), sun = C("FF9A6B"), sunIntensity = 0.5f, sunPitch = 34f, fogDensity = 0.0022f, wallGlow = 0.4f, groundTiling = 2.5f },
        new() { music = "canyon", zenith = C("3E7BD6"), horizon = C("FFD39A"), glow = C("FF8A3D"), fog = C("F0B98A"), ground = C("C76B3A"),
            neonA = C("7CFF4F"), neonB = C("FF2E88"), sun = C("FFE2B8"), sunIntensity = 1.7f, sunPitch = 42f, fogDensity = 0.0009f, groundTiling = 1f },
    };

    static Color C(string h) => ColorUtility.TryParseHtmlString("#" + h, out var c) ? c : Color.magenta;

    static Shader lit;
    static Material road, curb, checker, palette, carPalette, ghost, wallMat, wallNeon, groundMat;
    static readonly Dictionary<string, Mesh> meshes = new();
    static System.Random rng;

    [MenuItem("Gridflare/Build All Scenes", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        lit = Shader.Find("Universal Render Pipeline/Lit");
        meshes.Clear();
        SharedMaterials();
        ComicPass();

        var scenes = new List<EditorBuildSettingsScene> { new(BuildMenu(), true) };
        for (int i = 0; i < Districts.Length; i++) scenes.Add(new EditorBuildSettingsScene(BuildTrack(i), true));
        EditorBuildSettings.scenes = scenes.ToArray();

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.productName = "Gridflare";
        PlayerSettings.bundleVersion = "3.0.0";
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(scenes[0].path);
        Debug.Log("Gridflare: menu and 4 districts built. Press Play.");
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path[..i], path[(i + 1)..]);
    }

    static Texture2D Tex(string name, int w, int h, Func<int, int, Color> f, FilterMode filter = FilterMode.Trilinear)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = filter, anisoLevel = 8 };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.Apply(true);
        AssetDatabase.CreateAsset(t, $"{Gen}/{name}.asset");
        return t;
    }

    static Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/{name}.png");

    static Material Mat(string name, Color color, float smooth = 0.3f, Texture2D tex = null, Color? emission = null, Texture2D emissionMap = null)
    {
        var m = new Material(lit) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        if (tex) m.SetTexture("_BaseMap", tex);
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            if (emissionMap) m.SetTexture("_EmissionMap", emissionMap);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, $"{Gen}/{name}.mat");
        return m;
    }

    static void SharedMaterials()
    {
        rng = new System.Random(3);
        var stripes = Tex("T_Curb", 4, 4, (x, y) => y < 2 ? C("FF2E88") : C("FFF8E7"), FilterMode.Point);
        var checks = Tex("T_Checker", 16, 2, (x, y) => (x + y) % 2 == 0 ? C("FFF8E7") : C("141018"), FilterMode.Point);
        road = Mat("M_Road", Color.white, 0.35f, Art("road"));
        curb = Mat("M_Curb", Color.white, 0.3f, stripes);
        checker = Mat("M_StartLine", Color.white, 0.3f, checks);

        var pal = AssetDatabase.LoadAssetAtPath<Texture2D>(Models + "/car_palette.png");
        var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(Models + "/car_glow.png");
        palette = Mat("M_Palette", Color.white, 0.25f, pal, Color.white * 2.6f, glow);
        carPalette = Mat("M_CarPalette", Color.white, 0.55f, pal, Color.white * 2f, glow);

        ghost = new Material(lit) { name = "M_Ghost" };
        ghost.SetColor("_BaseColor", new Color(0.1f, 0.9f, 1f, 0.35f));
        ghost.SetFloat("_Surface", 1f);
        ghost.SetFloat("_Blend", 0f);
        ghost.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        ghost.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        ghost.SetFloat("_ZWrite", 0f);
        ghost.SetOverrideTag("RenderType", "Transparent");
        ghost.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        ghost.renderQueue = (int)RenderQueue.Transparent;
        ghost.EnableKeyword("_EMISSION");
        ghost.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        ghost.SetColor("_EmissionColor", new Color(0.1f, 0.9f, 1f) * 0.8f);
        AssetDatabase.CreateAsset(ghost, $"{Gen}/M_Ghost.mat");
    }

    static void ComicPass()
    {
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        var shader = Shader.Find("Gridflare/Comic");
        if (!data || !shader) return;
        const string path = Root + "/Art/M_Comic.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat)
        {
            mat = new Material(shader) { name = "M_Comic" };
            AssetDatabase.CreateAsset(mat, path);
        }
        if (data.rendererFeatures.Exists(f => f is FullScreenPassRendererFeature { name: "Comic" })) return;
        var feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
        feature.name = "Comic";
        feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
        feature.fetchColorBuffer = true;
        feature.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal;
        feature.passMaterial = mat;
        AssetDatabase.AddObjectToAsset(feature, data);
        data.rendererFeatures.Add(feature);
        typeof(ScriptableRendererData).GetMethod("ValidateRendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(data, null);
        data.SetDirty();
        EditorUtility.SetDirty(data);
    }

    static Mesh M(string name)
    {
        if (meshes.TryGetValue(name, out var m)) return m;
        return meshes[name] = AssetDatabase.LoadAllAssetsAtPath($"{Models}/{name}.fbx").OfType<Mesh>().First();
    }

    enum Col { None, Box, Mesh }

    static GameObject Model(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3? scale = null, Col col = Col.None, Material mat = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetLocalPositionAndRotation(pos, rot);
        go.transform.localScale = scale ?? Vector3.one;
        var mesh = M(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat ? mat : palette;
        if (col == Col.Box)
        {
            var b = go.AddComponent<BoxCollider>();
            b.center = mesh.bounds.center;
            b.size = mesh.bounds.size;
        }
        else if (col == Col.Mesh) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static float R() => (float)rng.NextDouble();
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

    static void Environment(District d, int index)
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = d.sun;
        sun.intensity = d.sunIntensity;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(d.sunPitch, -40f + index * 60f, 0f);
        RenderSettings.sun = sun;

        var sky = new Material(Shader.Find("Gridflare/NightSky")) { name = "M_Sky" + index };
        sky.SetColor("_ZenithColor", d.zenith);
        sky.SetColor("_HorizonColor", d.horizon);
        sky.SetColor("_HorizonGlow", d.glow);
        sky.SetColor("_GroundColor", d.fog * 0.6f);
        sky.SetFloat("_StarBrightness", d.sunIntensity > 1f ? 0f : 1.6f);
        sky.SetFloat("_MoonGlow", d.sunIntensity > 1f ? 0.2f : 0.6f);
        AssetDatabase.CreateAsset(sky, $"{Gen}/M_Sky{index}.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(d.zenith, Color.white, 0.35f);
        RenderSettings.ambientEquatorColor = Color.Lerp(d.horizon, Color.white, 0.2f);
        RenderSettings.ambientGroundColor = d.ground * 0.6f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = d.fogDensity;
        RenderSettings.fogColor = d.fog;

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = Profile(index, d.sunIntensity > 1f);
    }

    static VolumeProfile Profile(int index, bool day)
    {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, $"{Gen}/Profile{index}.asset");
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(day ? 1.1f : 0.85f);
        bloom.intensity.Override(day ? 0.6f : 1.2f);
        bloom.scatter.Override(0.6f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(day ? 0.2f : 0.8f);
        color.saturation.Override(30f);
        color.contrast.Override(18f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.22f);
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    class MB
    {
        readonly List<Vector3> v = new();
        readonly List<Vector2> uv = new();
        readonly List<int> t = new();

        public void Quad(Vector3 a0, Vector3 b0, Vector3 a1, Vector3 b1, Vector2 ua0, Vector2 ub0, Vector2 ua1, Vector2 ub1, Vector3 normal)
        {
            int i = v.Count;
            v.Add(a0); v.Add(b0); v.Add(a1); v.Add(b1);
            uv.Add(ua0); uv.Add(ub0); uv.Add(ua1); uv.Add(ub1);
            Tri(i, i + 1, i + 2, normal);
            Tri(i + 1, i + 3, i + 2, normal);
        }

        void Tri(int a, int b, int c, Vector3 n)
        {
            bool front = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n) >= 0f;
            t.Add(a); t.Add(front ? b : c); t.Add(front ? c : b);
        }

        public bool Empty => v.Count == 0;

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, $"{Gen}/{name}.asset");
            return m;
        }
    }

    static GameObject MeshObj(string name, Transform parent, Mesh mesh, Material mat, bool collider, PhysicsMaterial physics = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (collider)
        {
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            mc.sharedMaterial = physics;
        }
        return go;
    }

    struct Cut
    {
        public float d;
        public int side;
        public Vector3 a, b;
    }

    static List<Cut> FindCuts(TrackSpline s)
    {
        var cuts = new List<Cut>();
        var candidates = new List<(float d, float angle)>();
        for (float d = 60f; d < s.Length - 60f; d += 5f)
        {
            float angle = Vector3.Angle(Flat(s.TangentAt(d - 40f)), Flat(s.TangentAt(d + 40f)));
            if (angle > 70f) candidates.Add((d, angle));
        }
        candidates.Sort((x, y) => y.angle.CompareTo(x.angle));
        foreach (var c in candidates)
        {
            if (cuts.Count == 2) break;
            if (cuts.Exists(k => Mathf.Abs(k.d - c.d) < 250f)) continue;
            if (c.d < 120f || c.d > s.Length - 120f) continue;
            Vector3 a = s.PointAt(c.d - 46f), b = s.PointAt(c.d + 46f), mid = (a + b) * 0.5f, apex = s.PointAt(c.d);
            int side = Vector3.Dot(s.RightAt(c.d), mid - apex) > 0f ? 1 : -1;
            float clearance = Vector3.Distance(new Vector3(mid.x, 0f, mid.z), new Vector3(apex.x, 0f, apex.z));
            if (clearance < RoadHalf + CutHalf + 6f) continue;
            a += s.RightAt(c.d - 46f) * (side * (RoadHalf - 2f));
            b += s.RightAt(c.d + 46f) * (side * (RoadHalf - 2f));
            cuts.Add(new Cut { d = c.d, side = side, a = a, b = b });
        }
        return cuts;
    }

    static bool Gap(List<Cut> cuts, float d, int side)
    {
        foreach (var c in cuts)
            if (c.side == side && ((d > c.d - 58f && d < c.d - 34f) || (d > c.d + 34f && d < c.d + 58f))) return true;
        return false;
    }

    static string BuildTrack(int index)
    {
        var d = Districts[index];
        rng = new System.Random(100 + index);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Environment(d, index);
        var wallArt = Art("wall" + index);
        wallMat = d.sunIntensity > 1f ? Mat("M_Wall" + index, Color.white, 0.3f, wallArt) : Mat("M_Wall" + index, Color.white, 0.3f, wallArt, Color.white * d.wallGlow, wallArt);
        wallNeon = Mat("M_WallNeon" + index, Color.black, 0.5f, null, d.neonA * 3f);
        groundMat = Mat("M_Ground" + index, Color.white, 0.1f, Art("ground" + index));
        groundMat.SetTextureScale("_BaseMap", Vector2.one * d.groundTiling);

        var rootGo = new GameObject("Track");
        var root = rootGo.transform;
        var spline = rootGo.AddComponent<TrackSpline>();
        spline.controlPoints = (Vector3[])TrackLayouts.All[index].Clone();
        spline.Bake();
        float minY = spline.controlPoints.Min(p => p.y);
        float groundY = d.elevated ? minY - 24f : minY - 1.5f;
        var cuts = FindCuts(spline);

        int n = spline.Count;
        float length = spline.Length, step = length / n;
        var p = new Vector3[n + 1];
        var r = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            p[i] = spline.PointAt(i * step);
            r[i] = spline.RightAt(i * step);
        }

        MB roadMb = new(), curbMb = new(), wallMb = new(), topMb = new();
        Vector3 up = Vector3.up, lift = up * 0.03f;
        for (int i = 0; i < n; i++)
        {
            int j = i + 1;
            float v0 = i * step, v1 = j * step;
            roadMb.Quad(p[i] - r[i] * RoadHalf, p[i] + r[i] * RoadHalf, p[j] - r[j] * RoadHalf, p[j] + r[j] * RoadHalf,
                new(0f, v0 / 16f), new(1f, v0 / 16f), new(0f, v1 / 16f), new(1f, v1 / 16f), up);
            bool corner = spline.CurvatureAt(v0) > 0.008f;
            for (int s = -1; s <= 1; s += 2)
            {
                if (corner)
                    curbMb.Quad(p[i] + r[i] * (s * (LineHalf + 0.2f)) + lift, p[i] + r[i] * (s * (RoadHalf - 0.1f)) + lift,
                        p[j] + r[j] * (s * (LineHalf + 0.2f)) + lift, p[j] + r[j] * (s * (RoadHalf - 0.1f)) + lift,
                        new(0f, v0 / 3f), new(1f, v0 / 3f), new(0f, v1 / 3f), new(1f, v1 / 3f), up);
                if (Gap(cuts, v0, s)) continue;
                Wall(wallMb, topMb, p[i] + r[i] * (s * RoadHalf), p[j] + r[j] * (s * RoadHalf), r[i] * s, r[j] * s, -s, v0, v1, d.elevated ? p[i].y - 1.2f : groundY, d.elevated ? p[j].y - 1.2f : groundY);
            }
            if (d.elevated)
                wallMb.Quad(p[i] - r[i] * RoadHalf - up * 1.2f, p[i] + r[i] * RoadHalf - up * 1.2f, p[j] - r[j] * RoadHalf - up * 1.2f, p[j] + r[j] * RoadHalf - up * 1.2f,
                    new(0.02f, 0.04f), new(0.02f, 0.06f), new(0.08f, 0.04f), new(0.08f, 0.06f), -up);
        }

        var cutRoad = new MB();
        foreach (var c in cuts)
        {
            Vector3 dir = c.b - c.a, side = Vector3.Cross(Vector3.up, Flat(dir)).normalized;
            int segs = Mathf.CeilToInt(dir.magnitude / 3f);
            for (int k = 0; k < segs; k++)
            {
                Vector3 a = c.a + dir * (k / (float)segs) + up * 0.02f, b = c.a + dir * ((k + 1) / (float)segs) + up * 0.02f;
                cutRoad.Quad(a - side * CutHalf, a + side * CutHalf, b - side * CutHalf, b + side * CutHalf, new(0.1f, k), new(0.9f, k), new(0.1f, k + 1), new(0.9f, k + 1), up);
                if (k < 3 || k >= segs - 3) continue;
                for (int s = -1; s <= 1; s += 2)
                    Wall(wallMb, topMb, a + side * (s * CutHalf), b + side * (s * CutHalf), side * s, side * s, -s, k * 3f, k * 3f + 3f, d.elevated ? a.y - 1.2f : groundY, d.elevated ? b.y - 1.2f : groundY);
                if (d.elevated)
                    wallMb.Quad(a - side * CutHalf - up * 1.2f, a + side * CutHalf - up * 1.2f, b - side * CutHalf - up * 1.2f, b + side * CutHalf - up * 1.2f, new(0.02f, 0.04f), new(0.02f, 0.06f), new(0.08f, 0.04f), new(0.08f, 0.06f), -up);
            }
        }

        var wallPhysics = new PhysicsMaterial("PM_Wall") { dynamicFriction = 0.05f, staticFriction = 0.05f, bounciness = 0.1f, frictionCombine = PhysicsMaterialCombine.Minimum };
        AssetDatabase.CreateAsset(wallPhysics, $"{Gen}/PM_Wall{index}.asset");
        MeshObj("Road", root, roadMb.Build($"Mesh_Road{index}"), road, true);
        if (!cutRoad.Empty) MeshObj("Shortcuts", root, cutRoad.Build($"Mesh_Cut{index}"), road, true);
        if (!curbMb.Empty) MeshObj("Curbs", root, curbMb.Build($"Mesh_Curbs{index}"), curb, false);
        MeshObj("Walls", root, wallMb.Build($"Mesh_Walls{index}"), wallMat, true, wallPhysics);
        MeshObj("WallNeon", root, topMb.Build($"Mesh_WallNeon{index}"), wallNeon, false);

        var lineMb = new MB();
        Vector3 s0 = spline.PointAt(-1f) + up * 0.02f, s1 = spline.PointAt(1f) + up * 0.02f, rs0 = spline.RightAt(-1f), rs1 = spline.RightAt(1f);
        lineMb.Quad(s0 - rs0 * RoadHalf, s0 + rs0 * RoadHalf, s1 - rs1 * RoadHalf, s1 + rs1 * RoadHalf, new(0f, 0f), new(1f, 0f), new(0f, 1f), new(1f, 1f), up);
        MeshObj("StartLine", root, lineMb.Build($"Mesh_StartLine{index}"), checker, false);
        Model("StartGantry", root, spline.PointAt(0f), Quaternion.LookRotation(Flat(spline.TangentAt(0f))));

        float[] gates = { 0.18f, 0.47f, 0.72f };
        foreach (float g in gates)
        {
            float gd = g * length;
            var arch = Model("FluxArch", root, spline.PointAt(gd), Quaternion.LookRotation(Flat(spline.TangentAt(gd))));
            var bc = arch.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 3f, 0f);
            bc.size = new Vector3(RoadHalf * 2f, 6f, 3f);
            arch.AddComponent<FluxGate>();
        }

        var pads = new List<float>();
        for (float pd = 0.08f * length; pd < length * 0.95f && pads.Count < 5; pd += 9f)
        {
            if (spline.CurvatureAt(pd) > 0.003f || spline.CurvatureAt(pd + 40f) > 0.004f) continue;
            if (pads.Exists(x => Mathf.Abs(x - pd) < length * 0.15f) || gates.Any(g => Mathf.Abs(g * length - pd) < 40f)) continue;
            pads.Add(pd);
            float off = (pads.Count % 2 == 0 ? 1f : -1f) * 3f;
            var pad = Model("BoostPad", root, spline.PointAt(pd) + spline.RightAt(pd) * off + up * 0.01f, Quaternion.LookRotation(Flat(spline.TangentAt(pd))));
            var tc = pad.AddComponent<BoxCollider>();
            tc.isTrigger = true;
            tc.center = new Vector3(0f, 0.8f, 0f);
            tc.size = new Vector3(5f, 1.6f, 3f);
            pad.AddComponent<BoostPad>();
        }

        int tagIndex = 0;
        foreach (var c in cuts) Tag(root, (c.a + c.b) * 0.5f, tagIndex++);
        for (float f = 0.31f; tagIndex < Catalog.TagsPerTrack; f += 0.19f)
        {
            float td = (f % 1f) * length;
            Tag(root, spline.PointAt(td) + spline.RightAt(td) * ((tagIndex % 2 == 0 ? 1f : -1f) * (RoadHalf - 1.6f)), tagIndex++);
        }

        Dress(index, d, root, spline, p, n, groundY);
        Model("Ground", root, new Vector3(p[0].x, groundY, p[0].z) + new Vector3(150f, 0f, 120f), Quaternion.identity, null, Col.None, groundMat);

        float podD = 26f;
        var podium = new GameObject("Podium").transform;
        podium.SetParent(root, false);
        Vector3 podPos = spline.PointAt(podD) + spline.RightAt(podD) * (RoadHalf + 16f);
        podium.SetPositionAndRotation(new Vector3(podPos.x, spline.PointAt(podD).y - 0.05f, podPos.z), Quaternion.LookRotation(-spline.RightAt(podD)));
        Model("Podium", podium, Vector3.zero, Quaternion.identity, null, Col.Box);
        float[] heights = { 2.4f, 1.6f, 1.0f }, xs = { 0f, 3.2f, -3.2f };
        for (int k = 0; k < 3; k++)
        {
            var slot = new GameObject($"Slot{k + 1}").transform;
            slot.SetParent(podium, false);
            slot.SetLocalPositionAndRotation(new Vector3(xs[k], heights[k] + 0.45f, 0f), Quaternion.Euler(0f, 160f + k * 10f, 0f));
        }
        var podCam = MakeCamera("Podium Camera", false);
        podCam.transform.SetParent(podium, false);
        podCam.transform.SetLocalPositionAndRotation(new Vector3(0f, 4.2f, 12f), Quaternion.LookRotation(new Vector3(0f, 1.8f, 0f) - new Vector3(0f, 4.2f, 12f)));
                podCam.gameObject.SetActive(false);

        foreach (var t in root.GetComponentsInChildren<Transform>())
            if (!t.GetComponent<FluxGate>() && !t.GetComponent<BoostPad>() && !t.GetComponent<TagPickup>() && !t.GetComponentInParent<TagPickup>() && !t.GetComponent<Camera>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);

        var cars = new CarController[6];
        for (int i = 0; i < cars.Length; i++) cars[i] = MakeCar(i == 0 ? "Player" : "Rival" + i, i == 0);
        var ghostCar = MakeGhost();
        var cam = MakeCamera("Main Camera", true);
        cam.gameObject.AddComponent<CarCamera>().target = cars[0];

        var rm = new GameObject("Race Manager").AddComponent<RaceManager>();
        rm.track = spline;
        rm.trackRoot = root;
        rm.podium = podium;
        rm.player = cars[0];
        rm.cars = cars;
        rm.ghostCar = ghostCar;
        rm.music = d.music;
        rm.gameObject.AddComponent<RaceHUD>();

        string path = $"{Root}/Scenes/Track{index}.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    static void Wall(MB wall, MB top, Vector3 a0, Vector3 a1, Vector3 out0, Vector3 out1, int reading, float v0, float v1, float floor0, float floor1)
    {
        Vector3 up = Vector3.up;
        Vector3 b0 = a0 + up * 1.15f, b1 = a1 + up * 1.15f, c0 = b0 + out0 * 0.6f, c1 = b1 + out1 * 0.6f;
        Vector3 d0 = new(c0.x, floor0, c0.z), d1 = new(c1.x, floor1, c1.z);
        float u0 = reading * v0 / WallTile, u1 = reading * v1 / WallTile;
        wall.Quad(a0, b0, a1, b1, new(u0, 0.5f), new(u0, 1f), new(u1, 0.5f), new(u1, 1f), -out0);
        wall.Quad(b0, c0, b1, c1, new(u0, 0.355f), new(u0, 0.5f), new(u1, 0.355f), new(u1, 0.5f), up);
        wall.Quad(c0, d0, c1, d1, new(u0, 0.355f), new(u0, 0f), new(u1, 0.355f), new(u1, 0f), out0);
        Vector3 n0 = b0 + up * 0.01f, n1 = b1 + up * 0.01f;
        top.Quad(n0, n0 + out0 * 0.14f, n1, n1 + out1 * 0.14f, new(v0, 0f), new(v0, 1f), new(v1, 0f), new(v1, 1f), up);
    }

    static void Tag(Transform root, Vector3 at, int index)
    {
        var t = new GameObject($"Tag {index + 1}");
        t.transform.SetParent(root, false);
        t.transform.position = at;
        var sc = t.AddComponent<SphereCollider>();
        sc.isTrigger = true;
        sc.radius = 2.4f;
        sc.center = new Vector3(0f, 1.5f, 0f);
        Model("SprayCan", t.transform, new Vector3(0f, 1.6f, 0f), Quaternion.identity, Vector3.one * 1.4f);
        t.AddComponent<TagPickup>().index = index;
    }

    static bool Clear(Vector3[] p, int n, Vector3 at, float radius)
    {
        for (int i = 0; i < n; i += 2)
            if (new Vector2(p[i].x - at.x, p[i].z - at.z).sqrMagnitude < radius * radius) return false;
        return true;
    }

    static void Dress(int index, District d, Transform root, TrackSpline s, Vector3[] p, int n, float groundY)
    {
        var dress = new GameObject("Dressing").transform;
        dress.SetParent(root, false);
        var bounds = new Bounds(p[0], Vector3.zero);
        foreach (var pt in p) bounds.Encapsulate(pt);

        void Scatter(string[] models, int count, float spread, float clearance, float minScale, float maxScale, bool onGround = true)
        {
            for (int k = 0, placed = 0; k < count * 12 && placed < count; k++)
            {
                var at = new Vector3(Mathf.Lerp(bounds.min.x - spread, bounds.max.x + spread, R()), groundY, Mathf.Lerp(bounds.min.z - spread, bounds.max.z + spread, R()));
                if (!Clear(p, n, at, clearance)) continue;
                float sc = Mathf.Lerp(minScale, maxScale, R());
                Model(models[rng.Next(models.Length)], dress, at, Quaternion.Euler(0f, R() * 360f, 0f), Vector3.one * sc);
                placed++;
            }
        }

        for (float dd = 10f; dd < s.Length; dd += 42f)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 at = s.PointAt(dd) + s.RightAt(dd) * (side * (RoadHalf + 1.6f));
                Model("StreetLamp", dress, at, Quaternion.LookRotation(-s.RightAt(dd) * side));
            }

        switch (index)
        {
            case 0:
                Scatter(new[] { "Container" }, 70, 160f, 26f, 1f, 1f);
                Scatter(new[] { "Crane" }, 8, 220f, 40f, 1f, 1.3f);
                Scatter(new[] { "Warehouse" }, 14, 200f, 40f, 1f, 1.2f);
                Scatter(new[] { "TowerA", "TowerB", "TowerC", "TowerD" }, 40, 420f, 90f, 1f, 1.8f);
                break;
            case 1:
                for (float dd = 0f; dd < s.Length; dd += 26f)
                {
                    Vector3 at = s.PointAt(dd);
                    Model("Pillar", dress, at - Vector3.up * 1.2f, Quaternion.LookRotation(Flat(s.TangentAt(dd))), new Vector3(1f, at.y - 1.2f - groundY, 1f));
                }
                for (float dd = 140f; dd < s.Length - 100f; dd += 330f)
                    Model("SignGantry", dress, s.PointAt(dd), Quaternion.LookRotation(Flat(s.TangentAt(dd))), null, Col.Mesh);
                Scatter(new[] { "TowerA", "TowerB", "TowerC", "TowerD" }, 90, 360f, 46f, 1.2f, 2.6f);
                Scatter(new[] { "Billboard" }, 14, 120f, 30f, 1.5f, 2f);
                break;
            case 2:
                for (float dd = 6f; dd < s.Length; dd += 14f)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (R() < 0.35f) continue;
                        Vector3 at = s.PointAt(dd) + s.RightAt(dd) * (side * (RoadHalf + 4.5f));
                        if (Clear(p, n, at, RoadHalf + 3f)) Model("Stall", dress, at, Quaternion.LookRotation(-s.RightAt(dd) * side));
                        Model("Lantern", dress, s.PointAt(dd) + s.RightAt(dd) * (side * (RoadHalf + 0.3f)) + Vector3.up * 3.2f, Quaternion.identity);
                    }
                Scatter(new[] { "Shophouse" }, 60, 140f, 26f, 1f, 1.6f);
                Scatter(new[] { "TowerB", "TowerC" }, 30, 320f, 70f, 1f, 1.5f);
                Scatter(new[] { "Billboard" }, 12, 90f, 24f, 1.2f, 1.6f);
                break;
            default:
                float t0 = 0.42f * s.Length, t1 = 0.52f * s.Length;
                for (float dd = t0; dd < t1; dd += 10f)
                    Model("Tunnel", dress, s.PointAt(dd), Quaternion.LookRotation(Flat(s.TangentAt(dd))), new Vector3(1f, 1f, 1.05f), Col.Mesh);
                Scatter(new[] { "RockA", "RockB", "RockC" }, 110, 260f, 26f, 1f, 2.6f);
                Scatter(new[] { "Cactus" }, 60, 140f, 14f, 0.8f, 1.4f);
                for (float dd = 30f; dd < s.Length; dd += 60f)
                    if (s.CurvatureAt(dd) > 0.01f)
                        for (int k = 0; k < 4; k++)
                            Model("Cone", dress, s.PointAt(dd + k * 3f) + s.RightAt(dd + k * 3f) * (Vector3.Dot(s.RightAt(dd), s.TangentAt(dd + 20f)) > 0f ? -1f : 1f) * (RoadHalf - 0.6f), Quaternion.identity);
                break;
        }
    }

    static Camera MakeCamera(string name, bool main)
    {
        var go = new GameObject(name);
        if (main) go.tag = "MainCamera";
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 2500f;
        cam.fieldOfView = 60f;
        if (main) go.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }

    static readonly string[] CarModels = { "Car_Volt", "Car_Kite", "Car_Brick", "Car_Hex", "Car_Rook", "Car_Apex" };
    static readonly Vector3[] WheelPos = { new(-0.88f, 0.5f, 1.38f), new(0.88f, 0.5f, 1.38f), new(-0.88f, 0.5f, -1.35f), new(0.88f, 0.5f, -1.35f) };

    static CarLooks Looks(Transform t)
    {
        var body = new GameObject("Body");
        body.transform.SetParent(t, false);
        body.AddComponent<MeshFilter>().sharedMesh = M(CarModels[0]);
        var mr = body.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { carPalette, carPalette, carPalette };
        var looks = t.gameObject.AddComponent<CarLooks>();
        looks.bodies = CarModels.Select(M).ToArray();
        looks.palette = carPalette;
        looks.body = mr;
        return looks;
    }

    static CarController MakeCar(string name, bool player)
    {
        var root = new GameObject("Car_" + name);
        var rb = root.AddComponent<Rigidbody>();
        rb.mass = 1250f;
        rb.linearDamping = 0.02f;
        rb.angularDamping = 0.05f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.85f, 0f);
        box.size = new Vector3(1.8f, 0.6f, 4.3f);
        var t = root.transform;
        Looks(t);

        var car = root.AddComponent<CarController>();
        string[] wn = { "FL", "FR", "RL", "RR" };
        for (int i = 0; i < 4; i++)
        {
            var wgo = new GameObject("WC_" + wn[i]);
            wgo.transform.SetParent(t, false);
            wgo.transform.localPosition = WheelPos[i];
            var wc = wgo.AddComponent<WheelCollider>();
            wc.radius = 0.36f;
            wc.mass = 20f;
            wc.wheelDampingRate = 0.5f;
            wc.suspensionDistance = 0.18f;
            wc.forceAppPointDistance = 0.1f;
            wc.suspensionSpring = new JointSpring { spring = 38000f, damper = 4200f, targetPosition = 0.45f };
            wc.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.4f, extremumValue = 1f, asymptoteSlip = 0.8f, asymptoteValue = 0.5f, stiffness = 1.6f };
            wc.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.22f, extremumValue = 1f, asymptoteSlip = 0.5f, asymptoteValue = 0.75f, stiffness = 1.8f };
            car.wheels[i] = wc;
            var wheel = new GameObject("WM_" + wn[i]).transform;
            wheel.SetParent(t, false);
            wheel.localPosition = WheelPos[i];
            Model("Wheel", wheel, Vector3.zero, i % 2 == 0 ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity, null, Col.None, carPalette);
            car.wheelMeshes[i] = wheel;
        }
        if (player)
        {
            root.AddComponent<PlayerDriver>();
            root.AddComponent<EngineAudio>();
        }
        else root.AddComponent<AIDriver>();
        return car;
    }

    static GhostCar MakeGhost()
    {
        var root = new GameObject("Ghost");
        var looks = Looks(root.transform);
        foreach (var wp in WheelPos)
        {
            var w = Model("Wheel", root.transform, wp, Quaternion.identity, null, Col.None, ghost);
            w.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        looks.body.shadowCastingMode = ShadowCastingMode.Off;
        var g = root.AddComponent<GhostCar>();
        g.looks = looks;
        g.ghostMaterial = ghost;
        return g;
    }

    static string BuildMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        rng = new System.Random(9);
        Environment(Districts[0], 4);
        groundMat = Mat("M_GroundMenu", Color.white, 0.2f, Art("ground0"));
        var stage = new GameObject("Showroom").transform;
        Model("Turntable", stage, Vector3.zero, Quaternion.identity);
        var spin = new GameObject("Spinner").transform;
        spin.SetParent(stage, false);
        spin.localPosition = new Vector3(0f, 0.36f, 0f);
        spin.gameObject.AddComponent<Turntable>();
        var display = new GameObject("Display").transform;
        display.SetParent(spin, false);
        Looks(display);
        foreach (var wp in WheelPos)
            Model("Wheel", display, wp, Quaternion.identity, null, Col.None, carPalette);
        Model("Ground", null, new Vector3(0f, -0.01f, 0f), Quaternion.identity, null, Col.None, groundMat);
        string[] towers = { "TowerA", "TowerB", "TowerC", "TowerD" };
        for (int i = 0; i < 40; i++)
        {
            float a = R() * Mathf.PI * 2f, dist = 60f + R() * 100f;
            Model(towers[rng.Next(4)], null, new Vector3(Mathf.Cos(a) * dist, 0f, Mathf.Sin(a) * dist), Quaternion.Euler(0f, R() * 90f, 0f), Vector3.one * (1f + R()));
        }
        for (int i = 4; i < 9; i++)
        {
            float a = i * Mathf.PI / 4f;
            Model("StreetLamp", null, new Vector3(Mathf.Cos(a) * 13f, 0f, Mathf.Sin(a) * 13f), Quaternion.LookRotation(-new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))));
        }
        var cam = MakeCamera("Main Camera", true);
        cam.transform.SetPositionAndRotation(new Vector3(-1.2f, 2.6f, 10.5f), Quaternion.LookRotation(new Vector3(3.2f, 0.9f, 0f) - new Vector3(-1.2f, 2.6f, 10.5f)));
        cam.fieldOfView = 42f;
        var menu = new GameObject("Menu").AddComponent<MainMenu>();
        menu.display = display.GetComponent<CarLooks>();
        string path = Root + "/Scenes/Menu.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }
}
