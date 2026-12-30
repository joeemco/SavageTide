using UnityEngine;

// The driving. You and the 6 others use the same script, so nobody can cheat.
// Somebody else (your keyboard, or a robot) only says: how much gas, steer left or right, and boost.
public class WaterBike : MonoBehaviour
{
    [Header("How good is this vehicle?")]
    public float topSpeed = 32f;   // metres in one second. 32 is 115 km/h
    public float push = 13f;       // how fast it gets faster
    public float turn = 74f;       // degrees in one second
    public float boostPower = 1f;
    public float grip = 2.4f;      // small = it slides a lot
    public float gravity = 17f;

    public Transform model;
    public YetiRider rider;

    // What the driver wants
    [HideInInspector] public float gas, steer, brake, dive; // dive = steer down
    [HideInInspector] public bool wantBoost;
    [HideInInspector] public int wantTrick; // 0 = nothing, 1 = back flip, 2 = front flip, 3 = roll left, 4 = roll right

    // What is happening
    [HideInInspector] public Route route;
    [HideInInspector] public MapMaker map;
    [HideInInspector] public Vector3 velocity;
    [HideInInspector] public float heading, distance, side, speed, boost = 0.35f, airTime, stun, padTime, slow = 1f;
    [HideInInspector] public bool inAir, boosting, isYou;
    [HideInInspector] public int coins, tricks;

    public event System.Action<string> Happened; // "splash", "crash", "coin", "pad", "trick", "wall", "bad trick"

    [HideInInspector] public SkyTrack sky;  // the road in the sky you are on (or nothing)
    [HideInInspector] public float skyAt;
    [HideInInspector] public int stunts;
    [HideInInspector] public float wait;    // you hit the road in the sky: so long you must still wait
    float skySide, skySpeed, skyFree;

    float steerNow, upSpeed, lastSurface, tilt, roll, trickTurn;
    int hint, trick;
    public float Turned { get { return steerNow; } } // the soft steering. "steer" jumps when you press a button, this one does not

    public Vector3 Ahead { get { return Quaternion.Euler(0f, heading, 0f) * Vector3.forward; } }
    public bool DoingTrick { get { return trick != 0; } }
    public Vector3 Motion { get { return sky != null || !inAir ? velocity : velocity + Vector3.up * upSpeed; } } // also up and down

    // This racer is a friend on another phone. We do not drive him, we only put him where his phone says he is.
    // A letter is always a little bit old, so we guess how far he went since then.
    public void Follow(Moment m, double now, float dt)
    {
        float late = Mathf.Clamp((float)(now - m.when), 0f, 0.4f), soft = 1f - Mathf.Exp(-9f * dt);
        Vector3 want = m.spot + m.speed * late, spot = transform.position + m.speed * dt;
        spot = (want - spot).sqrMagnitude > 144f ? want : Vector3.Lerp(spot, want, soft);
        transform.SetPositionAndRotation(spot, Quaternion.Slerp(transform.rotation, m.turn, soft));
        model.localRotation = Quaternion.Slerp(model.localRotation, m.pose, 1f - Mathf.Exp(-16f * dt));
        model.localPosition = m.air ? Vector3.up * 0.8f - model.localRotation * Vector3.up * 0.8f : Vector3.zero;
        velocity = m.speed;
        speed = m.speed.magnitude;
        heading = m.turn.eulerAngles.y;
        distance = m.distance + (m.sky < 0 ? Vector3.Dot(m.speed, route.Ahead(m.distance)) * late : 0f);
        side = Vector3.Dot(spot - route.At(distance), route.Right(distance));
        hint = Mathf.RoundToInt(distance / Route.Step);
        steer = steerNow = Mathf.Clamp(m.steer, -1f, 1f);
        boosting = m.boost;
        sky = m.sky >= 0 && m.sky < map.skies.Count ? map.skies[m.sky] : null;
        if (inAir && !m.air && sky == null) Tell("splash");
        inAir = m.air;
        rider.lean = steer;
        rider.air = Mathf.MoveTowards(rider.air, inAir ? 1f : 0f, dt * 5f);
        rider.tuck = Mathf.MoveTowards(rider.tuck, boosting ? 1f : 0f, dt * 5f);
    }

    // What the other phones must know about this racer.
    public Moment Report(double now, float finish)
    {
        return new Moment { when = now, spot = transform.position, speed = Motion, turn = transform.rotation, pose = model.localRotation, distance = distance, steer = steerNow, finish = finish, air = inAir, boost = boosting, sky = sky == null ? -1 : map.skies.IndexOf(sky) };
    }

