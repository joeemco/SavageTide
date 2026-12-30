using UnityEngine;

// Changes the sky, the fog and the light when you come to a new place.
public class Air : MonoBehaviour
{
    public Light sun;
    public Texture2D noisePicture;
    public Texture2D ripplePicture;
    public Material sky;
    public Vector2 sunPlace = new Vector2(34f, -28f); // how high the sun stands, and from which side it shines
    [Range(0f, 1f)] public float night;               // 1 = it is dark

    public void Prepare()
    {
        Shader.SetGlobalTexture("_NoisePic", noisePicture);
        Shader.SetGlobalTexture("_RipplePic", ripplePicture);
        RenderSettings.skybox = sky;
        RenderSettings.sun = sun;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        sun.transform.rotation = Quaternion.Euler(sunPlace.x, 180f + sunPlace.y, 0f);
    }

    public void ShowPlace(Place place) { Show(place, place, 0f); }

    public void Show(Route route, float distance)
    {
        route.Mix(distance, 90f, out Place a, out Place b, out float t);
        Show(a, b, t);
    }

    void Show(Place a, Place b, float t)
    {
        Color dark = Color.Lerp(Color.white, new Color(0.30f, 0.37f, 0.56f), night);
        Color Mix(Color x, Color y) { return Color.Lerp(x, y, t) * dark; }
        float light = Mathf.Lerp(a.light, b.light, t);
        Color top = Mix(a.skyTop, b.skyTop), middle = Mix(a.skyMid, b.skyMid), low = Mix(a.skyLow, b.skyLow), shine = Color.Lerp(a.sun, b.sun, t) * Color.Lerp(Color.white, new Color(0.62f, 0.74f, 1f), night);
        Shader.SetGlobalVector("_SkyTop", top.linear);
        Shader.SetGlobalVector("_SkyMid", middle.linear);
        Shader.SetGlobalVector("_SkyLow", low.linear);
        Shader.SetGlobalVector("_SunTint", shine.linear * Mathf.Lerp(1f, 0.35f, night));
        Shader.SetGlobalVector("_SunWay", -sun.transform.forward);
        Shader.SetGlobalVector("_SkyExtra", new Vector4(Mathf.Lerp(a.aurora, b.aurora, t) * Mathf.Lerp(0.35f, 1.3f, night), Mathf.Max(night, Mathf.Lerp(a.stars, b.stars, t)), Mathf.Lerp(a.clouds, b.clouds, t), 1f));
        Looks.Film(a.kind, b.kind, t, night); // the colours of a film
        sun.color = shine;
        sun.intensity = 1.5f * light * Mathf.Lerp(1f, 0.55f, night);
        RenderSettings.fogColor = Mix(a.fog, b.fog);
        RenderSettings.fogDensity = Mathf.Lerp(a.fogMuch, b.fogMuch, t);
        RenderSettings.ambientSkyColor = Color.Lerp(top, middle, 0.45f) * (1.05f * light);
        RenderSettings.ambientEquatorColor = Color.Lerp(middle, low, 0.3f) * (0.8f * light);
        RenderSettings.ambientGroundColor = low * (0.5f * light);
    }
}
