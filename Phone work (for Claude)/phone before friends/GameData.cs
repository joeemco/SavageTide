using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class VehicleInfo { public string name, words; public int price, shape; public float speed, push, turn, boost; public Color paint, paint2; }
public class RacerInfo { public string name, words; public int shape; public float good; public Color fur, paint, paint2; }
public class DivisionInfo { public string name; public int seed, prize; public List<Place> places = new List<Place>(); public float wild, waves, robotSpeed, hard, night; }

// Reads the three text files in the folder Resources: Vehicles, Racers and Divisions.
public static class GameData
{
    public const int RacesInDivision = 3;
    public static readonly int[] Points = { 10, 8, 6, 5, 4, 3, 2 }; // for place 1, 2, 3 ...

    static List<VehicleInfo> vehicles;
    static List<RacerInfo> racers;
    static List<DivisionInfo> divisions;

    public static List<VehicleInfo> Vehicles { get { if (vehicles == null) Read(); return vehicles; } }
    public static List<RacerInfo> Racers { get { if (racers == null) Read(); return racers; } }
    public static List<DivisionInfo> Divisions { get { if (divisions == null) Read(); return divisions; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { vehicles = null; racers = null; divisions = null; }

    static float Number(string text) { return float.Parse(text, CultureInfo.InvariantCulture); }
    static Color Paint(string text) { ColorUtility.TryParseHtmlString(text, out Color colour); return colour; }

    static IEnumerable<string[]> Lines(string file)
    {
        foreach (string line in Resources.Load<TextAsset>(file).text.Split('\n'))
        {
            if (line.Trim() == "" || line.StartsWith("//")) continue;
            string[] parts = line.Split('|');
            for (int i = 0; i < parts.Length; i++) parts[i] = parts[i].Trim();
            yield return parts;
        }
    }

    static void Read()
    {
        vehicles = new List<VehicleInfo>();
        foreach (string[] p in Lines("Vehicles"))
            vehicles.Add(new VehicleInfo { name = p[0], price = (int)Number(p[1]), speed = Number(p[2]), push = Number(p[3]), turn = Number(p[4]), boost = Number(p[5]), shape = (int)Number(p[6]), paint = Paint(p[7]), paint2 = Paint(p[8]), words = p[9] });
        racers = new List<RacerInfo>();
        foreach (string[] p in Lines("Racers"))
            racers.Add(new RacerInfo { name = p[0], fur = Paint(p[1]), shape = (int)Number(p[2]), paint = Paint(p[3]), paint2 = Paint(p[4]), good = Number(p[5]), words = p[6] });
        divisions = new List<DivisionInfo>();
        foreach (string[] p in Lines("Divisions"))
        {
            DivisionInfo one = new DivisionInfo { name = p[0], seed = (int)Number(p[1]), wild = Number(p[3]), waves = Number(p[4]), robotSpeed = Number(p[5]), hard = Number(p[6]), night = Number(p[7]), prize = (int)Number(p[8]) };
            foreach (string kind in p[2].Split(' ')) one.places.Add(Place.Of((PlaceKind)System.Enum.Parse(typeof(PlaceKind), kind)));
            divisions.Add(one);
        }
    }
}
