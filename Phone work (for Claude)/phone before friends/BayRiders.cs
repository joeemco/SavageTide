using System.Collections.Generic;
using UnityEngine;

// The other yetis! They are not in the race. They drive round and round in the bays next to it, and jump over a ramp.
// We only make 2 groups. When you are past a bay, the group goes to the next one.
public class BayRiders : MonoBehaviour
{
    const int InGroup = 4;
    static int Groups { get { return Phone.Light ? 1 : 2; } }

    class Rider { public Transform thing, model; public YetiRider yeti; public ParticleSystem jet; public float angle, circle, speed, party; }
    class Group { public Transform root, ramp; public Rider[] riders = new Rider[InGroup]; public int bay = -1; }

    RaceManager race;
    readonly List<Group> groups = new List<Group>();

    static readonly Color[] Furs = { new Color(0.45f, 0.30f, 0.18f), new Color(0.20f, 0.55f, 0.75f), new Color(0.80f, 0.66f, 0.30f), new Color(0.55f, 0.58f, 0.62f), new Color(0.85f, 0.40f, 0.20f), new Color(0.35f, 0.60f, 0.30f), new Color(0.90f, 0.92f, 0.96f), new Color(0.60f, 0.25f, 0.55f) };
    static readonly Color[] Paints = { new Color(0.90f, 0.75f, 0.10f), new Color(0.75f, 0.08f, 0.10f), new Color(0.10f, 0.45f, 0.80f), new Color(0.12f, 0.55f, 0.30f), new Color(0.85f, 0.88f, 0.92f), new Color(0.95f, 0.45f, 0.08f), new Color(0.35f, 0.12f, 0.55f), new Color(0.10f, 0.11f, 0.13f) };

    const float RampLong = 7f, RampHigh = 1.9f, Fly = 17f; // metres

    public void Begin(RaceManager race)
    {
        this.race = race;
        for (int g = 0; g < Mathf.Min(Groups, race.map.bays.Count); g++)
        {
            Group group = new Group { root = new GameObject("Bay group").transform };
            group.root.SetParent(transform, false);
            group.ramp = MakeRamp(group.root);
            for (int i = 0; i < InGroup; i++)
            {
                int n = g * InGroup + i;
                Rider one = new Rider { thing = new GameObject("Yeti in the bay").transform };
                one.thing.SetParent(group.root, false);
                one.model = RaceManager.MakeVehicle(one.thing, (n * 3 + 1) % 4, Paints[n % Paints.Length], Paints[(n + 3) % Paints.Length], Furs[n % Furs.Length], out one.yeti, race.vehiclePaint, race.yetiPrefab, 4);
                one.yeti.lazy = true;
                one.angle = i * Mathf.PI * 2f / InGroup + Random.Range(-0.3f, 0.3f);
                one.circle = i % 2 == 0 ? 0f : 6.5f; // two of them jump over the ramp, two drive on the inside
                one.speed = Random.Range(12f, 13.5f) - one.circle * 0.4f;
                one.jet = Jet(one.thing, race.drops);
                group.riders[i] = one;
            }
            group.root.gameObject.SetActive(false);
            groups.Add(group);
        }
    }

    Transform MakeRamp(Transform to)
    {
        Shape clay = new Shape();
        Vector3 P(float x, float y, float z) { return new Vector3(x, y, z); }
        const float w = 2.4f, deep = -2f;
        for (int i = 0; i < 6; i++) // stripes
        {
            float a = i / 6f, b = (i + 1) / 6f;
            clay.Paint(i % 2 == 0 ? new Color(0.95f, 0.42f, 0.06f) : new Color(0.90f, 0.93f, 0.96f), 0.7f);
            clay.Quad(P(-w, a * a * RampHigh, a * RampLong), P(-w, b * b * RampHigh, b * RampLong), P(w, b * b * RampHigh, b * RampLong), P(w, a * a * RampHigh, a * RampLong));
            clay.Paint(new Color(0.20f, 0.24f, 0.30f), 0.5f);
            clay.Quad(P(-w, deep, a * RampLong), P(-w, deep, b * RampLong), P(-w, b * b * RampHigh, b * RampLong), P(-w, a * a * RampHigh, a * RampLong));
            clay.Quad(P(w, a * a * RampHigh, a * RampLong), P(w, b * b * RampHigh, b * RampLong), P(w, deep, b * RampLong), P(w, deep, a * RampLong));
        }
        clay.Quad(P(-w, deep, RampLong), P(w, deep, RampLong), P(w, RampHigh, RampLong), P(-w, RampHigh, RampLong));
        GameObject thing = new GameObject("Ramp in the bay", typeof(MeshFilter), typeof(MeshRenderer));
        thing.transform.SetParent(to, false);
        thing.GetComponent<MeshFilter>().sharedMesh = clay.ToMesh("Ramp in the bay");
        thing.GetComponent<MeshRenderer>().sharedMaterial = race.vehiclePaint;
        return thing.transform;
    }

