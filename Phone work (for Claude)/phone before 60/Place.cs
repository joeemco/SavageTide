using UnityEngine;

public enum PlaceKind { Arctic, IceCave, Jungle, Volcano, Stadium, Desert, StormSea }

// One place on the map, like the ice cave or the volcano. It knows its colours and how rough the water is.
// Every map has 5 places. The first one is always the arctic, and the last one is always the big stadium.
public class Place
{
    public PlaceKind kind;
    public string name;
    public float length = 1350f;    // metres
    public float halfWidth = 20f;  // from the middle of the water to the side
    public float rough = 1f;       // how high the waves are
    public Color skyTop, skyMid, skyLow, sun, water, deep, fog;
    public float light = 1f;       // how bright the light from the sky is
    public float fogMuch = 0.0022f;
    public float aurora, stars, clouds = 0.4f;

    static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color colour); return colour; }

    public static Place Of(PlaceKind kind)
    {
        switch (kind)
        {
            case PlaceKind.Arctic:
                return new Place { kind = kind, name = "ARCTIC START", length = 1350f, halfWidth = 24f, rough = 0.75f,
                    skyTop = C("1F4E8C"), skyMid = C("A9CFE8"), skyLow = C("7FA6BF"), sun = C("FFE3BD"), water = C("1B4F6C"), fog = C("B4D3E6"),
                    fogMuch = 0.0021f, aurora = 0.75f, clouds = 0.35f };
            case PlaceKind.IceCave:
                return new Place { kind = kind, name = "CRYSTAL CAVE", length = 950f, halfWidth = 15f, rough = 0.35f,
                    skyTop = C("0C2C52"), skyMid = C("2E7FB5"), skyLow = C("143B5C"), sun = C("7FBFE8"), water = C("12688A"), fog = C("1C5478"),
                    light = 0.95f, fogMuch = 0.0055f, clouds = 0f };
            case PlaceKind.Jungle:
                return new Place { kind = kind, name = "LOST JUNGLE", length = 1350f, halfWidth = 18f, rough = 0.6f,
                    skyTop = C("2F78B8"), skyMid = C("CFE6D8"), skyLow = C("5C7A5E"), sun = C("FFE9B8"), water = C("1B5A55"), fog = C("BFD8C4"),
                    fogMuch = 0.0030f, clouds = 0.5f };
            case PlaceKind.Volcano:
                return new Place { kind = kind, name = "VOLCANO PASS", length = 1350f, halfWidth = 18f, rough = 1f,
                    skyTop = C("2A1A24"), skyMid = C("B4532C"), skyLow = C("6B4438"), sun = C("FFC896"), water = C("22343C"), fog = C("7A3A28"),
                    light = 1.15f, fogMuch = 0.0036f, clouds = 0.85f };
            case PlaceKind.Desert:
                return new Place { kind = kind, name = "RED CANYON", length = 1350f, halfWidth = 19f, rough = 0.7f,
                    skyTop = C("2C6DB5"), skyMid = C("F0D2A4"), skyLow = C("A8764C"), sun = C("FFDFA6"), water = C("21666E"), fog = C("E8CBA0"),
                    fogMuch = 0.0024f, clouds = 0.15f };
            case PlaceKind.StormSea:
                return new Place { kind = kind, name = "STORM SEA", length = 1350f, halfWidth = 26f, rough = 1.7f,
                    skyTop = C("222C38"), skyMid = C("7C8C98"), skyLow = C("4C5A64"), sun = C("B8C4CC"), water = C("1C3C48"), fog = C("75858F"),
                    light = 0.8f, fogMuch = 0.0042f, clouds = 1f };
            default:
                return new Place { kind = PlaceKind.Stadium, name = "YETI STADIUM", length = 1350f, halfWidth = 24f, rough = 0.6f,
                    skyTop = C("1D5FA8"), skyMid = C("BBD9EE"), skyLow = C("6F8DA3"), sun = C("FFF0D2"), water = C("1B4763"), fog = C("BCD6E8"),
                    fogMuch = 0.0017f, clouds = 0.55f };
        }
    }
}