    public void PutAt(Route route, MapMaker map, float distance, float side)
    {
        this.route = route;
        this.map = map;
        this.distance = distance;
        this.side = side;
        hint = Mathf.RoundToInt(distance / Route.Step);
        transform.position = route.At(distance, side);
        heading = Quaternion.LookRotation(route.Ahead(distance)).eulerAngles.y;
        velocity = Vector3.zero;
        lastSurface = Surface(transform.position, out _);
        Vector3 spot = transform.position; spot.y = lastSurface; transform.position = spot;
        Show(0.02f);
    }

    void Tell(string what) { if (Happened != null) Happened(what); }

    // How high is the water, or the ramp, on this spot?
    float Surface(Vector3 spot, out bool onRamp)
    {
        onRamp = false;
        float rough = route.Rough(distance);
        Vector3 ahead = Ahead * 1.5f;
        float high = (Waves.Height(spot.x, spot.z, rough) * 2f + Waves.Height(spot.x + ahead.x, spot.z + ahead.z, rough) + Waves.Height(spot.x - ahead.x, spot.z - ahead.z, rough)) * 0.25f;
        foreach (Ramp ramp in map.ramps)
        {
            float along = distance - ramp.distance;
            if (along < 0f || along > Ramp.Long || Mathf.Abs(side - ramp.side) > Ramp.Wide * 0.5f + 0.3f) continue;
            float rampHigh = Mathf.Lerp(-0.5f, Ramp.High, along / Ramp.Long);
            if (rampHigh < high || spot.y < rampHigh - 1.4f) continue;
            high = rampHigh;
            onRamp = true;
        }
        return high;
    }

    public void Step(float dt)
    {
        stun = Mathf.Max(0f, stun - dt);
        padTime = Mathf.Max(0f, padTime - dt);
        if (stun > 0f) { wantBoost = false; gas *= 0.4f; }
        if (sky != null) { StepSky(dt); return; }
        if (wait > 0f) { WaitForStart(dt); return; }
        skyFree = Mathf.Max(0f, skyFree - dt);

        // Steering
        steerNow = Mathf.MoveTowards(steerNow, steer, dt * (Mathf.Abs(steer) < 0.1f ? 5f : 4f));
        float turning = turn * steerNow * Mathf.Lerp(1.05f, 0.62f, speed / 40f) * Mathf.Clamp01(speed / 7f) * (inAir ? 0.3f : 1f) * (1f + brake * 0.35f);
        heading += turning * dt;

        // Faster and slower
        Vector3 ahead = Ahead, right = new Vector3(ahead.z, 0f, -ahead.x);
        float forward = Vector3.Dot(velocity, ahead), sideways = Vector3.Dot(velocity, right);
        boosting = wantBoost && boost > 0.01f && !inAir && gas > 0.1f;
        if (boosting) boost = Mathf.Max(0f, boost - dt * 0.30f);
        float top = topSpeed * slow * (boosting ? 1f + 0.27f * boostPower : 1f) * (padTime > 0f ? 1.24f : 1f);
        float strong = push * (boosting ? 2f : 1f) * (padTime > 0f ? 2.4f : 1f);
        if (!inAir)
        {
            if (forward < top) forward += gas * strong * (1f - Mathf.Clamp01(forward / top) * 0.92f) * dt;
            else forward = Mathf.MoveTowards(forward, top, 7f * dt);
            forward -= (brake * 20f + (1f - gas) * 3.5f + Mathf.Abs(steerNow) * 1.6f) * dt;
            sideways *= Mathf.Exp(-grip * dt);
        }
        forward = Mathf.Max(forward, -3f);
        velocity = ahead * forward + right * sideways;

        Vector3 spot = transform.position + velocity * dt;
        distance = route.Find(spot, ref hint, out side);

        // The side of the water
        float limit = route.Width(distance) - 1.2f;
        if (Mathf.Abs(side) > limit)
        {
            float hand = Mathf.Sign(side);
            Vector3 outside = route.Right(distance) * hand;
            spot -= outside * (Mathf.Abs(side) - limit);
            side = hand * limit;
            float hit = Vector3.Dot(velocity, outside);
            if (hit > 0f)
            {
                velocity -= outside * hit * 1.3f;
                velocity *= 1f - Mathf.Clamp01(hit * 0.018f);
                if (hit > 3f) Tell("wall");
                float want = Quaternion.LookRotation(route.Ahead(distance)).eulerAngles.y;
                heading = Mathf.MoveTowardsAngle(heading, want, dt * 130f); // the wall turns you back
            }
        }

        HitBlocks(ref spot);
        UpAndDown(ref spot, dt);
        if (HitSky(spot)) return; // stay where you were
        TakeThings(spot);

        transform.position = spot;
        speed = new Vector2(velocity.x, velocity.z).magnitude;
        Show(dt);
        FindSky();
    }