    // White water behind the vehicle.
    public static ParticleSystem Jet(Transform to, Material drops)
    {
        GameObject thing = new GameObject("Water");
        thing.transform.SetParent(to, false);
        thing.transform.localPosition = new Vector3(0f, 0.1f, -2f);
        thing.transform.localRotation = Quaternion.Euler(-32f, 180f, 0f);
        ParticleSystem jet = thing.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = jet.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.7f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 1f;
        main.maxParticles = 60;
        ParticleSystem.EmissionModule much = jet.emission; much.rateOverTime = 38f;
        ParticleSystem.ShapeModule form = jet.shape; form.shapeType = ParticleSystemShapeType.Cone; form.angle = 13f; form.radius = 0.25f;
        ParticleSystemRenderer picture = thing.GetComponent<ParticleSystemRenderer>();
        picture.sharedMaterial = drops;
        picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return jet;
    }

    void Update()
    {
        if (race == null || groups.Count == 0) return;
        float here = race.You.distance;
        // Which bays are the closest ones in front of you?
        for (int g = 0; g < groups.Count; g++)
        {
            Group group = groups[g];
            if (group.bay >= 0 && race.map.bays[group.bay].distance > here - 70f) continue;
            int next = -1;
            for (int i = 0; i < race.map.bays.Count && next < 0; i++)
            {
                if (race.map.bays[i].distance < here - 30f) continue;
                bool busy = false;
                foreach (Group other in groups) if (other != group && other.bay == i) busy = true;
                if (!busy) next = i;
            }
            group.bay = next;
            if (next < 0) { group.root.gameObject.SetActive(false); continue; }
            Bay bay = race.map.bays[next];
            group.root.position = bay.middle;
            // The ramp is on the side of the race, so you see them fly.
            Vector3 toRace = race.route.Right(bay.distance) * -bay.hand;
            float at = Mathf.Atan2(toRace.x, toRace.z);
            group.ramp.localPosition = new Vector3(Mathf.Sin(at), 0f, Mathf.Cos(at)) * (bay.size - 7f);
            group.ramp.localRotation = Quaternion.Euler(0f, at * Mathf.Rad2Deg + 90f, 0f);
        }

        foreach (Group group in groups)
        {
            if (group.bay < 0) continue;
            Bay bay = race.map.bays[group.bay];
            bool show = Mathf.Abs(bay.distance - here) < 330f;
            if (group.root.gameObject.activeSelf != show) group.root.gameObject.SetActive(show);
            if (show) foreach (Rider one in group.riders) Drive(group, bay, one);
        }
    }

    void Drive(Group group, Bay bay, Rider one)
    {
        float circle = bay.size - 7f - one.circle;
        one.angle = Mathf.Repeat(one.angle + one.speed / circle * Time.deltaTime, Mathf.PI * 2f);
        Vector3 spot = bay.middle + new Vector3(Mathf.Sin(one.angle), 0f, Mathf.Cos(one.angle)) * circle;
        Vector3 ahead = new Vector3(Mathf.Cos(one.angle), 0f, -Mathf.Sin(one.angle));
        float sea = Waves.Height(spot.x, spot.z, bay.rough), front = Waves.Height(spot.x + ahead.x * 2f, spot.z + ahead.z * 2f, bay.rough);
        float high = sea, nose = -Mathf.Atan2(front - sea, 2f) * Mathf.Rad2Deg * 0.7f;
        bool flies = false;
        if (one.circle == 0f)
        {
            // How many metres past the start of the ramp?
            float start = group.ramp.localEulerAngles.y * Mathf.Deg2Rad - Mathf.PI * 0.5f;
            float past = Mathf.Repeat(one.angle - start, Mathf.PI * 2f) * circle;
            if (past < RampLong) { float t = past / RampLong; high = Mathf.Max(sea, t * t * RampHigh); nose = -28f * t; }
            else if (past < RampLong + Fly)
            {
                float t = (past - RampLong) / Fly;
                high = Mathf.Max(sea, Mathf.Lerp(RampHigh, sea, t) + 4f * t * (1f - t) * 2.6f);
                nose = Mathf.Lerp(-28f, 16f, t);
                flies = true;
            }
        }
        one.party = Mathf.MoveTowards(one.party, flies ? 1f : 0f, Time.deltaTime * 4f);
        one.thing.SetPositionAndRotation(new Vector3(spot.x, high + 0.12f, spot.z), Quaternion.LookRotation(ahead) * Quaternion.Euler(nose, 0f, flies ? 0f : -17f));
        one.yeti.lean = flies ? 0f : 0.6f;
        one.yeti.air = one.party;
        one.yeti.party = one.party * 0.9f; // arms up in the air!
        ParticleSystem.EmissionModule much = one.jet.emission;
        much.rateOverTime = flies ? 6f : 38f;
    }
}
