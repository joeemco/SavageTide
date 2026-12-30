using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// This helper keeps the game at 60 pictures in one second.
// Every second it counts the pictures. Too slow? Then it draws a little less sharp.
// Still too slow? Then it switches the shadows off, and after that the glow. Fast again? Then it draws sharper.
public class Phone : MonoBehaviour
{
    public const int Want = 60; // so many pictures in one second

    public static bool Light { get { return TouchButtons.Use; } } // a phone: less hair, fewer yetis in the background, easier paint
    public static Vector3 Eye;       // where is the camera? Things far away from it can be lazy
    public static float Fast = Want; // so many pictures did we make in the last second
    public static int Level;         // 0 = everything, 1 = no shadows, 2 = also no glow

    static float Least { get { return Light ? 0.5f : 0.6f; } }   // how sharp: 1 = every point of the screen
    static float Most { get { return Light ? 0.85f : 1f; } }

    UniversalRenderPipelineAsset paint;
    float sharpBefore, shadowBefore; // we give these back at the end
    float time, wait = 3f;
    int pictures;
    bool light, wentUp;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Want;
        if (Application.isMobilePlatform) Screen.sleepTimeout = SleepTimeout.NeverSleep; // with tilt you do not touch the screen, but it must stay on
        DontDestroyOnLoad(new GameObject("60 pictures").AddComponent<Phone>().gameObject);
    }

    void Awake()
    {
        Level = 0;
        paint = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (paint != null) { sharpBefore = paint.renderScale; shadowBefore = paint.shadowDistance; }
        SceneManager.sceneLoaded += NewScene;
        Choose();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= NewScene;
        Shader.DisableKeyword("YETI_LIGHT");
        if (paint != null) { paint.renderScale = sharpBefore; paint.shadowDistance = shadowBefore; }
    }

    void NewScene(Scene scene, LoadSceneMode mode) { time = 0f; pictures = 0; wait = 2f; Glow(); }

    // Phone or computer?
    void Choose()
    {
        light = Light;
        if (light) Shader.EnableKeyword("YETI_LIGHT"); else Shader.DisableKeyword("YETI_LIGHT"); // the easy paint for land and water
        if (paint != null) paint.renderScale = light ? 0.68f : Mathf.Min(Most, sharpBefore);
    }

    void Update()
    {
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
            else if (Level < 2) { Level++; if (Level == 1) paint.shadowDistance = 0f; Glow(); }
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
        if (Level < 2) return;
        foreach (Volume one in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (one.profile.TryGet(out Bloom bloom)) bloom.active = false;
    }
}
