using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The lesson: you learn one key at a time. You only go to the next step when you did it yourself.
public class Tutorial : MonoBehaviour
{
    class Lesson { public string words, touch; public string[] keys; public Key[] real; public System.Action begin; public System.Func<bool> done, again; }

    RaceManager race;
    RectTransform canvas, panel;
    TMP_Text number, words;
    readonly List<Image> caps = new List<Image>();
    readonly List<Lesson> lessons = new List<Lesson>();
    int now = -1;
    float held, wait;
    string heard = "";
    static readonly Vector2 Top = new Vector2(0.5f, 1f);

    WaterBike You { get { return race.You; } }

    public void Begin(RaceManager race, RectTransform canvas)
    {
        this.race = race;
        this.canvas = canvas;
        bool touch = TouchButtons.Use, tilt = touch && TouchButtons.Tilt;
        You.Happened += what => heard += what + ";";
        Ramp ramp = race.map.ramps.Count > 0 ? race.map.ramps[0] : null;
        SkyTrack sky = race.map.skies.Count > 0 ? race.map.skies[0] : null;
        Lesson Add(string words, string touch, string[] keys, Key[] real, System.Func<bool> done) { Lesson one = new Lesson { words = words, touch = touch, keys = keys, real = real, done = done }; lessons.Add(one); return one; }

        Add("HOLD THE UP ARROW TO GO", "YOUR RIDE GOES BY ITSELF. JUST LOOK!", new[] { "UP" }, new[] { Key.UpArrow }, () => You.speed > 16f);
        Add("HOLD THE LEFT ARROW TO GO LEFT", tilt ? "TILT YOUR PHONE TO THE LEFT" : "PRESS THE LEFT ARROW", new[] { "LEFT" }, new[] { Key.LeftArrow }, () => Hold(You.steer < -0.5f, 0.7f));
        Add("HOLD THE RIGHT ARROW TO GO RIGHT", tilt ? "TILT YOUR PHONE TO THE RIGHT" : "PRESS THE RIGHT ARROW", new[] { "RIGHT" }, new[] { Key.RightArrow }, () => Hold(You.steer > 0.5f, 0.7f));
        Add("HOLD  W  TO BRAKE", "PRESS SLOW", new[] { "W" }, new[] { Key.W }, () => Hold(You.brake > 0.5f, 0.6f));
        Add("HOLD THE UP ARROW AND SPACE FOR BOOST!", "PRESS BOOST", new[] { "UP", "SPACE" }, new[] { Key.UpArrow, Key.Space }, () => Hold(You.boosting, 0.9f)).begin = () => You.boost = 1f;
        if (ramp != null)
        {
            Lesson one = Add("DRIVE OVER THE RAMP. IN THE AIR, HOLD THE DOWN ARROW!", "DRIVE OVER THE RAMP. IN THE AIR, PRESS SLOW TO DIVE!", new[] { "UP", "DOWN" }, new[] { Key.UpArrow, Key.DownArrow }, () => Hold(You.inAir && You.dive > 0.5f, 0.25f));
            one.begin = () => Put(ramp.distance - 65f, ramp.side);
            one.again = () => You.distance > ramp.distance + 45f && !You.inAir;
        }
        if (ramp != null)
        {
            Lesson one = Add("DRIVE OVER THE RAMP. IN THE AIR, HOLD  E  FOR A TRICK!", "DRIVE OVER THE RAMP. IN THE AIR, PRESS TRICK!", new[] { "UP", "E" }, new[] { Key.UpArrow, Key.E }, () => heard.Contains(";trick;") || heard.StartsWith("trick;"));
            one.begin = () => Put(ramp.distance - 65f, ramp.side);
            one.again = () => heard.Contains("bad trick") || (You.distance > ramp.distance + 45f && !You.inAir);
        }
        if (sky != null)
        {
            Lesson one = Add("DRIVE ONTO THE ROAD IN THE SKY. DO NOT HIT THE SIDE!", "DRIVE ONTO THE ROAD IN THE SKY. DO NOT HIT THE SIDE!", new[] { "LEFT", "UP", "RIGHT" }, new[] { Key.LeftArrow, Key.UpArrow, Key.RightArrow }, () => heard.Contains("stunt"));
            one.begin = () => Put(sky.distance - 75f, sky.side);
            one.again = () => heard.Contains("back") || (You.sky == null && You.distance > sky.end + 12f);
        }

        panel = Ui.Box(canvas, Top, new Vector2(0f, -150f), new Vector2(1240f, touch ? 140f : 210f), Ui.Dark, "Lesson").rectTransform;
        Ui.Box(panel, Top, Vector2.zero, new Vector2(1240f, 7f), Ui.Line);
        number = Ui.Text(panel, new Vector2(0f, 1f), new Vector2(24f, touch ? -88f : -150f), new Vector2(220f, 44f), "", 32f, Ui.Soft, TextAlignmentOptions.Left);
        words = Ui.Text(panel, Top, new Vector2(0f, -26f), new Vector2(1180f, 70f), "", 42f, Color.white);
        Ui.Button(canvas, touch ? Vector2.one : new Vector2(1f, 0f), touch ? new Vector2(-40f, -170f) : new Vector2(-40f, 36f), new Vector2(300f, 80f), "SKIP", 40f, Ui.Dark, Ui.Soft, race.ToMenu);
        Next();
    }

