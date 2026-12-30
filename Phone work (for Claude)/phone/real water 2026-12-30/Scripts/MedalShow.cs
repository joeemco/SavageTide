using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// After 3 races: the best 3 yetis stand in the stadium, and the black yeti brings the medal.
public class MedalShow : MonoBehaviour
{
    public MapMaker map;
    public Air air;
    public Camera eye;
    public GameObject yetiPrefab;
    public Material vehiclePaint, drops;
    public AudioClip crowdSound, cheerSound;

    static readonly float[] BlockHigh = { 0.75f, 0.5f, 0.34f }, BlockSide = { 0f, 2.35f, -2.35f };
    const float Floor = 1.1f, Front = 1.05f;

    Transform place;
    readonly List<YetiRider> winners = new List<YetiRider>();
    YetiRider black, lofi, star;     // star = the one who gets the medal
    GameObject medal;
    int starPlace, yourPlace, prize;
    bool opened, given, shown;
    float clock;
    string divisionName, nextName;
    RectTransform canvas;
    TMP_Text title, under;
    readonly List<ParticleSystem> fountains = new List<ParticleSystem>();
    AudioSource sounds;
    Vector3 handsFrom;

    void Start()
    {
        Time.timeScale = 1f;
        Application.targetFrameRate = Looks.Frames;
        List<int> table = CountPoints();

        Place start = Place.Of(PlaceKind.Arctic), stadium = Place.Of(PlaceKind.Stadium);
        start.length = 420f; stadium.length = 620f;
        Route route = new Route(5, new List<Place> { start, stadium }, 0f);
        Waves.strength = 0.7f; Waves.clock = 20f; Waves.Tick(0f);
        air.night = 0f;
        Shader.SetGlobalVector("_HairWind", new Vector4(0.12f, 0f, 0f, 0f));
        air.Prepare();
        map.Build(route, 5, -1f);
        float where = start.length + 270f;
        air.Show(route, where);
        place = new GameObject("Podium").transform;
        place.SetPositionAndRotation(route.At(where), Quaternion.LookRotation(route.Ahead(where)));
        MakePodium();

        List<RacerInfo> racers = GameData.Racers;
        for (int i = 0; i < 3; i++)
        {
            YetiRider one = Yeti(racers[table[i]].fur, new Vector3(BlockSide[i], Floor + BlockHigh[i], 0f), 0f, 0.92f);
            winners.Add(one);
            if (table[i] == 0) lofi = one;
        }
        starPlace = lofi != null ? yourPlace : 0;
        star = winners[starPlace];
        for (int i = 0; i < 3; i++) if (i != starPlace) MedalMaker.Wear(MedalMaker.Make(i, vehiclePaint), winners[i]);
        if (lofi == null) lofi = Yeti(racers[0].fur, new Vector3(-5.6f, Floor, 0.6f), 30f, 0.92f); // no medal, but he looks at the winners
        black = Yeti(new Color(0.035f, 0.036f, 0.042f), Black(0f), 270f, 1.06f);
        medal = MedalMaker.Make(starPlace, vehiclePaint);

        Vector4[] spots = new Vector4[7];
        for (int i = 0; i < 7; i++) spots[i] = place.position;
        Shader.SetGlobalVectorArray("_Racers", spots);
        Shader.SetGlobalFloat("_Party", 1f);

        AudioSource crowd = gameObject.AddComponent<AudioSource>();
        crowd.clip = crowdSound; crowd.loop = true; crowd.volume = 0.5f; crowd.Play();
        sounds = gameObject.AddComponent<AudioSource>();
        canvas = Ui.Screen("Medal Screen");
        title = Ui.Text(canvas, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1500f, 130f), "THE MEDALS", 110f, Color.white);
        under = Ui.Text(title.transform, new Vector2(0.5f, 0f), new Vector2(0f, -50f), new Vector2(1300f, 60f), divisionName, 46f, Ui.Gold);
        Step(0f);
    }

    // Who has the most points? It also gives you the prize and opens the next division.
    List<int> CountPoints()
    {
        Save save = Save.Now;
        if (save.division < 0 || save.race < GameData.RacesInDivision)
        {
            // Somebody pressed Play in this scene. Then we only pretend.
            divisionName = GameData.Divisions[0].name;
            yourPlace = 0;
            return new List<int> { 0, 1, 2, 3, 4, 5, 6 };
        }
        List<int> table = save.Table();
        DivisionInfo division = GameData.Divisions[save.division];
        divisionName = division.name;
        yourPlace = table.IndexOf(0);
        if (yourPlace < 3)
        {
            prize = Mathf.RoundToInt(division.prize * new[] { 1f, 0.6f, 0.4f }[yourPlace]);
            save.coins += prize;
            int old = save.medals[save.division];
            if (old == 0 || yourPlace + 1 < old) save.medals[save.division] = yourPlace + 1;
            if (save.division + 2 > save.openDivisions && save.division + 1 < GameData.Divisions.Count)
            {
                save.openDivisions = save.division + 2;
                opened = true;
                nextName = GameData.Divisions[save.division + 1].name;
            }
        }
        save.division = -1;
        save.race = 0;
        save.Write();
        return table;
    }

    YetiRider Yeti(Color fur, Vector3 spot, float turn, float size)
    {
        YetiRider one = Instantiate(yetiPrefab, place).GetComponent<YetiRider>();
        one.transform.localPosition = spot;
        one.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        one.transform.localScale = Vector3.one * size;
        one.SetFur(fur);
        one.Hair(12);
        one.pose = Pose.Stand;
        return one;
    }

    void MakePodium()
    {
        Shape clay = new Shape();
        Color dark = new Color(0.07f, 0.10f, 0.15f), white = new Color(0.86f, 0.90f, 0.94f);
        clay.Paint(white, 0.6f); clay.Box(new Vector3(0f, Floor - 0.45f, 0.4f), new Vector3(17f, 0.9f, 9f));
        clay.Paint(dark, 0.8f); clay.Box(new Vector3(0f, Floor - 0.04f, 0.4f), new Vector3(16.4f, 0.1f, 8.4f));
        clay.Paint(new Color(0.2f, 0.7f, 1f), 0.5f, 0f, 1.6f); clay.Box(new Vector3(0f, Floor - 0.3f, 4.92f), new Vector3(16.6f, 0.1f, 0.05f));
        for (int i = 0; i < 3; i++)
        {
            clay.Paint(white, 0.7f); clay.Box(new Vector3(BlockSide[i], Floor + BlockHigh[i] * 0.5f, 0f), new Vector3(2.2f, BlockHigh[i], 1.8f));
            clay.Paint(MedalMaker.Colours[i], 1f, 0f, 0.05f, 0.7f); clay.Box(new Vector3(BlockSide[i], Floor + BlockHigh[i] - 0.03f, 0f), new Vector3(2.28f, 0.08f, 1.88f));
            TextMeshPro number = new GameObject("Number", typeof(RectTransform)).AddComponent<TextMeshPro>();
            number.font = Resources.Load<TMP_FontAsset>("Race Font");
            number.transform.SetParent(place, false);
            number.transform.localPosition = new Vector3(BlockSide[i], Floor + BlockHigh[i] * 0.5f - 0.04f, 0.915f);
            number.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            number.rectTransform.sizeDelta = new Vector2(2f, 1f);
            number.text = (i + 1).ToString(); number.fontSize = BlockHigh[i] * 9f; number.alignment = TextAlignmentOptions.Center; number.color = dark; number.fontStyle = FontStyles.Bold;
        }
        GameObject podium = new GameObject("Blocks", typeof(MeshFilter), typeof(MeshRenderer));
        podium.transform.SetParent(place, false);
        podium.GetComponent<MeshFilter>().sharedMesh = clay.ToMesh("Podium");
        podium.GetComponent<MeshRenderer>().sharedMaterial = vehiclePaint;
        // Water that shoots up when you get the medal.
        for (int i = 0; i < 6; i++)
        {
            ParticleSystem one = new GameObject("Fountain").AddComponent<ParticleSystem>();
            one.transform.SetParent(place, false);
            one.transform.localPosition = new Vector3((i % 2 == 0 ? -1f : 1f) * (10f + i / 2 * 3.2f), 0f, -3f + i / 2 * 2f);
            one.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem.MainModule main = one.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(11f, 16f); main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.5f); main.startLifetime = 2.1f; main.gravityModifier = 1.3f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f); main.maxParticles = 260; main.startColor = new Color(1f, 1f, 1f, 0.75f);
            ParticleSystem.EmissionModule emission = one.emission; emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = one.shape; shape.angle = 4f; shape.radius = 0.15f;
            one.GetComponent<ParticleSystemRenderer>().sharedMaterial = drops;
            fountains.Add(one);
        }
    }

    // Where does the black yeti walk? From the right side to the front of the star, and later one step back.
    Vector3 Black(float time)
    {
        Vector3 from = new Vector3(7.2f, Floor, 2.7f), way = new Vector3(BlockSide[starPlace] + 0.6f, Floor, 2.6f), front = new Vector3(BlockSide[starPlace], Floor, Front + 0.42f), aside = front + new Vector3(0.9f, 0f, 1.1f), after = new Vector3(5.1f, Floor, 1.7f);
        if (time < 5.2f) return Vector3.Lerp(from, way, Mathf.InverseLerp(2.2f, 5.2f, time));
        if (time < 6f) return Vector3.Lerp(way, front, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.2f, 6f, time)));
        if (time < 9f) return Vector3.Lerp(front, aside, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(8.2f, 9f, time)));
        return Vector3.Lerp(aside, after, Mathf.InverseLerp(9f, 11.4f, time));
    }

    void Update()
    {
        Waves.Tick(Time.deltaTime);
        clock += Time.deltaTime;
        Step(clock);
    }

    void Step(float t)
    {
        // The black yeti
        Vector3 now = Black(t), next = Black(t + 0.1f), move = next - now;
        black.transform.localPosition = now;
        black.walk = Mathf.MoveTowards(black.walk, move.magnitude > 0.02f ? 1f : 0f, Time.deltaTime * 5f);
        float turn = move.magnitude > 0.02f && (t < 7f || t > 9f) ? Mathf.Atan2(move.x, move.z) * Mathf.Rad2Deg : t < 9f ? 180f : 335f;
        black.transform.localRotation = Quaternion.Euler(0f, Mathf.MoveTowardsAngle(black.transform.localEulerAngles.y, turn, t == 0f ? 999f : Time.deltaTime * 260f), 0f);
        black.lookAt = t > 9f ? Vector3.zero : new Vector3(-8f, 0f, 0f);

        // The medal: first in his hands, then over the head of the star, then around his neck.
        star.bow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5.8f, 6.5f, t)) - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7.7f, 8.4f, t));
        if (!given)
        {
            Quaternion way = black.transform.rotation * Quaternion.Euler(0f, 180f, 0f);
            Vector3 carry = black.transform.TransformPoint(new Vector3(0f, 1.42f, 0.62f)) - way * new Vector3(0f, 1.6f, 0f);
            Vector3 neck = star.spine.TransformPoint(new Vector3(0f, -1.05f, 0f)), high = star.spine.TransformPoint(new Vector3(0f, -1.05f + 0.55f, 0.05f));
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.2f, 7f, t)), down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7f, 7.6f, t));
            medal.transform.localScale = Vector3.one * 0.92f;
            medal.transform.position = Vector3.Lerp(Vector3.Lerp(carry, high, up), neck, down);
            medal.transform.rotation = Quaternion.Slerp(way, star.spine.rotation, up);
            Vector3 one = medal.transform.TransformPoint(new Vector3(-0.31f, 1.62f, 0.12f)), two = medal.transform.TransformPoint(new Vector3(0.31f, 1.62f, 0.12f));
            black.holdRight = one; black.holdLeft = two;
            handsFrom = black.transform.InverseTransformPoint(one);
            if (t >= 7.6f)
            {
                given = true;
                MedalMaker.Wear(medal, star);
                if (cheerSound != null) sounds.PlayOneShot(cheerSound, 1f);
            }
        }
        else
        {
            // His arms go down again.
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7.6f, 8.5f, t));
            if (k < 1f)
            {
                Vector3 right = Vector3.Lerp(handsFrom, new Vector3(0.62f, 0.93f, 0.05f), k);
                black.holdRight = black.transform.TransformPoint(right);
                black.holdLeft = black.transform.TransformPoint(new Vector3(-right.x, right.y, right.z));
            }
            else { black.holdRight = null; black.holdLeft = null; }
        }
        bool happy = t > 8.4f;
        for (int i = 0; i < winners.Count; i++) winners[i].pose = i == starPlace ? (happy || t < 1.8f ? Pose.Cheer : Pose.Stand) : (happy ? Pose.Cheer : Pose.Wave);
        if (yourPlace > 2) lofi.pose = Pose.Stand;
        foreach (ParticleSystem one in fountains) { ParticleSystem.EmissionModule emission = one.emission; emission.rateOverTime = happy && t < 14f ? 110f : 0f; }

        // The camera
        Vector3 starSpot = new Vector3(BlockSide[starPlace], Floor + BlockHigh[starPlace], 0f), from, look; float view;
        if (t < 3.2f) { float k = t / 3.2f; from = Vector3.Lerp(new Vector3(-15f, 7.5f, 17f), new Vector3(-7f, 4.2f, 12f), Mathf.SmoothStep(0f, 1f, k)); look = new Vector3(0f, 2.6f, 0f); view = 52f; }
        else if (t < 5.7f) { from = new Vector3(starSpot.x - 1.6f, 2.9f, 8.6f - (t - 3.2f) * 0.35f); look = new Vector3(starSpot.x + 1.3f, 2.35f, 0.8f); view = 46f; }
        else if (t < 8.6f) { from = starSpot + new Vector3(-3.1f + (t - 5.7f) * 0.12f, 1.75f, 3.1f); look = starSpot + new Vector3(0.15f, 1.15f, 0.55f); view = 42f; }
        else { float k = Mathf.Min(1f, (t - 8.6f) / 6f); from = starSpot + Vector3.Lerp(new Vector3(-0.7f, 1.6f, 3.4f), new Vector3(-1.6f, 2.3f, 7.6f), Mathf.SmoothStep(0f, 1f, k)); look = starSpot + new Vector3(0f, 1.35f - k * 0.35f, 0f); view = 44f; }
        if (yourPlace > 2 && t > 8.6f) { from = new Vector3(-3.5f, 3.2f, 9f); look = new Vector3(-1.6f, 2.1f, 0f); view = 50f; }
        eye.transform.position = place.TransformPoint(from);
        eye.transform.rotation = Quaternion.LookRotation(place.TransformPoint(look) - eye.transform.position);
        eye.fieldOfView = view;

        title.alpha = under.alpha = Mathf.Clamp01(5f - t);
        if (t > 10.2f && !shown) { shown = true; ShowWords(); }
    }

    void ShowWords()
    {
        UnityEngine.UI.Image box = Ui.Box(canvas, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1380f, 330f), Ui.Dark, "Words");
        bool won = yourPlace < 3;
        Ui.Box(box.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1380f, 6f), won ? MedalMaker.Colours[yourPlace] : Ui.Line);
        Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(1300f, 100f), won ? MedalMaker.Names[yourPlace] + " MEDAL FOR LOFI!" : "LOFI IS " + Ui.PlaceWord(yourPlace + 1) + ". NO MEDAL THIS TIME", 78f, won ? Ui.Gold : Color.white);
        string words = !won ? "The best 3 get a medal. Buy an upgrade in the shop and try again!" : opened ? $"+ {prize} coins.   {nextName} is open now!" : $"+ {prize} coins.";
        Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(1300f, 60f), words, 40f, Ui.Soft);
        Ui.Button(box.transform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(520f, 104f), "GO ON", 56f, Ui.Line, Ui.Dark, () => SceneManager.LoadScene("Menu"));
    }

    void OnDestroy() { Shader.SetGlobalFloat("_Party", 0f); }
}
