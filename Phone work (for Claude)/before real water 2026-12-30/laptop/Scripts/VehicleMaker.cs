using System.Collections.Generic;
using UnityEngine;

// Builds the water vehicles: a long boat with a tall, sharp nose, and the yeti sits at the back.
// There are 4 shapes. The colours come from the text file Vehicles.
public static class VehicleMaker
{
    static readonly Dictionary<int, Mesh> made = new Dictionary<int, Mesh>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { made.Clear(); }

    // Where the rider sits, where his feet stand and where his hands hold on.
    public static readonly Vector3 Seat = new Vector3(0f, 0.86f, -1.06f), Foot = new Vector3(0.39f, 0.53f, -0.80f), Grip = new Vector3(0.42f, 1.41f, -0.43f);

    static readonly Color Paint1 = new Color(1f, 1f, 1f, 0f), Paint2 = new Color(1f, 1f, 1f, 0.5f), Black = new Color(0.035f, 0.04f, 0.05f), Metal = new Color(0.55f, 0.58f, 0.62f), White = new Color(0.88f, 0.90f, 0.92f), Glass = new Color(0.05f, 0.09f, 0.14f);

    // One vehicle is made of slices, from the back to the front. This is one slice.
    struct Slice
    {
        public float z, wide, top, low;
        public Slice(float z, float wide, float top, float low) { this.z = z; this.wide = wide; this.top = top; this.low = low; }
    }

    public static Mesh Get(int shape)
    {
        if (made.TryGetValue(shape, out Mesh mesh) && mesh != null) return mesh;
        Shape clay = new Shape();
        float longer = 1f, wider = 1f, taller = 1f, sharp = 1f;
        if (shape == 1) { longer = 1.12f; wider = 0.9f; taller = 0.92f; sharp = 1.25f; }
        if (shape == 2) { longer = 1f; wider = 0.82f; taller = 1.02f; sharp = 1.1f; }
        if (shape == 3) { longer = 1.06f; wider = 1.16f; taller = 1.08f; sharp = 0.8f; }

        Slice[] boat =
        {
            new Slice(-1.75f, 0.46f * wider, 0.46f, -0.24f), new Slice(-1.3f, 0.60f * wider, 0.46f, -0.32f), new Slice(-0.4f, 0.67f * wider, 0.48f, -0.35f),
            new Slice(0.6f * longer, 0.64f * wider, 0.54f, -0.31f), new Slice(1.5f * longer, 0.50f * wider, 0.58f, -0.17f), new Slice(2.2f * longer, 0.31f * wider, 0.55f, 0.04f),
            new Slice(2.75f * longer, 0.13f * wider, 0.49f, 0.24f), new Slice(3.0f * longer, 0.015f, 0.44f, 0.40f)
        };
        Slice[] shell =
        {
            new Slice(-0.10f, 0.40f * wider, 1.06f * taller, 0.40f), new Slice(0.12f, 0.55f * wider, 1.26f * taller, 0.40f), new Slice(0.55f, 0.61f * wider, 1.30f * taller, 0.40f),
            new Slice(1.05f * longer, 0.57f * wider, 1.17f * taller, 0.42f), new Slice(1.6f * longer, 0.45f * wider, 0.96f * Mathf.Lerp(1f, taller, 0.6f), 0.44f), new Slice(2.15f * longer, 0.29f * wider, 0.76f, 0.44f),
            new Slice(2.65f * longer, 0.14f * wider, 0.58f, 0.42f), new Slice(2.98f * longer, 0.02f, 0.46f, 0.42f)
        };
        Boat(clay, boat, 0f);
        Shell(clay, shell, sharp);
        Stripes(clay, shell, sharp, shape);
        Back(clay, shape, wider);
        Extras(clay, shape, wider, longer, boat);
        mesh = clay.ToMesh("Vehicle " + shape);
        made[shape] = mesh;
        return mesh;
    }

