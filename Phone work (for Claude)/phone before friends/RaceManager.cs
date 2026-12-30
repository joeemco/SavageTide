using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The boss of a race. It builds the map, puts 7 yetis on the start, counts 3-2-1, and knows who is first.
public class RaceManager : MonoBehaviour
{
    public MapMaker map;
    public Air air;
    public ChaseCamera chase;
    public GameObject yetiPrefab;
    public Material vehiclePaint, foam, drops, fire, mist;
    public ParticleSystem weather;      // snow, sparks or rain around the camera
    public AudioClip crowdSound, cheerSound;
    public AudioClip jetSound;
    public AudioClip[] roars;           // the fans shout when you do something cool

    [Header("Only to try things")]
    public int testDivision = 0;        // which map, if you press Play in this scene

    [HideInInspector] public List<WaterBike> bikes = new List<WaterBike>();
    [HideInInspector] public List<RacerInfo> racers = new List<RacerInfo>();
    [HideInInspector] public List<float> times = new List<float>();
    [HideInInspector] public float clock;
    [HideInInspector] public bool racing, over;
    [HideInInspector] public Route route;
    [HideInInspector] public DivisionInfo division;
    [HideInInspector] public bool autopilot; // the computer drives for you (for tests)

    public WaterBike You { get { return bikes[0]; } }

    readonly List<RobotRacer> robots = new List<RobotRacer>();
    readonly List<int> finished = new List<int>();
    readonly Vector4[] spots = new Vector4[7];
    RaceScreen screen;
    TouchButtons touch;
    RectTransform screenRect;
    RaceSounds sounds;
    [HideInInspector] public Cheerleaders cheerleaders;
    float countdown = 4.2f, trickTimer;
    int lastCount = 9, placeNow = -1, raceNumber;
    bool paused;

    void Start()
    {
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        Save save = Save.Now;
        if (!QuickGame.Any && save.division >= 0 && save.race >= GameData.RacesInDivision) { SceneManager.LoadScene("Medals"); enabled = false; return; }
        if (!QuickGame.Any && save.division < 0) save.StartDivision(Mathf.Clamp(testDivision, 0, GameData.Divisions.Count - 1));
        division = GameData.Divisions[QuickGame.Any ? QuickGame.division : save.division];
        raceNumber = QuickGame.Any ? 0 : save.race;
        int seed = QuickGame.Any ? QuickGame.seed : division.seed + raceNumber * 101; // every race of a division has another route

        // The first race goes through the 5 places like in the list. In the next races the middle ones are mixed.
        List<Place> places = new List<Place>(division.places);
        for (int i = 0; i < raceNumber; i++) { Place one = places[1]; places.RemoveAt(1); places.Insert(3, one); }
        route = new Route(seed, places, division.wild, true);
        Waves.strength = division.waves;
        Waves.clock = 40f;
        Waves.Tick(0f);
        air.night = division.night;
        air.Prepare();
        map.Build(route, seed, division.hard);
        MakeRacers(save);

        chase.target = You;
        chase.Jump();
        RectTransform canvas = Ui.Screen("Race Screen");
        screenRect = canvas;
        if (TouchButtons.Use) touch = TouchButtons.Make(canvas);
        if (Application.isMobilePlatform) Screen.orientation = Screen.orientation; // tilt must not turn the picture around
        screen = canvas.gameObject.AddComponent<RaceScreen>();
        screen.Begin(this, canvas);
        sounds = gameObject.AddComponent<RaceSounds>();
        sounds.Begin(this);
        cheerleaders = new GameObject("All Cheerleaders").AddComponent<Cheerleaders>();
        cheerleaders.Begin(this);
        new GameObject("Yetis in the bays").AddComponent<BayRiders>().Begin(this);
        if (QuickGame.lesson)
        {
            for (int i = 1; i < bikes.Count; i++) { bikes[i].PutAt(route, map, 5f, (i - 3.5f) * 4f); bikes[i].gameObject.SetActive(false); } // you are alone
            racing = true;
            gameObject.AddComponent<Tutorial>().Begin(this, canvas);
        }
        air.Show(route, You.distance);
        Weather();
    }

