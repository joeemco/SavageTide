using UnityEngine;

// Lava that shoots up out of the water, again and again. First it bubbles and glows: that is the warning. Then: BOOM!
public class LavaFountain : MonoBehaviour
{
    public Block block;             // while the lava is up, you can hit it
    public Transform glow;          // the hot spot on the water
    public ParticleSystem lava;
    public float offset;            // so they do not all go at the same time

    const float Round = 4.2f, Warning = 1.3f, Up = 1.5f; // seconds

    void Update()
    {
        float t = Mathf.Repeat(Waves.clock + offset, Round);
        bool warning = t < Warning, up = t >= Warning && t < Warning + Up;
        block.hot = up;
        float size = warning ? 0.5f + 0.5f * t / Warning + Mathf.Sin(t * 26f) * 0.06f : up ? 1.15f : 0.45f;
        glow.localScale = new Vector3(size, 1f, size);
        glow.position = new Vector3(block.spot.x, Waves.Height(block.spot.x, block.spot.z, 1f) + 0.10f, block.spot.z);
        ParticleSystem.EmissionModule much = lava.emission;
        much.rateOverTime = up ? 150f : warning ? 9f : 0f;
        ParticleSystem.MainModule main = lava.main;
        main.startSpeed = up ? new ParticleSystem.MinMaxCurve(12f, 19f) : new ParticleSystem.MinMaxCurve(2f, 5f);
    }
}