    // The lower part that swims.
    static void Boat(Shape clay, Slice[] slices, float x)
    {
        List<Vector3[]> deck = new List<Vector3[]>(), bottom = new List<Vector3[]>();
        foreach (Slice s in slices)
        {
            float w = s.wide, side = Mathf.Lerp(s.low, s.top, 0.55f);
            Vector3 P(float a, float b) { return new Vector3(x + a, b, s.z); }
            deck.Add(new[] { P(-w, side), P(-w * 1.03f, side + 0.06f), P(-w * 0.9f, s.top - 0.03f), P(-w * 0.8f, s.top), P(w * 0.8f, s.top), P(w * 0.9f, s.top - 0.03f), P(w * 1.03f, side + 0.06f), P(w, side) });
            bottom.Add(new[] { P(w, side), P(w * 0.96f, side - 0.07f), P(w * 0.78f, Mathf.Lerp(side, s.low, 0.6f)), P(w * 0.38f, Mathf.Lerp(side, s.low, 0.84f)), P(0f, s.low), P(-w * 0.38f, Mathf.Lerp(side, s.low, 0.84f)), P(-w * 0.78f, Mathf.Lerp(side, s.low, 0.6f)), P(-w * 0.96f, side - 0.07f), P(-w, side) });
        }
        clay.Paint(Paint2, 0.75f); clay.Skin(deck, false, false);
        clay.Paint(Paint1, 0.85f); clay.Skin(bottom, false, false);
        Slice first = slices[0];
        clay.Paint(Black, 0.4f);
        Vector3 middle = new Vector3(x, Mathf.Lerp(first.low, first.top, 0.5f), first.z);
        for (int i = 0; i + 1 < deck[0].Length; i++) clay.Triangle(middle, deck[0][i], deck[0][i + 1]);
        for (int i = 0; i + 1 < bottom[0].Length; i++) clay.Triangle(middle, bottom[0][i], bottom[0][i + 1]);
        clay.Paint(Black, 0.6f);
        for (int i = 0; i + 1 < slices.Length; i++)
            foreach (int hand in new[] { -1, 1 })
            {
                Slice a = slices[i], b = slices[i + 1];
                clay.Bar(new Vector3(x + hand * a.wide, Mathf.Lerp(a.low, a.top, 0.55f), a.z), new Vector3(x + hand * b.wide, Mathf.Lerp(b.low, b.top, 0.55f), b.z), 0.04f, 0.04f, 6, false);
            }
    }

