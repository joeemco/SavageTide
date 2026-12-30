using UnityEngine;

// How high is the water here? The vehicles ask this script, and the water shader does the same sum.
// If you change the list here, change it in Shaders/World.hlsl too!
public static class Waves
{
    public static float strength = 1f; // bigger = higher waves
    public static float clock;         // the time for the waves

    // x and y = the way the wave goes, z = how long it is, w = how high it is
    static readonly Vector4[] list =
    {
        new Vector4(0.31f, 0.95f, 46f, 0.50f), new Vector4(-0.72f, 0.69f, 27f, 0.27f),
        new Vector4(0.88f, -0.47f, 17f, 0.14f), new Vector4(-0.17f, -0.98f, 10.5f, 0.07f)
    };

    public static float Height(float x, float z, float rough)
    {
        float height = 0f;
        foreach (Vector4 wave in list)
        {
            float k = 2f * Mathf.PI / wave.z;
            height += Mathf.Sin((wave.x * x + wave.y * z) * k + clock * Mathf.Sqrt(9.8f * k)) * wave.w;
        }
        return height * rough * strength;
    }

    // Tell the shaders what time it is.
    public static void Tick(float seconds)
    {
        clock += seconds;
        Shader.SetGlobalFloat("_WaveClock", clock);
        Shader.SetGlobalFloat("_WaveStrength", strength);
    }
}
