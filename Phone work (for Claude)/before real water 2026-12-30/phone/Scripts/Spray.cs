using System.Collections.Generic;
using UnityEngine;

// The white water behind a vehicle: a stripe of foam on the water, and drops that fly up.
public class Spray : MonoBehaviour
{
    public WaterBike bike;
    public Material foam;    // the stripe on the water
    public Material drops;   // the drops in the air
    public Material fire;    // the light of the boost
    public Material soft;    // fine water like fog
    public float stripeTime = 3.4f;

    struct Mark { public Vector3 spot, right; public float born, much; }
    readonly List<Mark> marks = new List<Mark>();
    Mesh stripe;
    ParticleSystem back, jet, mist, left, right, splash, flame;
    Vector3 last;
    readonly List<Vector3> spots = new List<Vector3>();
    readonly List<Color> colours = new List<Color>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<int> corners = new List<int>();
    GameObject stripeThing;
    int turn; // the others make a new stripe only sometimes

    public void Prepare()
    {
        stripeThing = new GameObject("Foam of " + name, typeof(MeshFilter), typeof(MeshRenderer));
        stripe = new Mesh { name = "Foam" };
        stripe.MarkDynamic();
        stripeThing.GetComponent<MeshFilter>().sharedMesh = stripe;
        MeshRenderer picture = stripeThing.GetComponent<MeshRenderer>();
        picture.sharedMaterial = foam;
        picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        back = Make("Back", new Vector3(0f, 0.05f, -2.0f), new Vector3(-46f, 180f, 0f), 13f, 0.2f, 1.1f, 0.35f, 1.5f, 13f, drops);
        // The big jet: it shoots out of the back and makes a high fountain behind you.
        jet = Make("Jet", new Vector3(0f, 0.2f, -2.1f), new Vector3(-34f, 180f, 0f), 5f, 0.1f, 1.25f, 0.5f, 1.9f, 15f, drops);
        mist = Make("Mist", new Vector3(0f, 0.4f, -2.6f), new Vector3(-30f, 180f, 0f), 18f, 0.2f, 1.5f, 1.8f, 4.2f, 6f, soft);
        Colour(mist, 0.16f);
        Drag(back, 0.72f); Drag(jet, 0.80f); Drag(mist, 0.62f);
        left = Make("Left", new Vector3(-0.55f, -0.15f, 0.4f), new Vector3(-36f, -66f, 0f), 11f, 1.7f, 0.9f, 0.25f, 1.05f, 10f, drops);
        right = Make("Right", new Vector3(0.55f, -0.15f, 0.4f), new Vector3(-36f, 66f, 0f), 11f, 1.7f, 0.9f, 0.25f, 1.05f, 10f, drops);
        splash = Make("Splash", new Vector3(0f, -0.2f, 0.3f), new Vector3(-90f, 0f, 0f), 62f, 1.3f, 1.3f, 0.4f, 2.0f, 14f, drops);
        Drag(left, 0.70f); Drag(right, 0.70f); Drag(splash, 0.55f);
        flame = Make("Boost", new Vector3(0f, 0.36f, -2f), new Vector3(0f, 180f, 0f), 5f, 0.1f, 0.16f, 0.35f, 0.6f, 12f, fire);
        ParticleSystem.MainModule main = flame.main;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.8f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.9f));
        last = bike.transform.position;
    }

    static void Colour(ParticleSystem one, float much) { ParticleSystem.MainModule main = one.main; main.startColor = new Color(1f, 1f, 1f, much); main.gravityModifier = 0.35f; }

    // The drops fly with the vehicle for a while, so you see them longer.
    static void Drag(ParticleSystem one, float much)
    {
        ParticleSystem.InheritVelocityModule with = one.inheritVelocity;
        with.enabled = true;
        with.mode = ParticleSystemInheritVelocityMode.Initial;
        with.curve = much;
    }

    ParticleSystem Make(string name, Vector3 place, Vector3 turn, float wide, float thick, float life, float small, float big, float fast, Material paint)
    {
        ParticleSystem one = new GameObject(name).AddComponent<ParticleSystem>();
        one.transform.SetParent(bike.transform, false);
        one.transform.localPosition = place;
        one.transform.localEulerAngles = turn;
        ParticleSystem.MainModule main = one.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSize = new ParticleSystem.MinMaxCurve(small, big);
        main.startSpeed = new ParticleSystem.MinMaxCurve(fast * 0.5f, fast);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new Color(1f, 1f, 1f, 0.8f);
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Phone.Light ? 300 : 420;
        ParticleSystem.EmissionModule emission = one.emission;
        emission.rateOverTime = 0f;
        ParticleSystem.ShapeModule shape = one.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = wide;
        shape.radius = 0.16f;
        if (thick > 0.3f) shape.scale = new Vector3(thick * 5f, 1f, 1f); // a long row of drops next to the vehicle
        ParticleSystem.ColorOverLifetimeModule fade = one.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        ParticleSystem.SizeOverLifetimeModule grow = one.sizeOverLifetime;
        grow.enabled = true;
        grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.45f, 1f, 1.35f));
        ParticleSystemRenderer picture = one.GetComponent<ParticleSystemRenderer>();
        picture.sharedMaterial = paint;
        picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return one;
    }

    public void Splash(float much) { splash.Emit(Mathf.RoundToInt(130f * much)); }

    void LateUpdate()
    {
        if (stripe == null) return;
        float fast = Mathf.Clamp01(bike.speed / 28f);
        bool wet = !bike.inAir;
        bool road = bike.sky != null; // on a road in the sky there is no white stripe on the water
        // Far away you do not see so many drops, so we make less of them. That keeps the game fast.
        float distance = Vector3.Distance(Phone.Eye, bike.transform.position), near = 0.6f * Mathf.Clamp01(1.3f - distance / 60f);
        if (bike.isYou) near = 1f;
        if (Phone.Light) near *= 0.8f; // a phone gets a few drops less
        Rate(back, wet ? 170f * fast * fast * near : 0f);
        Rate(jet, wet ? (bike.boosting ? 300f : 210f) * fast * near : 0f);
        Rate(mist, wet ? 34f * fast * near : 0f);
        Rate(left, wet ? 190f * fast * near * (0.55f + Mathf.Max(0f, -bike.steer)) : 0f);
        Rate(right, wet ? 190f * fast * near * (0.55f + Mathf.Max(0f, bike.steer)) : 0f);
        Rate(flame, bike.boosting || bike.padTime > 0f ? 110f : 0f);

        Vector3 now = bike.transform.position;
        if ((now - last).sqrMagnitude > 1.7f)
        {
            last = now;
            Vector3 ahead = bike.Ahead;
            marks.Add(new Mark { spot = now - ahead * 1.2f, right = new Vector3(ahead.z, 0f, -ahead.x), born = Time.time, much = wet && !road ? fast : 0f });
        }
        turn++;
        if (!bike.isYou && turn % (distance > 70f ? 8 : Phone.Light ? 3 : 2) != 0) return;
        while (marks.Count > 0 && Time.time - marks[0].born > stripeTime) marks.RemoveAt(0);
        spots.Clear(); colours.Clear(); uvs.Clear(); corners.Clear();
        float rough = bike.route.Rough(bike.distance);
        for (int i = 0; i < marks.Count; i++)
        {
            float age = (Time.time - marks[i].born) / stripeTime, wide = Mathf.Lerp(1.0f, 4.6f, Mathf.Pow(age, 0.65f));
            Color colour = new Color(1f, 1f, 1f, marks[i].much * (1f - age) * (i == 0 ? 0f : 0.95f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 spot = marks[i].spot + marks[i].right * (wide * s);
                spot.y = Waves.Height(spot.x, spot.z, rough) + 0.06f;
                spots.Add(spot); colours.Add(colour); uvs.Add(new Vector2(s < 0 ? 0f : 1f, age));
            }
            if (i > 0) { int k = i * 2; corners.Add(k - 2); corners.Add(k); corners.Add(k - 1); corners.Add(k - 1); corners.Add(k); corners.Add(k + 1); }
        }
        stripe.Clear();
        stripe.SetVertices(spots); stripe.SetColors(colours); stripe.SetUVs(0, uvs); stripe.SetTriangles(corners, 0);
        stripe.RecalculateBounds();
    }

    static void Rate(ParticleSystem one, float many) { ParticleSystem.EmissionModule emission = one.emission; emission.rateOverTime = many; }

    void OnDestroy() { if (stripeThing != null) Destroy(stripeThing); }
}