    void MakeRacers(Save save)
    {
        racers = GameData.Racers;
        for (int i = 0; i < 7; i++)
        {
            RacerInfo info = racers[i];
            GameObject thing = new GameObject(info.name);
            WaterBike bike = thing.AddComponent<WaterBike>();
            VehicleInfo vehicle = GameData.Vehicles[i == 0 ? save.vehicle : 0];
            bike.model = MakeVehicle(thing.transform, i == 0 ? vehicle.shape : info.shape, i == 0 ? vehicle.paint : info.paint, i == 0 ? vehicle.paint2 : info.paint2, info.fur, out YetiRider rider, vehiclePaint, yetiPrefab, i == 0 ? 14 : 5);
            bike.rider = rider;
            rider.lazy = i != 0;
            if (i == 0)
            {
                bike.isYou = true;
                bike.topSpeed = vehicle.speed + save.Upgrade(save.vehicle, 0) * 0.7f;
                bike.push = vehicle.push + save.Upgrade(save.vehicle, 1) * 0.9f;
                bike.turn = vehicle.turn + save.Upgrade(save.vehicle, 2) * 2.2f;
                bike.boostPower = vehicle.boost + save.Upgrade(save.vehicle, 3) * 0.09f;
            }
            else
            {
                // The others get faster in every division.
                bike.topSpeed = division.robotSpeed + (info.good - 0.7f) * 3.4f + raceNumber * 0.35f;
                bike.push = 11.5f + division.hard * 5f;
                bike.turn = 78f;
                bike.boostPower = 0.8f + division.hard * 0.5f;
            }
            float lane = ((i + 3) % 7 - 3) * 5.4f;
            bike.PutAt(route, map, Route.StartLine - (Mathf.Abs(lane) > 9f ? 5f : 0f), lane);
            bikes.Add(bike);
            times.Add(-1f);
            RobotRacer robot = thing.AddComponent<RobotRacer>();
            robot.bike = bike;
            robot.skill = i == 0 ? 0.9f : Mathf.Clamp01(info.good * Mathf.Lerp(0.55f, 1f, division.hard));
            robot.hard = division.hard;
            robot.Begin(lane);
            robots.Add(robot);
            Spray spray = thing.AddComponent<Spray>();
            spray.bike = bike; spray.foam = foam; spray.drops = drops; spray.fire = fire; spray.soft = mist;
            spray.Prepare();
            int number = i;
            bike.Happened += what => WhenHappened(number, what, spray);
        }
        foreach (RobotRacer robot in robots) { robot.you = You; robot.all = bikes.ToArray(); }
    }

    // A vehicle with a yeti on it. The shop uses this too.
    public static Transform MakeVehicle(Transform parent, int shape, Color paint, Color paint2, Color fur, out YetiRider rider, Material material, GameObject yeti, int hair = 14)
    {
        GameObject model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
        model.transform.SetParent(parent, false);
        model.GetComponent<MeshFilter>().sharedMesh = VehicleMaker.Get(shape);
        MeshRenderer picture = model.GetComponent<MeshRenderer>();
        picture.sharedMaterial = material;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor("_Paint", paint);
        block.SetColor("_Paint2", paint2);
        picture.SetPropertyBlock(block);
        rider = Instantiate(yeti, model.transform).GetComponent<YetiRider>();
        rider.name = "Yeti";
        rider.SetFur(fur);
        rider.Hair(hair);
        rider.pose = Pose.Ride;
        return model.transform;
    }