    // ---------------------------------------------------------------- the roads in the sky

    // Do I drive onto a road in the sky right now?
    bool FindSky()
    {
        if (skyFree > 0f || transform.position.y > 3f) return false;
        foreach (SkyTrack one in map.skies)
        {
            float along = distance - one.distance;
            if (along < 0f || along > 5f || Mathf.Abs(side - one.side) > SkyTrack.HalfWide + (isYou ? 0.6f : 1.6f) || speed < 2f) continue;
            sky = one;
            skyAt = along;
            skySide = Mathf.Clamp(side - one.side, -3.3f, 3.3f);
            skySpeed = Mathf.Max(speed, 24f);
            Tell("sky");
            return true;
        }
        return false;
    }

    // On the road we follow its points. The water jet keeps you on it, also when you hang upside down!
    void StepSky(float dt)
    {
        steerNow = Mathf.MoveTowards(steerNow, steer, dt * 5f);
        boosting = wantBoost && boost > 0.01f;
        if (boosting) boost = Mathf.Max(0f, boost - dt * 0.30f);
        float top = Mathf.Max(topSpeed * slow * 1.12f, 34f) * (boosting ? 1.22f : 1f);
        skySpeed = Mathf.MoveTowards(skySpeed, top, dt * (skySpeed < top ? 13f : 8f));
        skySide = Mathf.Clamp(skySide + steerNow * 8f * dt, -3.3f, 3.3f);
        float before = skyAt;
        skyAt += skySpeed * dt;
        sky.At(Mathf.Min(skyAt, sky.Length), out Vector3 spot, out Vector3 ahead, out Vector3 up);
        Vector3 right = Vector3.Cross(up, ahead);
        transform.SetPositionAndRotation(spot + right * skySide + up * 0.3f, Quaternion.LookRotation(ahead, up));
        velocity = ahead * skySpeed;
        speed = skySpeed;
        distance = Mathf.Lerp(sky.distance, sky.end, skyAt / sky.Length);
        inAir = false;
        airTime = 0f;
        roll = Mathf.Lerp(roll, -steerNow * 20f, 1f - Mathf.Exp(-7f * dt));
        tilt = Mathf.Lerp(tilt, boosting ? -4f : 0f, 1f - Mathf.Exp(-7f * dt));
        model.localRotation = Quaternion.Euler(tilt, steerNow * 5f, roll);
        model.localPosition = Vector3.zero;
        rider.lean = steerNow;
        rider.air = Mathf.MoveTowards(rider.air, 0.35f, dt * 3f);
        rider.tuck = Mathf.MoveTowards(rider.tuck, 1f, dt * 4f);
        if (isYou)
            foreach (Coin coin in map.coins)
            {
                if (coin.sky != sky || coin.taken || coin.metres < before - 1f || coin.metres > skyAt + 1f || Mathf.Abs(skySide) > 2.6f) continue;
                coin.taken = true;
                coin.model.gameObject.SetActive(false);
                coins += 10;
                Tell("coin");
            }
        if (skyAt < sky.Length) return;

        // The end of the road: back to the water, or flying!
        bool fly = sky.jump;
        sky = null;
        skyFree = 2f;
        heading = Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg;
        velocity = new Vector3(ahead.x, 0f, ahead.z).normalized * skySpeed;
        hint = Mathf.RoundToInt(distance / Route.Step);
        distance = route.Find(transform.position, ref hint, out side);
        lastSurface = Surface(transform.position, out _);
        inAir = fly || transform.position.y > lastSurface + 1f;
        upSpeed = fly ? 7.5f : 0f;
        stunts++;
        boost = 1f;
        Tell("stunt");
    }

    // ---------------------------------------------------------------- the road in the sky is hard!

    const float WaitAfterCrash = 2f; // seconds you wait after you hit the road

