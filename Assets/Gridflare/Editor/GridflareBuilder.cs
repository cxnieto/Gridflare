using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class GridflareBuilder
{
    const string Root = "Assets/Gridflare", Gen = Root + "/Generated";
    const float RoadHalf = 8.5f, LineHalf = 7f, GroundY = -1.5f;

    static readonly Vector3[] Layout =
    {
        new(0, 0, 0), new(0, 0, 250), new(30, 0, 330), new(110, 4, 360), new(190, 8, 330), new(220, 10, 260),
        new(180, 10, 200), new(220, 8, 140), new(300, 4, 120), new(360, 0, 60), new(350, 0, -40), new(290, 0, -110),
        new(200, 3, -120), new(150, 6, -60), new(80, 4, -90), new(20, 0, -150), new(-40, 0, -120), new(-30, 0, -50)
    };

    static Shader lit;
    static Material road, curb, checker, wall, wallNeon, ground, dark, carbon, glass, tire, rim, cyan, pink, headlight, taillight, building;
    static Mesh bodyMesh, cabinMesh;

    [MenuItem("Gridflare/Build All Scenes", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root);
        Folder(Gen);
        Folder(Root + "/Scenes");
        lit = Shader.Find("Universal Render Pipeline/Lit");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateMaterials();
        SetupEnvironment();
        var track = BuildTrack();
        var cars = BuildCars(track, out var player, out var names);
        BuildCamera(player);

        var rm = new GameObject("Race Manager").AddComponent<RaceManager>();
        rm.track = track;
        rm.player = player;
        rm.cars = cars;
        rm.names = names;
        rm.gameObject.AddComponent<RaceHUD>();

        string racePath = Root + "/Scenes/Race.unity";
        EditorSceneManager.SaveScene(scene, racePath);

        string menuPath = BuildMenu();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(menuPath, true), new EditorBuildSettingsScene(racePath, true) };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(menuPath);
        Debug.Log($"Gridflare: scenes built ({track.Length:0} m lap). Press Play.");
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

    static Material Mat(string name, Color color, float metallic = 0f, float smooth = 0.4f, Texture2D tex = null, Color? emission = null, Vector2? tiling = null, Texture2D emissionMap = null)
    {
        var m = new Material(lit) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Smoothness", smooth);
        if (tex)
        {
            m.SetTexture("_BaseMap", tex);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            if (emissionMap) m.SetTexture("_EmissionMap", emissionMap);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, $"{Gen}/{name}.mat");
        return m;
    }

    static void CreateMaterials()
    {
        var rng = new System.Random(3);
        float uL = 0.5f - LineHalf / (2f * RoadHalf), uR = 1f - uL, lw = 0.09f / (2f * RoadHalf);
        var asphalt = Tex("T_Asphalt", 256, 256, (x, y) =>
        {
            float u = x / 255f;
            float g = 0.16f + Mathf.PerlinNoise(x * 0.11f, y * 0.11f) * 0.05f + (float)rng.NextDouble() * 0.04f;
            bool line = Mathf.Abs(u - uL) < lw || Mathf.Abs(u - uR) < lw || (Mathf.Abs(u - 0.5f) < lw * 0.7f && y < 128);
            return line ? new Color(0.85f, 0.85f, 0.82f) : new Color(g, g, g * 1.04f);
        });
        var stripes = Tex("T_Curb", 4, 4, (x, y) => y < 2 ? new Color(0.85f, 0.08f, 0.1f) : Color.white, FilterMode.Point);
        var checks = Tex("T_Checker", 16, 2, (x, y) => (x + y) % 2 == 0 ? Color.white : new Color(0.05f, 0.05f, 0.05f), FilterMode.Point);
        var grass = Tex("T_Grass", 128, 128, (x, y) =>
        {
            float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.5f + (float)rng.NextDouble() * 0.15f;
            return new Color(0.05f + n * 0.04f, 0.08f + n * 0.06f, 0.09f + n * 0.05f);
        });
        var windows = Tex("T_Windows", 64, 128, (x, y) =>
        {
            int cx = x / 8, cy = y / 8;
            bool frame = x % 8 < 2 || y % 8 < 3;
            double lit = new System.Random(cx * 131 + cy * 7919).NextDouble();
            if (frame || lit > 0.26) return Color.black;
            return lit < 0.12 ? new Color(0.2f, 0.9f, 1f) : lit < 0.2 ? new Color(1f, 0.35f, 0.75f) : new Color(1f, 0.82f, 0.55f);
        });

        road = Mat("M_Road", Color.white, 0f, 0.35f, asphalt);
        curb = Mat("M_Curb", Color.white, 0f, 0.3f, stripes);
        checker = Mat("M_StartLine", Color.white, 0f, 0.3f, checks);
        wall = Mat("M_Wall", new Color(0.24f, 0.25f, 0.3f), 0.1f, 0.35f);
        wallNeon = Mat("M_WallNeon", Color.black, 0f, 0.5f, null, new Color(0.1f, 2.4f, 3f));
        ground = Mat("M_Ground", Color.white, 0f, 0.1f, grass, null, new Vector2(250f, 250f));
        dark = Mat("M_Dark", new Color(0.08f, 0.08f, 0.1f), 0.3f, 0.5f);
        carbon = Mat("M_Carbon", new Color(0.04f, 0.04f, 0.05f), 0.2f, 0.7f);
        glass = Mat("M_Glass", new Color(0.02f, 0.03f, 0.05f), 0.9f, 0.95f);
        tire = Mat("M_Tire", new Color(0.03f, 0.03f, 0.03f), 0f, 0.2f);
        rim = Mat("M_Rim", new Color(0.75f, 0.75f, 0.8f), 1f, 0.8f);
        cyan = Mat("M_NeonCyan", Color.black, 0f, 0.5f, null, new Color(0.1f, 3f, 4f));
        pink = Mat("M_NeonPink", Color.black, 0f, 0.5f, null, new Color(4f, 0.4f, 2f));
        headlight = Mat("M_Headlight", Color.white, 0f, 0.9f, null, new Color(3f, 3f, 2.8f));
        taillight = Mat("M_Taillight", Color.black, 0f, 0.9f, null, new Color(4f, 0.1f, 0.1f));
        building = Mat("M_Building", new Color(0.05f, 0.055f, 0.08f), 0.4f, 0.6f, windows, new Color(1.1f, 1.1f, 1.1f), new Vector2(2f, 3f), windows);
    }

    static void SetupEnvironment()
    {
        var moon = new GameObject("Moon").AddComponent<Light>();
        moon.type = LightType.Directional;
        moon.color = new Color(0.55f, 0.65f, 1f);
        moon.intensity = 0.45f;
        moon.shadows = LightShadows.Soft;
        moon.transform.rotation = Quaternion.Euler(38f, -40f, 0f);
        RenderSettings.sun = moon;
        var sky = new Material(Shader.Find("Gridflare/NightSky")) { name = "M_NightSky" };
        AssetDatabase.CreateAsset(sky, $"{Gen}/M_NightSky.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.24f, 0.24f, 0.42f);
        RenderSettings.ambientEquatorColor = new Color(0.14f, 0.08f, 0.18f);
        RenderSettings.ambientGroundColor = new Color(0.03f, 0.03f, 0.05f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0018f;
        RenderSettings.fogColor = new Color(0.08f, 0.06f, 0.14f);

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = Profile();
    }

    static VolumeProfile Profile()
    {
        string path = Gen + "/GridflareProfile.asset";
        var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (existing) return existing;

        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(1.4f);
        bloom.scatter.Override(0.7f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.5f);
        color.saturation.Override(18f);
        color.contrast.Override(12f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.3f);
        vignette.smoothness.Override(0.45f);
        profile.Add<ChromaticAberration>(true).intensity.Override(0.08f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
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

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider = false, Quaternion? rot = null)
        => Primitive(PrimitiveType.Cube, name, parent, pos, scale, mat, keepCollider, rot ?? Quaternion.identity);

    static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider, Quaternion rot)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z).normalized;

    static TrackSpline BuildTrack()
    {
        var root = new GameObject("Track");
        var spline = root.AddComponent<TrackSpline>();
        spline.controlPoints = Layout;
        spline.Bake();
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

                Vector3 a0 = p[i] + r[i] * (s * RoadHalf), a1 = p[j] + r[j] * (s * RoadHalf);
                Vector3 b0 = a0 + up * 1.15f, b1 = a1 + up * 1.15f;
                Vector3 c0 = b0 + r[i] * (s * 0.6f), c1 = b1 + r[j] * (s * 0.6f);
                Vector3 d0 = new(c0.x, GroundY, c0.z), d1 = new(c1.x, GroundY, c1.z);
                wallMb.Quad(a0, b0, a1, b1, new(v0 / 4f, 0f), new(v0 / 4f, 1f), new(v1 / 4f, 0f), new(v1 / 4f, 1f), -r[i] * s);
                wallMb.Quad(b0, c0, b1, c1, new(v0 / 4f, 0f), new(v0 / 4f, 1f), new(v1 / 4f, 0f), new(v1 / 4f, 1f), up);
                Vector3 n0 = b0 + up * 0.01f, n1 = b1 + up * 0.01f;
                topMb.Quad(n0, n0 + r[i] * (s * 0.12f), n1, n1 + r[j] * (s * 0.12f), new(v0, 0f), new(v0, 1f), new(v1, 0f), new(v1, 1f), up);
                wallMb.Quad(c0, d0, c1, d1, new(v0 / 4f, 0f), new(v0 / 4f, 1f), new(v1 / 4f, 0f), new(v1 / 4f, 1f), r[i] * s);
            }
        }

        var wallPhysics = new PhysicsMaterial("PM_Wall") { dynamicFriction = 0.05f, staticFriction = 0.05f, bounciness = 0.1f, frictionCombine = PhysicsMaterialCombine.Minimum };
        AssetDatabase.CreateAsset(wallPhysics, $"{Gen}/PM_Wall.asset");

        var t = root.transform;
        MeshObj("Road", t, roadMb.Build("Mesh_Road"), road, true);
        MeshObj("Curbs", t, curbMb.Build("Mesh_Curbs"), curb, false);
        MeshObj("Walls", t, wallMb.Build("Mesh_Walls"), wall, true, wallPhysics);
        MeshObj("WallNeon", t, topMb.Build("Mesh_WallNeon"), wallNeon, false);

        var lineMb = new MB();
        Vector3 s0 = spline.PointAt(-1f) + up * 0.02f, s1 = spline.PointAt(1f) + up * 0.02f;
        Vector3 rs0 = spline.RightAt(-1f), rs1 = spline.RightAt(1f);
        lineMb.Quad(s0 - rs0 * RoadHalf, s0 + rs0 * RoadHalf, s1 - rs1 * RoadHalf, s1 + rs1 * RoadHalf, new(0f, 0f), new(1f, 0f), new(0f, 1f), new(1f, 1f), up);
        MeshObj("StartLine", t, lineMb.Build("Mesh_StartLine"), checker, false);

        Arch("StartGantry", t, spline, 0f, pink, 7.5f, false);
        float[] gates = { 0.18f, 0.47f, 0.72f };
        for (int g = 0; g < gates.Length; g++) Arch($"FluxGate_{g + 1}", t, spline, gates[g] * length, cyan, 6.5f, true);

        var deco = new GameObject("Pylons").transform;
        deco.SetParent(t, false);
        int k = 0;
        for (float d = 20f; d < length - 20f; d += 40f, k++)
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = spline.PointAt(d) + spline.RightAt(d) * (s * (RoadHalf + 5f));
                float top = c.y + 4.5f, h = top - GroundY;
                Box("Pylon", deco, new(c.x, GroundY + h * 0.5f, c.z), new(0.35f, h, 0.35f), dark);
                Box("PylonLight", deco, new(c.x, top + 0.4f, c.z), new(0.5f, 0.8f, 0.5f), (k + (s > 0 ? 1 : 0)) % 2 == 0 ? cyan : pink);
            }

        BuildCity(t, p, n);

        var floor = Primitive(PrimitiveType.Plane, "Ground", t, Vector3.zero, new Vector3(300f, 1f, 300f), ground, true, Quaternion.identity);
        var bounds = new Bounds(p[0], Vector3.zero);
        foreach (var pt in p) bounds.Encapsulate(pt);
        floor.transform.position = new Vector3(bounds.center.x, GroundY, bounds.center.z);

        foreach (var tr in root.GetComponentsInChildren<Transform>())
            if (!tr.GetComponent<FluxGate>()) GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);
        return spline;
    }

    static void Arch(string name, Transform parent, TrackSpline s, float d, Material neon, float height, bool trigger)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Vector3 at = s.PointAt(d);
        go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Flat(s.TangentAt(d))));
        var t = go.transform;
        float half = RoadHalf + 1.4f, baseY = GroundY - at.y, h = height - baseY, midY = (height + baseY) * 0.5f;
        for (int side = -1; side <= 1; side += 2)
        {
            Box("Pillar", t, new(side * half, midY, 0f), new(0.7f, h, 0.7f), dark, true);
            Box("PillarNeon", t, new(side * (half - 0.36f), midY, 0f), new(0.06f, h, 0.5f), neon);
        }
        Box("Beam", t, new(0f, height, 0f), new(half * 2f + 0.7f, 0.9f, 0.9f), dark, true);
        Box("BeamNeon", t, new(0f, height - 0.47f, 0f), new(half * 2f - 0.7f, 0.06f, 0.7f), neon);
        if (!trigger) return;
        var bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0f, 3f, 0f);
        bc.size = new Vector3(RoadHalf * 2f, 6f, 3f);
        go.AddComponent<FluxGate>();
    }

    static void BuildCity(Transform parent, Vector3[] p, int n)
    {
        var city = new GameObject("City").transform;
        city.SetParent(parent, false);
        var bounds = new Bounds(p[0], Vector3.zero);
        foreach (var pt in p) bounds.Encapsulate(pt);
        var rng = new System.Random(7);
        float R() => (float)rng.NextDouble();
        int placed = 0;
        for (int attempt = 0; attempt < 600 && placed < 70; attempt++)
        {
            float x = Mathf.Lerp(bounds.min.x - 350f, bounds.max.x + 350f, R());
            float z = Mathf.Lerp(bounds.min.z - 350f, bounds.max.z + 350f, R());
            float w = 20f + 40f * R(), depth = 20f + 40f * R(), h = 15f + 110f * R() * R();
            float clear = 30f + Mathf.Max(w, depth);
            bool ok = true;
            for (int i = 0; i < n && ok; i += 3)
                ok = new Vector2(p[i].x - x, p[i].z - z).sqrMagnitude > clear * clear;
            if (!ok) continue;
            var rot = Quaternion.Euler(0f, R() * 90f, 0f);
            Box("Tower", city, new(x, GroundY + h * 0.5f, z), new(w, h, depth), building, true, rot);
            if (R() < 0.6f) Box("Crown", city, new(x, GroundY + h + 0.3f, z), new(w + 0.4f, 0.6f, depth + 0.4f), R() < 0.5f ? cyan : pink, false, rot);
            placed++;
        }
    }

    static CarController[] BuildCars(TrackSpline s, out CarController player, out string[] names)
    {
        names = new[] { "YOU", "VOLT", "KAIROS", "NYX", "RAZE", "ORION" };
        Color[] colors = { new(0.05f, 0.85f, 1f), new(1f, 0.25f, 0.1f), new(0.95f, 0.8f, 0.1f), new(0.6f, 0.2f, 1f), new(0.15f, 0.95f, 0.35f), new(1f, 0.15f, 0.55f) };
        float[] skills = { 1f, 0.98f, 0.95f, 0.93f, 0.9f, 0.88f };
        int[] slots = { 3, 0, 1, 2, 4, 5 };
        var cars = new CarController[names.Length];
        player = null;
        for (int i = 0; i < names.Length; i++)
        {
            float d = s.Length - 12f - slots[i] * 9f;
            Vector3 pos = s.PointAt(d) + s.RightAt(d) * (slots[i] % 2 == 0 ? -3.2f : 3.2f) + Vector3.up * 0.6f;
            var car = MakeCar(names[i], colors[i], pos, Quaternion.LookRotation(s.TangentAt(d)));
            if (i == 0)
            {
                car.gameObject.AddComponent<PlayerDriver>();
                car.gameObject.AddComponent<EngineAudio>();
                player = car;
            }
            else
            {
                var ai = car.gameObject.AddComponent<AIDriver>();
                ai.track = s;
                ai.skill = skills[i];
                ai.laneOffset = (i % 3 - 1) * 1.5f;
            }
            cars[i] = car;
        }
        return cars;
    }

    static CarController MakeCar(string name, Color color, Vector3 pos, Quaternion rot)
    {
        var root = new GameObject("Car_" + name);
        root.transform.SetPositionAndRotation(pos, rot);
        var rb = root.AddComponent<Rigidbody>();
        rb.mass = 1250f;
        rb.linearDamping = 0.02f;
        rb.angularDamping = 0.05f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.85f, 0f);
        box.size = new Vector3(1.8f, 0.6f, 4.3f);

        var paint = Mat("M_Car_" + name, color, 0.55f, 0.85f);
        var glow = Mat("M_Glow_" + name, Color.black, 0f, 0.5f, null, color * 4f);
        var t = root.transform;
        if (bodyMesh == null) bodyMesh = Hull("Mesh_CarBody", new[]
        {
            new Vector4(-2.18f, 0.78f, 0.52f, 0.86f), new Vector4(-2.0f, 0.9f, 0.48f, 0.98f), new Vector4(-1.1f, 0.93f, 0.46f, 1.0f),
            new Vector4(0.6f, 0.93f, 0.46f, 0.97f), new Vector4(1.45f, 0.9f, 0.46f, 0.84f), new Vector4(1.95f, 0.82f, 0.48f, 0.68f),
            new Vector4(2.22f, 0.7f, 0.5f, 0.58f)
        });
        if (cabinMesh == null) cabinMesh = Hull("Mesh_CarCabin", new[]
        {
            new Vector4(-1.35f, 0.55f, 0.97f, 1.02f), new Vector4(-0.95f, 0.66f, 0.97f, 1.36f), new Vector4(0.05f, 0.7f, 0.97f, 1.42f),
            new Vector4(0.55f, 0.64f, 0.95f, 1.26f), new Vector4(1.1f, 0.55f, 0.93f, 0.98f)
        });
        MeshObj("Body", t, bodyMesh, paint, false);
        MeshObj("Cabin", t, cabinMesh, glass, false);
        Box("Splitter", t, new(0f, 0.5f, 2.2f), new(1.9f, 0.05f, 0.35f), carbon);
        Box("Diffuser", t, new(0f, 0.55f, -2.12f), new(1.6f, 0.12f, 0.2f), carbon);
        Box("Wing", t, new(0f, 1.3f, -1.95f), new(1.9f, 0.06f, 0.42f), carbon);
        Box("StrutL", t, new(-0.6f, 1.12f, -1.95f), new(0.06f, 0.32f, 0.2f), carbon);
        Box("StrutR", t, new(0.6f, 1.12f, -1.95f), new(0.06f, 0.32f, 0.2f), carbon);
        Box("SideGlowL", t, new(-0.935f, 0.62f, 0f), new(0.02f, 0.05f, 3.2f), glow);
        Box("SideGlowR", t, new(0.935f, 0.62f, 0f), new(0.02f, 0.05f, 3.2f), glow);
        Box("Underglow", t, new(0f, 0.47f, 0f), new(1.6f, 0.02f, 3.8f), glow);
        for (int s = -1; s <= 1; s += 2)
        {
            Box("Headlight", t, new(s * 0.5f, 0.63f, 2.2f), new(0.4f, 0.06f, 0.04f), headlight, false, Quaternion.Euler(-20f, 0f, 0f));
            Box("Taillight", t, new(s * 0.55f, 0.8f, -2.19f), new(0.5f, 0.06f, 0.02f), taillight);
        }

        var car = root.AddComponent<CarController>();
        Vector3[] wp = { new(-0.88f, 0.5f, 1.38f), new(0.88f, 0.5f, 1.38f), new(-0.88f, 0.5f, -1.35f), new(0.88f, 0.5f, -1.35f) };
        string[] wn = { "FL", "FR", "RL", "RR" };
        var wheelRot = Quaternion.Euler(0f, 0f, 90f);
        for (int i = 0; i < 4; i++)
        {
            var wgo = new GameObject("WC_" + wn[i]);
            wgo.transform.SetParent(t, false);
            wgo.transform.localPosition = wp[i];
            var wc = wgo.AddComponent<WheelCollider>();
            wc.radius = 0.36f;
            wc.mass = 20f;
            wc.wheelDampingRate = 0.5f;
            wc.suspensionDistance = 0.18f;
            wc.forceAppPointDistance = 0.1f;
            wc.center = Vector3.zero;
            wc.suspensionSpring = new JointSpring { spring = 38000f, damper = 4200f, targetPosition = 0.45f };
            wc.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.4f, extremumValue = 1f, asymptoteSlip = 0.8f, asymptoteValue = 0.5f, stiffness = 1.6f };
            wc.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.22f, extremumValue = 1f, asymptoteSlip = 0.5f, asymptoteValue = 0.75f, stiffness = 1.8f };
            car.wheels[i] = wc;

            var mesh = new GameObject("WM_" + wn[i]).transform;
            mesh.SetParent(t, false);
            mesh.localPosition = wp[i];
            Primitive(PrimitiveType.Cylinder, "Tire", mesh, Vector3.zero, new Vector3(0.72f, 0.13f, 0.72f), tire, false, wheelRot);
            Primitive(PrimitiveType.Cylinder, "Rim", mesh, Vector3.zero, new Vector3(0.46f, 0.135f, 0.46f), rim, false, wheelRot);
            car.wheelMeshes[i] = mesh;
        }
        return car;
    }

    static Mesh Hull(string name, Vector4[] sections)
    {
        var mb = new MB();
        Vector3[] Ring(Vector4 sec)
        {
            float z = sec.x, w = sec.y, b = sec.z, top = sec.w, c = Mathf.Min(0.14f, (top - b) * 0.35f, w * 0.3f);
            return new[]
            {
                new Vector3(-w + c, b, z), new Vector3(w - c, b, z), new Vector3(w, b + c, z), new Vector3(w, top - c, z),
                new Vector3(w - c * 1.6f, top, z), new Vector3(-w + c * 1.6f, top, z), new Vector3(-w, top - c, z), new Vector3(-w, b + c, z)
            };
        }

        for (int i = 0; i < sections.Length - 1; i++)
        {
            Vector3[] a = Ring(sections[i]), b = Ring(sections[i + 1]);
            for (int k = 0; k < 8; k++)
            {
                int n = (k + 1) % 8;
                Vector3 mid = (a[k] + a[n]) * 0.5f;
                Vector3 outward = new Vector3(mid.x, mid.y - (sections[i].z + sections[i].w) * 0.5f, 0f);
                mb.Quad(a[k], a[n], b[k], b[n], Vector2.zero, Vector2.right, Vector2.up, Vector2.one, outward);
            }
        }

        foreach ((Vector4 sec, float dir) in new[] { (sections[0], -1f), (sections[^1], 1f) })
        {
            Vector3[] r = Ring(sec);
            for (int k = 1; k < 7; k++)
                mb.Quad(r[0], r[k], r[0], r[k + 1], Vector2.zero, Vector2.right, Vector2.zero, Vector2.up, new Vector3(0f, 0f, dir));
        }
        return mb.Build(name);
    }

    static string BuildMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupEnvironment();
        var showroom = new GameObject("Showroom");
        Primitive(PrimitiveType.Cylinder, "RingGlow", showroom.transform, new Vector3(0f, -0.06f, 0f), new Vector3(9.3f, 0.02f, 9.3f), cyan, false, Quaternion.identity);
        Primitive(PrimitiveType.Cylinder, "Turntable", showroom.transform, new Vector3(0f, -0.05f, 0f), new Vector3(9f, 0.05f, 9f), dark, false, Quaternion.identity);
        Primitive(PrimitiveType.Plane, "Ground", null, new Vector3(0f, -0.1f, 0f), new Vector3(60f, 1f, 60f), ground, false, Quaternion.identity);

        CarController car = MakeCar("SHOW", new Color(0.05f, 0.85f, 1f), Vector3.zero, Quaternion.identity);
        GameObject show = car.gameObject;
        Object.DestroyImmediate(car);
        Object.DestroyImmediate(show.GetComponent<BoxCollider>());
        Object.DestroyImmediate(show.GetComponent<Rigidbody>());
        foreach (var wc in show.GetComponentsInChildren<WheelCollider>()) Object.DestroyImmediate(wc.gameObject);
        show.transform.SetParent(showroom.transform, false);
        showroom.AddComponent<Turntable>();

        var city = new GameObject("Skyline").transform;
        var rng = new System.Random(11);
        for (int i = 0; i < 40; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 70f + (float)rng.NextDouble() * 90f;
            float w = 12f + (float)rng.NextDouble() * 20f, h = 20f + (float)rng.NextDouble() * 70f;
            Box("Tower", city, new Vector3(Mathf.Cos(a) * d, h * 0.5f - 1f, Mathf.Sin(a) * d), new Vector3(w, h, w), building);
        }

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.transform.SetPositionAndRotation(new Vector3(-2.4f, 2.3f, 11f), Quaternion.LookRotation(new Vector3(2.9f, 0.6f, 0f) - new Vector3(-2.4f, 2.3f, 11f)));
        cam.fieldOfView = 42f;
        cam.gameObject.AddComponent<AudioListener>();
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        new GameObject("Menu").AddComponent<MainMenu>();
        string path = Root + "/Scenes/Menu.unity";
        EditorSceneManager.SaveScene(scene, path);
        return path;
    }

    static void BuildCamera(CarController player)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = go.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 3000f;
        cam.fieldOfView = 60f;
        go.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        go.AddComponent<CarCamera>().target = player;
        var pt = player.transform;
        go.transform.SetPositionAndRotation(pt.position - pt.forward * 6.2f + Vector3.up * 2f, pt.rotation);
    }
}
