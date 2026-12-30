using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Everything you read during a race: your place, the time, your speed, the boost, and how far it still is.
public class RaceScreen : MonoBehaviour
{
    RaceManager race;
    RectTransform canvas;
    TMP_Text place, clock, speed, coins, message, bigCount, placeName, hint;
    Image boost, boostBack;
    readonly List<RectTransform> dots = new List<RectTransform>();
    RectTransform line, namePlate;
    float messageTime, countTime, nameTime, pop;
    int lastPlace = -1;
    GameObject pausePage;
    const float LineLong = 860f;

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

    public void Begin(RaceManager race, RectTransform canvas)
    {
        this.race = race;
        this.canvas = canvas;

        Image left = Ui.Box(canvas, new Vector2(0f, 1f), new Vector2(30f, -28f), new Vector2(300f, 150f), Ui.Dark, "Place");
        Ui.Box(left.transform, new Vector2(0f, 0f), Vector2.zero, new Vector2(300f, 6f), Ui.Line);
        place = Ui.Text(left.transform, Middle, new Vector2(0f, 4f), new Vector2(270f, 140f), "", 110f, Color.white);
        Image right = Ui.Box(canvas, new Vector2(1f, 1f), new Vector2(-30f, -28f), new Vector2(330f, 150f), Ui.Dark, "Clock");
        Ui.Box(right.transform, new Vector2(0f, 0f), Vector2.zero, new Vector2(330f, 6f), Ui.Line);
        clock = Ui.Text(right.transform, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(300f, 78f), "0:00.00", 62f, Color.white);
        coins = Ui.Text(right.transform, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(300f, 48f), "", 36f, Ui.Gold);

        // The line on top: every dot is a racer.
        Image back = Ui.Box(canvas, new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(LineLong, 12f), new Color(0.03f, 0.07f, 0.12f, 0.75f), "Way");
        line = back.rectTransform;
        for (int i = 1; i < race.route.places.Count; i++) Ui.Box(line, new Vector2(0f, 0.5f), new Vector2(Along(race.route.starts[i]), 0f), new Vector2(4f, 26f), new Color(1f, 1f, 1f, 0.5f));
        for (int i = 6; i >= 0; i--)
        {
            Image dot = Ui.Box(line, new Vector2(0f, 0.5f), Vector2.zero, i == 0 ? new Vector2(24f, 44f) : new Vector2(15f, 27f), race.racers[i].fur, race.racers[i].name);
            dots.Insert(0, dot.rectTransform);
            dot.gameObject.SetActive(!race.Away(i));
        }

        boostBack = Ui.Box(canvas, new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(520f, 40f), Ui.Dark, "Boost");
        boost = Ui.Box(boostBack.transform, new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(510f, 30f), Ui.Line, "Bar");
        Ui.Text(boostBack.transform, Middle, Vector2.zero, new Vector2(400f, 34f), "BOOST", 26f, Color.white);
        speed = Ui.Text(canvas, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(520f, 84f), "", 66f, Color.white);

        message = Ui.Text(canvas, Middle, new Vector2(0f, 235f), new Vector2(1200f, 110f), "", 74f, Color.white);
        bigCount = Ui.Text(canvas, Middle, new Vector2(0f, 90f), new Vector2(1000f, 420f), "", 340f, Color.white);
        namePlate = Ui.Box(canvas, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(720f, 96f), Ui.Dark, "Name of the place").rectTransform;
        placeName = Ui.Text(namePlate, Middle, Vector2.zero, new Vector2(690f, 84f), "", 58f, Ui.Line);
        namePlate.gameObject.SetActive(false);
        hint = Ui.Text(canvas, new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(1500f, 60f), TouchButtons.Use ? (TouchButtons.Tilt ? "TILT YOUR PHONE TO STEER" : "") : "ARROWS = DRIVE     W = BRAKE     SPACE = BOOST     E IN THE AIR = TRICK", 38f, Color.white);
        Ui.Text(canvas, new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(LineLong, 44f), (QuickGame.lesson ? "LESSON" : race.WithFriends ? "WITH FRIENDS" : QuickGame.on ? "QUICK GAME" : race.division.name + "   RACE " + Mathf.Min(Save.Now.race + 1, GameData.RacesInDivision) + " / " + GameData.RacesInDivision), 28f, Color.white);
        if (TouchButtons.Use) Ui.Button(canvas, new Vector2(1f, 1f), new Vector2(-380f, -28f), new Vector2(90f, 90f), "II", 48f, Ui.Dark, Color.white, () => race.Pause(true));
    }

