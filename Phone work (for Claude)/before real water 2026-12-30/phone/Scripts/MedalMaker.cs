using UnityEngine;

// Makes a medal on a ribbon. It fits exactly around the neck of a yeti.
public static class MedalMaker
{
    public static readonly Color[] Colours = { new Color(1f, 0.68f, 0.14f), new Color(0.78f, 0.82f, 0.88f), new Color(0.74f, 0.40f, 0.18f) };
    public static readonly string[] Names = { "GOLD", "SILVER", "BRONZE" };

    // The way of the ribbon: from the back of the neck, over the shoulder, to the chest.
    static readonly Vector3[] Way =
    {
        new Vector3(0f, 1.56f, -0.30f), new Vector3(0.14f, 1.61f, -0.29f), new Vector3(0.25f, 1.66f, -0.18f), new Vector3(0.29f, 1.665f, -0.02f),
        new Vector3(0.265f, 1.61f, 0.15f), new Vector3(0.22f, 1.52f, 0.25f), new Vector3(0.165f, 1.42f, 0.305f), new Vector3(0.09f, 1.31f, 0.31f), new Vector3(0.012f, 1.21f, 0.305f)
    };

    public static GameObject Make(int which, Material paint)
    {
        Shape clay = new Shape();
        for (int hand = -1; hand <= 1; hand += 2)
            for (int stripe = 0; stripe < 3; stripe++)
            {
                clay.Paint(stripe == 1 ? new Color(0.92f, 0.94f, 0.97f) : new Color(0.06f, 0.24f, 0.55f), 0.3f);
                for (int i = 0; i + 1 < Way.Length; i++)
                {
                    Vector3 a = Edge(i, hand, stripe), b = Edge(i, hand, stripe + 1), c = Edge(i + 1, hand, stripe + 1), d = Edge(i + 1, hand, stripe);
                    clay.Quad(a, b, c, d); clay.Quad(d, c, b, a);
                }
            }
        Vector3 middle = new Vector3(0f, 1.08f, 0.315f);
        clay.Paint(Colours[which], 1f, 0f, 0.12f, 0.75f);
        clay.Bar(middle - Vector3.forward * 0.018f, middle + Vector3.forward * 0.018f, 0.135f, 0.135f, 28);
        clay.Paint(Color.Lerp(Colours[which], Color.black, 0.35f), 0.8f, 0f, 0f, 0.7f);
        clay.Bar(middle + Vector3.forward * 0.012f, middle + Vector3.forward * 0.022f, 0.112f, 0.112f, 28);
        clay.Paint(Color.Lerp(Colours[which], Color.white, 0.25f), 1f, 0f, 0.15f, 0.7f);
        for (int i = 0; i < 3; i++) clay.Box(middle + Vector3.forward * 0.024f, new Vector3(0.17f, 0.022f, 0.012f), Quaternion.Euler(0f, 0f, 30f + i * 60f)); // a snow star
        clay.Bar(new Vector3(0f, 1.225f, 0.31f), new Vector3(0f, 1.20f, 0.315f), 0.028f, 0.028f, 10);
        GameObject medal = new GameObject("Medal " + Names[which], typeof(MeshFilter), typeof(MeshRenderer));
        medal.GetComponent<MeshFilter>().sharedMesh = clay.ToMesh("Medal");
        medal.GetComponent<MeshRenderer>().sharedMaterial = paint;
        return medal;
    }

    static Vector3 Edge(int i, int hand, int stripe)
    {
        Vector3 spot = Way[i], along = (Way[Mathf.Min(i + 1, Way.Length - 1)] - Way[Mathf.Max(i - 1, 0)]).normalized;
        Vector3 outside = new Vector3(spot.x, i > 1 && i < 5 ? 0.35f : 0f, spot.z).normalized;
        spot += Vector3.Cross(along, outside).normalized * ((stripe - 1.5f) * 0.024f);
        spot.x *= hand;
        return spot;
    }

    // Around his neck. It moves together with his chest.
    public static void Wear(GameObject medal, YetiRider yeti)
    {
        medal.transform.SetParent(yeti.spine, false);
        medal.transform.localPosition = new Vector3(0f, -1.05f, 0f);
        medal.transform.localRotation = Quaternion.identity;
        medal.transform.localScale = Vector3.one;
    }
}