    // A spot on the big nose. around: -1 = left side, 0 = on top, 1 = right side.
    static Vector3 On(Slice[] slices, float sharp, float z, float around, float above = 0f)
    {
        int i = 0;
        while (i < slices.Length - 2 && slices[i + 1].z < z) i++;
        Slice a = slices[i], b = slices[i + 1], before = slices[Mathf.Max(0, i - 1)], after = slices[Mathf.Min(slices.Length - 1, i + 2)];
        float t = Mathf.InverseLerp(a.z, b.z, z);
        float Smooth(float p0, float p1, float p2, float p3) { return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t); }
        float wide = Smooth(before.wide, a.wide, b.wide, after.wide) + above, top = Smooth(before.top, a.top, b.top, after.top) + above, low = Mathf.Lerp(a.low, b.low, t);
        float angle = around * Mathf.PI * 0.5f, up = Mathf.Cos(angle), out1 = Mathf.Sin(angle);
        float shape = Mathf.Pow(Mathf.Max(0f, up), 0.72f / sharp * 1.05f);
        return new Vector3(Mathf.Sign(out1) * Mathf.Pow(Mathf.Abs(out1), 0.86f) * Mathf.Max(0.004f, wide), Mathf.Lerp(low, top, shape), z);
    }

    static void Shell(Shape clay, Slice[] slices, float sharp)
    {
        List<Vector3[]> rings = new List<Vector3[]>();
        const int around = 21;
        float from = slices[0].z, to = slices[slices.Length - 1].z;
        for (int r = 0; r <= 22; r++)
        {
            float z = Mathf.Lerp(from, to, r / 22f);
            Vector3[] ring = new Vector3[around];
            for (int i = 0; i < around; i++) ring[i] = On(slices, sharp, z, i / (around - 1f) * 2f - 1f);
            rings.Add(ring);
        }
        clay.Paint(Paint1, 0.95f);
        clay.Skin(rings, false, false);
        clay.Paint(Black, 0.3f); // the back of the nose, with the dashboard
        Vector3 middle = new Vector3(0f, 0.6f, from);
        for (int i = 0; i + 1 < around; i++) clay.Triangle(middle, rings[0][i], rings[0][i + 1]);
        clay.Paint(new Color(0.2f, 0.85f, 1f), 0f, 0f, 1.8f);
        clay.Box(new Vector3(0f, 0.88f, from - 0.012f), new Vector3(0.2f, 0.09f, 0.02f)); // a little screen
    }

    // A painted line that lies on the nose.
    static void Line(Shape clay, Slice[] slices, float sharp, float z1, float a1, float z2, float a2, float thick1, float thick2, float bend = 0f, float above = 0.012f)
    {
        const int steps = 10;
        for (int hand = -1; hand <= 1; hand += 2)
        {
            int first = clay.spots.Count;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, z = Mathf.Lerp(z1, z2, t), a = Mathf.Lerp(a1, a2, t) + Mathf.Sin(t * Mathf.PI) * bend, thick = Mathf.Lerp(thick1, thick2, t);
                Vector3 up = On(slices, sharp, z, hand * Mathf.Max(0.001f, a - thick), above), down = On(slices, sharp, z, hand * (a + thick), above);
                Vector3 normal = new Vector3(hand * Mathf.Sin(a * 1.4f), Mathf.Cos(a * 1.4f), 0.25f);
                clay.Add(up, normal); clay.Add(down, normal);
            }
            for (int i = 0; i < steps; i++)
            {
                int k = first + i * 2;
                bool turn = (z2 > z1) == (hand > 0);
                if (turn) clay.corners.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); else clay.corners.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }
        }
    }

    static void Stripes(Shape clay, Slice[] s, float sharp, int shape)
    {
        float end = s[s.Length - 1].z;
        clay.Paint(Glass, 1f, 0f, 0f, 0.3f); // a dark window
        Line(clay, s, sharp, 0.18f, 0.20f, end * 0.42f, 0.10f, 0.17f, 0.02f, 0.02f, 0.02f);
        if (shape == 0)
        {
            clay.Paint(Paint2, 0.8f); // long claws
            Line(clay, s, sharp, 0.0f, 0.62f, end * 0.74f, 0.34f, 0.10f, 0.004f, -0.1f); Line(clay, s, sharp, 0.1f, 0.84f, end * 0.62f, 0.62f, 0.05f, 0.004f, -0.05f);
            clay.Paint(White, 0.8f); Line(clay, s, sharp, 0.25f, 0.48f, end * 0.66f, 0.22f, 0.035f, 0.002f, -0.08f, 0.016f);
        }
        else if (shape == 1)
        {
            clay.Paint(White, 0.8f); Line(clay, s, sharp, -0.05f, 0.9f, end * 0.93f, 0.95f, 0.09f, 0.12f, 0f); // a white belly, like a shark
            clay.Paint(Paint2, 0.8f); for (int i = 0; i < 4; i++) Line(clay, s, sharp, 0.35f + i * 0.17f, 0.42f, 0.22f + i * 0.17f, 0.76f, 0.012f, 0.012f, 0f, 0.016f); // gills
            clay.Paint(new Color(1f, 0.25f, 0.1f), 0.4f, 0f, 1.4f); Line(clay, s, sharp, end * 0.62f, 0.5f, end * 0.7f, 0.42f, 0.05f, 0.01f, 0.03f, 0.018f); // the eye
        }
        else if (shape == 2)
        {
            clay.Paint(Paint2, 0.8f); // lightning
            Line(clay, s, sharp, 0f, 0.45f, end * 0.3f, 0.72f, 0.06f, 0.05f); Line(clay, s, sharp, end * 0.26f, 0.5f, end * 0.52f, 0.7f, 0.05f, 0.04f); Line(clay, s, sharp, end * 0.47f, 0.48f, end * 0.8f, 0.62f, 0.045f, 0.003f);
            clay.Paint(White, 0.8f); Line(clay, s, sharp, 0.05f, 0.9f, end * 0.85f, 0.88f, 0.03f, 0.03f, 0f, 0.014f);
        }
        else
        {
            clay.Paint(Paint2, 0.4f, 0f, 0f); Line(clay, s, sharp, 0f, 0.5f, end * 0.86f, 0.42f, 0.02f, 0.01f, 0.05f); Line(clay, s, sharp, 0.1f, 0.78f, end * 0.8f, 0.72f, 0.02f, 0.01f, 0.03f);
            clay.Paint(new Color(0.16f, 0.78f, 1f), 0f, 0f, 2.6f); Line(clay, s, sharp, 0.2f, 0.63f, end * 0.72f, 0.56f, 0.014f, 0.004f, 0.04f, 0.018f); // a line of light
        }
        clay.Paint(Black, 0.5f); // holes for the air of the engine
        for (int i = 0; i < 4; i++) Line(clay, s, sharp, 0.02f + i * 0.11f, 0.93f, 0.09f + i * 0.11f, 0.74f, 0.008f, 0.008f, 0f, 0.02f);
        clay.Paint(new Color(0.85f, 0.96f, 1f), 0.6f, 0f, 2.6f); Line(clay, s, sharp, end * 0.70f, 0.72f, end * 0.80f, 0.62f, 0.05f, 0.02f, 0f, 0.02f); // lamps
    }

    static Vector3[] Round(float z, float x, float wide, float low, float top, int count = 12)
    {
        Vector3[] ring = new Vector3[count];
        for (int i = 0; i < count; i++) { float a = i * 2f * Mathf.PI / count; ring[i] = new Vector3(x + Mathf.Sin(a) * wide, Mathf.Lerp(low, top, 0.5f + 0.5f * Mathf.Cos(a)), z); }
        return ring;
    }

    // The seat, the handlebar and the engine
    static void Back(Shape clay, int shape, float wider)
    {
        clay.Paint(Black, 0.35f);
        clay.Skin(new List<Vector3[]> { Round(-1.62f, 0f, 0.13f, 0.4f, 0.80f), Round(-1.5f, 0f, 0.23f, 0.38f, 0.90f), Round(-1.25f, 0f, 0.27f, 0.38f, 0.82f), Round(-0.95f, 0f, 0.19f, 0.38f, 0.79f), Round(-0.72f, 0f, 0.13f, 0.4f, 0.78f), Round(-0.4f, 0f, 0.12f, 0.4f, 0.80f), Round(-0.05f, 0f, 0.15f, 0.42f, 0.86f) }, true, true);
        clay.Paint(Paint1, 0.8f);
        clay.Skin(new List<Vector3[]> { Round(-1.78f, 0f, 0.1f, 0.45f, 0.74f), Round(-1.6f, 0f, 0.2f, 0.42f, 0.84f), Round(-1.52f, 0f, 0.2f, 0.42f, 0.86f) }, true, true);
        clay.Paint(Black, 0.5f); clay.Bar(new Vector3(0f, 0.84f, -0.10f), new Vector3(0f, 1.20f, -0.34f), 0.06f, 0.05f, 8);
        foreach (int hand in new[] { -1, 1 })
        {
            clay.Paint(Metal, 0.8f, 0f, 0f, 0.8f); clay.Bar(new Vector3(0f, 1.20f, -0.34f), new Vector3(hand * 0.24f, 1.25f, -0.34f), 0.03f, 0.03f, 7);
            clay.Paint(Black, 0.3f); clay.Bar(new Vector3(hand * 0.24f, 1.25f, -0.34f), new Vector3(hand * 0.52f, 1.24f, -0.40f), 0.043f, 0.043f, 8);
            clay.Paint(Black, 0.2f); clay.Box(new Vector3(hand * 0.44f * Mathf.Min(1f, wider), 0.49f, -0.85f), new Vector3(0.22f, 0.03f, 1f));
            clay.Paint(Paint1, 0.85f); clay.Bar(new Vector3(hand * (0.59f * wider + 0.03f), 0.46f, -1.6f), new Vector3(hand * (0.64f * wider + 0.03f), 0.49f, -0.1f), 0.045f, 0.07f, 8);
        }
        int pipes = shape == 3 ? 2 : 1;
        for (int p = 0; p < pipes; p++)
        {
            float x = pipes == 1 ? 0f : (p * 2 - 1) * 0.3f, y = 0.16f;
            clay.Paint(Metal, 0.8f, 0f, 0f, 0.9f);
            clay.Bar(new Vector3(x, y, -1.6f), new Vector3(x, y, -2.15f), 0.18f, 0.15f, 14);
            for (int i = 0; i < 4; i++) clay.Bar(new Vector3(x, y, -1.76f - i * 0.1f), new Vector3(x, y, -1.81f - i * 0.1f), 0.24f, 0.24f, 14);
            clay.Paint(new Color(0.25f, 0.8f, 1f), 0f, 0f, 2f); clay.Bar(new Vector3(x, y, -2.151f), new Vector3(x, y, -2.16f), 0.12f, 0.12f, 12);
        }
    }

    // A flat wing or fin with 4 corners. You can see it from both sides.
    static void Plate(Shape clay, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float thick)
    {
        Vector3 up = Vector3.Cross(b - a, c - a).normalized * thick * 0.5f;
        clay.Quad(a + up, b + up, c + up, d + up); clay.Quad(d - up, c - up, b - up, a - up);
        clay.Quad(a - up, b - up, b + up, a + up); clay.Quad(b - up, c - up, c + up, b + up); clay.Quad(c - up, d - up, d + up, c + up); clay.Quad(d - up, a - up, a + up, d + up);
    }

    static void Extras(Shape clay, int shape, float wider, float longer, Slice[] boat)
    {
        foreach (int hand in new[] { -1, 1 })
        {
            Vector3 V(float x, float y, float z) { return new Vector3(hand * x, y, z); }
            if (shape == 0)
            {
                clay.Paint(Paint1, 0.85f); Plate(clay, V(0.6f, 0.2f, 1.1f), V(0.92f, 0.02f, 0.4f), V(0.92f, 0.02f, 0.05f), V(0.64f, 0.2f, 0.2f), 0.05f); // little wings at the side
            }
            if (shape == 1)
            {
                clay.Paint(Paint1, 0.85f); Plate(clay, V(0.5f, 0.24f, 0.9f), V(1.12f, 0.0f, -0.1f), V(1.08f, 0.0f, -0.4f), V(0.56f, 0.24f, 0.1f), 0.06f); // the fins of a shark
                clay.Paint(Paint2, 0.8f); Plate(clay, V(0.38f, 0.5f, -1.35f), V(0.62f, 1.12f, -2.0f), V(0.58f, 1.1f, -2.2f), V(0.36f, 0.5f, -1.75f), 0.05f);
            }
            if (shape == 2)
            {
                Slice[] thin = new Slice[boat.Length]; // two extra boats, left and right
                for (int i = 0; i < boat.Length; i++) thin[i] = new Slice(boat[i].z * 0.62f - 0.5f, boat[i].wide * 0.36f, 0.24f, Mathf.Lerp(-0.30f, 0.16f, Mathf.InverseLerp(3f, boat.Length - 1f, i)));
                Boat(clay, thin, hand * 1.02f);
                clay.Paint(Paint1, 0.85f);
                Plate(clay, V(0.5f, 0.36f, 0.75f), V(1.02f, 0.2f, 0.45f), V(1.02f, 0.2f, 0.1f), V(0.5f, 0.36f, 0.3f), 0.07f); Plate(clay, V(0.5f, 0.3f, -0.9f), V(1.02f, 0.2f, -1.0f), V(1.02f, 0.2f, -1.4f), V(0.5f, 0.3f, -1.4f), 0.07f);
                clay.Bar(V(0.34f, 0.5f, -1.5f), V(0.5f, 1.2f, -1.95f), 0.05f, 0.04f, 6);
                clay.Paint(Paint2, 0.85f); Plate(clay, V(0f, 1.24f, -1.75f), V(0.72f, 1.2f, -1.85f), V(0.72f, 1.2f, -2.15f), V(0f, 1.24f, -2.12f), 0.05f); // the wing at the back
            }
            if (shape == 3)
            {
                clay.Paint(Paint1, 0.8f); // thick plates
                Plate(clay, V(0.74f, 0.66f, 1.3f), V(0.92f, 0.16f, 0.9f), V(0.95f, 0.12f, -0.3f), V(0.80f, 0.68f, -0.1f), 0.09f); Plate(clay, V(0.76f, 0.62f, -0.4f), V(0.96f, 0.1f, -0.5f), V(0.86f, 0.1f, -1.8f), V(0.68f, 0.66f, -1.75f), 0.09f);
                clay.Paint(new Color(0.16f, 0.78f, 1f), 0f, 0f, 2.6f);
                clay.Bar(V(0.92f, 0.42f, 1.0f), V(0.955f, 0.4f, -0.2f), 0.022f, 0.022f, 6); clay.Bar(V(0.93f, 0.38f, -0.5f), V(0.84f, 0.4f, -1.72f), 0.022f, 0.022f, 6);
                clay.Paint(Metal, 0.8f, 0f, 0f, 0.8f); clay.Bar(V(0.3f, 0.6f, -1.55f), V(0.42f, 1.0f, -2.05f), 0.07f, 0.09f, 9);
            }
        }
    }
}