    float Along(float distance) { return Mathf.Clamp01((distance - Route.StartLine) / (race.route.FinishLine - Route.StartLine)) * LineLong; }

    public void Say(string words, Color colour, float seconds = 1.4f) { message.text = words; message.color = colour; messageTime = seconds; }

    public void Count(int number)
    {
        bigCount.text = number == 0 ? "GO!" : number.ToString();
        bigCount.color = number == 0 ? Ui.Gold : Color.white;
        countTime = 1f;
    }

    public void ShowPlace(int now, int before)
    {
        place.text = Ui.PlaceWord(now) + "<size=45%> / " + race.HowMany + "</size>";
        place.color = now == 1 ? Ui.Gold : Color.white;
        if (before > 0) pop = 1f;
    }

    void Update()
    {
        if (race == null || race.over) return;
        float dt = Time.deltaTime;
        WaterBike you = race.You;
        if (Time.frameCount % (Phone.Light ? 5 : 1) == 0) // new letters are work, so a phone writes them only 12 times in a second
        {
            clock.text = Ui.Clock(race.times[0] >= 0f ? race.times[0] : race.clock);
            coins.text = "COINS  " + you.coins;
            speed.text = Mathf.RoundToInt(you.speed * 3.6f) + "<size=50%> KM/H</size>";
        }
        boost.rectTransform.sizeDelta = new Vector2(510f * you.boost, 30f);
        boost.color = you.boosting ? Ui.Gold : Ui.Line;
        for (int i = 0; i < 7; i++) dots[i].anchoredPosition = new Vector2(Along(race.bikes[i].distance) - dots[i].sizeDelta.x * 0.5f, 0f);

        pop = Mathf.MoveTowards(pop, 0f, dt * 3f);
        place.transform.localScale = Vector3.one * (1f + pop * 0.35f);
        messageTime -= dt;
        message.alpha = Mathf.Clamp01(messageTime * 3f);
        message.transform.localScale = Vector3.one * (1f + Mathf.Clamp(messageTime - 1.2f, 0f, 0.2f) * (messageTime > 1.41f ? 0f : 1.5f));
        countTime -= dt;
        bigCount.alpha = Mathf.Clamp01(countTime * 2f);
        bigCount.transform.localScale = Vector3.one * (0.75f + Mathf.Clamp01(countTime) * 0.4f);
        hint.alpha = QuickGame.lesson ? 0f : Mathf.Clamp01(9f - race.clock);

        int now = race.route.PlaceNumber(you.distance);
        if (now != lastPlace) { lastPlace = now; placeName.text = race.route.places[now].name; nameTime = 3.4f; namePlate.gameObject.SetActive(true); }
        nameTime -= dt;
        if (nameTime < 0f && namePlate.gameObject.activeSelf) namePlate.gameObject.SetActive(false);
        namePlate.anchoredPosition = new Vector2(Mathf.Pow(Mathf.Clamp01(nameTime - 3f) / 0.4f, 2f) * -900f + Mathf.Pow(Mathf.Clamp01(0.4f - nameTime) / 0.4f, 2f) * 900f, QuickGame.lesson ? -400f : -150f);
    }