    // Did I drive or fly into the road (not through the front door)?
    bool HitSky(Vector3 spot)
    {
        if (skyFree > 0f) return false;
        foreach (SkyTrack one in map.skies)
        {
            if (distance < one.distance - 12f || distance > one.end + 24f || !one.Touches(spot + Vector3.up * 0.5f)) continue;
            wait = WaitAfterCrash;
            velocity = Vector3.zero;
            speed = 0f;
            upSpeed = 0f;
            boosting = false;
            trick = 0;
            tilt = roll = 0f;
            Tell("road");
            return true;
        }
        return false;
    }

    // You wait, and then you come back right next to the road. Never further than where you crashed!
    void WaitForStart(float dt)
    {
        wait -= dt;
        Vector3 spot = transform.position;
        float surface = Surface(spot, out _);
        upSpeed -= gravity * dt;
        spot.y = Mathf.Max(surface, spot.y + upSpeed * dt);
        if (spot.y <= surface) upSpeed = 0f;
        transform.position = spot;
        Show(dt);
        if (wait > 0f) return;

        float width = route.Width(distance) - 2.2f;
        for (float back = 0f; back < 130f; back += 3f)
            for (float away = 0f; away < width * 2f; away += 0.5f)
                foreach (int hand in new[] { 1, -1 })
                {
                    float d = Mathf.Max(5f, distance - back), s = side + away * hand;
                    if (Mathf.Abs(s) > width || !Free(d, s)) continue;
                    float full = boost;
                    inAir = false;
                    airTime = upSpeed = 0f;
                    PutAt(route, map, d, s);
                    boost = full;
                    Tell("back");
                    return;
                }
    }

    // Is there nothing in the way here, and also not in the next 26 metres?
    bool Free(float d, float s)
    {
        for (float more = -2f; more <= 26f; more += 2f)
        {
            Vector3 spot = route.At(d + more, s);
            foreach (SkyTrack one in map.skies) if (d + more > one.distance - 14f && d < one.end + 24f && one.Above(spot)) return false;
            foreach (Block block in map.blocks) if (Mathf.Abs(block.distance - d - more) < 8f && new Vector2(block.spot.x - spot.x, block.spot.z - spot.z).magnitude < block.size + 1.8f) return false;
        }
        return true;
    }

    void HitBlocks(ref Vector3 spot)
    {
        foreach (Block block in map.blocks)
        {
            if (Mathf.Abs(block.distance - distance) > 5f || (block.lava ? !block.hot || spot.y > 9f : spot.y > block.size * 1.5f + 0.4f)) continue;
            if (block.lava)
            {
                // The fountain throws you up in the air!
                if (new Vector2(spot.x - block.spot.x, spot.z - block.spot.z).magnitude > block.size + 0.6f || stun > 0f) continue;
                velocity *= 0.35f; stun = 1f; inAir = true; upSpeed = 9f; airTime = 0f; Tell("lava");
                continue;
            }
            Vector3 away = new Vector3(spot.x - block.spot.x, 0f, spot.z - block.spot.z);
            float far = away.magnitude, need = block.size * 0.85f + 0.85f;
            if (far >= need || far < 0.001f) continue;
            away /= far;
            spot += away * (need - far);
            float hit = -Vector3.Dot(velocity, away);
            if (hit <= 0f) continue;
            velocity += away * hit * 1.25f;
            if (hit > 7f) { velocity *= 0.55f; stun = 0.45f; Tell("crash"); }
        }
    }

    void UpAndDown(ref Vector3 spot, float dt)
    {
        float surface = Surface(spot, out bool onRamp);
        float surfaceSpeed = Mathf.Clamp((surface - lastSurface) / dt, -16f, 16f);
        lastSurface = surface;
        if (inAir)
        {
            upSpeed -= gravity * (1f + dive * 1.4f) * dt;
            spot.y += upSpeed * dt;
            airTime += dt;
            DoTrick(dt);
            if (spot.y <= surface)
            {
                spot.y = surface;
                inAir = false;
                if (upSpeed < -5f) Tell("splash");
                Land();
                upSpeed = 0f;
                airTime = 0f;
            }
            return;
        }
        float before = spot.y;
        // The water holds you, but on a high wave or at the end of a ramp you fly!
        float follow = Mathf.Lerp(spot.y, surface, 1f - Mathf.Exp(-(onRamp ? 40f : 11f) * dt));
        float falling = upSpeed - gravity * dt;
        if (spot.y + falling * dt > surface + 0.32f && falling > -9f && speed > 12f)
        {
            inAir = true;
            airTime = 0f;
            upSpeed = Mathf.Min(falling, 8.6f);
            spot.y += upSpeed * dt;
            return;
        }
        spot.y = Mathf.Max(follow, surface - 0.35f);
        upSpeed = Mathf.Lerp(upSpeed, onRamp ? surfaceSpeed : Mathf.Min((spot.y - before) / dt, 4.2f), onRamp ? 0.6f : 0.3f);
    }

