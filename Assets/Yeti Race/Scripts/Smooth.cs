using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// This helper keeps the game at 60 pictures in one second. Too slow? Then it draws a tiny bit less sharp. Fast again? Then it draws sharper.
public class Smooth : MonoBehaviour
{
    static int Want { get { return Looks.Frames; } }
    float time, wait = 3f;
    int pictures, slow;
    bool wentUp;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Want;
        DontDestroyOnLoad(new GameObject("60 pictures").AddComponent<Smooth>().gameObject);
    }

    void Update()
    {
        if (Time.unscaledDeltaTime > 0.3f) { time = 0f; pictures = 0; return; } // it is loading
        time += Time.unscaledDeltaTime;
        pictures++;
        if (time < 1f) return;
        float fast = pictures / time;
        time = 0f; pictures = 0; wait -= 1f;
        UniversalRenderPipelineAsset paint = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (paint == null) return;
        if (fast < Want * 0.93f)
        {
            if (wentUp) wait = 25f; // sharper was too much, so do not try it again soon
            wentUp = false;
            // As little sharp as allowed, and still too slow for 10 seconds? Then an easier look, but only if you did not choose one yourself.
            if (paint.renderScale <= Looks.Least + 0.01f && fast < Want * 0.85f && ++slow >= 10) { slow = 0; if (Looks.StepDown()) wait = 5f; }
            paint.renderScale = Mathf.Max(Looks.Least, paint.renderScale * Mathf.Clamp(Mathf.Sqrt(fast / Want), 0.86f, 0.97f));
        }
        else if (fast > Want * 0.975f && wait < 0f && paint.renderScale < Looks.Most) { paint.renderScale = Mathf.Min(Looks.Most, paint.renderScale + 0.02f); wentUp = true; wait = 1f; slow = 0; }
        else { wentUp = false; slow = 0; }
    }
}
