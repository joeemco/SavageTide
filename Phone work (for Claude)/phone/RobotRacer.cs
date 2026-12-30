using UnityEngine;

// The brain of the other racers. It looks ahead, steers through the bends, and stays away from ice and rocks.
public class RobotRacer : MonoBehaviour
{
    public WaterBike bike;
    [Range(0f, 1f)] public float skill = 0.5f; // 1 = he is very good
    public float hard;                          // how hard is this division?
    [HideInInspector] public WaterBike you;     // the player
    [HideInInspector] public WaterBike[] all;

    bool waited;
    float mistake;
    SkyTrack seen; bool likes; // the next road in the sky, and does he want to drive on it?
    float myNumber, lane, wantedLane, nextThink, trickMood, boostMood;

    public void Begin(float startLane)
    {
        lane = wantedLane = startLane;
        myNumber = startLane * 3.7f + Random.Range(0f, 100f);
        boostMood = Random.Range(2f, 7f);
    }

    public void Think(float dt)
    {
        Route route = bike.route;
        float look = 13f + bike.speed * 0.62f, width = route.Width(bike.distance + look) - 2.6f;
        nextThink -= dt;
        if (nextThink <= 0f)
        {
            nextThink = Random.Range(0.35f, 0.8f);
            float bend = route.BendAhead(bike.distance + 10f, bike.distance + 90f);
            wantedLane = Mathf.Clamp(bend / 26f, -1f, 1f) * width * 0.62f * Mathf.Lerp(0.5f, 1f, skill) + Mathf.Sin(Time.time * 0.23f + skill * 40f) * width * 0.34f; // the inside of a bend is shorter
            LookForThings(width);
        }
        foreach (SkyTrack one in bike.map.skies)
        {
            float ahead = one.distance - bike.distance;
            if (ahead < -(one.end - one.distance) - 4f || ahead > 150f) continue;
            bool left = one.passLeft > -width, right = one.passRight < width; // on which side is there room?
            if (seen != one) { seen = one; likes = (!left && !right) || Random.value < 0.35f + 0.45f * skill; mistake = Random.value < 0.08f ? (Random.value < 0.5f ? -1f : 1f) * (SkyTrack.HalfWide + 1.9f) : 0f; }
            // Yes: go to the middle of the road. No: pass it on the side with room.
            if (likes && ahead > -1f) wantedLane = one.side + mistake; // a mistake: he drives against the side of it
            else wantedLane = left && (!right || Mathf.Abs(bike.side - one.passLeft) < Mathf.Abs(bike.side - one.passRight)) ? Mathf.Min(wantedLane, one.passLeft) : Mathf.Max(wantedLane, one.passRight);
        }
        if (bike.wait > 0f) { waited = true; bike.gas = 0f; return; }
        if (waited) { waited = false; lane = bike.side; likes = false; } // he crashed: now he drives past it
        lane = Mathf.MoveTowards(lane, wantedLane, dt * (7f + 5f * skill));
        bool aims = seen != null && likes && seen.distance > bike.distance && seen.distance - bike.distance < 60f;
        float target = Mathf.Clamp(lane + (aims ? 0f : StayAway()), -width, width);
        // He drives past a road in the sky: stay on the free side, also when others push him.
        if (seen != null && !(likes && seen.distance > bike.distance) && bike.distance > seen.distance - 60f && bike.distance < seen.end + 4f)
        {
            if (seen.passLeft > -width && (bike.side < seen.side || seen.passRight >= width)) target = Mathf.Clamp(target, -width, seen.passLeft);
            else if (seen.passRight < width) target = Mathf.Clamp(target, seen.passRight, width);
        }
        if (bike.sky != null) { bike.gas = 1f; bike.steer = 0f; return; }

        Vector3 to = route.At(bike.distance + look, target) - bike.transform.position;
        float angle = Mathf.DeltaAngle(bike.heading, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
        bike.steer = Mathf.Clamp(angle / 11f, -1f, 1f);
        bike.gas = 1f;
        bike.brake = Mathf.Abs(angle) > 34f && bike.speed > 20f ? 0.6f : 0f;

        // Boost on the straight parts.
        boostMood -= dt;
        bool straight = Mathf.Abs(route.BendAhead(bike.distance, bike.distance + 70f)) < 14f;
        if (bike.wantBoost) { if (bike.boost < 0.03f || !straight) { bike.wantBoost = false; boostMood = Random.Range(2f, 8f - 5f * skill); } }
        else if (boostMood < 0f && straight && bike.boost > 0.3f) bike.wantBoost = true;

        // Tricks: only the good ones try them.
        if (!bike.inAir) { trickMood = Random.value; bike.wantTrick = 0; }
        else if (trickMood < skill * 0.75f && bike.airTime > 0.06f && bike.airTime < 0.2f && bike.transform.position.y > 2.4f) bike.wantTrick = 1 + (int)(trickMood * 97f) % 4;
        else bike.wantTrick = 0;

        // Keep the race exciting: far in front they slow down a little, far behind they hurry.
        if (you == null || you == bike) return;
        float gap = bike.distance - you.distance;
        float kind = Mathf.Lerp(0.085f, 0.03f, hard);
        bike.slow = 1f - Mathf.Clamp(gap / 120f, -0.6f, 1f) * kind;
    }

    void LookForThings(float width)
    {
        foreach (SpeedPad one in bike.map.pads)
            if (one.distance - bike.distance > 20f && one.distance - bike.distance < 75f && Mathf.Abs(one.side - bike.side) < 11f && Random.value < 0.35f + 0.6f * skill) wantedLane = one.side;
        foreach (Ramp ramp in bike.map.ramps)
            if (ramp.distance - bike.distance > 15f && ramp.distance - bike.distance < 85f && Mathf.Abs(ramp.side - bike.side) < 12f && Random.value < 0.3f + 0.5f * skill) wantedLane = ramp.side;
        FindFreeWay(width);
    }

    // Rocks, ice and lava: try many lanes and take the one with the most room. Sometimes he does not see one of them. Then: crash!
    void FindFreeWay(float width)
    {
        float best = wantedLane, bestCost = float.MaxValue;
        for (float way = -width; way <= width + 0.01f; way += Mathf.Max(0.5f, width / 12f))
        {
            float cost = Mathf.Abs(way - wantedLane) + Mathf.Abs(way - bike.side) * 0.35f;
            foreach (Block block in bike.map.blocks)
            {
                float ahead = block.distance - bike.distance;
                if (ahead < 0f || ahead > 20f + bike.speed * 1.4f || Sleeps(block)) continue;
                float room = Mathf.Abs(block.side - way) - block.size - 2.4f;
                if (room < 0f) cost += (8f - room * 6f) * (ahead < 40f ? 2f : 1f);
            }
            if (cost < bestCost) { bestCost = cost; best = way; }
        }
        if (Mathf.Abs(best - wantedLane) > width / 12f) nextThink = 0.25f;
        wantedLane = best;
    }

    // Does he miss this one? Every racer misses other ones. A good racer misses only a few.
    bool Sleeps(Block block)
    {
        float number = Mathf.Repeat(Mathf.Sin(block.distance * 12.9f + block.side * 78.2f + myNumber) * 43758f, 1f);
        return number < Mathf.Lerp(0.17f, 0.07f, skill);
    }

    // Do not drive over somebody who is right in front of you.
    float StayAway()
    {
        float push = 0f;
        foreach (WaterBike other in all)
        {
            if (other == bike) continue;
            float ahead = other.distance - bike.distance, side = other.side - bike.side;
            if (ahead < -2f || ahead > 13f || Mathf.Abs(side) > 3f) continue;
            push -= (side >= 0f ? 1f : -1f) * (3f - Mathf.Abs(side)) * 1.3f;
        }
        return push;
    }
}
