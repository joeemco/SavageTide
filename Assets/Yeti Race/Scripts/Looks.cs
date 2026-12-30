using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// How beautiful is the game? LOW is fast, ULTRA is the most beautiful. You choose it in the menu, or when the game is paused.
// This script switches the mirror in the water, the wakes, the shadows, the sun rays and the speed blur on and off.
[DefaultExecutionOrder(1000)] // the camera must move first
public class Looks : MonoBehaviour
{
    static readonly string[] names = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
    const string SelfKey = "yeti looks self 2", Key = "yeti looks", BlurKey = "yeti blur";
    static readonly string[] blurNames = { "OFF", "A LITTLE", "MORE" };

    static int level = -1;
    static float wet;
    static Looks now;

    // The game begins with HIGH. If a phone can not make 60 pictures with it, it goes one step down by itself. But when you choose something, it stays like that.
    public static int Level { get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt(Key, PlayerPrefs.GetInt(SelfKey, 2)), 0, 3); return level; } }
    public static string Name { get { return names[Level]; } }
    public static bool Easy { get { return Level < 2; } }     // the easy paint, for a phone
    public static bool Wakes { get { return Level > 0; } }    // real waves behind the vehicles
    public static bool Mirror { get { return Level > 0 && !(Tired && Level < 2); } }   // you see the vehicles and the mountains in the water
    public static bool Tired; // this phone is hot and slow, also with MEDIUM: then no mirror, until the game starts again
    public static int Blur { get { return Mathf.Clamp(PlayerPrefs.GetInt(BlurKey, 1), 0, 2); } }
    public static string BlurName { get { return blurNames[Blur]; } }

    // How many pictures in one second? 60 is smooth. 30 is for an old phone, or if you want to save the battery.
    const string FramesKey = "yeti frames";
    public static int Frames { get { return PlayerPrefs.GetInt(FramesKey, 60) == 30 ? 30 : 60; } }
    public static void NextFrames() { PlayerPrefs.SetInt(FramesKey, Frames == 60 ? 30 : 60); PlayerPrefs.Save(); Application.targetFrameRate = Frames; }

    public static void Next() { Set((Level + 1) % names.Length); PlayerPrefs.SetInt(Key, level); PlayerPrefs.Save(); }
    // Too slow, also when the picture is less sharp? Then one step down. LOW is only for people who choose it.
    public static bool StepDown()
    {
        if (PlayerPrefs.HasKey(Key)) return false;
        if (Level < 2) { if (Tired || Level < 1) return false; Tired = true; return true; }
        Set(Level - 1);
        PlayerPrefs.SetInt(SelfKey, level); PlayerPrefs.Save();
        return true;
    }
    public static void NextBlur() { PlayerPrefs.SetInt(BlurKey, (Blur + 1) % blurNames.Length); PlayerPrefs.Save(); }
    public static void Set(int number) { level = number; if (now != null) now.Choose(); }

    // Water flew against the camera!
    public static void Wet(float much) { wet = Mathf.Clamp01(Mathf.Max(wet, much)); }


    UniversalRenderPipelineAsset paint, own;
    RenderPipelineAsset before;
    public static Vector3 Eye; // where is the camera?
    Camera glass; // this camera hangs upside down under the water. What it sees is the mirror
    RenderTexture mirror;
    Light sun;
    bool sea;
    Volume film;
    ChaseCamera chase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { level = -1; Tired = false; wet = 0f; now = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin() { DontDestroyOnLoad(new GameObject("Looks", typeof(Looks), typeof(WakePicture))); }

    void Awake()
    {
        now = this;
        // We change a copy, so the settings in the project stay like they are.
        before = QualitySettings.renderPipeline;
        paint = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (paint != null) { own = Instantiate(paint); own.name = paint.name + " now"; QualitySettings.renderPipeline = own; }
        SceneManager.sceneLoaded += NewScene;
        Choose();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= NewScene;
        if (own != null) { Features(true, true); QualitySettings.renderPipeline = before; }
        Shader.DisableKeyword("YETI_LIGHT");
        Shader.SetGlobalVector("_Rich", Vector4.zero);
        if (mirror != null) mirror.Release();
    }

    void NewScene(Scene scene, LoadSceneMode mode) { sun = null; sea = false; film = null; chase = null; wet = 0f; Invoke(nameof(Look), 0f); Look(); }

    // What is there in this scene?
    void Look()
    {
        foreach (Light one in FindObjectsByType<Light>()) if (one.type == LightType.Directional) sun = one;
        foreach (MeshRenderer one in FindObjectsByType<MeshRenderer>()) if (one.sharedMaterial != null && one.sharedMaterial.shader.name == "Yeti Race/Water") { sea = true; break; }
        chase = FindAnyObjectByType<ChaseCamera>();
        film = FindAnyObjectByType<Volume>();
        Choose();
    }

    void Choose()
    {
        int n = Level;
        bool phone = TouchButtons.Use;
        if (Easy) Shader.EnableKeyword("YETI_LIGHT"); else Shader.DisableKeyword("YETI_LIGHT");
        Shader.SetGlobalVector("_Rich", new Vector4(Wakes ? 1f : 0f, 0f, n > 1 ? 1f : 0f, n > 0 ? 1f : 0.4f));
        if (sun != null && sun.shadows != LightShadows.None) sun.shadows = n > 0 ? LightShadows.Soft : LightShadows.Hard;
        if (own == null) return;
        own.msaaSampleCount = n < 3 ? 2 : 4;
        own.shadowDistance = new[] { 60f, 75f, 95f, 150f }[n];
        own.shadowCascadeCount = new[] { 1, 1, 2, 4 }[n];
        own.mainLightShadowmapResolution = new[] { 1024, phone ? 1024 : 2048, 2048, 4096 }[n];
        own.renderScale = Mathf.Min(own.renderScale, Most);
        if (own.renderScale < Least) own.renderScale = Least;
        Features(n > 1, n > 2);
    }

    // How sharp may the picture be? 1 = every point of the screen.
    public static float Most { get { return TouchButtons.Use ? 0.9f : Level == 0 ? 0.85f : 1f; } }
    public static float Least { get { return TouchButtons.Use ? 0.65f : Level < 3 ? 0.7f : 0.8f; } }

    void Features(bool finish, bool corners)
    {
        foreach (ScriptableRendererData one in own.rendererDataList)
        {
            if (one == null) continue;
            foreach (ScriptableRendererFeature feature in one.rendererFeatures)
            {
                if (feature == null) continue;
                bool on = feature is FullScreenPassRendererFeature ? finish : corners; // the other one makes the corners dark (ambient occlusion)
                if (feature.isActive != on) feature.SetActive(on);
            }
        }
    }

    void LateUpdate()
    {
        Camera eye = Camera.main;
        float dt = Time.deltaTime;
        if (eye != null) Eye = eye.transform.position;
        wet = Mathf.MoveTowards(wet, 0f, dt * 0.55f);
        float speed = 0f;
        if (chase != null && chase.target != null && !chase.party)
        {
            WaterBike you = chase.target;
            speed = Mathf.Clamp01((you.speed - 17f) / 26f) * 0.62f + (you.boosting ? 0.38f : 0f) + (you.inAir ? 0.12f : 0f) + Mathf.Abs(you.Turned) * 0.10f * Mathf.Clamp01(you.speed / 30f);
        }
        Shader.SetGlobalVector("_FilmMove", new Vector4(Mathf.Min(1f, speed) * Blur * 0.5f, wet, Time.unscaledTime % 100f, 0f));

        // Where on the screen is the sun?
        Vector4 spot = Vector4.zero;
        if (eye != null && sun != null)
        {
            Vector3 on = eye.WorldToViewportPoint(eye.transform.position - sun.transform.forward * 100f);
            float inside = on.z <= 0f ? 0f : Mathf.Clamp01(1.5f - Mathf.Max(Mathf.Abs(on.x - 0.5f), Mathf.Abs(on.y - 0.5f)));
            spot = new Vector4(on.x, on.y, inside, 0f);
        }
        Shader.SetGlobalVector("_SunSpot", spot);

        bool want = Mirror && sea && eye != null && eye.transform.position.y > 0.1f && eye.transform.position.y < 60f;
        Vector4 rich = Shader.GetGlobalVector("_Rich"); rich.y = want ? 1f : 0f; Shader.SetGlobalVector("_Rich", rich);
        if (want) Reflect(eye); else if (glass != null) glass.enabled = false;
    }

    // The second camera is as deep under the water as your camera is high above it.
    void Reflect(Camera eye)
    {
        if (glass == null)
        {
            glass = new GameObject("Mirror in the water").AddComponent<Camera>();
            glass.transform.SetParent(transform, false);
            UniversalAdditionalCameraData more = glass.GetUniversalAdditionalCameraData();
            more.renderPostProcessing = false;
            more.renderShadows = false;
            more.requiresColorOption = CameraOverrideOption.Off;
            more.requiresDepthOption = CameraOverrideOption.Off;
            if (own != null && own.rendererDataList.Length > 1) more.SetRenderer(1); // the plain painter, without film effects
            glass.clearFlags = CameraClearFlags.SolidColor;
            glass.backgroundColor = Color.clear;
            glass.allowMSAA = false;
            glass.depth = -50f;
        }
        float size = Level > 2 ? 0.6f : Level > 1 ? 0.35f : 0.25f;
        int wide = Mathf.Max(64, Mathf.RoundToInt(eye.pixelWidth * size)), high = Mathf.Max(64, Mathf.RoundToInt(eye.pixelHeight * size));
        if (mirror == null || mirror.width != wide || mirror.height != high)
        {
            if (mirror != null) { glass.targetTexture = null; mirror.Release(); Destroy(mirror); }
            mirror = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGBHalf) { name = "Mirror in the water", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            glass.targetTexture = mirror;
            Shader.SetGlobalTexture("_MirrorPic", mirror);
        }
        glass.enabled = true;
        glass.cullingMask = eye.cullingMask & ~((1 << 1) | (1 << 4) | (1 << 5)); // no drops, no water and no letters in the mirror
        glass.nearClipPlane = 0.2f;
        glass.farClipPlane = Level > 2 ? 420f : Level > 1 ? 260f : 150f;
        glass.fieldOfView = eye.fieldOfView;
        glass.aspect = eye.aspect;
        Vector3 place = eye.transform.position, ahead = eye.transform.forward, up = eye.transform.up;
        place.y = -place.y; ahead.y = -ahead.y; up.y = -up.y;
        glass.transform.SetPositionAndRotation(place, Quaternion.LookRotation(ahead, up));
        glass.ResetProjectionMatrix();
        // It may only see what is above the water.
        Matrix4x4 see = glass.worldToCameraMatrix;
        Vector3 spot = see.MultiplyPoint(new Vector3(0f, -0.15f, 0f)), way = see.MultiplyVector(Vector3.up).normalized;
        glass.projectionMatrix = glass.CalculateObliqueMatrix(new Vector4(way.x, way.y, way.z, -Vector3.Dot(spot, way)));
    }

    // The colours of a film. x = warm, y = pink or green, z = more colour, w = more contrast.
    static Vector4 Grade(PlaceKind kind)
    {
        switch (kind)
        {
            case PlaceKind.Arctic: return new Vector4(-6f, 0f, 8f, 12f);    // cold and clear
            case PlaceKind.IceCave: return new Vector4(-4f, 2f, 6f, 5f);  // deep blue
            case PlaceKind.Jungle: return new Vector4(5f, -3f, 11f, 12f);    // a warm tropical day
            case PlaceKind.Volcano: return new Vector4(6f, 2f, 8f, 9f);   // hot like a sunset
            case PlaceKind.Desert: return new Vector4(10f, 1f, 9f, 11f);    // golden light
            case PlaceKind.StormSea: return new Vector4(-7f, -2f, -2f, 13f);// a dark storm
            default: return new Vector4(3f, 0f, 9f, 11f);
        }
    }

    // Air.cs tells us where we are.
    public static void Film(PlaceKind a, PlaceKind b, float t, float night)
    {
        if (now == null || now.film == null) return;
        VolumeProfile profile = now.film.profile; // this is a copy, only for this race
        Vector4 g = Vector4.Lerp(Grade(a), Grade(b), t);
        g.x -= night * 12f;
        if (!profile.TryGet(out WhiteBalance white)) white = profile.Add<WhiteBalance>();
        white.active = true; white.temperature.Override(g.x); white.tint.Override(g.y);
        if (profile.TryGet(out ColorAdjustments colours)) { colours.saturation.Override(g.z); colours.contrast.Override(g.w); }
        if (!profile.TryGet(out SplitToning two)) two = profile.Add<SplitToning>();
        two.active = true; two.shadows.Override(new Color(0.42f, 0.50f, 0.58f)); two.highlights.Override(new Color(0.55f, 0.51f, 0.45f)); two.balance.Override(10f);
    }
}