    bool Hold(bool yes, float seconds) { if (yes) held += Time.deltaTime; return held >= seconds; }

    // Brings you to the start of an exercise, already with some speed.
    void Put(float distance, float side)
    {
        You.sky = null; You.wait = 0f;
        You.inAir = false;
        You.PutAt(race.route, race.map, Mathf.Max(10f, distance), side);
        You.velocity = race.route.Ahead(distance) * 24f;
        You.speed = 24f;
        race.chase.Jump();
    }

    void Next()
    {
        now++;
        held = 0f; heard = "";
        foreach (Image one in caps) Destroy(one.gameObject);
        caps.Clear();
        if (now >= lessons.Count) { End(); return; }
        Lesson lesson = lessons[now];
        number.text = (now + 1) + " / " + lessons.Count;
        words.text = TouchButtons.Use ? lesson.touch : lesson.words;
        words.color = Color.white;
        if (!TouchButtons.Use)
            for (int i = 0; i < lesson.keys.Length; i++)
            {
                string key = lesson.keys[i];
                int turn = System.Array.IndexOf(new[] { "RIGHT", "UP", "LEFT", "DOWN" }, key); // is it an arrow? Then we draw an arrow
                float wide = key == "SPACE" ? 320f : 100f;
                Image cap = Ui.Box(panel, Top, new Vector2((i - (lesson.keys.Length - 1) * 0.5f) * (lesson.keys.Contains("SPACE") ? 240f : 130f), -108f), new Vector2(wide, 78f), Color.white, "Key");
                if (turn < 0) Ui.Text(cap.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, 70f), key, 40f, Ui.Dark);
                else
                {
                    Image arrow = Ui.Box(cap.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f), Ui.Dark, "Arrow");
                    arrow.sprite = Ui.Arrow;
                    arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn * 90f);
                }
                caps.Add(cap);
            }
        if (lesson.begin != null) lesson.begin();
    }

    void Update()
    {
        if (race == null || now >= lessons.Count || Time.timeScale == 0f) return;
        Lesson lesson = lessons[now];
        Keyboard keys = Keyboard.current;
        for (int i = 0; i < caps.Count; i++) caps[i].color = keys != null && keys[lesson.real[i]].isPressed ? Ui.Line : Color.white; // the key lights up when you press it
        if (wait > 0f) { wait -= Time.deltaTime; if (wait <= 0f) Next(); return; }
        if (lesson.done()) { words.text = "VERY GOOD!"; words.color = Ui.Gold; wait = 1.1f; race.LessonSound(); return; }
        if (lesson.again != null && lesson.again()) { heard = ""; words.color = Ui.Fire; lesson.begin(); }
    }

    void End()
    {
        PlayerPrefs.SetInt("yeti lesson", 1);
        race.autopilot = true; // now the computer drives, so you can read
        Destroy(panel.gameObject);
        Image page = Ui.Full(canvas, new Color(0f, 0.03f, 0.06f, 0.82f), "Lesson done");
        page.raycastTarget = true;
        Vector2 middle = new Vector2(0.5f, 0.5f);
        Ui.Text(page.transform, middle, new Vector2(0f, 250f), new Vector2(1500f, 150f), "YOU KNOW IT ALL!", 120f, Ui.Gold);
        Ui.Text(page.transform, middle, new Vector2(0f, 100f), new Vector2(1400f, 150f), "Bright arrows on the water make you faster.  Tricks and sky roads give you boost.\nHit a sky road?  Then you wait 2 seconds." + (TouchButtons.Use ? "" : "\nP  =  pause"), 38f, Color.white, TextAlignmentOptions.Center, false);
        Ui.Button(page.transform, middle, new Vector2(0f, -70f), new Vector2(620f, 120f), "QUICK GAME", 60f, Ui.Line, Ui.Dark, () => { QuickGame.Start(0); race.Again(); });
        Ui.Button(page.transform, middle, new Vector2(0f, -210f), new Vector2(620f, 110f), "MENU", 54f, Ui.Dark, Color.white, race.ToMenu);
    }
}
