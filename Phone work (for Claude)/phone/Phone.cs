using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// This helper keeps the game at 60 pictures in one second.
// Every second it counts the pictures. Too slow? Then it draws a little less sharp. Fast again? Then it draws sharper.
// But the game must stay beautiful: it never goes below "Least", and the shadows, the glow and the hair always stay.
public class Phone : MonoBehaviour
{
    public const int Want = 60; // so many pictures in one second

    public static bool Light { get { return TouchButtons.Use; } } // a phone: less hair, fewer yetis in the background, easier paint
    public static Vector3 Eye;       // where is the camera? Things far away from it can be lazy
    public static float Fast = Want; // so many pictures did we make in the last second

    static float Least { get { return Light ? 0.65f : 0.85f; } }   // how sharp: 1 = every point of the screen
    static float Most { get { return Light ? 0.9f : 1f; } }

    UniversalRenderPipelineAsset paint;
    UpscalingFilterSelection filterBefore;
    float sharpBefore; // we give this back at the end
    float time, wait = 3f;
    int pictures;
    bool light, wentUp;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Want;
        if (!Application.isMobilePlatform) Application.runInBackground = true; // the music and your friends go on when you click on another window
        if (Application.isMobilePlatform) Screen.sleepTimeout = SleepTimeout.NeverSleep; // with tilt you do not touch the screen, but it must stay on
        DontDestroyOnLoad(new GameObject("60 pictures").AddComponent<Phone>().gameObject);
    }

    void Awake()
    {
        paint = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (paint != null) { filterBefore = paint.upscalingFilter; sharpBefore = paint.renderScale; }
        SceneManager.sceneLoaded += NewScene;
        AudioSettings.OnAudioConfigurationChanged += NewSpeaker;
        Choose();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= NewScene;
        AudioSettings.OnAudioConfigurationChanged -= NewSpeaker;
        Shader.DisableKeyword("YETI_LIGHT");
        if (paint != null) { paint.upscalingFilter = filterBefore; paint.renderScale = sharpBefore; }
    }

    void NewScene(Scene scene, LoadSceneMode mode) { time = 0f; pictures = 0; wait = 2f; Glow(); }

    // You put headphones in, or take them out? Then all sounds stop. We start the music, the sea and the motors again.
    void NewSpeaker(bool other)
    {
        foreach (AudioSource one in FindObjectsByType<AudioSource>()) if (one.loop && one.clip != null && !one.isPlaying) one.Play();
    }

    // Phone or computer?
    void Choose()
    {
        light = Light;
        if (light) Shader.EnableKeyword("YETI_LIGHT"); else Shader.DisableKeyword("YETI_LIGHT"); // the easy paint for land and water
        if (paint != null)
        {
            paint.upscalingFilter = UpscalingFilterSelection.Linear; // makes the picture bigger in a soft way, without little squares
            paint.renderScale = light ? 0.8f : Mathf.Min(Most, sharpBefore);
        }
        Glow();
    }

    void Update()
    {
        if (Friends.Now != null) Friends.Now.Work(Time.unscaledDeltaTime); // letters from your friends
        if (light != Light) Choose();
        if (Camera.main != null) Eye = Camera.main.transform.position;
        if (Time.unscaledDeltaTime > 0.3f) { time = 0f; pictures = 0; return; } // it is loading
        time += Time.unscaledDeltaTime;
        pictures++;
        if (time < 1f) return;
        Fast = pictures / time;
        time = 0f; pictures = 0;
        wait -= 1f;
        if (paint == null) return;

        if (Fast < Want - 3)
        {
            if (wentUp) wait = 25f; // sharper was too much, so do not try it again soon
            wentUp = false;
            if (paint.renderScale > Least + 0.005f) paint.renderScale = Mathf.Max(Least, paint.renderScale * Mathf.Clamp(Mathf.Sqrt(Fast / Want), 0.86f, 0.97f));
        }
        else if (Fast > Want - 1.5f && wait < 0f && paint.renderScale < Most)
        {
            paint.renderScale = Mathf.Min(Most, paint.renderScale + 0.02f);
            wentUp = true; wait = 1f;
        }
        else wentUp = false;
    }

    void Glow()
    {
        if (!light) return;
        foreach (Volume one in FindObjectsByType<Volume>())
        {
            if (!one.profile.TryGet(out Bloom bloom)) continue;
            bloom.downscale.Override(BloomDownscaleMode.Quarter); bloom.maxIterations.Override(4); // a phone makes the glow from a smaller picture
        }
    }
}