    // ---------------------------------------------------------------- tricks in the air

    void DoTrick(float dt)
    {
        if (trick == 0)
        {
            if (wantTrick != 0 && airTime > 0.05f && transform.position.y - lastSurface > 0.7f) { trick = wantTrick; trickTurn = 0f; }
            return;
        }
        trickTurn = Mathf.Min(360f, trickTurn + dt * 470f);
        if (trickTurn < 360f) return;
        tricks++;
        boost = Mathf.Min(1f, boost + 0.34f);
        trick = 0;
        trickTurn = 0f;
        Tell("trick");
    }

    void Land()
    {
        if (trick == 0) return;
        // He was not ready with his trick...
        bool almost = trickTurn > 300f || trickTurn < 50f;
        trick = 0;
        trickTurn = 0f;
        if (almost) return;
        velocity *= 0.5f;
        stun = 0.7f;
        Tell("bad trick");
    }

    void TakeThings(Vector3 spot)
    {
        foreach (SpeedPad one in map.pads)
        {
            if (Mathf.Abs(one.distance - distance) > 3.4f || Mathf.Abs(one.side - side) > 2.7f || padTime > 0.7f || spot.y > 2.2f + lastSurface) continue;
            padTime = 1.15f;
            boost = Mathf.Min(1f, boost + 0.1f);
            Tell("pad");
        }
        if (!isYou) return; // only you collect coins
        foreach (Coin coin in map.coins)
        {
            if (coin.taken || Mathf.Abs(coin.distance - distance) > 4f) continue;
            Vector3 to = coin.model.position - spot; to.y *= 0.4f;
            if (to.sqrMagnitude > 7f) continue;
            coin.taken = true;
            coin.model.gameObject.SetActive(false);
            coins += 10;
            Tell("coin");
        }
    }

    // ---------------------------------------------------------------- how it looks

    void Show(float dt)
    {
        Vector3 spot = transform.position, ahead = Ahead;
        float want;
        if (inAir) want = Mathf.Clamp(-upSpeed * 2.6f + dive * 24f, -20f, 42f);
        else
        {
            float rough = route.Rough(distance);
            float front = Waves.Height(spot.x + ahead.x * 2f, spot.z + ahead.z * 2f, rough), back = Waves.Height(spot.x - ahead.x * 2f, spot.z - ahead.z * 2f, rough);
            want = Mathf.Atan2(back - front, 4f) * Mathf.Rad2Deg * 0.8f - Mathf.Clamp01(speed / 25f) * 4f - (boosting ? 5f : 0f) + brake * 5f + dive * 5f;
            Surface(spot, out bool onRamp);
            if (onRamp) want = -Mathf.Atan2(Ramp.High + 0.5f, Ramp.Long) * Mathf.Rad2Deg;
        }
        tilt = Mathf.Lerp(tilt, want, 1f - Mathf.Exp(-9f * dt));
        roll = Mathf.Lerp(roll, -steerNow * 27f * Mathf.Clamp01(speed / 18f), 1f - Mathf.Exp(-7f * dt));
        transform.rotation = Quaternion.Euler(0f, heading, 0f);
        Quaternion trickPose = Quaternion.identity;
        float t = Mathf.SmoothStep(0f, 1f, trickTurn / 360f) * 360f;
        if (trick == 1) trickPose = Quaternion.Euler(-t, 0f, 0f);
        else if (trick == 2) trickPose = Quaternion.Euler(t, 0f, 0f);
        else if (trick != 0) trickPose = Quaternion.Euler(0f, 0f, trick == 3 ? t : -t);
        Quaternion pose = Quaternion.Euler(tilt, steerNow * 4f, roll) * trickPose;
        model.localRotation = pose;
        model.localPosition = new Vector3(0f, -0.06f, 0f) + (trick == 0 ? Vector3.zero : Vector3.up * 0.8f - pose * Vector3.up * 0.8f); // he turns around his belly
        if (stun > 0f) model.localPosition += Random.insideUnitSphere * stun * 0.12f;
        rider.lean = steerNow;
        rider.air = Mathf.MoveTowards(rider.air, inAir ? 1f : 0f, dt * 5f);
        rider.tuck = Mathf.MoveTowards(rider.tuck, boosting || padTime > 0f ? 1f : 0f, dt * 5f);
    }
}
