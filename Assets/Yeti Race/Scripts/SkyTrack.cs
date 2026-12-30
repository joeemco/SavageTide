using System.Collections.Generic;
using UnityEngine;

// A road in the sky for stunts! Loop = around and over your head. Spiral = a big round turn high in the air, and then you fly off the end.
// Corkscrew = you roll around while you go forward. The vehicle follows the points of the road, so it can never fall off.
public class SkyTrack
{
    public enum Kind { Loop, Spiral, Corkscrew }
    public const float HalfWide = 4.2f;

    public Kind kind;
    public float distance, side;    // where it starts on the route
    public float end;               // where you are back on the water
    public bool jump;               // do you fly off the end?
    public readonly List<Vector3> spots = new List<Vector3>(), ups = new List<Vector3>(), aheads = new List<Vector3>();
    public readonly List<float> along = new List<float>();
    public float Length { get { return along[along.Count - 1]; } }

    public SkyTrack(Route route, float distance, float side, Kind kind)
    {
        this.kind = kind;
        this.distance = distance;
        this.side = side;
        Vector3 start = route.At(distance, side), z = route.Ahead(distance), x = route.Right(distance);
        float hand = side > 0f ? -1f : 1f; // the round parts go to the middle of the water
        void Put(float px, float py, float pz, Vector3 up) { spots.Add(start + x * px * hand + Vector3.up * py + z * pz); ups.Add((x * up.x * hand + Vector3.up * up.y + z * up.z).normalized); }
        float S(float t) { return Mathf.SmoothStep(0f, 1f, t); }

        if (kind == Kind.Loop)
        {
            const float R = 13f;
            for (float p = 0f; p < 26f; p += 1f) Put(0f, Mathf.Lerp(-0.7f, 1f, S(p / 26f)), p, Vector3.up);
            for (int i = 0; i < 84; i++)
            {
                float t = i / 84f, a = t * 2f * Mathf.PI;
                Put(10.5f * S(t), 1f + R * (1f - Mathf.Cos(a)), 26f + R * Mathf.Sin(a), new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)));
            }
            for (float p = 0f; p <= 26f; p += 1f) Put(10.5f, Mathf.Lerp(1f, -0.6f, S(p / 26f)), 26f + p, Vector3.up);
            end = distance + 52f;
        }
        else if (kind == Kind.Spiral)
        {
            const float R = 14f;
            for (float p = 0f; p < 46f; p += 1f) Put(0f, Mathf.Lerp(-0.7f, 9f, S(p / 46f)), p, new Vector3(0.45f * S((p - 26f) / 20f), 1f, 0f));
            for (int i = 0; i < 88; i++)
            {
                float t = i / 88f, a = t * 2f * Mathf.PI;
                Vector3 inside = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
                Put(R - R * Mathf.Cos(a), 9f + 11f * S(t), 46f + R * Mathf.Sin(a), Vector3.up + inside * 0.75f * Mathf.Min(1f, 0.6f + t * 3f) );
            }
            for (float p = 0f; p <= 40f; p += 1f) { float t = p / 40f; Put(0f, 20f - 9f * S(t * 1.25f) + 3.2f * t * t * t, 46f + p, new Vector3(0.45f * (1f - S(t * 2f)), 1f, 0f)); }
            end = distance + 86f;
            jump = true;
        }
        else
        {
            const float R = 6f;
            for (float p = 0f; p < 34f; p += 1f) Put(0f, Mathf.Lerp(-0.7f, 4f, S(p / 34f)), p, Vector3.up);
            for (int i = 0; i < 110; i++)
            {
                float t = i / 110f, a = t * 4f * Mathf.PI; // two times around
                Put(R * Mathf.Sin(a), 4f + R * (1f - Mathf.Cos(a)), 34f + 78f * t, new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f));
            }
            for (float p = 0f; p <= 30f; p += 1f) Put(0f, Mathf.Lerp(4f, -0.6f, S(p / 30f)), 112f + p, Vector3.up);
            end = distance + 142f;
        }

        float metres = 0f;
        for (int i = 0; i < spots.Count; i++)
        {
            if (i > 0) metres += Vector3.Distance(spots[i], spots[i - 1]);
            along.Add(metres);
            Vector3 way = (spots[Mathf.Min(i + 1, spots.Count - 1)] - spots[Mathf.Max(i - 1, 0)]).normalized;
            aheads.Add(way);
            ups[i] = Vector3.ProjectOnPlane(ups[i], way).normalized;
        }
        FindSides(route);
        // Make the 'up' softer, or the vehicle shakes where two parts meet.
        for (int round = 0; round < 4; round++)
        {
            List<Vector3> old = new List<Vector3>(ups);
            for (int i = 1; i + 1 < ups.Count; i++) ups[i] = Vector3.ProjectOnPlane(old[i - 1] + old[i] * 2f + old[i + 1], aheads[i]).normalized;
        }
    }

    // Does this spot touch the road? The front door is open: there you drive onto it.
    public bool Touches(Vector3 spot)
    {
        for (int i = 0; i < spots.Count; i++)
        {
            Vector3 to = spot - spots[i];
            if (to.sqrMagnitude > 42f || Mathf.Abs(Vector3.Dot(to, aheads[i])) > 1.1f) continue;
            float x = Mathf.Abs(Vector3.Dot(to, Vector3.Cross(ups[i], aheads[i]))), y = Vector3.Dot(to, ups[i]);
            if (x > 5.6f || y < -2.6f || y > 1.5f || (i < 6 && x < HalfWide + 0.5f)) continue;
            return true;
        }
        return false;
    }

    // Is the road here, so low that you cannot drive under it? (y does not matter)
    public bool Above(Vector3 spot)
    {
        for (int i = 0; i < spots.Count; i++)
        {
            if (spots[i].y > 3.4f) continue;
            Vector3 to = spot - spots[i], ahead = new Vector3(aheads[i].x, 0f, aheads[i].z).normalized;
            to.y = 0f;
            if (to.sqrMagnitude < 60f && Mathf.Abs(Vector3.Dot(to, ahead)) < 1.6f && Mathf.Abs(to.x * ahead.z - to.z * ahead.x) < 6.9f) return true;
        }
        return false;
    }

    // The robots want to know: where can I pass it on the left, and where on the right?
    public float passLeft, passRight;
    public readonly List<Vector3> legs = new List<Vector3>();
    void FindSides(Route route)
    {
        passLeft = 99f; passRight = -99f;
        int hint = Mathf.RoundToInt(distance / Route.Step);
        foreach (Vector3 one in spots)
        {
            if (one.y > 3.4f) continue;
            route.Find(one, ref hint, out float here);
            passLeft = Mathf.Min(passLeft, here - 7.4f);
            passRight = Mathf.Max(passRight, here + 7.4f);
        }
    }

    public static float Need(Kind kind) { return kind == Kind.Loop ? 60f : kind == Kind.Spiral ? 100f : 150f; }

    // Where am I after so many metres on the road?
    public void At(float metres, out Vector3 spot, out Vector3 ahead, out Vector3 up)
    {
        int low = 0, high = along.Count - 1;
        while (high - low > 1) { int middle = (low + high) / 2; if (along[middle] <= metres) low = middle; else high = middle; }
        float t = Mathf.InverseLerp(along[low], along[high], metres);
        spot = Vector3.Lerp(spots[low], spots[high], t);
        ahead = Vector3.Slerp(aheads[low], aheads[high], t).normalized;
        up = Vector3.Slerp(ups[low], ups[high], t).normalized;
    }

    // The road itself: dark blue ice, two bright pipes at the sides, white ribs under it, and legs in the water.
    public Mesh Draw()
    {
        Shape clay = new Shape();
        Vector2[] top = { new Vector2(-5.3f, 1.25f), new Vector2(-4.75f, 0.5f), new Vector2(-3.7f, 0.08f), new Vector2(0f, 0f), new Vector2(3.7f, 0.08f), new Vector2(4.75f, 0.5f), new Vector2(5.3f, 1.25f) };
        Vector3 P(int i, float x, float y) { return spots[i] + Vector3.Cross(ups[i], aheads[i]) * x + ups[i] * y; }
        for (int i = 0; i + 1 < spots.Count; i++)
        {
            bool stripe = i / 4 % 2 == 0;
            for (int k = 0; k + 1 < top.Length; k++)
            {
                bool lip = k == 0 || k == top.Length - 2;
                clay.Paint(lip ? stripe ? new Color(0.95f, 0.40f, 0.06f) : new Color(0.88f, 0.92f, 0.96f) : new Color(0.05f, 0.17f, 0.30f), 0.85f);
                clay.Quad(P(i, top[k].x, top[k].y), P(i + 1, top[k].x, top[k].y), P(i + 1, top[k + 1].x, top[k + 1].y), P(i, top[k + 1].x, top[k + 1].y));
                clay.Paint(new Color(0.80f, 0.85f, 0.90f), 0.6f, 0f, 0f, 0.3f);
                clay.Quad(P(i, top[k + 1].x, top[k + 1].y - 0.35f), P(i + 1, top[k + 1].x, top[k + 1].y - 0.35f), P(i + 1, top[k].x, top[k].y - 0.35f), P(i, top[k].x, top[k].y - 0.35f));
            }
            if (i % 9 < 2) // arrows that show the way
            {
                clay.Paint(new Color(0.15f, 0.8f, 1f), 0.3f, 0f, 1.8f);
                float q = i % 9 == 0 ? 0f : 0f;
                if (i % 9 == 0 && i + 3 < spots.Count)
                {
                    clay.Quad(P(i, -1.7f, 0.09f + q), P(i + 1, -1.7f, 0.09f), P(i + 3, 0f, 0.06f), P(i + 2, 0f, 0.06f));
                    clay.Quad(P(i + 2, 0f, 0.06f), P(i + 3, 0f, 0.06f), P(i + 1, 1.7f, 0.09f), P(i, 1.7f, 0.09f));
                }
            }
            clay.Paint(new Color(0.3f, 0.85f, 1f), 0.4f, 0f, 1.9f);
            clay.Bar(P(i, -5.35f, 1.3f), P(i + 1, -5.35f, 1.3f), 0.15f, 0.15f, 6, false); clay.Bar(P(i, 5.35f, 1.3f), P(i + 1, 5.35f, 1.3f), 0.15f, 0.15f, 6, false);
            if (i % 6 == 0)
            {
                clay.Paint(new Color(0.85f, 0.89f, 0.93f), 0.7f, 0f, 0f, 0.4f);
                for (int k = 0; k + 1 < top.Length; k++) clay.Bar(P(i, top[k].x, top[k].y - 0.5f), P(i, top[k + 1].x, top[k + 1].y - 0.5f), 0.24f, 0.24f, 6);
            }
            if (i % 12 == 0 && spots[i].y > 3f && ups[i].y > 0.35f)
            {
                bool free = true; // is there another piece of road under this one?
                foreach (Vector3 one in spots) if (one.y < spots[i].y - 4f && new Vector2(one.x - spots[i].x, one.z - spots[i].z).magnitude < 7f) free = false;
                if (!free) continue;
                clay.Paint(new Color(0.85f, 0.89f, 0.93f), 0.7f, 0f, 0f, 0.4f);
                Vector3 foot = spots[i]; foot.y = -3f;
                clay.Bar(P(i, 0f, -0.4f), foot, 0.45f, 0.75f, 9);
                legs.Add(new Vector3(foot.x, 0f, foot.z));
            }
        }
        return clay.ToMesh("Sky Road");
    }
}