    public void ShowPause(bool now)
    {
        if (pausePage != null) Destroy(pausePage);
        if (!now) return;
        Image page = Ui.Full(canvas, new Color(0f, 0.03f, 0.06f, 0.75f), "Pause");
        page.raycastTarget = true;
        pausePage = page.gameObject;
        Ui.Text(page.transform, Middle, new Vector2(0f, 250f), new Vector2(1500f, 150f), race.WithFriends ? "YOUR FRIENDS DRIVE ON!" : "PAUSE", race.WithFriends ? 84f : 130f, Color.white);
        Ui.Button(page.transform, Middle, new Vector2(0f, 70f), new Vector2(560f, 110f), "GO ON", 56f, Ui.Line, Ui.Dark, () => race.Pause(false));
        if (!race.WithFriends) Ui.Button(page.transform, Middle, new Vector2(0f, -60f), new Vector2(560f, 110f), "START AGAIN", 56f, Ui.Dark, Color.white, race.Again);
        Ui.Button(page.transform, Middle, new Vector2(0f, -190f), new Vector2(560f, 110f), race.WithFriends ? "LEAVE" : "MENU", 56f, Ui.Dark, Color.white, race.Leave);
        Ui.Button(page.transform, new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(380f, 84f), "LOOK: " + Looks.Name, 40f, Ui.Dark, Ui.Line, () => { Looks.Next(); ShowPause(true); });
        Ui.Button(page.transform, new Vector2(1f, 0f), new Vector2(-40f, 130f), new Vector2(380f, 84f), "FRAMES: " + Looks.Frames, 40f, Ui.Dark, Ui.Gold, () => { Looks.NextFrames(); ShowPause(true); });
        if (TouchButtons.Use && UnityEngine.InputSystem.Accelerometer.current != null) Ui.Button(page.transform, Middle, new Vector2(0f, -320f), new Vector2(560f, 110f), TouchButtons.Tilt ? "STEER: TILT" : "STEER: BUTTONS", 50f, Ui.Dark, Ui.Gold, () => { race.ChangeSteering(); ShowPause(true); });
    }

    public void ShowResult(List<int> order, int prize, int found)
    {
        for (int i = 0; i < canvas.childCount; i++) canvas.GetChild(i).gameObject.SetActive(false); // the driving numbers can go now
        Image page = Ui.Full(canvas, new Color(0f, 0.03f, 0.06f, 0.62f), "Result");
        page.raycastTarget = true;
        int you = order.IndexOf(0) + 1;
        Ui.Text(page.transform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1400f, 150f), you == 1 ? "YOU WIN!" : "YOU ARE " + Ui.PlaceWord(you), 130f, you <= 3 ? Ui.Gold : Color.white);
        for (int i = 0; i < order.Count; i++)
        {
            int one = order[i];
            Image row = Ui.Box(page.transform, Middle, new Vector2(0f, 245f - i * 76f), new Vector2(1200f, 68f), one == 0 ? new Color(0.10f, 0.42f, 0.62f, 0.95f) : Ui.Dark, "Row");
            Ui.Box(row.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(12f, 68f), race.racers[one].fur);
            Ui.Text(row.transform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(110f, 60f), Ui.PlaceWord(i + 1), 44f, i == 0 ? Ui.Gold : Color.white);
            Ui.Text(row.transform, new Vector2(0f, 0.5f), new Vector2(170f, 0f), new Vector2(400f, 60f), race.racers[one].name.ToUpper() + (race.WithFriends && one == 0 ? "  (YOU)" : ""), 44f, Color.white, TextAlignmentOptions.Left);
            Ui.Text(row.transform, new Vector2(1f, 0.5f), new Vector2(-360f, 0f), new Vector2(230f, 60f), Ui.Clock(race.times[one]), 40f, Ui.Soft);
            if (!QuickGame.Any) Ui.Text(row.transform, new Vector2(1f, 0.5f), new Vector2(-190f, 0f), new Vector2(150f, 60f), "+" + GameData.Points[i], 40f, Ui.Line);
            if (!QuickGame.Any) Ui.Text(row.transform, new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(170f, 60f), Save.Now.points[one] + " P", 44f, Color.white);
        }
        Ui.Text(page.transform, Middle, new Vector2(0f, -320f), new Vector2(1200f, 60f), $"PRIZE  {prize}     FOUND ON THE WATER  {found}     ALL YOUR COINS  {Save.Now.coins}", 38f, Ui.Gold);
        bool last = !QuickGame.Any && Save.Now.race >= GameData.RacesInDivision;
        bool wait = race.WithFriends && !race.Boss; // only the one who made the game can start the next race
        Button next = Ui.Button(page.transform, new Vector2(0.5f, 0f), new Vector2(300f, 40f), new Vector2(560f, 110f), last ? "TO THE MEDALS" : wait ? "WAIT FOR THE NEXT RACE" : QuickGame.Any ? "AGAIN" : "NEXT RACE", 56f, Ui.Line, Ui.Dark, race.Next);
        next.interactable = !wait;
        Ui.Button(page.transform, new Vector2(0.5f, 0f), new Vector2(-300f, 40f), new Vector2(560f, 110f), race.WithFriends ? "BACK TO THE ROOM" : "MENU AND SHOP", 56f, Ui.Dark, Color.white, race.ToMenu);
    }
}
