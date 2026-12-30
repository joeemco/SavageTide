using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// This helper keeps the game at 60 pictures in one second.
// Every second it counts the pictures. Too slow? Then it draws a little less sharp. Fast again? Then it draws sharper.
// But the game must stay beautiful: it never goes below "Least", and the shadows, the glow and the hair always stay.
public class Phone : MonoBehaviour
{
    public static int Want { get { return Looks.Frames; } } // so many pictures in one second: 60, or 30 if you chose that

    public static bool Light { get { return TouchButtons.Use; } } // a phone: less hair, fewer yetis in the background, easier paint
    public static Vector3 Eye;       // where is the camera? Things far away from it can be lazy
    public static float Fast = 60f; // so many pictures did we make in the last second

    static float Least { get { return Looks.Least; } }   // how sharp: 1 = every point of the screen
    static float Most { get { return Looks.Most; } }

    UniversalRenderPipelineAsset paint;
    UpscalingFilterSelection filterBefore;
    float sharpBefore; // we give this back at the end
    float time, wait = 3f;
    int pictures;
    bool light;
    int slow, calm;  // so many seconds it was too slow, or fast enough
    float top = 1f;  // sharper than this was too much for this phone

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
        top = 1f;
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
        if (paint == null) return;
        if (wait > 0f) { wait -= 1f; return; } // it just loaded or changed something

        // Every change of the sharpness gives a tiny hiccup. So we change it only when we must, and we never try again what was too much.
        if (Fast < Want * 0.95f)
        {
            calm = 0; slow++;
            if (slow < 2) return; // one slow second can happen
            if (paint.renderScale > Least + 0.005f)
            {
                top = Mathf.Max(Least, paint.renderScale - 0.05f);
                paint.renderScale = Mathf.Clamp(paint.renderScale * Mathf.Sqrt(Fast / Want) - 0.02f, Least, top);
                slow = 0; wait = 1f;
            }
            else if (Light && slow >= 5) { slow = 0; if (Looks.StepDown()) { wait = 3f; top = 0.8f; } } // as little sharp as allowed, and still too slow: an easier look
        }
        else
        {
            slow = 0;
            if (Fast < Want * 0.975f) { calm = 0; return; }
            if (++calm < 12 || paint.renderScale + 0.05f > Mathf.Min(top, Most) + 0.001f) return;
            calm = 0; paint.renderScale += 0.05f; wait = 1f;
        }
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
