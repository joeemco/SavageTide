using System.Collections.Generic;
using UnityEngine;

// The route of a race. It is a line of points in the middle of the water, one point every 5 metres.
// The same number (seed) always makes the same route, so every division has its own map.
public class Route
{
    public const float Step = 5f;
    public const float StartLine = 70f; // the racers wait here
    public List<Vector3> points = new List<Vector3>();
    public List<Vector3> rights = new List<Vector3>();
    public List<float> widths = new List<float>();
    public List<float> bends = new List<float>(); // degrees per point. 0 = straight on
    public List<float> stunts = new List<float>();   // here the water is straight, so there can be a road in the sky
    public List<Place> places;
    public List<float> starts = new List<float>(); // where every place starts

    public float Length { get { return (points.Count - 1) * Step; } }
    public float FinishLine { get { return Length - 230f; } }

    public Route(int seed, List<Place> places, float wildness, bool stuntRoads = false)
    {
        this.places = places;
        System.Random dice = new System.Random(seed);
        float Roll(float from, float to) { return Mathf.Lerp(from, to, (float)dice.NextDouble()); }

        float total = 0f;
        foreach (Place place in places) { starts.Add(total); total += place.length; }

        // First we decide where to turn. We never turn back, so the route can not cross itself.
        List<float> headings = new List<float>();
        float heading = 0f, made = 0f;
        bool toTheRight = dice.Next(2) == 0;
        void Straight(float metres) { for (float m = 0; m < metres; m += Step) { headings.Add(heading); made += Step; } }
        void Bend(float to, float radius)
        {
            float from = heading;
            int steps = Mathf.Max(6, Mathf.CeilToInt(Mathf.Abs(to - from) * Mathf.Deg2Rad * radius * 1.5f / Step));
            for (int i = 1; i <= steps; i++) { headings.Add(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, i / (float)steps))); made += Step; }
            heading = to;
        }
        Straight(260f);
        float nextStunt = 360f;
        while (made < total - 420f)
        {
            int now = PlaceNumber(made);
            float left = starts[now] + places[now].length - made;
            if (stuntRoads && made > nextStunt && places[now].kind != PlaceKind.IceCave && left > 260f && made < total - 800f)
            {
                stunts.Add(made + 25f);
                nextStunt = made + 880f;
                Straight(205f);
            }
            float to = (toTheRight ? 1f : -1f) * Roll(16f, 34f + 30f * wildness);
            Bend(to, Roll(105f, 150f) - 30f * wildness);
            Straight(Roll(25f, 120f));
            toTheRight = !toTheRight;
        }
        Bend(0f, 170f); // the last part is straight, so everybody can see the finish
        while (made < total) Straight(Step);

        Vector3 place2 = Vector3.zero;
        for (int i = 0; i < headings.Count; i++)
        {
            Vector3 ahead = Quaternion.Euler(0f, headings[i], 0f) * Vector3.forward;
            points.Add(place2);
            rights.Add(new Vector3(ahead.z, 0f, -ahead.x));
            bends.Add(i > 0 ? headings[i] - headings[i - 1] : 0f);
            place2 += ahead * Step;
        }
        for (int i = 0; i < points.Count; i++) widths.Add(Blend(i * Step, 60f, place => place.halfWidth));
    }

    // Which place are we in?
    // Is there a road in the sky here? Then we do not put other big things on this spot.
    public bool HasStunt(float distance)
    {
        foreach (float one in stunts) if (distance > one - 30f && distance < one + 185f) return true;
        return false;
    }

    public int PlaceNumber(float distance)
    {
        for (int i = places.Count - 1; i > 0; i--) if (distance >= starts[i]) return i;
        return 0;
    }

    // Takes a number from the places, and goes slowly from one place to the next.
    public float Blend(float distance, float over, System.Func<Place, float> what)
    {
        Mix(distance, over, out Place a, out Place b, out float t);
        return Mathf.Lerp(what(a), what(b), t);
    }

    public void Mix(float distance, float over, out Place a, out Place b, out float t)
    {
        int now = PlaceNumber(distance);
        a = b = places[now];
        t = 0f;
        if (now + 1 < places.Count && starts[now + 1] - distance < over * 0.5f)
        {
            b = places[now + 1];
            t = Mathf.SmoothStep(0f, 1f, 0.5f - (starts[now + 1] - distance) / over);
        }
        else if (now > 0 && distance - starts[now] < over * 0.5f)
        {
            a = places[now - 1];
            t = Mathf.SmoothStep(0f, 1f, 0.5f + (distance - starts[now]) / over);
        }
    }

    public float Rough(float distance) { return Blend(distance, 60f, place => place.rough); }

    void Split(float distance, out int i, out float part)
    {
        float number = Mathf.Clamp(distance / Step, 0f, points.Count - 1.001f);
        i = (int)number;
        part = number - i;
    }

    public Vector3 At(float distance, float side = 0f)
    {
        Split(distance, out int i, out float part);
        return Vector3.Lerp(points[i], points[i + 1], part) + Right(distance) * side;
    }

    public Vector3 Right(float distance)
    {
        Split(distance, out int i, out float part);
        return Vector3.Lerp(rights[i], rights[i + 1], part).normalized;
    }

    public Vector3 Ahead(float distance) { Vector3 right = Right(distance); return new Vector3(-right.z, 0f, right.x); }

    public float Width(float distance)
    {
        Split(distance, out int i, out float part);
        return Mathf.Lerp(widths[i], widths[i + 1], part);
    }

    // How sharp is the bend between here and there?
    public float BendAhead(float from, float to)
    {
        float sum = 0f;
        for (int i = Mathf.Clamp((int)(from / Step), 0, bends.Count - 1); i <= Mathf.Clamp((int)(to / Step), 0, bends.Count - 1); i++) sum += bends[i];
        return sum;
    }

    // Where on the route is this spot? We remember the last answer (hint), then we only have to look close to it.
    public float Find(Vector3 spot, ref int hint, out float side)
    {
        int best = hint;
        float nearest = float.MaxValue;
        for (int i = Mathf.Max(0, hint - 8); i <= Mathf.Min(points.Count - 1, hint + 12); i++)
        {
            float far = new Vector2(points[i].x - spot.x, points[i].z - spot.z).sqrMagnitude;
            if (far < nearest) { nearest = far; best = i; }
        }
        hint = best;
        Vector3 to = spot - points[best];
        Vector3 right = rights[best], ahead = new Vector3(-right.z, 0f, right.x);
        float distance = best * Step + Vector3.Dot(to, ahead);
        side = Vector3.Dot(spot - At(distance), Right(distance));
        return distance;
    }

    // How far is this spot from the water of the race? Less than 0 = it is in the water. We use this when we make the land.
    public float FromWater(float x, float z, out int nearestPoint)
    {
        float best = float.MaxValue;
        nearestPoint = 0;
        for (int i = 0; i < points.Count; i += 2)
        {
            float dx = points[i].x - x, dz = points[i].z - z;
            float far = dx * dx + dz * dz;
            if (far < best) { best = far; nearestPoint = i; }
        }
        // Now we know the closest point. Look between it and the point next to it, that is more exact.
        Vector3 to = new Vector3(x, 0f, z) - points[nearestPoint];
        Vector3 right = rights[nearestPoint];
        float along = Mathf.Clamp(-to.x * right.z + to.z * right.x, -Step, Step);
        float across = Mathf.Sqrt(Mathf.Max(0f, to.sqrMagnitude - along * along));
        return across - widths[nearestPoint];
    }
}