    void WhenHappened(int number, string what, Spray spray)
    {
        float near = Vector3.Distance(bikes[number].transform.position, chase.transform.position);
        if (what == "splash" || what == "bad trick") spray.Splash(what == "splash" ? 1f : 1.6f);
        if (what == "crash" || what == "wall" || what == "road") spray.Splash(0.6f);
        if (near < 60f) sounds.Play(what == "road" || what == "lava" ? "crash" : what, number == 0 ? 1f : Mathf.Clamp01(1f - near / 60f) * 0.5f);
        if (number != 0) return;
        if (what == "splash") chase.Shake(0.35f);
        if (what == "crash" || what == "bad trick") { chase.Shake(1f); screen.Say(what == "crash" ? "OUCH!" : "TOO LATE!", Ui.Fire); }
        if (what == "wall") chase.Shake(0.4f);
        if (what == "trick") { screen.Say("NICE TRICK!  + BOOST", Ui.Gold); sounds.Roar(); }
        if (what == "road") { chase.Shake(1.2f); screen.Say("CRASH!  WAIT 2 SECONDS", Ui.Fire); }
        if (what == "lava") { chase.Shake(1.4f); screen.Say("HOT! HOT! HOT!", Ui.Fire); }
        if (what == "back") { chase.Jump(); screen.Say("GO!", Ui.Line); }
        if (what == "sky") screen.Say("HOLD ON!", Ui.Line);
        if (what == "stunt") { screen.Say("SKY STUNT!  FULL BOOST", Ui.Gold); sounds.Roar(); }
        if (what == "pad") screen.Say("SPEED!", Ui.Line);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.034f);
        if (Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame) && !over) Pause(!paused);
        if (dt <= 0f || paused) return;
        Waves.Tick(dt);

        if (!racing && !over)
        {
            countdown -= dt;
            int count = Mathf.CeilToInt(countdown);
            if (count != lastCount && count <= 3 && count >= 0)
            {
                lastCount = count;
                screen.Count(count);
                sounds.Count(count);
            }
            if (countdown <= 0f) racing = true;
        }
        else clock += dt;

        for (int i = 0; i < bikes.Count; i++)
        {
            if (QuickGame.lesson && i > 0) continue;
            if (!racing && !over) { bikes[i].gas = 0f; bikes[i].steer = 0f; }
            else if (i == 0 && times[0] < 0f && !autopilot) YourHands(bikes[0], dt);
            else robots[i].Think(dt);
            if (times[i] >= 0f) { bikes[i].gas = 0.35f; bikes[i].wantBoost = false; bikes[i].wantTrick = 0; } // after the finish: slowly
        }
        Bump();
        for (int i = 0; i < bikes.Count; i++)
        {
            if (QuickGame.lesson && i > 0) continue;
            bikes[i].Step(dt);
            if (times[i] < 0f && racing && bikes[i].distance >= route.FinishLine) Finish(i);
            spots[i] = bikes[i].transform.position;
            if (times[i] >= 0f) bikes[i].rider.party = Mathf.MoveTowards(bikes[i].rider.party, finished.IndexOf(i) < 3 && bikes[i].speed < 22f ? 1f : 0f, dt * 2f);
        }
        Shader.SetGlobalVectorArray("_Racers", spots);
        Shader.SetGlobalFloat("_Party", times[0] >= 0f ? 0.8f : 0f);
        Shader.SetGlobalVector("_HairWind", -You.velocity * 0.035f);
        air.Show(route, You.distance);
        Weather();
        int place = PlaceOf(0);
        if (place != placeNow) { if (place < placeNow && place <= 3 && clock > 6f) sounds.Roar(); screen.ShowPlace(place, placeNow); placeNow = place; }
    }

    // The keyboard, or your fingers.
    void YourHands(WaterBike you, float dt)
    {
        Keyboard keys = Keyboard.current;
        float steer = 0f;
        bool go = false, slow = false, boost = false, trick = false, down = false;
        if (keys != null)
        {
            if (keys.leftArrowKey.isPressed) steer -= 1f;
            if (keys.rightArrowKey.isPressed) steer += 1f;
            go = keys.upArrowKey.isPressed;
            slow = keys.wKey.isPressed;
            down = keys.downArrowKey.isPressed;
            boost = keys.spaceKey.isPressed;
            trick = keys.eKey.isPressed;
        }
        if (touch != null)
        {
            steer += touch.Steer(dt); // tilt or buttons
            boost |= touch.boost.Held; trick |= touch.trick.Held;
            if (you.inAir) down |= touch.brake.Held; else slow |= touch.brake.Held; // SLOW in the air = dive
            go |= !slow; // on a phone you do not need a button for the gas
        }
        you.steer = Mathf.Clamp(steer, -1f, 1f);
        you.gas = go ? 1f : 0f;
        you.brake = slow ? 1f : 0f;
        you.dive = down && !trick ? 1f : 0f; // the nose goes down. In the air you come down faster
        you.wantBoost = boost;
        // Hold E in the air. The arrows choose which trick.
        you.wantTrick = !trick ? 0 : steer < -0.35f ? 3 : steer > 0.35f ? 4 : down || slow ? 2 : 1;
    }

    // Two vehicles touch? Then they push each other away.
    void Bump()
    {
        for (int i = 0; i < bikes.Count; i++)
            for (int j = i + 1; j < bikes.Count; j++)
            {
                Vector3 to = bikes[j].transform.position - bikes[i].transform.position;
                if (Mathf.Abs(to.y) > 1.8f || bikes[i].sky != null || bikes[j].sky != null) continue;
                to.y = 0f;
                float far = to.magnitude;
                if (far > 2.3f || far < 0.01f) continue;
                to /= far;
                Vector3 push = to * (2.3f - far) * 0.5f;
                bikes[i].transform.position -= push;
                bikes[j].transform.position += push;
                float hit = Vector3.Dot(bikes[i].velocity - bikes[j].velocity, to);
                if (hit <= 0f) continue;
                bikes[i].velocity -= to * hit * 0.55f;
                bikes[j].velocity += to * hit * 0.55f;
                if (hit > 3f && (i == 0 || j == 0)) sounds.Play("wall", 0.7f);
            }
    }

    // Place 1 is the best one.
    public int PlaceOf(int number)
    {
        int done = finished.IndexOf(number);
        if (done >= 0) return done + 1;
        int place = 1;
        for (int i = 0; i < bikes.Count; i++) if (i != number && (times[i] >= 0f || bikes[i].distance > bikes[number].distance)) place++;
        return place;
    }

    void Finish(int number)
    {
        times[number] = clock;
        finished.Add(number);
        if (number != 0) return;
        chase.party = true;
        sounds.Win();
        Invoke(nameof(End), 3.2f);
    }

    void End()
    {
        over = true;
        // Who is still on the water gets the place he has now.
        List<int> rest = new List<int>();
        for (int i = 0; i < bikes.Count; i++) if (!finished.Contains(i)) rest.Add(i);
        rest.Sort((a, b) => bikes[b].distance.CompareTo(bikes[a].distance));
        foreach (int one in rest)
        {
            finished.Add(one);
            times[one] = clock + (route.FinishLine - bikes[one].distance) / Mathf.Max(18f, bikes[one].topSpeed * 0.9f);
        }
        Save save = Save.Now;
        int place = finished.IndexOf(0), prize = Mathf.RoundToInt(division.prize * new[] { 0.5f, 0.35f, 0.25f, 0.15f, 0.1f, 0.07f, 0.05f }[place] / 10f) * 10;
        if (!QuickGame.Any) { for (int i = 0; i < finished.Count; i++) save.points[finished[i]] += GameData.Points[i]; save.race++; } // a quick game does not count for the medal
        save.coins += prize + You.coins;
        save.Write();
        screen.ShowResult(finished, prize, You.coins);
    }

    // The button after the race.
    public void Next()
    {
        Save save = Save.Now;
        Time.timeScale = 1f;
        if (QuickGame.Any) { QuickGame.NewRoute(); SceneManager.LoadScene("Race"); return; }
        SceneManager.LoadScene(save.race >= GameData.RacesInDivision ? "Medals" : "Race");
    }

    // You changed tilt or buttons: make the buttons new.
    public void ChangeSteering()
    {
        TouchButtons.Tilt = !TouchButtons.Tilt;
        int layer = touch.transform.GetSiblingIndex();
        Destroy(touch.gameObject);
        touch = TouchButtons.Make(screenRect);
        touch.transform.SetSiblingIndex(layer);
    }

    public void LessonSound() { sounds.Play("stunt", 0.8f); }

    public void ToMenu() { Time.timeScale = 1f; SceneManager.LoadScene("Menu"); }

    public void Again() { Time.timeScale = 1f; SceneManager.LoadScene("Race"); }

    public void Pause(bool now)
    {
        paused = now;
        Time.timeScale = now ? 0f : 1f;
        AudioListener.pause = now;
        screen.ShowPause(now);
    }

    void OnDestroy() { AudioListener.pause = false; Time.timeScale = 1f; }

    // Snow in the arctic, hot sparks at the volcano, rain on the storm sea.
    void Weather()
    {
        if (weather == null) return;
        PlaceKind kind = route.places[route.PlaceNumber(You.distance)].kind;
        weather.transform.position = chase.transform.position + chase.transform.forward * 16f + Vector3.up * 7f;
        ParticleSystem.MainModule main = weather.main;
        ParticleSystem.EmissionModule emission = weather.emission;
        ParticleSystemRenderer picture = weather.GetComponent<ParticleSystemRenderer>();
        bool rain = kind == PlaceKind.StormSea, hot = kind == PlaceKind.Volcano, snow = kind == PlaceKind.Arctic;
        emission.rateOverTime = rain ? 520f : hot ? 60f : snow ? 150f : 0f;
        main.startColor = hot ? new Color(1f, 0.45f, 0.1f, 1f) : new Color(1f, 1f, 1f, rain ? 0.28f : 0.8f);
        main.startSize = hot ? 0.09f : rain ? 0.05f : new ParticleSystem.MinMaxCurve(0.06f, 0.15f);
        main.gravityModifier = rain ? 2.2f : hot ? -0.12f : 0.06f;
        picture.renderMode = rain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
        picture.lengthScale = 7f;
        picture.sharedMaterial = hot ? fire : drops;
    }
}
