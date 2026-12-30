using System.Collections.Generic;
using UnityEngine;

// Things on the water that do something with the racers.
public class Ramp { public float distance, side, turn; public Vector3 spot; public const float Long = 15f, Wide = 8.5f, High = 3.3f; }
public class SpeedPad { public Vector3 spot; public float distance, side; }
public class Coin { public Vector3 spot; public Transform model; public bool taken; public float distance; public SkyTrack sky; public float metres; }
public class Bay { public Vector3 middle; public float distance, size, rough; public int hand; } // round water next to the race, for the other yetis
public class Stage { public Vector3 spot; public Quaternion turn; public float distance; } // here the cheerleaders dance
public class Block { public Vector3 spot; public float size; public float distance, side; public bool lava, hot; } // lava = a fountain. It only hurts while it is hot

// Builds the whole map when a race starts: the water, the land, the fans' stands and all the things on the water.
// It does it in pieces of 100 metres. Unity then only draws the pieces that the camera sees.
public class MapMaker : MonoBehaviour
{
    [Header("The paints")]
    public Material water;
    public Material land;
    public Material things;
    public Material fans;
    public Material leaves;
    public Material flow;      // waterfalls and lava
    public Material pad;
    public GameObject coinModel;

    [Header("How much of everything?")]
    [Range(0f, 1f)] public float fansInStand = 0.85f;
    public float fanSpace = 1.05f; // metres between two fans. Smaller = more fans, but slower

    public const float Piece = 100f;
    public Route route;
    public List<Ramp> ramps = new List<Ramp>();
    public List<SpeedPad> pads = new List<SpeedPad>();
    public List<Coin> coins = new List<Coin>();
    public List<Block> blocks = new List<Block>();
    public List<SkyTrack> skies = new List<SkyTrack>();
    public Material flags;
    public Material banner;    // the cloth with the face of Lofi
    public Material fire;
    public List<Stage> stages = new List<Stage>();
    public List<Bay> bays = new List<Bay>();
    public List<Vector3> standSpots = new List<Vector3>(); // the cheering sound comes from here
    public int fanCount;

    readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>();
    readonly Dictionary<string, Material> paints = new Dictionary<string, Material>();
    readonly Dictionary<int, FanCrowd> crowds = new Dictionary<int, FanCrowd>();
    System.Random dice;

    class FanCrowd { public List<Vector3> spots = new List<Vector3>(), who = new List<Vector3>(); public List<Vector2> corner = new List<Vector2>(); public List<int> corners = new List<int>(); }

    float Roll(float from, float to) { return Mathf.Lerp(from, to, (float)dice.NextDouble()); }

    public void Build(Route route, int seed, float difficulty)
    {
        this.route = route;
        dice = new System.Random(seed * 7 + 3);
        if (difficulty >= 0f) FindBays();
        MakeWater();
        MakeLand();
        for (int i = 0; i < route.places.Count; i++) Decorate(route.places[i], route.starts[i], route.starts[i] + route.places[i].length);
        if (difficulty >= 0f) MakeBuoys(); // less than 0 = only a nice view, for the menu
        if (difficulty >= 0f) MakeSkies(seed);
        if (difficulty >= 0f) MakeItems(difficulty);
        if (difficulty >= 0f) for (int i = 0; i < route.places.Count; i++) if (route.places[i].kind == PlaceKind.Volcano) LavaDanger(route.starts[i], route.starts[i] + route.places[i].length, difficulty);
        foreach (KeyValuePair<string, Shape> one in shapes) if (one.Value.corners.Count > 0) Show(one.Key, one.Value.ToMesh(one.Key), paints[one.Key], one.Value.corners.Count > 30);
        foreach (KeyValuePair<int, FanCrowd> one in crowds) ShowFans(one.Key, one.Value);
        shapes.Clear();
        crowds.Clear();
    }

    // Every piece of the map has one shape for every paint.
    Shape Get(Material paint, float distance)
    {
        string key = paint.name + " " + Mathf.FloorToInt(distance / Piece);
        if (!shapes.TryGetValue(key, out Shape shape)) { shapes[key] = shape = new Shape(); paints[key] = paint; }
        shape.at = Matrix4x4.identity;
        return shape;
    }

    // The same, but now (0, 0, 0) is a spot next to the route, z goes along the route and x to the right.
    Shape GetAt(Material paint, float distance, float side, float high = 0f, float turn = 0f, float size = 1f)
    {
        Shape shape = Get(paint, distance);
        shape.at = Matrix4x4.TRS(route.At(distance, side) + Vector3.up * high, Quaternion.LookRotation(route.Ahead(distance)) * Quaternion.Euler(0f, turn, 0f), Vector3.one * size);
        return shape;
    }

    GameObject Show(string name, Mesh mesh, Material paint, bool shadow)
    {
        GameObject thing = new GameObject(name);
        thing.transform.SetParent(transform, false);
        thing.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer picture = thing.AddComponent<MeshRenderer>();
        picture.sharedMaterial = paint;
        picture.shadowCastingMode = shadow && paint != water && paint != fans && paint != flow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        if (paint == water) thing.layer = 4; // the mirror camera does not look at the water itself
        return thing;
    }

    // ------------------------------------------------------------------ water

    void MakeWater()
    {
        const float step = 2.5f;
        float[] outside = { 1.5f, 4f, 9f, 17f, 26f, 36f, 47f, 60f, 82f, 120f, 185f, 270f };
        const int inside = 21;
        int columns = inside + outside.Length * 2;
        int rowsInPiece = Mathf.RoundToInt(Piece / step);
        int pieces = Mathf.CeilToInt(route.Length / Piece);
        for (int piece = 0; piece < pieces; piece++)
        {
            Shape shape = new Shape();
            List<Vector3> extra = new List<Vector3>(); // how rough, foam at the side, how shallow
            int rows = 0;
            for (int row = 0; row <= rowsInPiece; row++)
            {
                float distance = piece * Piece + row * step;
                if (distance > route.Length) break;
                rows++;
                float width = route.Width(distance), rough = route.Rough(distance);
                route.Mix(distance, 60f, out Place a, out Place b, out float t);
                Vector3 middle = route.At(distance), right = route.Right(distance);
                shape.colour = Color.Lerp(a.water, b.water, t);
                for (int c = 0; c < columns; c++)
                {
                    float side;
                    if (c < outside.Length) side = -width - outside[outside.Length - 1 - c];
                    else if (c < outside.Length + inside) side = Mathf.Lerp(-width, width, (c - outside.Length) / (inside - 1f));
                    else side = width + outside[c - outside.Length - inside];
                    float over = Mathf.Abs(side) - width;
                    shape.Add(middle + right * side, Vector3.up);
                    extra.Add(new Vector3(over > 60f ? rough * 0.4f : rough, Mathf.Clamp01(1f - Mathf.Abs(over - 0.3f) / 2.4f), Mathf.Clamp01(1f + over / 6.5f) * (over > 12f ? 0f : 1f)));
                }
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int c = 0; c + 1 < columns; c++)
                {
                    int k = r * columns + c;
                    shape.corners.AddRange(new[] { k, k + columns, k + 1, k + 1, k + columns, k + columns + 1 });
                }
            if (rows < 2) continue;
            Mesh mesh = shape.ToMesh("Water " + piece);
            mesh.SetUVs(1, extra);
            Bounds box = mesh.bounds; box.Expand(new Vector3(0f, 8f, 0f)); mesh.bounds = box; // the waves go higher than the mesh
            Show(mesh.name, mesh, water, false);
        }

        // The big sea far away.
        Shape sea = new Shape { colour = route.places[0].water };
        Vector3 end = route.points[route.points.Count - 1];
        sea.Quad(new Vector3(-3000f, -3.4f, -2500f), new Vector3(-3000f, -3.4f, end.z + 2500f), new Vector3(3000f, -3.4f, end.z + 2500f), new Vector3(3000f, -3.4f, -2500f));
        Mesh far = sea.ToMesh("Far Sea");
        far.SetUVs(1, new List<Vector3> { Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero });
        Show("Far Sea", far, water, false);
    }

    // ------------------------------------------------------------------ land

