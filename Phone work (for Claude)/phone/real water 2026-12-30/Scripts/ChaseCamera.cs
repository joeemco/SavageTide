using UnityEngine;

// The camera flies behind you. When you go fast it opens its eye wider, so it feels faster.
public class ChaseCamera : MonoBehaviour
{
    public Camera eye;
    public WaterBike target;
    public float back = 6.4f;
    public float high = 2.9f;
    public float normalView = 60f;
    public float fastView = 80f;

    [HideInInspector] public bool party; // after the finish the camera turns around you
    float lean, turn, shake, upNow, partyTurn, skyNow;
    Quaternion skyTurn = Quaternion.identity;

    public void Shake(float much) { shake = Mathf.Max(shake, much); }

    public void Jump()
    {
        turn = target.heading;
        lean = 0f;
        upNow = target.transform.position.y;
        Follow(1f);
    }

    void LateUpdate() { if (target != null && !hold) Follow(Time.deltaTime); }

    [HideInInspector] public bool hold; // somebody else moves the camera now

    void Follow(float dt)
    {
        turn = Mathf.LerpAngle(turn, target.heading, 1f - Mathf.Exp(-5.5f * dt));
        lean = Mathf.Lerp(lean, target.Turned, 1f - Mathf.Exp(-3.5f * dt)); // softly! With buttons the steering jumps, and then the whole screen would shake
        Vector3 spot = target.transform.position;
        upNow = Mathf.Lerp(upNow, spot.y, 1f - Mathf.Exp(-(target.inAir ? 4.5f : 7f) * dt));
        float fast = Mathf.Clamp01(target.speed / 46f);
        if (party) partyTurn += dt * 24f; else partyTurn = 0f;
        Quaternion way = Quaternion.Euler(0f, turn + (party ? 150f + partyTurn : 0f), 0f);
        float far = party ? 5.2f : back + fast * 0.7f;
        Vector3 place = new Vector3(spot.x, upNow, spot.z) - way * Vector3.forward * far + Vector3.up * (party ? 2f : high);
        float water = Waves.Height(place.x, place.z, target.route.Rough(target.distance)) + 0.9f;
        place.y = Mathf.Max(place.y, water);
        transform.position = place;
        Vector3 look = new Vector3(spot.x, upNow + 1.35f, spot.z) + (party ? Vector3.zero : way * Vector3.forward * 5f);
        transform.rotation = Quaternion.LookRotation(look - place) * Quaternion.Euler(0f, 0f, party ? 0f : -lean * 2f);
        // On a road in the sky the camera turns around together with you.
        skyNow = Mathf.MoveTowards(skyNow, target.sky != null ? 1f : 0f, dt * 2.6f);
        if (target.sky != null) skyTurn = Quaternion.Slerp(skyTurn, target.transform.rotation, 1f - Mathf.Exp(-7f * dt));
        else if (skyNow <= 0f) skyTurn = target.transform.rotation;
        if (skyNow > 0f)
        {
            float t = Mathf.SmoothStep(0f, 1f, skyNow);
            Vector3 behind = spot - skyTurn * Vector3.forward * 7.6f + skyTurn * Vector3.up * 3.1f;
            Quaternion see = Quaternion.LookRotation(spot + skyTurn * Vector3.up * 1.3f + skyTurn * Vector3.forward * 4f - behind, skyTurn * Vector3.up);
            transform.position = Vector3.Lerp(transform.position, behind, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, see, t);
        }
        if (shake > 0f)
        {
            transform.position += Random.insideUnitSphere * shake * 0.25f;
            shake = Mathf.Max(0f, shake - dt * 2.4f);
        }
        eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, party ? 48f : Mathf.Lerp(normalView, fastView, fast * fast) + (target.boosting ? 7f : 0f), 1f - Mathf.Exp(-4f * dt));
    }
}
