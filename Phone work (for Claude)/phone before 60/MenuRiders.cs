using UnityEngine;

// Other yetis drive round on the water behind the menu.
public class MenuRiders : MonoBehaviour
{
    class Rider { public Transform thing; public YetiRider yeti; public float round, middle, longWay, wide, speed; public Vector3 before; public float turn; }

    static int HowMany { get { return Phone.Light ? 3 : 5; } } // more yetis = more work for the computer
    Route route;
    readonly Rider[] riders = new Rider[5];
    readonly Vector4[] spots = new Vector4[7]; // the water shader makes foam here

    public void Begin(MainMenu menu, Route route, float where)
    {
        this.route = route;
        Material drops = menu.snow.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        for (int i = 0; i < HowMany; i++)
        {
            RacerInfo info = GameData.Racers[i + 1]; // the ones you race against
            Rider one = new Rider { thing = new GameObject("Menu " + info.name).transform };
            one.thing.SetParent(transform, false);
            RaceManager.MakeVehicle(one.thing, info.shape, info.paint, info.paint2, info.fur, out one.yeti, menu.vehiclePaint, menu.yetiPrefab, 5);
            BayRiders.Jet(one.thing, drops);
            one.round = i * Mathf.PI * 2f / HowMany;
            bool big = i % 2 == 0; // a big round and a small round
            one.middle = where + (big ? 44f : 27f);
            one.longWay = big ? 34f : 18f;
            one.wide = big ? 0.75f : 0.55f;
            one.speed = 15f + i % 3;
            one.before = (Spot(one, one.round) - Spot(one, one.round - 0.02f)).normalized;
            riders[i] = one;
        }
    }

    Vector3 Spot(Rider one, float round)
    {
        float distance = one.middle + Mathf.Sin(round) * one.longWay;
        return route.At(distance, Mathf.Cos(round) * one.wide * (route.Width(distance) - 2f));
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        if (route == null || dt <= 0f) return;
        for (int i = 0; i < HowMany; i++)
        {
            Rider one = riders[i];
            float metres = (Spot(one, one.round + 0.02f) - Spot(one, one.round)).magnitude / 0.02f; // how long is this part of the round?
            one.round = Mathf.Repeat(one.round + one.speed * dt / Mathf.Max(6f, metres), Mathf.PI * 2f);
            Vector3 spot = Spot(one, one.round), ahead = (Spot(one, one.round + 0.03f) - Spot(one, one.round - 0.03f)).normalized;
            float rough = route.Rough(one.middle), sea = Waves.Height(spot.x, spot.z, rough), front = Waves.Height(spot.x + ahead.x * 2f, spot.z + ahead.z * 2f, rough);
            float bend = Vector3.SignedAngle(Flat(one.before), ahead, Vector3.up) / dt; // degrees in one second
            one.before = ahead;
            one.turn = Mathf.Lerp(one.turn, Mathf.Clamp(bend / 50f, -1f, 1f), dt * 4f);
            float nose = -Mathf.Atan2(front - sea, 2f) * Mathf.Rad2Deg * 0.7f - 4f;
            one.thing.SetPositionAndRotation(new Vector3(spot.x, sea + 0.12f, spot.z), Quaternion.LookRotation(ahead) * Quaternion.Euler(nose, 0f, -20f * one.turn));
            one.yeti.lean = one.turn * 0.7f;
            spots[i] = one.thing.position;
        }
        Shader.SetGlobalVectorArray("_Racers", spots);
    }

    static Vector3 Flat(Vector3 way) { way.y = 0f; return way.sqrMagnitude < 0.01f ? Vector3.forward : way; }
}