    static float Noise(float x, float z, float size) { return Mathf.PerlinNoise(x / size + 500.3f, z / size + 700.7f); }
    static float Ridge(float x, float z, float size) { return 1f - Mathf.Abs(Noise(x, z, size) * 2f - 1f); } // sharp tops, like mountains
    static float Ramp01(float from, float to, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x)); }

    // How high is the land, 'far' metres away from the water?
    static float LandHeight(PlaceKind kind, float far, float x, float z)
    {
        if (far < -0.5f) return -3.5f;
        float small = Noise(x, z, 7f), middle = Noise(x, z, 24f), big = Ridge(x, z, 120f);
        switch (kind)
        {
            case PlaceKind.Arctic:
                float shelf = Mathf.Lerp(-3f, 1.2f + small * 1.6f, Ramp01(-0.4f, 0.9f, far)) + Ramp01(0f, 9f, far) * middle * 2.5f;
                shelf -= Ramp01(0.62f, 0.72f, Noise(x, z, 55f)) * 7f * Ramp01(1f, 5f, far) * (1f - Ramp01(45f, 75f, far)); // bays with water
                return shelf + Mathf.Pow(Ramp01(48f, 230f, far), 1.3f) * (28f + 105f * big * big);
            case PlaceKind.IceCave:
                return Mathf.Lerp(-3f, 2.4f + small * 2f, Ramp01(-0.4f, 1f, far)) + Ramp01(1.2f, 8.5f, far) * (15f + 7f * middle) + Ramp01(9f, 40f, far) * (14f + 26f * big);
            case PlaceKind.Jungle:
                return Mathf.Lerp(-3f, 0.5f + small * 1.1f, Ramp01(-0.4f, 1.6f, far)) + Ramp01(3f, 9f, far) * middle * 3f + Ramp01(10f, 24f, far) * Ramp01(0.32f, 0.6f, Noise(x, z, 60f)) * (18f + 12f * small) + Ramp01(40f, 200f, far) * 60f * big;
            case PlaceKind.Volcano:
                return Mathf.Lerp(-3f, 1.4f + small * 2.6f, Ramp01(-0.4f, 1f, far)) + Ramp01(1.5f, 12f, far) * (6f + 20f * Ridge(x, z, 46f) + 5f * small) + Ramp01(26f, 210f, far) * (25f + 85f * big);
            case PlaceKind.Desert:
                float wall = Ramp01(1.5f, 34f, far) * (24f + 26f * Noise(x, z, 70f)) + middle * 3f;
                float stairs = Mathf.Floor(wall / 6.5f) * 6.5f;
                return Mathf.Lerp(-3f, 1f + small, Ramp01(-0.4f, 1f, far)) + stairs + Ramp01(0.55f, 1f, (wall - stairs) / 6.5f) * 6.5f;
            case PlaceKind.StormSea:
                return -4f + Ramp01(6f, 14f, far) * Ramp01(0.66f, 0.82f, Noise(x, z, 38f)) * (22f + 14f * small);
            default:
                return -5f; // the stadium stands in the water
        }
    }

    static void LandPaint(PlaceKind kind, float high, float flat, float x, float z, out Color colour, out Vector4 made)
    {
        float n = Noise(x, z, 13f);
        made = new Vector4(0.15f, 0f, 0f, 0f);
        switch (kind)
        {
            case PlaceKind.Arctic:
                colour = Color.Lerp(new Color(0.36f, 0.63f, 0.80f), new Color(0.62f, 0.80f, 0.90f), n);
                made = new Vector4(0.75f, 1f, 0f, 0f);
                break;
            case PlaceKind.IceCave:
                colour = Color.Lerp(new Color(0.13f, 0.42f, 0.66f), new Color(0.42f, 0.74f, 0.90f), n);
                made = new Vector4(0.9f, 0.35f, 0.05f, 0f);
                break;
            case PlaceKind.Jungle:
                colour = Color.Lerp(new Color(0.30f, 0.28f, 0.22f), Color.Lerp(new Color(0.13f, 0.27f, 0.07f), new Color(0.25f, 0.37f, 0.12f), n), Mathf.InverseLerp(0.5f, 0.78f, flat));
                if (high < 1.1f) colour = new Color(0.55f, 0.47f, 0.31f);
                break;
            case PlaceKind.Volcano:
                colour = Color.Lerp(new Color(0.075f, 0.06f, 0.06f), new Color(0.19f, 0.15f, 0.14f), n);
                made = new Vector4(0.35f, 0f, 0f, 0f);
                break;
            case PlaceKind.Desert:
                float layer = Mathf.Repeat(high * 0.32f + n * 0.5f, 1f);
                colour = Color.Lerp(new Color(0.60f, 0.25f, 0.13f), new Color(0.83f, 0.51f, 0.29f), Mathf.Abs(layer * 2f - 1f));
                break;
            default:
                colour = Color.Lerp(new Color(0.16f, 0.18f, 0.19f), new Color(0.30f, 0.32f, 0.32f), n);
                made = new Vector4(0.5f, 0f, 0f, 0f);
                break;
        }
    }

    float LandAt(float x, float z, out PlaceKind kind)
    {
        float far = route.FromWater(x, z, out int nearest);
        route.Mix(nearest * Route.Step, 46f, out Place a, out Place b, out float t);
        kind = t < 0.5f ? a.kind : b.kind;
        float high = LandHeight(a.kind, far, x, z);
        if (t > 0f) high = Mathf.Lerp(high, LandHeight(b.kind, far, x, z), t);
        // In a bay we take the land away. The edge is not perfectly round, that looks more real.
        foreach (Bay bay in bays)
        {
            float dx = x - bay.middle.x, dz = z - bay.middle.z, from = Mathf.Sqrt(dx * dx + dz * dz) - bay.size - (Noise(x, z, 11f) - 0.5f) * 7f;
            if (from < 26f) high = Mathf.Lerp(-3.6f, high, Ramp01(0f, 26f, from));
        }
        // Behind the start and after the finish there is open water.
        return high;
    }

    // Looks for good places for the bays: not at a stand, not in the cave, not in the stadium.
    void FindBays()
    {
        int hand = dice.Next(2) * 2 - 1;
        for (float distance = 400f; distance < route.FinishLine - 500f; distance += 20f)
        {
            Place place = route.places[route.PlaceNumber(distance)];
            if (place.kind == PlaceKind.IceCave || place.kind == PlaceKind.Stadium || route.PlaceNumber(distance - 90f) != route.PlaceNumber(distance + 90f)) continue;
            if (route.HasStunt(distance - 60f) || route.HasStunt(distance + 60f) || route.HasStunt(distance)) continue;
            float size = Roll(25f, 30f), side = hand * (route.Width(distance) + size + 3f);
            Vector3 middle = route.At(distance, side);
            if (route.FromWater(middle.x, middle.z, out int _) < size) continue; // the race comes back here
            bays.Add(new Bay { middle = middle, distance = distance, size = size, rough = route.Rough(distance), hand = hand });
            hand = -hand;
            distance += 400f;
        }
    }

    // Is this spot in (or almost in) a bay? Then no tree, no rock and no stand here.
    public bool InBay(Vector3 spot, float extra)
    {
        foreach (Bay bay in bays) if (new Vector2(spot.x - bay.middle.x, spot.z - bay.middle.z).magnitude < bay.size + extra) return true;
        return false;
    }

    void MakeLand()
    {
        float[] outs = { -0.6f, 0.4f, 1.4f, 3f, 5f, 8f, 12f, 17f, 24f, 33f, 45f, 62f, 85f, 115f, 155f, 205f, 265f };
        int count = outs.Length, rows = route.points.Count;
        for (int hand = -1; hand <= 1; hand += 2)
        {
            Vector3[,] spots = new Vector3[rows, count];
            PlaceKind[,] kinds = new PlaceKind[rows, count];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < count; c++)
                {
                    Vector3 spot = route.points[r] + route.rights[r] * (hand * (route.widths[r] + outs[c]));
                    if (c > 3) { spot.x += (Noise(spot.x, spot.z, 9f) - 0.5f) * outs[c] * 0.22f; spot.z += (Noise(spot.z, spot.x, 9f) - 0.5f) * outs[c] * 0.22f; } // not so straight
                    spot.y = LandAt(spot.x, spot.z, out kinds[r, c]);
                    spots[r, c] = spot;
                }
            int perPiece = Mathf.RoundToInt(Piece / Route.Step);
            for (int from = 0; from < rows - 1; from += perPiece)
            {
                Shape shape = Get(land, from * Route.Step);
                int to = Mathf.Min(from + perPiece, rows - 1), first = shape.spots.Count;
                for (int r = from; r <= to; r++)
                    for (int c = 0; c < count; c++)
                    {
                        Vector3 along = spots[Mathf.Min(r + 1, rows - 1), c] - spots[Mathf.Max(r - 1, 0), c], across = spots[r, Mathf.Min(c + 1, count - 1)] - spots[r, Mathf.Max(c - 1, 0)];
                        Vector3 normal = Vector3.Cross(along, across).normalized;
                        if (normal.y < 0f) normal = -normal;
                        LandPaint(kinds[r, c], spots[r, c].y, normal.y, spots[r, c].x, spots[r, c].z, out shape.colour, out shape.made);
                        shape.Add(spots[r, c], normal);
                    }
                for (int r = 0; r < to - from; r++)
                    for (int c = 0; c + 1 < count; c++)
                    {
                        int k = first + r * count + c;
                        if (shape.spots[k].y < -2.5f && shape.spots[k + 1].y < -2.5f && shape.spots[k + count].y < -2.5f && shape.spots[k + count + 1].y < -2.5f) continue; // under water
                        if (hand > 0) shape.corners.AddRange(new[] { k, k + count, k + 1, k + 1, k + count, k + count + 1 });
                        else shape.corners.AddRange(new[] { k, k + 1, k + count, k + 1, k + count + 1, k + count });
                    }
            }
        }
    }

    // Finds a good spot on the land. Not too steep, not under water, and never in the water of the race.
    bool LandSpot(float distance, float side, out Vector3 spot)
    {
        spot = route.At(distance, side);
        if (route.FromWater(spot.x, spot.z, out int _) < 1.5f || InBay(spot, 6f)) return false;
        spot.y = LandAt(spot.x, spot.z, out PlaceKind _);
        return spot.y > 0.2f;
    }

    // ------------------------------------------------------------------ every place gets its own things

    void Decorate(Place place, float from, float to)
    {
        switch (place.kind)
        {
            case PlaceKind.Arctic: Arctic(from, to); break;
            case PlaceKind.IceCave: IceCave(from, to); break;
            case PlaceKind.Jungle: Jungle(from, to); break;
            case PlaceKind.Volcano: Volcano(from, to); break;
            case PlaceKind.Desert: Desert(from, to); break;
            case PlaceKind.StormSea: StormSea(from, to); break;
            case PlaceKind.Stadium: Stadium(from, to); break;
        }
    }

    static readonly Color Ice = new Color(0.55f, 0.80f, 0.93f), Snow = new Color(0.92f, 0.96f, 1f), White = new Color(0.80f, 0.84f, 0.88f), Steel = new Color(0.32f, 0.36f, 0.42f);
    static readonly Color Orange = new Color(0.95f, 0.36f, 0.08f), Blue = new Color(0.08f, 0.30f, 0.62f), Yellow = new Color(1f, 0.78f, 0.22f);

    void Arctic(float from, float to)
    {
        Stand(20f, 250f, -1, 9f, 9, true);
        Stand(20f, 250f, 1, 9f, 9, true);
        Gate(Route.StartLine + 8f, "start");
        for (int i = 0; i < 74; i++)
        {
            // Icebergs, big and small.
            float distance = Roll(from + 270f, to - 20f), hand = dice.Next(2) * 2 - 1;
            float side = hand * (route.Width(distance) + Roll(6f, 80f));
            Vector3 spot = route.At(distance, side);
            float big = Roll(2f, 5f) + Mathf.Abs(side) * 0.09f;
            if (route.FromWater(spot.x, spot.z, out int _) < big * 1.15f + 1f || InBay(spot, big * 1.3f + 1f)) continue;
            Shape shape = Get(things, distance);
            shape.Paint(Color.Lerp(Ice, new Color(0.36f, 0.66f, 0.86f), Roll(0f, 1f)), 0.8f, 1f);
            shape.Rock(new Vector3(spot.x, Mathf.Max(0f, LandAt(spot.x, spot.z, out PlaceKind _)) + big * 0.35f, spot.z), new Vector3(big * Roll(0.7f, 1.2f), big * Roll(0.8f, 1.7f), big * Roll(0.7f, 1.2f)), dice, 0.38f, 5, 7);
        }
        for (int i = 0; i < 14; i++)
        {
            float distance = Roll(from + 280f, to - 60f), hand = dice.Next(2) * 2 - 1;
            if (LandSpot(distance, hand * (route.Width(distance) + Roll(12f, 26f)), out Vector3 spot)) Igloo(distance, spot, Roll(1.6f, 2.6f));
        }
        for (float distance = from + 330f; distance < to - 80f; distance += 170f) IceBridge(distance);
    }

    void Igloo(float distance, Vector3 spot, float size)
    {
        Shape shape = Get(things, distance);
        shape.at = Matrix4x4.TRS(spot - Vector3.up * 0.3f, Quaternion.LookRotation(route.At(distance) - new Vector3(spot.x, 0f, spot.z)), Vector3.one * size);
        shape.Paint(Snow, 0.35f, 0.4f);
        List<Vector3[]> rings = new List<Vector3[]>();
        for (int r = 0; r <= 6; r++)
        {
            float up = r / 6f * Mathf.PI * 0.5f;
            Vector3[] ring = new Vector3[14];
            for (int i = 0; i < 14; i++) { float a = -i * 2f * Mathf.PI / 14f; ring[i] = new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up)) * 1.5f; }
            rings.Add(ring);
        }
        shape.Skin(rings, true, false);
        shape.Bar(new Vector3(0f, 0.25f, 1.1f), new Vector3(0f, 0.25f, 2.1f), 0.62f, 0.62f, 12);
        shape.Paint(new Color(1f, 0.62f, 0.2f), 0f, 0f, 1.6f); // a warm light inside
        shape.Bar(new Vector3(0f, 0.25f, 2.09f), new Vector3(0f, 0.25f, 2.13f), 0.44f, 0.44f, 12);
    }

    // A bridge of ice that hangs over the water.
    void IceBridge(float distance)
    {
        if (route.HasStunt(distance) || route.HasStunt(distance + 20f)) return;
        float wide = route.Width(distance) + 7f, high = 15f;
        List<Vector3[]> rings = new List<Vector3[]>();
        for (int r = 0; r <= 14; r++)
        {
            float t = r / 14f, angle = Mathf.PI * t;
            Vector3 middle = new Vector3(-Mathf.Cos(angle) * wide, Mathf.Sin(angle) * high - 1f, 0f);
            Vector3 outward = new Vector3(-Mathf.Cos(angle) * high, Mathf.Sin(angle) * wide, 0f).normalized;
            float thick = Mathf.Lerp(5.5f, 2.6f, Mathf.Sin(angle));
            Vector3[] ring = new Vector3[8];
            for (int i = 0; i < 8; i++) { float a = i * 2f * Mathf.PI / 8f, much = thick * Roll(0.75f, 1.15f); ring[i] = middle + (outward * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a) * 1.3f) * much; }
            rings.Add(ring);
        }
        Shape shape = GetAt(things, distance, 0f);
        shape.Paint(Ice, 0.85f, 1f);
        shape.Skin(rings, true, true);
        for (int i = 0; i < 16; i++)
        {
            float angle = Mathf.PI * Roll(0.2f, 0.8f); // icicles
            Vector3 top = new Vector3(-Mathf.Cos(angle) * wide, Mathf.Sin(angle) * high - 3f, Roll(-2f, 2f));
            shape.Bar(top, top - Vector3.up * Roll(1.2f, 3.4f), Roll(0.25f, 0.5f), 0.02f, 5, false);
        }
    }

    void IceCave(float from, float to)
    {
        // The roof of the cave.
        const int around = 15;
        List<Vector3[]> rings = new List<Vector3[]>();
        float pieceStart = from + 14f;
        for (float distance = from + 14f; distance <= to - 13f; distance += 6f)
        {
            float wide = route.Width(distance) + 9f, high = 17f + 5f * Noise(distance, 0f, 60f);
            Vector3 middle = route.At(distance), right = route.Right(distance);
            Vector3[] ring = new Vector3[around];
            for (int i = 0; i < around; i++)
            {
                float angle = Mathf.PI * i / (around - 1f), much = 0.86f + 0.26f * Mathf.PerlinNoise(distance * 0.09f, i * 0.7f);
                ring[i] = middle + right * (Mathf.Cos(angle) * wide * Mathf.Max(0.97f, much)) + Vector3.up * (Mathf.Sin(angle) * high * much + 1.5f);
            }
            rings.Add(ring);
            if (distance - pieceStart >= Piece - 6f || distance + 6f > to - 13f)
            {
                Shape shape = Get(land, distance);
                shape.Paint(new Color(0.22f, 0.55f, 0.78f), 0.9f, 0f, 0.07f);
                shape.Skin(rings, false, false);
                rings = new List<Vector3[]> { ring };
                pieceStart = distance;
            }
        }
        // The two big doors: a thick wall of ice around the hole.
        foreach (float door in new[] { from + 14f, to - 13f })
        {
            float wide = route.Width(door) + 8f, high = 18f;
            Shape shape = GetAt(land, door, 0f);
            shape.Paint(Ice, 0.85f, 1f);
            for (int i = 0; i < 22; i++)
            {
                float angle = Mathf.PI * i / 21f;
                shape.Rock(new Vector3(-Mathf.Cos(angle) * (wide + 5f), Mathf.Sin(angle) * (high + 4f) + 1f, Roll(-2f, 2f)), new Vector3(Roll(6f, 8f), Roll(6f, 8f), Roll(7f, 11f)), dice, 0.3f, 4, 7);
            }
        }
        for (float distance = from + 22f; distance < to - 20f; distance += Roll(5f, 10f))
        {
            float hand = dice.Next(2) * 2 - 1, wide = route.Width(distance);
            Color glow = Color.Lerp(new Color(0.15f, 0.75f, 1f), new Color(0.65f, 0.3f, 1f), Noise(distance, 9f, 90f) * 1.5f - 0.25f);
            Shape shape = GetAt(things, distance, hand * (wide + Roll(0.8f, 3.5f)), Roll(0.5f, 2.5f));
            shape.Paint(glow, 0.9f, 0f, 0.75f);
            int many = dice.Next(3, 7);
            for (int i = 0; i < many; i++) // crystals that glow
            {
                Vector3 way = new Vector3(Roll(-0.7f, 0.7f) - hand * 0.35f, 1f, Roll(-0.7f, 0.7f)).normalized;
                float tall = Roll(1f, 4.2f), thick = tall * 0.13f;
                shape.Bar(Vector3.zero, way * tall * 0.75f, thick, thick * 1.15f, 6, false);
                shape.Bar(way * tall * 0.75f, way * tall, thick * 1.15f, 0.01f, 6, false);
            }
            // Long icicles on the roof
            Shape roof = GetAt(things, distance, Roll(-wide, wide) * 0.8f, 0f);
            roof.Paint(new Color(0.5f, 0.82f, 0.96f), 0.95f, 0f, 0.12f);
            float top = 17.5f;
            roof.Bar(new Vector3(0f, top + 2f, 0f), new Vector3(0f, top - Roll(3f, 7f), 0f), Roll(0.5f, 1.3f), 0.03f, 6, false);
        }
    }

    void Jungle(float from, float to)
    {
        for (float distance = from + 12f; distance < to - 14f; distance += Roll(2f, 4.5f))
        {
            float hand = dice.Next(2) * 2 - 1;
            if (!LandSpot(distance, hand * (route.Width(distance) + Roll(2.5f, 34f)), out Vector3 spot)) continue;
            if (Roll(0f, 1f) < 0.6f) Palm(distance, spot, Roll(6f, 13f)); else Bush(distance, spot, Roll(1.6f, 3.4f));
        }
        SmallStand(from + 180f, 1);
        for (float distance = from + 300f; distance < to - 80f; distance += 290f) TempleGate(distance);
        for (float distance = from + 120f, hand = 1f; distance < to - 60f; distance += 230f, hand = -hand) Falls(distance, (int)hand, new Color(0.85f, 0.95f, 1f), 0f);
        for (float distance = from + 60f; distance < to - 60f; distance += Roll(40f, 80f))
        {
            float hand = dice.Next(2) * 2 - 1;
            if (!LandSpot(distance, hand * (route.Width(distance) + Roll(3f, 6f)), out Vector3 spot)) continue;
            Shape shape = Get(things, distance);
            shape.at = Matrix4x4.TRS(spot, Quaternion.Euler(Roll(-8f, 8f), Roll(0f, 360f), Roll(-8f, 8f)), Vector3.one);
            Stone(shape);
            float tall = Roll(2f, 6f); // broken pillars of the old temple
            shape.Box(new Vector3(0f, 0f, 0f), new Vector3(2f, 1f, 2f));
            for (float y = 0.5f; y < tall; y += 1.1f) shape.Bar(new Vector3(0f, y, 0f), new Vector3(Roll(-0.05f, 0.05f), y + 1.05f, 0f), 0.75f, 0.7f, 10);
            if (tall > 4f) shape.Box(new Vector3(0f, tall + 0.6f, 0f), new Vector3(2f, 0.7f, 2f));
        }
    }

    void Stone(Shape shape) { shape.Paint(Color.Lerp(new Color(0.36f, 0.36f, 0.30f), new Color(0.50f, 0.48f, 0.40f), Roll(0f, 1f)), 0.1f); }

    void Palm(float distance, Vector3 spot, float tall)
    {
        Shape wood = Get(things, distance);
        wood.Paint(new Color(0.34f, 0.25f, 0.16f), 0.05f);
        Vector3 lean = new Vector3(Roll(-0.25f, 0.25f), 0f, Roll(-0.25f, 0.25f)) * tall, last = spot - Vector3.up * 0.5f;
        for (int i = 1; i <= 4; i++)
        {
            float t = i / 4f;
            Vector3 next = spot + Vector3.up * tall * t + lean * t * t;
            wood.Bar(last, next, Mathf.Lerp(0.36f, 0.2f, t - 0.25f), Mathf.Lerp(0.36f, 0.2f, t), 6, false);
            last = next;
        }
        Leaves(distance, last, 11, tall * 0.36f + 1.2f, 0.45f);
    }

    void Bush(float distance, Vector3 spot, float size) { Leaves(distance, spot, 9, size, 1.1f); }

    // Long leaves in a circle. They go up first and then hang down.
    void Leaves(float distance, Vector3 top, int many, float size, float up)
    {
        Shape shape = Get(leaves, distance);
        float start = Roll(0f, 6f), dark = Roll(0.65f, 1.05f);
        for (int i = 0; i < many; i++)
        {
            float angle = start + i * 2f * Mathf.PI / many + Roll(-0.2f, 0.2f), rise = up * Roll(0.6f, 1.3f);
            Vector3 way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)), side = new Vector3(-way.z, 0f, way.x) * size * 0.2f;
            int first = shape.spots.Count;
            for (int k = 0; k <= 4; k++)
            {
                float t = k / 4f;
                Vector3 spot = top + way * size * t + Vector3.up * size * (rise * t - 1.15f * t * t);
                Vector3 normal = (Vector3.up + way * (t - 0.3f)).normalized;
                for (int s = 0; s <= 1; s++)
                {
                    shape.colour = new Color(dark, dark, dark, 1f);
                    shape.made = new Vector4(s, t, Roll(0f, 0.2f), size); // here 'made' is the place in the picture of the leaf
                    shape.Add(spot + side * (s * 2 - 1), normal);
                }
            }
            for (int k = 0; k < 4; k++) { int q = first + k * 2; shape.corners.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
        }
    }

    void TempleGate(float distance)
    {
        if (route.HasStunt(distance) || route.HasStunt(distance + 20f)) return;
        float wide = route.Width(distance) + 4f;
        Shape shape = GetAt(things, distance, 0f);
        foreach (int hand in new[] { -1, 1 })
        {
            Stone(shape);
            for (int i = 0; i < 4; i++) { float size = 9f - i * 1.6f; shape.Box(new Vector3(hand * (wide + 2f), 1f + i * 3.4f, 0f), new Vector3(size, 3.6f, size)); }
            shape.Paint(new Color(0.2f, 0.9f, 0.6f), 0.2f, 0f, 1.2f); // old signs that glow
            shape.Box(new Vector3(hand * (wide - 1.6f), 5f, -2.2f), new Vector3(0.1f, 1.6f, 0.5f));
            shape.Box(new Vector3(hand * (wide + 1.6f), 8.2f, -2.95f), new Vector3(1.8f, 0.35f, 0.1f));
        }
        Stone(shape);
        for (int i = -4; i <= 4; i++) shape.Box(new Vector3(i * (wide + 2f) / 4.5f, 14.4f + Roll(-0.15f, 0.15f), 0f), new Vector3((wide + 2f) / 4.5f - 0.12f, 2f, 4.4f));
        shape.Box(new Vector3(0f, 16.4f, 0f), new Vector3(wide * 1.2f, 1.8f, 3.4f));
        shape.Box(new Vector3(0f, 18f, 0f), new Vector3(wide * 0.6f, 1.6f, 2.8f));
    }

    // Water or lava that falls down from a rock.
    void Falls(float distance, int hand, Color colour, float glow)
    {
        if (InBay(route.At(distance, hand * (route.Width(distance) + 6f)), 14f)) return;
        float edge = route.Width(distance);
        Shape rock = GetAt(land, distance, hand * (edge + 9f));
        rock.Paint(glow > 0f ? new Color(0.09f, 0.07f, 0.07f) : new Color(0.27f, 0.27f, 0.22f), 0.3f);
        for (int i = 0; i < 9; i++) rock.Rock(new Vector3(Roll(-2f, 4f), Roll(0f, 16f), (i - 4f) * 2.7f + Roll(-1f, 1f)), new Vector3(Roll(4f, 6f), Roll(6f, 10f), Roll(3f, 5f)), dice, 0.35f, 5, 7);
        Shape shape = GetAt(flow, distance, hand * (edge + 3.2f));
        shape.colour = colour;
        shape.made = new Vector4(0f, 0f, glow, 0f);
        int first = shape.spots.Count;
        const int rows = 7;
        for (int r = 0; r < rows; r++)
        {
            float t = r / (rows - 1f), y = Mathf.Lerp(19f, -0.6f, t), x = hand * Mathf.Lerp(3.2f, -1.6f, Mathf.Sqrt(t));
            for (int c = 0; c < 6; c++) { float z = (c - 2.5f) * Mathf.Lerp(1.5f, 2.2f, t); shape.Add(new Vector3(x - hand * Mathf.Cos(c * 2f) * 0.25f, y, z), new Vector3(-hand, 0.3f, 0f)); }
        }
        for (int r = 0; r + 1 < rows; r++) for (int c = 0; c < 5; c++) { int k = first + r * 6 + c; shape.corners.AddRange(new[] { k, k + 6, k + 1, k + 1, k + 6, k + 7 }); }
    }

    void Volcano(float from, float to)
    {
        for (float distance = from + 60f; distance < to - 50f; distance += Roll(75f, 125f)) Falls(distance, dice.Next(2) * 2 - 1, new Color(1f, 0.30f, 0.04f), 2.2f);
        for (int i = 0; i < 74; i++)
        {
            float distance = Roll(from + 10f, to - 14f), hand = dice.Next(2) * 2 - 1;
            if (!LandSpot(distance, hand * (route.Width(distance) + Roll(2f, 8f)), out Vector3 spot)) continue;
            Shape shape = Get(land, distance);
            shape.Paint(new Color(0.10f, 0.08f, 0.08f), 0.4f);
            float tall = Roll(3f, 11f); // sharp black rocks
            shape.Bar(spot - Vector3.up, spot + new Vector3(Roll(-0.25f, 0.25f), 1f, Roll(-0.25f, 0.25f)) * tall, tall * 0.26f, 0.1f, 6, false);
            shape.Paint(new Color(1f, 0.34f, 0.05f), 0f, 0f, 2f);
            if (i % 2 == 0) shape.Rock(spot - Vector3.up * 0.6f, new Vector3(Roll(1f, 2.4f), 0.9f, Roll(1f, 2.4f)), dice, 0.3f, 4, 7); // a pool of lava
        }
        // The volcano itself, far away.
        float half = (from + to) * 0.5f;
        Shape cone = GetAt(land, half, 420f, -10f);
        cone.Paint(new Color(0.12f, 0.09f, 0.09f), 0.2f);
        cone.Bar(Vector3.zero, Vector3.up * 190f, 260f, 42f, 22, false);
        cone.Paint(new Color(1f, 0.35f, 0.06f), 0f, 0f, 3f);
        cone.Bar(Vector3.up * 186f, Vector3.up * 189f, 41f, 41f, 22);
        for (int i = 0; i < 9; i++)
        {
            float angle = i * 0.7f + Roll(-0.2f, 0.2f);
            Vector3 Down(float t, float plus) { float r = Mathf.Lerp(43f, 261f, t); return new Vector3(Mathf.Cos(angle + plus) * r, Mathf.Lerp(191f, 1f, t), Mathf.Sin(angle + plus) * r); }
            float deep = Roll(0.3f, 0.8f);
            for (int k = 0; k < 8; k++) { float a = k / 8f * deep, b = (k + 1) / 8f * deep; cone.Quad(Down(a, 0.05f), Down(b, 0.04f), Down(b, -0.04f), Down(a, -0.05f)); cone.Quad(Down(a, -0.05f), Down(b, -0.04f), Down(b, 0.04f), Down(a, 0.05f)); }
        }
        SmallStand(from + 250f, -1);
    }

    void Desert(float from, float to)
    {
        for (float distance = from + 190f; distance < to - 90f; distance += 260f)
        {
            if (route.HasStunt(distance) || route.HasStunt(distance + 20f)) continue;
            float wide = route.Width(distance) + 10f; // a bridge of rock
            Shape shape = GetAt(land, distance, 0f);
            for (int i = 0; i <= 14; i++)
            {
                float angle = Mathf.PI * i / 14f;
                shape.Paint(Color.Lerp(new Color(0.60f, 0.27f, 0.15f), new Color(0.80f, 0.49f, 0.28f), Roll(0f, 1f)), 0.1f);
                shape.Rock(new Vector3(-Mathf.Cos(angle) * wide, Mathf.Sin(angle) * 19f, Roll(-1f, 1f)), new Vector3(Roll(5f, 7f), Roll(4f, 5.4f), Roll(6f, 8f)), dice, 0.25f, 4, 8);
            }
        }
        for (int i = 0; i < 64; i++)
        {
            float distance = Roll(from + 14f, to - 14f), hand = dice.Next(2) * 2 - 1;
            if (!LandSpot(distance, hand * (route.Width(distance) + Roll(2f, 12f)), out Vector3 spot) || spot.y > 16f) continue;
            if (i % 3 == 0) { Bush(distance, spot, Roll(0.9f, 1.7f)); continue; }
            Shape shape = Get(things, distance);
            shape.at = Matrix4x4.TRS(spot, Quaternion.Euler(0f, Roll(0f, 360f), 0f), Vector3.one * Roll(0.8f, 1.5f));
            shape.Paint(new Color(0.22f, 0.40f, 0.18f), 0.1f); // a cactus
            shape.Bar(new Vector3(0f, -0.4f, 0f), new Vector3(0f, 3.6f, 0f), 0.34f, 0.3f, 8);
            shape.Bar(new Vector3(0f, 1.6f, 0f), new Vector3(0.95f, 1.7f, 0f), 0.2f, 0.2f, 7); shape.Bar(new Vector3(0.95f, 1.6f, 0f), new Vector3(0.95f, 3f, 0f), 0.2f, 0.17f, 7);
            shape.Bar(new Vector3(0f, 1.1f, 0f), new Vector3(-0.85f, 1.2f, 0f), 0.2f, 0.2f, 7); shape.Bar(new Vector3(-0.85f, 1.1f, 0f), new Vector3(-0.85f, 2.3f, 0f), 0.2f, 0.17f, 7);
        }
        SmallStand(from + 330f, 1);
    }

    void StormSea(float from, float to)
    {
        for (int i = 0; i < 54; i++)
        {
            float distance = Roll(from + 10f, to - 10f), hand = dice.Next(2) * 2 - 1;
            Vector3 spot = route.At(distance, hand * (route.Width(distance) + Roll(5f, 70f)));
            float big = Roll(2.5f, 7f);
            if (route.FromWater(spot.x, spot.z, out int _) < big + 1f || InBay(spot, big + 2f)) continue;
            Shape shape = Get(land, distance);
            shape.Paint(new Color(0.17f, 0.19f, 0.20f), 0.6f);
            shape.Rock(spot + Vector3.up * big * 0.3f, new Vector3(big, big * Roll(0.9f, 2.2f), big), dice, 0.42f, 5, 7);
        }
        for (float distance = from + 200f; distance < to - 60f; distance += 300f)
        {
            float hand = dice.Next(2) * 2 - 1; // a lighthouse
            Shape shape = GetAt(things, distance, hand * (route.Width(distance) + 22f));
            shape.Paint(new Color(0.2f, 0.21f, 0.22f), 0.4f);
            shape.Rock(Vector3.zero, new Vector3(9f, 4.5f, 9f), dice, 0.3f, 5, 9);
            for (int i = 0; i < 6; i++) { shape.Paint(i % 2 == 0 ? White : new Color(0.75f, 0.1f, 0.08f), 0.3f); shape.Bar(new Vector3(0f, 3f + i * 3.4f, 0f), new Vector3(0f, 6.4f + i * 3.4f, 0f), 2.7f - i * 0.17f, 2.53f - i * 0.17f, 16, false); }
            shape.Paint(Steel, 0.5f, 0f, 0f, 0.6f); shape.Bar(new Vector3(0f, 23.4f, 0f), new Vector3(0f, 23.8f, 0f), 2.7f, 2.7f, 16); shape.Bar(new Vector3(0f, 26.2f, 0f), new Vector3(0f, 28f, 0f), 2f, 0.1f, 16);
            shape.Paint(new Color(1f, 0.85f, 0.5f), 0f, 0f, 4f); shape.Bar(new Vector3(0f, 23.8f, 0f), new Vector3(0f, 26.2f, 0f), 1.3f, 1.3f, 12);
        }
    }

    // ------------------------------------------------------------------ the stadium

    void Stadium(float from, float to)
    {
        // Along the water: a bright pipe, an orange and white stripe, and a wall.
        for (float distance = from + 6f; distance < to - 6f; distance += 5f)
        {
            foreach (int hand in new[] { -1, 1 })
            {
                Vector3 S(float d, float x, float y) { return route.At(d, hand * (route.Width(d) + x)) + Vector3.up * y; }
                Shape shape = Get(things, distance);
                shape.Paint(Yellow, 0.4f, 0f, 1.5f);
                shape.Bar(S(distance, 0.9f, 0.95f), S(distance + 5f, 0.9f, 0.95f), 0.2f, 0.2f, 6, false);
                float next = distance + 5f;
                void Wall(float x1, float y1, float x2, float y2) { if (hand > 0) shape.Quad(S(distance, x1, y1), S(distance, x2, y2), S(next, x2, y2), S(next, x1, y1)); else shape.Quad(S(next, x1, y1), S(next, x2, y2), S(distance, x2, y2), S(distance, x1, y1)); }
                shape.Paint(Steel, 0.5f); Wall(1.1f, -2f, 1.3f, 1.3f);
                shape.Paint((int)(distance / 5f) % 2 == 0 ? Orange : White, 0.6f); Wall(1.3f, 1.3f, 2.4f, 1.9f); Wall(2.4f, 1.9f, 3.4f, 1.9f);
            }
        }
        Stand(from + 40f, to - 60f, -1, 8f, 13, true);
        Stand(from + 40f, to - 60f, 1, 8f, 13, true);
        for (float distance = from + 70f; distance < route.FinishLine - 60f; distance += 165f) Ring(distance, (int)(distance / 165f) % 2 == 0);
        Gate(route.FinishLine, "finish");
        Ring(route.FinishLine + 26f, false);
        // The city behind it.
        for (int i = 0; i < 40; i++)
        {
            float distance = Roll(from + 60f, to), hand = dice.Next(2) * 2 - 1;
            Tower(distance, hand * Roll(120f, 330f), Roll(50f, 150f));
        }
        for (int i = -7; i <= 7; i++) Tower(to - 6f, i * 38f + Roll(-8f, 8f), Roll(50f, 170f), Roll(170f, 260f));
    }

    void Tower(float distance, float side, float tall, float further = 0f)
    {
        Shape shape = GetAt(things, distance, side, 0f, Roll(0f, 90f));
        shape.at = Matrix4x4.Translate(route.Ahead(distance) * further) * shape.at;
        if (route.FromWater(shape.at.GetColumn(3).x, shape.at.GetColumn(3).z, out int _) < 60f) return;
        float wide = Roll(14f, 26f), thin = wide * Roll(0.6f, 1f);
        Color wall = Color.Lerp(new Color(0.55f, 0.63f, 0.70f), new Color(0.24f, 0.34f, 0.46f), Roll(0f, 1f));
        for (float y = -4f, big = 1f; y < tall; big *= 0.86f)
        {
            float high = Mathf.Min(tall - y, Roll(24f, 52f));
            shape.Paint(wall, 0.85f, 0f, 0f, 0.25f);
            shape.Box(new Vector3(0f, y + high * 0.5f, 0f), new Vector3(wide * big, high, thin * big));
            shape.Paint(new Color(0.75f, 0.88f, 1f), 0.6f, 0f, 0.35f); // rows of windows
            for (float w = y + 3f; w < y + high - 1f; w += 6f) shape.Box(new Vector3(0f, w, 0f), new Vector3(wide * big + 0.12f, 1.1f, thin * big + 0.12f));
            y += high;
        }
        shape.Paint(White, 0.5f, 0f, 0f, 0.5f);
        shape.Bar(new Vector3(0f, tall, 0f), new Vector3(0f, tall + 14f, 0f), 0.7f, 0.05f, 6, false);
    }

    // A giant white arch over the water, with ribs, like in the picture.
    void Ring(float distance, bool board)
    {
        float wide = route.Width(distance) + 30f, high = 36f;
        Shape shape = GetAt(things, distance, 0f, -2f);
        Vector3 On(float t, float plus, float z) { float angle = Mathf.PI * t; return new Vector3(-Mathf.Cos(angle) * (wide + plus), Mathf.Sin(angle) * (high + plus), z); }
        const int pieces = 26;
        for (int i = 0; i < pieces; i++)
        {
            float a = i / (float)pieces, b = (i + 1f) / pieces;
            shape.Paint(White, 0.75f, 0f, 0f, 0.35f);
            shape.Bar(On(a, 0f, -2.6f), On(b, 0f, -2.6f), 0.75f, 0.75f, 7, false);
            shape.Bar(On(a, 0f, 2.6f), On(b, 0f, 2.6f), 0.75f, 0.75f, 7, false);
            shape.Paint(Steel, 0.7f, 0f, 0f, 0.7f);
            shape.Bar(On(a, 2.6f, 0f), On(b, 2.6f, 0f), 0.4f, 0.4f, 6, false);
            shape.Bar(On(a, 0f, -2.6f), On(b, 0f, 2.6f), 0.2f, 0.2f, 5, false);
            shape.Bar(On(a, 0f, 2.6f), On(b, 2.6f, 0f), 0.2f, 0.2f, 5, false);
            shape.Paint(new Color(0.45f, 0.85f, 1f), 0.4f, 0f, 2.2f); // a line of light
            shape.Bar(On(a, -0.95f, 0f), On(b, -0.95f, 0f), 0.14f, 0.14f, 4, false);
        }
        if (board) Checkers(distance, 15.5f, 5);
    }

    // Black and white squares that glow, hanging over the water.
    void Checkers(float distance, float low, int rows)
    {
        float wide = route.Width(distance) + 1f;
        const float size = 1.5f;
        Shape shape = GetAt(things, distance, 0f);
        int count = Mathf.FloorToInt(wide * 2f / size);
        for (int i = 0; i < count; i++)
        {
            float x = (i - count * 0.5f + 0.5f) * size, hang = Mathf.Sin(Mathf.PI * (i + 0.5f) / count) * 1.6f;
            for (int k = 0; k < rows; k++)
            {
                bool white = (i + k) % 2 == 0;
                shape.Paint(white ? new Color(0.85f, 0.95f, 1f) : new Color(0.06f, 0.11f, 0.22f), 0.7f, 0f, white ? 0.7f : 0f);
                shape.Box(new Vector3(x, low + k * size + hang, 0f), new Vector3(size, size, 0.25f));
            }
        }
        shape.Paint(White, 0.7f, 0f, 0f, 0.5f);
        shape.Bar(new Vector3(-wide - 2f, low + 0.5f, 0f), new Vector3(-wide - 2f, -3f, 0f), 0.7f, 1f, 8); shape.Bar(new Vector3(wide + 2f, low + 0.5f, 0f), new Vector3(wide + 2f, -3f, 0f), 0.7f, 1f, 8);
        foreach (float y in new[] { low - size * 0.5f, low + rows * size })
            for (int i = 0; i < 10; i++)
            {
                Vector3 P(float t) { return new Vector3(Mathf.Lerp(-wide - 2f, wide + 2f, t), y + Mathf.Sin(Mathf.PI * t) * 1.6f, 0f); }
                shape.Bar(P(i / 10f), P((i + 1f) / 10f), 0.3f, 0.3f, 6, false);
            }
    }

    void Gate(float distance, string kind)
    {
        Checkers(distance, kind == "start" ? 10.5f : 14f, kind == "start" ? 3 : 5);
        // The line on the water.
        float wide = route.Width(distance);
        Shape shape = GetAt(things, distance, 0f);
        foreach (int hand in new[] { -1, 1 })
        {
            shape.Paint(Orange, 0.6f); shape.Bar(new Vector3(hand * (wide + 3f), -3f, 0f), new Vector3(hand * (wide + 3f), 3.4f, 0f), 1.9f, 1.5f, 12);
            shape.Paint(new Color(0.5f, 0.9f, 1f), 0.4f, 0f, 3f); shape.Bar(new Vector3(hand * (wide + 3f), 3.4f, 0f), new Vector3(hand * (wide + 3f), 3.9f, 0f), 1.35f, 1.35f, 12);
        }
    }

    // The stands for the fans. They stand away from the racing place, behind a wall.
    void Stand(float from, float to, int hand, float away, int rows, bool roof)
    {
        const float step = 5f, deep = 1.15f, rise = 0.72f, low = 4f;
        for (float distance = from; distance < to - 0.1f; distance += step)
        {
            float next = distance + step;
            Vector3 S(float d, float x, float y) { return route.At(d, hand * (route.Width(d) + away + x)) + Vector3.up * y; }
            Shape shape = Get(things, distance);
            void Face(float x1, float y1, float x2, float y2)
            {
                if (hand > 0) shape.Quad(S(distance, x1, y1), S(distance, x2, y2), S(next, x2, y2), S(next, x1, y1));
                else shape.Quad(S(next, x1, y1), S(next, x2, y2), S(distance, x2, y2), S(distance, x1, y1));
            }
            bool stairs = Mathf.RoundToInt((distance - from) / step) % 4 == 2;
            shape.Paint(new Color(0.42f, 0.46f, 0.52f), 0.3f); Face(0f, -3f, 0f, low - 0.9f);
            bool blue = Mathf.FloorToInt(distance / 20f) % 2 == 0; // a board with light, in two colours
            shape.Paint(blue ? new Color(0.1f, 0.45f, 1f) : new Color(1f, 0.45f, 0.1f), 0.5f, 0f, 0.8f); Face(-0.05f, low - 0.9f, -0.05f, low + 0.35f);
            for (int r = 0; r < rows; r++)
            {
                float x = r * deep, y = low + r * rise;
                shape.Paint(new Color(0.50f, 0.54f, 0.60f), 0.2f); Face(x, y - rise, x, y);
                shape.Paint(new Color(0.40f, 0.44f, 0.50f), 0.25f); Face(x, y, x + deep, y);
                Color seat = (Mathf.FloorToInt(distance / 20f) + r / 5) % 2 == 0 ? new Color(0.10f, 0.32f, 0.62f) : new Color(0.80f, 0.84f, 0.88f);
                Vector3 across = (S(distance, x + deep, y) - S(distance, x, y)).normalized, forward = (S(next, x, y) - S(distance, x, y)).normalized;
                for (float d = distance + 0.15f; d < next - 0.3f; d += fanSpace)
                {
                    if (stairs && d - distance > 1.6f && d - distance < 3.4f) continue;
                    shape.Paint(seat, 0.45f); // a seat with a back
                    shape.Box(S(d, x + deep * 0.86f, y + 0.42f), new Vector3(0.75f, 0.62f, 0.09f), Quaternion.LookRotation(across));
                }
                if (stairs) { shape.Paint(new Color(0.95f, 0.75f, 0.2f), 0.2f, 0f, 0.15f); shape.Box(S(distance + 2.5f, x + deep * 0.5f, y + 0.18f), new Vector3(1.5f, 0.36f, 0.55f), Quaternion.LookRotation(across)); }
                for (float d = distance; d < next; d += fanSpace)
                    if (!(stairs && d - distance > 1.4f && d - distance < 3.5f) && dice.NextDouble() < fansInStand) Fan(d + Roll(-0.15f, 0.15f), S(d, x + deep * 0.55f, y));
            }
            // A stage for the cheerleaders, in front of the fans.
            int count = Mathf.RoundToInt((to - from) / step), number = Mathf.RoundToInt((distance - from) / step);
            if (count < 14 ? number == count / 2 : number % 26 == 9)
            {
                Vector3 middle = S(distance + 2.5f, -2.1f, 2.9f), way = (S(distance + 2.5f, -9f, 2.9f) - middle).normalized;
                Quaternion turn = Quaternion.LookRotation(way);
                stages.Add(new Stage { spot = middle, turn = turn, distance = distance });
                shape.Paint(new Color(0.10f, 0.13f, 0.18f), 0.8f); shape.Box(middle - Vector3.up * 0.2f, new Vector3(11f, 0.4f, 3.4f), turn);
                shape.Paint(new Color(0.3f, 0.85f, 1f), 0.4f, 0f, 2f); shape.Box(middle - Vector3.up * 0.2f + way * 1.72f, new Vector3(11f, 0.16f, 0.06f), turn);
                shape.Paint(Steel, 0.5f, 0f, 0f, 0.5f);
                foreach (int k in new[] { -1, 1 }) shape.Bar(middle + turn * new Vector3(k * 4.6f, -0.3f, 0f), middle + turn * new Vector3(k * 4.6f, -6f, 0f), 0.28f, 0.28f, 8);
            }
            // A rail in front, so nobody falls down.
            shape.Paint(new Color(0.85f, 0.88f, 0.92f), 0.8f, 0f, 0f, 0.6f);
            for (int k = 0; k < 2; k++) shape.Bar(S(distance, -0.02f, low + 0.75f + k * 0.42f), S(next, -0.02f, low + 0.75f + k * 0.42f), 0.05f, 0.05f, 5, false);
            shape.Bar(S(distance, -0.02f, low + 0.3f), S(distance, -0.02f, low + 1.17f), 0.06f, 0.06f, 5, false);
            // Flags that wave: big ones on the roof, small ones between the fans.
            int part = Mathf.RoundToInt((distance - from) / step);
            if (roof && part % 3 == 1) Flag(distance, S(distance, rows * deep * 0.3f, low + rows * rise + 6.2f), 5.5f, 3.4f);
            for (int k = 0; k < 2; k++) if (dice.NextDouble() < 0.45) { int r = dice.Next(1, rows); Flag(distance, S(distance + Roll(0f, 4.5f), r * deep + 0.5f, low + r * rise + 1.3f), 2.4f, Roll(1.5f, 2.3f)); }
            // Two fans hold a big cloth with the face of Lofi.
            if (part % 5 == 3 || dice.NextDouble() < 0.12) { int r = dice.Next(1, Mathf.Max(2, rows - 2)); Banner(distance, S(distance + 0.8f, r * deep + 0.3f, low + r * rise), S(distance + 4.4f, r * deep + 0.3f, low + r * rise), S(distance + 2.5f, r * deep - 5f, low + r * rise)); }
            if (part % 8 == 4) Words(S(distance + 2.5f, -0.12f, low - 0.28f), S(distance + 2.5f, 3f, low - 0.28f), Shouts[dice.Next(Shouts.Length)]);
            if (roof && part % 16 == 8) Screen(shape, S(distance, rows * deep * 0.55f, low + rows * rise + 9.4f), S(distance, rows * deep * 0.55f + 3f, low + rows * rise + 9.4f));
            float back = rows * deep, top = low + rows * rise;
            shape.Paint(White, 0.4f); Face(back, top - rise, back, top + 3.4f);
            // The outside of the stand, seen from behind.
            if (hand > 0) shape.Quad(S(next, back + 0.2f, top + 3.4f), S(next, back + 0.2f, -3f), S(distance, back + 0.2f, -3f), S(distance, back + 0.2f, top + 3.4f));
            else shape.Quad(S(distance, back + 0.2f, top + 3.4f), S(distance, back + 0.2f, -3f), S(next, back + 0.2f, -3f), S(next, back + 0.2f, top + 3.4f));
            if (roof)
            {
                shape.Paint(new Color(0.85f, 0.90f, 0.95f), 0.6f);
                Vector3 a = S(distance, back, top + 3.4f), b = S(next, back, top + 3.4f), c = S(next, back * 0.25f, top + 6.2f), e = S(distance, back * 0.25f, top + 6.2f);
                shape.Quad(a, b, c, e); shape.Quad(e, c, b, a);
                if (Mathf.RoundToInt((distance - from) / step) % 3 == 0)
                {
                    shape.Paint(White, 0.7f, 0f, 0f, 0.4f); // white ribs that hold the roof
                    Vector3 last = S(distance, back + 2.6f, -3f);
                    for (int i = 1; i <= 7; i++) { float t = i / 7f; Vector3 now = S(distance, Mathf.Lerp(back + 2.6f, back * 0.12f, t * t), Mathf.Lerp(-3f, top + 7f, Mathf.Sin(t * Mathf.PI * 0.5f))); shape.Bar(last, now, 0.42f - t * 0.2f, 0.4f - t * 0.2f, 7, false); last = now; }
                    shape.Paint(new Color(1f, 0.95f, 0.8f), 0f, 0f, 3f); shape.Box(last - Vector3.up * 0.3f, new Vector3(0.7f, 0.25f, 0.7f));
                }
            }
            if (Mathf.RoundToInt((distance - from) / step) % 6 == 0) standSpots.Add(S(distance, 4f, 5f));
        }
        // The two ends.
        foreach (float d in new[] { from, to })
        {
            Shape shape = Get(things, Mathf.Min(d, to - 1f));
            shape.Paint(White, 0.4f);
            float back = rows * deep + 0.2f, top = low + rows * rise + 3.4f;
            Vector3 S(float x, float y) { return route.At(d, hand * (route.Width(d) + away + x)) + Vector3.up * y; }
            shape.Quad(S(0f, -3f), S(0f, low + 0.3f), S(back, top), S(back, -3f)); shape.Quad(S(back, -3f), S(back, top), S(0f, low + 0.3f), S(0f, -3f));
        }
    }

    static readonly string[] Shouts = { "GO LOFI GO!", "ABOMINABLES", "YETI POWER", "MAKE SOME NOISE", "FASTER! FASTER!", "WE LOVE THE ICE", "LOFI NUMBER 1", "SPLASH!" };

    // Big words on the board in front of the stand.
    void Words(Vector3 spot, Vector3 behind, string words)
    {
        TMPro.TextMeshPro text = new GameObject("Words", typeof(RectTransform)).AddComponent<TMPro.TextMeshPro>();
        text.transform.SetParent(transform, false);
        text.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(behind - spot));
        text.rectTransform.sizeDelta = new Vector2(16f, 1.3f);
        text.font = Resources.Load<TMPro.TMP_FontAsset>("Race Font");
        text.text = words; text.fontSize = 11f; text.color = Color.white;
        text.alignment = TMPro.TextAlignmentOptions.Center; text.fontStyle = TMPro.FontStyles.Bold | TMPro.FontStyles.Italic; text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
    }

    // A giant screen on top of the stand.
    void Screen(Shape shape, Vector3 spot, Vector3 behind)
    {
        Quaternion turn = Quaternion.LookRotation(behind - spot);
        shape.Paint(new Color(0.05f, 0.06f, 0.08f), 0.7f); shape.Box(spot, new Vector3(15f, 6.4f, 0.8f), turn);
        shape.Paint(new Color(0.04f, 0.22f, 0.42f), 0.6f, 0f, 1.3f); shape.Box(spot - turn * Vector3.forward * 0.42f, new Vector3(14.2f, 5.6f, 0.06f), turn);
        shape.Paint(Steel, 0.6f, 0f, 0f, 0.6f);
        foreach (int k in new[] { -1, 1 }) shape.Bar(spot + turn * new Vector3(k * 5f, -3f, 0.3f), spot + turn * new Vector3(k * 5f, -7f, 0.3f), 0.35f, 0.35f, 8);
        Words(spot - turn * Vector3.forward * 0.5f, spot, dice.Next(2) == 0 ? "LOFI" : "GO! GO! GO!");
        TMPro.TMP_Text last = transform.GetChild(transform.childCount - 1).GetComponent<TMPro.TMP_Text>();
        last.fontSize = 38f; last.rectTransform.sizeDelta = new Vector2(15f, 6f); last.color = new Color(1f, 0.85f, 0.3f);
    }

    static readonly Color[] FlagColours = { new Color(0.10f, 0.38f, 0.85f), new Color(0.90f, 0.92f, 0.95f), new Color(0.95f, 0.42f, 0.08f), new Color(0.75f, 0.10f, 0.14f), new Color(0.95f, 0.76f, 0.15f), new Color(0.12f, 0.55f, 0.28f), new Color(0.42f, 0.22f, 0.72f) };

    // A flag on a stick. The shader Flags makes it wave. made: x = along the flag, y = up, z = its own number
    void Flag(float distance, Vector3 foot, float tall, float size)
    {
        Shape stick = Get(things, distance);
        stick.Paint(new Color(0.85f, 0.87f, 0.9f), 0.6f, 0f, 0f, 0.5f); stick.Bar(foot, foot + Vector3.up * tall, 0.045f * Mathf.Sqrt(size), 0.035f * Mathf.Sqrt(size), 5, false);
        Shape cloth = Get(flags, distance);
        int one = dice.Next(FlagColours.Length), two = (one + dice.Next(1, FlagColours.Length)) % FlagColours.Length, first = cloth.spots.Count;
        float number = Roll(0f, 1f), high = size * 0.62f, angle = Roll(-0.5f, 0.5f);
        Vector3 way = Quaternion.Euler(0f, angle * 57f, 0f) * route.Ahead(distance) * -1f;
        for (int r = 0; r <= 3; r++) for (int c = 0; c <= 6; c++)
        {
            cloth.colour = r == 1 || r == 2 ? FlagColours[one] : FlagColours[two];
            cloth.made = new Vector4(c / 6f, r / 3f, number, size);
            cloth.Add(foot + Vector3.up * (tall - high + high * r / 3f) + way * size * c / 6f, Vector3.Cross(way, Vector3.up));
        }
        for (int r = 0; r < 3; r++) for (int c = 0; c < 6; c++) { int k = first + r * 7 + c; cloth.corners.AddRange(new[] { k, k + 7, k + 1, k + 1, k + 7, k + 8 }); }
    }

    // A small stand in the middle of the wild.
    readonly List<Vector2> smallStands = new List<Vector2>(); // x = where, y = left or right
    void SmallStand(float distance, int hand)
    {
        foreach (Vector2 one in smallStands) if (one.y == hand && Mathf.Abs(one.x - distance) < 75f) return; // here is already one
        if (route.PlaceNumber(distance + 70f) == route.places.Count - 1) return; // the stadium has its own stands
        for (float d = distance; d <= distance + 60f; d += 15f) if (InBay(route.At(d, hand * (route.Width(d) + 12f)), 14f)) return;
        smallStands.Add(new Vector2(distance, hand));
        Stand(distance, distance + 60f, hand, 7f, 6, false);
    }

    void Fan(float distance, Vector3 foot)
    {
        int piece = Mathf.FloorToInt(distance / Piece);
        if (!crowds.TryGetValue(piece, out FanCrowd crowd)) crowds[piece] = crowd = new FanCrowd();
        int first = crowd.spots.Count;
        Vector3 who = new Vector3(dice.Next(8), (float)dice.NextDouble(), Roll(2.0f, 2.5f));
        for (int i = 0; i < 4; i++) { crowd.spots.Add(foot); crowd.who.Add(who); crowd.corner.Add(new Vector2(i == 1 || i == 2 ? 1f : 0f, i > 1 ? 1f : 0f)); }
        crowd.corners.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        fanCount++;
    }

    void ShowFans(int piece, FanCrowd crowd)
    {
        Mesh mesh = new Mesh { name = "Fans " + piece, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(crowd.spots);
        mesh.SetUVs(0, crowd.corner);
        mesh.SetUVs(1, crowd.who);
        mesh.SetTriangles(crowd.corners, 0);
        mesh.RecalculateBounds();
        Bounds box = mesh.bounds; box.Expand(5f); mesh.bounds = box;
        Show(mesh.name, mesh, fans, false);
    }

    // ------------------------------------------------------------------ things on the water

    // Orange balls show you where the side of the water is.
    void MakeBuoys()
    {
        for (float distance = 110f; distance < route.starts[route.places.Count - 1]; distance += 22f)
            foreach (int hand in new[] { -1, 1 })
            {
                Shape shape = GetAt(things, distance, hand * (route.Width(distance) - 0.2f), 0.25f);
                shape.Paint(Orange, 0.6f, 0f, 0.12f); shape.Bar(new Vector3(0f, -0.6f, 0f), new Vector3(0f, 0.5f, 0f), 0.6f, 0.42f, 9);
                shape.Paint(Snow, 0.4f); shape.Bar(new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.85f, 0f), 0.42f, 0.3f, 9);
                shape.Paint(new Color(1f, 0.85f, 0.4f), 0f, 0f, 3f); shape.Bar(new Vector3(0f, 0.85f, 0f), new Vector3(0f, 1.15f, 0f), 0.13f, 0.13f, 6);
            }
    }

    // The roads in the sky, with fans next to them.
    void MakeSkies(int seed)
    {
        for (int i = 0; i < route.stunts.Count; i++)
        {
            SkyTrack.Kind kind = (SkyTrack.Kind)((i + seed / 101) % 3);
            float distance = route.stunts[i], side = (dice.Next(2) * 2 - 1) * (kind == SkyTrack.Kind.Loop ? 5.5f : kind == SkyTrack.Kind.Spiral ? 9f : 4f);
            SkyTrack sky = new SkyTrack(route, distance, side, kind);
            skies.Add(sky);
            Show("Sky Road " + kind, sky.Draw(), pad, true);
            foreach (Vector3 leg in sky.legs) { int hint = Mathf.RoundToInt(distance / Route.Step); float at = route.Find(leg, ref hint, out float where); blocks.Add(new Block { spot = leg, size = 0.7f, distance = at, side = where }); }
            for (float metres = 24f; metres < sky.Length - 16f; metres += 11f)
            {
                sky.At(metres, out Vector3 spot, out Vector3 ahead, out Vector3 up);
                GameObject model = Instantiate(coinModel, transform);
                Destroy(model.GetComponent<Floating>());
                model.name = "Coin in the sky";
                model.transform.SetPositionAndRotation(spot + up * 1.3f, Quaternion.LookRotation(ahead, up));
                coins.Add(new Coin { spot = spot, model = model.transform, distance = -999f, sky = sky, metres = metres });
            }
            if (distance > 300f) { SmallStand(distance + 10f, 1); SmallStand(distance + 10f, -1); }
        }
    }

    void MakeItems(float difficulty)
    {
        float distance = 230f;
        while (distance < route.FinishLine - 70f)
        {
            if (route.HasStunt(distance)) { distance += 20f; continue; }
            float width = route.Width(distance), bend = Mathf.Abs(route.BendAhead(distance - 25f, distance + 60f));
            float lucky = Roll(0f, 1f);
            if (lucky < 0.30f && bend < 12f)
            {
                AddRamp(distance, Roll(-0.55f, 0.55f) * (width - 5f));
                distance += Roll(85f, 120f);
            }
            else if (lucky < 0.52f) { AddPad(distance, Roll(-0.75f, 0.75f) * (width - 3f)); distance += Roll(28f, 50f); }
            else if (lucky < 0.80f) { AddCoins(distance, width); distance += Roll(55f, 80f); }
            else
            {
                int many = 1 + (dice.NextDouble() < difficulty ? 1 : 0) + (dice.NextDouble() < difficulty * 0.6f ? 1 : 0);
                for (int i = 0; i < many; i++) AddBlock(distance + i * 14f, Roll(-0.85f, 0.85f) * (width - 3f));
                distance += Roll(35f, 60f) + many * 14f;
            }
        }
    }

    // The lava place is dangerous: black rocks with hot cracks, and fountains of lava.
    void LavaDanger(float from, float to, float difficulty)
    {
        int number = 0;
        for (float distance = from + 70f; distance < to - 60f; distance += Mathf.Lerp(44f, 32f, difficulty) + Roll(0f, 9f), number++)
        {
            if (route.HasStunt(distance) || route.HasStunt(distance + 14f)) continue;
            float width = route.Width(distance) - 3f;
            if (number % 3 == 0) Fountain(distance, Roll(-0.7f, 0.7f) * width);
            else if (number % 3 == 1)
            {
                // Two or three rocks next to each other. There is always a way through.
                float gap = Roll(-0.6f, 0.6f) * width;
                for (float side = -width + 1f; side < width; side += Roll(6.5f, 9f))
                    if (Mathf.Abs(side - gap) > 6f && !Taken(distance, side)) HotRock(distance + Roll(-4f, 4f), side, Roll(1.3f, 2.1f));
            }
            else { Fountain(distance, -0.5f * width); Fountain(distance + 12f, 0.5f * width); }
        }
    }

    // Is there already a ramp or a speed pad here?
    bool Taken(float distance, float side)
    {
        foreach (Ramp one in ramps) if (distance > one.distance - 16f && distance < one.distance + 40f && Mathf.Abs(one.side - side) < 6f) return true;
        foreach (SpeedPad one in pads) if (Mathf.Abs(one.distance - distance) < 14f && Mathf.Abs(one.side - side) < 5f) return true;
        foreach (Block one in blocks) if (Mathf.Abs(one.distance - distance) < 8f && Mathf.Abs(one.side - side) < 4f) return true;
        return false;
    }

    void HotRock(float distance, float side, float size)
    {
        Vector3 spot = route.At(distance, side);
        blocks.Add(new Block { spot = spot, size = size, distance = distance, side = side });
        Shape shape = Get(land, distance);
        shape.Paint(new Color(1f, 0.13f, 0.01f), 0f, 0f, 1.1f);
        shape.Rock(spot + Vector3.up * size * 0.18f, Vector3.one * size * 0.80f, dice, 0.05f, 6, 9); // hot inside
        shape.Paint(new Color(0.09f, 0.075f, 0.075f), 0.4f);
        for (int i = 0; i < 15; i++) // black pieces of stone around it. Between them you see the fire
        {
            float angle = i * 2.4f, up = 1f - i / 11f;
            Vector3 way = new Vector3(Mathf.Cos(angle), up, Mathf.Sin(angle)).normalized;
            shape.Rock(spot + way * size * 0.58f + Vector3.up * size * 0.15f, Vector3.one * size * Roll(0.40f, 0.50f), dice, 0.35f, 4, 6);
        }
        shape.Bar(spot + Vector3.up * size * 0.4f, spot + new Vector3(Roll(-0.3f, 0.3f), 1.5f, Roll(-0.3f, 0.3f)) * size * 1.25f, size * 0.5f, 0.06f, 6, false);
    }

    void Fountain(float distance, float side)
    {
        if (Taken(distance, side)) return;
        Vector3 spot = route.At(distance, side);
        Block block = new Block { spot = spot, size = 2f, distance = distance, side = side, lava = true };
        blocks.Add(block);
        GameObject thing = new GameObject("Lava Fountain");
        thing.transform.SetParent(transform, false);
        thing.transform.position = spot;
        Shape clay = new Shape();
        for (int i = 0; i < 18; i++) // a hot spot on the water: yellow in the middle, red outside
        {
            Vector3 P(float r, float k, float y) { float a = k / 18f * Mathf.PI * 2f; r *= 1f + 0.13f * Mathf.Sin(k * 2.1f); return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            int j = (i + 1) % 18;
            clay.Paint(new Color(1f, 0.40f, 0.06f), 0f, 0f, 1.8f); clay.Triangle(Vector3.up * 0.1f, P(1.2f, j, 0.08f), P(1.2f, i, 0.08f));
            clay.Paint(new Color(0.9f, 0.10f, 0.01f), 0f, 0f, 1.0f); clay.Quad(P(1.2f, i, 0.08f), P(1.2f, j, 0.08f), P(2.4f, j, -0.05f), P(2.4f, i, -0.05f));
        }
        GameObject glow = Show("Hot spot", clay.ToMesh("Hot spot"), pad, false);
        glow.transform.SetParent(thing.transform, false);
        ParticleSystem lava = new GameObject("Lava").AddComponent<ParticleSystem>();
        lava.transform.SetParent(thing.transform, false);
        lava.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem.MainModule main = lava.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.7f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.8f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.09f, 0.01f), new Color(1f, 0.32f, 0.04f));
        main.gravityModifier = 1.7f;
        main.maxParticles = 260;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.ShapeModule form = lava.shape;
        form.shapeType = ParticleSystemShapeType.Cone; form.angle = 8f; form.radius = 0.8f;
        ParticleSystemRenderer picture = lava.GetComponent<ParticleSystemRenderer>();
        picture.sharedMaterial = fire;
        picture.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        LavaFountain work = thing.AddComponent<LavaFountain>();
        work.block = block; work.glow = glow.transform; work.lava = lava; work.offset = Roll(0f, 4f);
    }

    // A cloth between two sticks. a and b = where the two fans stand, front = the side of the water.
    void Banner(float distance, Vector3 a, Vector3 b, Vector3 front)
    {
        Vector3 out1 = Vector3.ProjectOnPlane(front - a, b - a);
        out1.y = 0f; out1.Normalize();
        if (Vector3.Dot(Vector3.Cross(Vector3.up, out1), b - a) > 0f) { Vector3 c = a; a = b; b = c; } // a is always on the left when you look at it
        Shape stick = Get(things, distance);
        stick.Paint(new Color(0.85f, 0.87f, 0.9f), 0.6f, 0f, 0f, 0.5f);
        foreach (Vector3 foot in new[] { a, b }) stick.Bar(foot + Vector3.up * 1.3f, foot + Vector3.up * 4.75f, 0.05f, 0.05f, 6, false);
        Shape cloth = Get(banner, distance);
        int first = cloth.spots.Count;
        float number = Roll(0f, 1f);
        cloth.colour = Color.white;
        for (int r = 0; r <= 3; r++) for (int c = 0; c <= 10; c++)
        {
            cloth.made = new Vector4(c / 10f, r / 3f, number, 1f);
            cloth.Add(Vector3.Lerp(a, b, c / 10f) + Vector3.up * Mathf.Lerp(2.35f, 4.7f, r / 3f), out1);
        }
        for (int r = 0; r < 3; r++) for (int c = 0; c < 10; c++) { int k = first + r * 11 + c; cloth.corners.AddRange(new[] { k, k + 11, k + 1, k + 1, k + 11, k + 12 }); }
    }

    void AddRamp(float distance, float side)
    {
        Ramp ramp = new Ramp { distance = distance, side = side, spot = route.At(distance, side) };
        ramps.Add(ramp);
        Shape shape = GetAt(things, distance, side);
        float wide = Ramp.Wide * 0.5f, tall = Ramp.High;
        Vector3 a = new Vector3(-wide, -0.5f, 0f), b = new Vector3(-wide, tall, Ramp.Long), c = new Vector3(wide, tall, Ramp.Long), d = new Vector3(wide, -0.5f, 0f);
        shape.Paint(new Color(0.16f, 0.20f, 0.27f), 0.7f); shape.Quad(a, b, c, d);
        for (int i = 0; i < 4; i++) // arrows that glow
        {
            shape.Paint(i % 2 == 0 ? new Color(0.15f, 0.8f, 1f) : White, 0.5f, 0f, i % 2 == 0 ? 1.8f : 0.6f);
            float t = 0.16f + i * 0.21f;
            Vector3 On(float x, float k) { return Vector3.Lerp(new Vector3(x, -0.5f, 0f), new Vector3(x, tall, Ramp.Long), k) + Vector3.up * 0.04f; }
            shape.Quad(On(-wide * 0.72f, t - 0.09f), On(-wide * 0.72f, t), On(0f, t + 0.1f), On(0f, t + 0.01f));
            shape.Quad(On(0f, t + 0.01f), On(0f, t + 0.1f), On(wide * 0.72f, t), On(wide * 0.72f, t - 0.09f));
        }
        shape.Paint(Orange, 0.6f);
        shape.Bar(a + Vector3.up * 0.1f, b + Vector3.up * 0.1f, 0.22f, 0.22f, 7); shape.Bar(d + Vector3.up * 0.1f, c + Vector3.up * 0.1f, 0.22f, 0.22f, 7);
        shape.Paint(White, 0.5f, 0f, 0f, 0.3f);
        Vector3 e = new Vector3(-wide, -1.5f, Ramp.Long), f = new Vector3(wide, -1.5f, Ramp.Long);
        shape.Quad(f, c, b, e); shape.Triangle(a, e, b); shape.Triangle(d, c, f);
    }

    void AddPad(float distance, float side)
    {
        pads.Add(new SpeedPad { distance = distance, side = side, spot = route.At(distance, side) });
        GameObject thing = new GameObject("Speed Pad", typeof(MeshFilter), typeof(MeshRenderer), typeof(Floating));
        thing.transform.SetParent(transform, false);
        thing.transform.SetPositionAndRotation(route.At(distance, side), Quaternion.LookRotation(route.Ahead(distance)));
        Shape shape = new Shape();
        for (int i = 0; i < 3; i++)
        {
            float z = i * 2f - 2.6f;
            shape.Paint(new Color(1f, 0.55f, 0.1f), 0.2f, 0f, 2.6f);
            shape.Quad(new Vector3(-1.9f, 0.3f, z), new Vector3(-1.9f, 0.3f, z + 1.1f), new Vector3(0f, 0.36f, z + 2.4f), new Vector3(0f, 0.36f, z + 1.3f));
            shape.Quad(new Vector3(0f, 0.36f, z + 1.3f), new Vector3(0f, 0.36f, z + 2.4f), new Vector3(1.9f, 0.3f, z + 1.1f), new Vector3(1.9f, 0.3f, z));
        }
        shape.Paint(Steel, 0.6f, 0f, 0f, 0.4f);
        shape.Bar(new Vector3(-2.3f, 0.1f, -3f), new Vector3(-2.3f, 0.1f, 3.6f), 0.13f, 0.13f, 8); shape.Bar(new Vector3(2.3f, 0.1f, -3f), new Vector3(2.3f, 0.1f, 3.6f), 0.13f, 0.13f, 8);
        thing.GetComponent<MeshFilter>().sharedMesh = shape.ToMesh("Speed Pad");
        thing.GetComponent<MeshRenderer>().sharedMaterial = pad;
        thing.GetComponent<Floating>().rough = route.Rough(distance);
    }

    // A row of snow coins that goes from one side to the other.
    void AddCoins(float distance, float width)
    {
        float side = Roll(-0.7f, 0.7f) * (width - 4f), to = Mathf.Clamp(side + Roll(-9f, 9f), -width + 4f, width - 4f);
        for (int i = 0; i < 6; i++)
        {
            float d = distance + i * 7f;
            GameObject model = Instantiate(coinModel, transform);
            model.name = "Coin";
            Vector3 spot = route.At(d, Mathf.Lerp(side, to, i / 5f));
            model.transform.position = spot;
            Floating floating = model.GetComponent<Floating>();
            if (floating != null) floating.rough = route.Rough(d);
            coins.Add(new Coin { spot = spot, model = model.transform, distance = d });
        }
    }

    void AddBlock(float distance, float side)
    {
        if (distance > route.FinishLine - 40f || route.HasStunt(distance)) return;
        float size = Roll(1.3f, 2.3f);
        Vector3 spot = route.At(distance, side);
        blocks.Add(new Block { spot = spot, size = size, distance = distance, side = side });
        Shape shape = Get(things, distance);
        switch (route.places[route.PlaceNumber(distance)].kind)
        {
            case PlaceKind.Arctic: case PlaceKind.IceCave:
                shape.Paint(new Color(0.62f, 0.86f, 0.97f), 0.9f, 1f, 0.05f); shape.Rock(spot + Vector3.up * 0.5f, new Vector3(size, size * 1.25f, size), dice, 0.35f, 5, 7); break;
            case PlaceKind.Jungle: shape.Paint(new Color(0.36f, 0.35f, 0.28f), 0.3f); shape.Rock(spot + Vector3.up * 0.2f, new Vector3(size, size, size), dice, 0.35f, 5, 7); break;
            case PlaceKind.Volcano: shape.Paint(new Color(0.12f, 0.09f, 0.09f), 0.5f); shape.Rock(spot + Vector3.up * 0.3f, new Vector3(size, size * 1.3f, size), dice, 0.4f, 5, 7); shape.Paint(new Color(1f, 0.35f, 0.05f), 0f, 0f, 2f); shape.Rock(spot + Vector3.up * 0.3f, new Vector3(size, size * 1.3f, size) * 0.72f, dice, 0.1f, 5, 7); break;
            case PlaceKind.Desert: shape.Paint(new Color(0.68f, 0.34f, 0.19f), 0.2f); shape.Rock(spot + Vector3.up * 0.3f, new Vector3(size, size * 1.2f, size), dice, 0.35f, 5, 7); break;
            default:
                // A yellow sea mine with spikes.
                shape.Paint(new Color(0.95f, 0.65f, 0.05f), 0.7f); shape.Rock(spot + Vector3.up * 0.5f, Vector3.one * size * 0.95f, dice, 0.02f, 8, 12);
                shape.Paint(Steel, 0.6f, 0f, 0f, 0.6f);
                for (int i = 0; i < 9; i++) { Vector3 way = Quaternion.Euler(-20f - 35f * (i % 3), i * 40f, 0f) * Vector3.forward; shape.Bar(spot + Vector3.up * 0.5f + way * size * 0.8f, spot + Vector3.up * 0.5f + way * size * 1.25f, 0.13f, 0.1f, 6); }
                break;
        }
    }
}
