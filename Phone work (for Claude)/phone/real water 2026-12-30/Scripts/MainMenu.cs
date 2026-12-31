using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The first screen: race, the divisions, and the shop where you buy and upgrade your vehicles.
public class MainMenu : MonoBehaviour
{
    public MapMaker map;
    public Air air;
    public Camera eye;
    public GameObject yetiPrefab;
    public Material vehiclePaint;
    public ParticleSystem snow;
    public AudioClip crowdSound, seaSound, music;
    public string gameName = "SAVAGE TIDE";

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    static readonly string[] Upgrades = { "TOP SPEED", "PUSH", "STEERING", "BOOST" };

    Route route;
    RectTransform canvas;
    GameObject page;
    Transform stand;          // the vehicle on show
    int shownVehicle = -1, looking;
    string pageName = "";
    AudioSource sounds;
    AudioClip click, buy, no;
    float turn = 205f;
    const float Where = 300f; // here the vehicle swims

    void Start()
    {
        QuickGame.Off();
        Time.timeScale = 1f;
        Application.targetFrameRate = Looks.Frames;
        Save save = Save.Now;
        if (Friends.Now == null && save.division >= 0 && save.race >= GameData.RacesInDivision) { SceneManager.LoadScene("Medals"); enabled = false; return; } // your medal is waiting

        Place arctic = Place.Of(PlaceKind.Arctic), stadium = Place.Of(PlaceKind.Stadium);
        stadium.length = 420f;
        route = new Route(5, new List<Place> { arctic, stadium }, 0.2f);
        Waves.strength = 0.6f; Waves.clock = 10f; Waves.Tick(0f);
        air.night = 0f;
        Shader.SetGlobalVector("_HairWind", new Vector4(0.12f, 0f, 0f, 0f));
        air.Prepare();
        map.Build(route, 5, -1f);
        air.Show(route, Where);
        new GameObject("Yetis behind the menu").AddComponent<MenuRiders>().Begin(this, route, Where);
        Shader.SetGlobalFloat("_Party", 0.15f);

        Loop(seaSound, 0.32f);
        Loop(crowdSound, 0.10f);
        song = Loop(music, PlayerPrefs.GetInt("yeti music", 1) == 1 ? 0.42f : 0f);
        sounds = gameObject.AddComponent<AudioSource>();
        click = SoundMaker.Whoosh(); buy = SoundMaker.Buy(); no = SoundMaker.Beep(160f, 0.2f);
        canvas = Ui.Screen("Menu Screen");
        ShowVehicle(save.vehicle);
        if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.AutoRotation;
        if (Friends.Now != null) Room(); // you come back from a race with friends
        else if (TouchButtons.Use && !TouchButtons.Chosen) Controls(); else Home(); // the first time on a phone: how do you want to steer?
        Camera(1f);
    }

    AudioSource song;
    AudioSource Loop(AudioClip clip, float loud)
    {
        AudioSource one = gameObject.AddComponent<AudioSource>();
        one.clip = clip; one.loop = true; one.volume = loud;
        if (clip != null) one.Play();
        return one;
    }

    void MusicOnOff()
    {
        bool on = song.volume < 0.01f;
        PlayerPrefs.SetInt("yeti music", on ? 1 : 0);
        song.volume = on ? 0.42f : 0f;
        Home();
    }

    void Update()
    {
        Waves.Tick(Time.deltaTime);
        if (pageName == "Room") LookAtFriends();
        if (stand == null) return;
        Vector3 spot = route.At(Where);
        float rough = route.Rough(Where), high = Waves.Height(spot.x, spot.z, rough);
        turn += pageName == "Shop" ? Time.deltaTime * 22f : 0f;
        if (pageName != "Shop") turn = Mathf.LerpAngle(turn, 212f, Time.deltaTime * 3f);
        float front = Waves.Height(spot.x, spot.z + 2f, rough), back = Waves.Height(spot.x, spot.z - 2f, rough);
        stand.SetPositionAndRotation(new Vector3(spot.x, high - 0.02f, spot.z), Quaternion.Euler(Mathf.Atan2(back - front, 4f) * 25f, turn, Mathf.Sin(Time.time * 0.8f) * 1.5f));
        Camera(Time.deltaTime * 3f);
        snow.transform.position = eye.transform.position + eye.transform.forward * 14f + Vector3.up * 6f;
    }

    Vector3 lookNow;
    void Camera(float quick)
    {
        Vector3 spot = route.At(Where), ahead = route.Ahead(Where), right = route.Right(Where);
        bool shop = pageName == "Shop";
        float swing = Mathf.Sin(Time.time * 0.12f);
        // The camera looks past the vehicle, so it is on the right half of your screen.
        Vector3 from = spot - ahead * (shop ? 7.4f : 7.8f) + right * swing * 0.7f + Vector3.up * (shop ? 2.7f : 2.1f), look = spot - right * (shop ? 2.35f : 2.0f) + Vector3.up * (shop ? 1.0f : 1.25f);
        eye.transform.position = quick >= 1f ? from : Vector3.Lerp(eye.transform.position, from, quick);
        lookNow = quick >= 1f ? look : Vector3.Lerp(lookNow, look, quick);
        eye.transform.rotation = Quaternion.LookRotation(lookNow - eye.transform.position);
        eye.fieldOfView = 50f;
    }

    void ShowVehicle(int number)
    {
        looking = number;
        if (shownVehicle == number) return;
        shownVehicle = number;
        if (stand != null) Destroy(stand.gameObject);
        VehicleInfo info = GameData.Vehicles[number];
        stand = new GameObject("On Show").transform;
        RaceManager.MakeVehicle(stand, info.shape, info.paint, info.paint2, GameData.Racers[0].fur, out YetiRider rider, vehiclePaint, yetiPrefab);
    }

    // ---------------------------------------------------------------- the pages

    Transform NewPage(string name)
    {
        pageName = name;
        if (page != null) Destroy(page);
        page = new GameObject(name, typeof(RectTransform));
        RectTransform rect = page.GetComponent<RectTransform>();
        rect.SetParent(canvas, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;
        Image coins = Ui.Box(rect, Vector2.one, new Vector2(-40f, -36f), new Vector2(360f, 84f), Ui.Dark, "Coins");
        Ui.Text(coins.transform, Middle, Vector2.zero, new Vector2(330f, 74f), Save.Now.coins + "<size=60%>  COINS</size>", 56f, Ui.Gold);
        return rect;
    }

    void Click() { sounds.PlayOneShot(click, 0.35f); }

    void Title(Transform to, string words)
    {
        Ui.Text(to, new Vector2(0f, 1f), new Vector2(60f, -36f), new Vector2(1000f, 100f), words, 84f, Color.white, TextAlignmentOptions.Left);
        Ui.Button(to, new Vector2(0f, 0f), new Vector2(60f, 40f), new Vector2(300f, 90f), "BACK", 48f, Ui.Dark, Color.white, () => { Click(); ShowVehicle(Save.Now.vehicle); Home(); });
    }

    public void Home()
    {
        Transform to = NewPage("Home");
        Save save = Save.Now;
        Ui.Text(to, new Vector2(0f, 1f), new Vector2(80f, -70f), new Vector2(1150f, 150f), gameName, 118f, Color.white, TextAlignmentOptions.Left);
        Ui.Box(to, new Vector2(0f, 1f), new Vector2(86f, -222f), new Vector2(420f, 8f), Ui.Line);
        Ui.Text(to, new Vector2(0f, 1f), new Vector2(84f, -240f), new Vector2(900f, 50f), "7 YETIS.  5 PLACES.  1 GOLD MEDAL.", 38f, Color.white, TextAlignmentOptions.Left);
        bool busy = save.division >= 0;
        int number = busy ? save.division : save.openDivisions - 1;
        string small = GameData.Divisions[number].name + (busy ? $"  -  RACE {save.race + 1} / {GameData.RacesInDivision}" : "");
        Button go = Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(84f, 78f), new Vector2(620f, 150f), "RACE", 84f, Ui.Line, Ui.Dark, () => { if (!busy) Save.Now.StartDivision(number); Go(); });
        Ui.Text(go.transform, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(580f, 36f), small, 28f, Ui.Dark);
        go.transform.Find("Words").GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 14f);
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(84f, -62f), new Vector2(TouchButtons.Use ? 302f : 620f, 104f), "QUICK GAME", TouchButtons.Use ? 48f : 56f, Ui.Gold, Ui.Dark, () => { Click(); Quick(); });
        if (TouchButtons.Use) Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(402f, -62f), new Vector2(302f, 104f), "WITH FRIENDS", 48f, Ui.Gold, Ui.Dark, () => { Click(); WithFriends(); }); // only on phones
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(84f, -178f), new Vector2(302f, 100f), "DIVISIONS", 44f, Ui.Dark, Color.white, () => { Click(); Divisions(); });
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(402f, -178f), new Vector2(302f, 100f), "SHOP", 44f, Ui.Dark, Color.white, () => { Click(); Shop(); });
        bool learned = PlayerPrefs.GetInt("yeti lesson", 0) == 1; // did you do the lesson? If not, the button is blue
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(84f, -290f), new Vector2(302f, 100f), "HOW TO PLAY", 40f, learned ? Ui.Dark : Ui.Line, learned ? Color.white : Ui.Dark, () => { QuickGame.StartLesson(); Go(); });
        Ui.Button(to, new Vector2(1f, 0f), new Vector2(-40f, 36f), new Vector2(300f, 76f), song.volume > 0.01f ? "MUSIC ON" : "MUSIC OFF", 36f, Ui.Dark, Ui.Soft, MusicOnOff);
        Ui.Button(to, new Vector2(1f, 0f), new Vector2(-40f, 122f), new Vector2(300f, 76f), "LOOK: " + Looks.Name, 36f, Ui.Dark, Ui.Line, () => { Click(); Looks.Next(); Home(); }); // LOW is fast, ULTRA is the most beautiful
        Ui.Button(to, new Vector2(1f, 0f), new Vector2(-40f, 208f), new Vector2(300f, 76f), "FRAMES: " + Looks.Frames, 36f, Ui.Dark, Ui.Gold, () => { Click(); Looks.NextFrames(); Home(); }); // 60 = smooth, 30 = saves the battery
        if (Looks.Level > 1) Ui.Button(to, new Vector2(1f, 0f), new Vector2(-40f, 294f), new Vector2(300f, 76f), "BLUR: " + Looks.BlurName, 36f, Ui.Dark, Ui.Soft, () => { Click(); Looks.NextBlur(); Home(); });
        if (ClaimCode.Ready) Ui.Button(to, new Vector2(1f, 0f), new Vector2(-40f, 380f), new Vector2(300f, 90f), "SUI WALLET", 40f, Ui.Line, Ui.Dark, () => { Click(); SuiWallet.Say = ""; if (SuiLesson.Seen) Sui(); else Learn(0); }); // coins become test USDC, and that becomes jet skis
        if (TouchButtons.Use) Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(402f, -290f), new Vector2(302f, 100f), TouchButtons.Tilt ? "STEER: TILT" : "STEER: BUTTONS", 40f, Ui.Dark, Ui.Gold, () => { Click(); Controls(); });
        else Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(402f, -290f), new Vector2(302f, 100f), "STOP", 40f, Ui.Dark, Ui.Soft, Application.Quit);
    }

    void Go()
    {
        Click();
        Transform to = NewPage("Loading");
        Ui.Full(to, new Color(0.02f, 0.05f, 0.09f, 1f));
        Ui.Text(to, Middle, Vector2.zero, new Vector2(1200f, 160f), "GET READY...", 110f, Color.white);
        Invoke(nameof(LoadRace), 0.1f);
    }

    void LoadRace() { SceneManager.LoadScene("Race"); }

    // Your wallet on Sui (testnet, so play money): race coins become test USDC, and with that you buy special jet skis.
    public void Sui() { DrawSui(); LookAtSui(); }

    // The little lesson: what are my coins good for, and what is a wallet?
    public void Learn(int step) { SuiLesson.Draw(NewPage("Learn"), step, next => { Click(); Learn(next); }, () => { Click(); SuiLesson.Done(); Sui(); }); }

    const string Asking = "Asking Sui...", OnFaucet = "On the page press Request, and keep it open. If it takes longer than a minute, load the page again. Then come back here.";

    async void LookAtSui()
    {
        try
        {
            await SuiWallet.Look();
            // The answer is here, so the waiting words must go away.
            if (SuiWallet.Say == Asking || SuiWallet.Say == OnFaucet)
                SuiWallet.Say = !SuiWallet.CanPayNetwork ? "Your wallet has no test SUI yet. Press GET FREE TEST SUI. It is free." : SuiWallet.ShopOpen ? "Your wallet is ready. You can swap now!" : "";
        } catch (System.Exception problem) { SuiWallet.Say = SuiWallet.Simple(problem.Message); }
        if (this == null || SuiWallet.Busy) return; // you left the menu
        if (pageName == "Sui") DrawSui(); else if (pageName == "Shop" && looking >= SuiWallet.FirstSki) Shop();
    }

    void DrawSui()
    {
        Transform to = NewPage("Sui");
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Title(to, "SUI WALLET");
        Ui.Button(to, new Vector2(0f, 0f), new Vector2(400f, 40f), new Vector2(420f, 90f), "HOW IT WORKS", 44f, Ui.Dark, Ui.Gold, () => { Click(); Learn(0); });
        if (!SuiWallet.Have)
        {
            Image big = Ui.Box(to, Middle, new Vector2(0f, 10f), new Vector2(1100f, 480f), Ui.Dark, "New Wallet");
            Ui.Box(big.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1100f, 8f), Ui.Line);
            Ui.Text(big.transform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1000f, 80f), "YOUR OWN WALLET IN THE GAME", 60f, Color.white);
            Ui.Text(big.transform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(960f, 150f), "Swap your race coins for test USDC and buy jet skis that are really yours on Sui.\nIt is TESTNET: play money. Never send real money to this wallet.", 34f, Ui.Soft, TextAlignmentOptions.Center, false);
            Ui.Button(big.transform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(620f, 120f), "MAKE MY WALLET", 56f, Ui.Line, Ui.Dark, () => { Click(); SuiWallet.Make(); Sui(); });
            return;
        }

        Image mine = Ui.Box(to, new Vector2(0f, 1f), new Vector2(60f, -160f), new Vector2(760f, 640f), Ui.Dark, "My Wallet");
        Ui.Box(mine.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(760f, 8f), Ui.Line);
        Transform left = mine.transform;
        Ui.Text(left, new Vector2(0f, 1f), new Vector2(30f, -28f), new Vector2(430f, 56f), SuiWallet.Short, 38f, Color.white, TextAlignmentOptions.Left, false);
        Ui.Button(left, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(250f, 66f), "COPY", 36f, new Color(0.16f, 0.24f, 0.32f), Color.white, () => { Click(); GUIUtility.systemCopyBuffer = SuiWallet.Address; SuiSay("Your address is copied."); });
        Ui.Text(left, new Vector2(0f, 1f), new Vector2(30f, -120f), new Vector2(700f, 130f), (SuiWallet.Fresh ? SuiWallet.Money2(SuiWallet.MyUsdc) : "...") + "<size=45%>  TEST USDC</size>", 116f, Ui.Gold, TextAlignmentOptions.Left);
        Ui.Text(left, new Vector2(0f, 1f), new Vector2(30f, -262f), new Vector2(700f, 50f), (SuiWallet.Fresh ? SuiWallet.Sui3(SuiWallet.MySui) : "...") + " TEST SUI" + (SuiWallet.Fresh && !SuiWallet.CanPayNetwork ? "   (you need a little for the network)" : ""), 34f, Ui.Soft, TextAlignmentOptions.Left, false);
        bool dry = SuiWallet.Fresh && !SuiWallet.CanPayNetwork;
        Ui.Button(left, new Vector2(0f, 1f), new Vector2(30f, -340f), new Vector2(700f, 96f), "GET FREE TEST SUI", 46f, dry ? Ui.Line : new Color(0.16f, 0.24f, 0.32f), dry ? Ui.Dark : Color.white, () => { Click(); GUIUtility.systemCopyBuffer = SuiWallet.Address; SuiSay(OnFaucet); Application.OpenURL("https://faucet.sui.io/?address=" + SuiWallet.Address); });
        Ui.Button(left, new Vector2(0f, 1f), new Vector2(30f, -452f), new Vector2(340f, 80f), "LOOK AGAIN", 38f, new Color(0.16f, 0.24f, 0.32f), Color.white, () => { Click(); SuiSay(Asking); LookAtSui(); });
        Ui.Button(left, new Vector2(1f, 1f), new Vector2(-30f, -452f), new Vector2(340f, 80f), "SECRET KEY", 38f, new Color(0.16f, 0.24f, 0.32f), Ui.Soft, () => { Click(); ShowSecret(); });
        Ui.Text(left, new Vector2(0f, 1f), new Vector2(30f, -552f), new Vector2(700f, 70f), "Testnet = play money. Delete the game and this wallet is gone, unless you keep the secret key.", 27f, Ui.Soft, TextAlignmentOptions.Left, false);

        Image swap = Ui.Box(to, new Vector2(0f, 1f), new Vector2(850f, -160f), new Vector2(1010f, 640f), Ui.Dark, "Swap");
        Ui.Box(swap.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1010f, 8f), Ui.Gold);
        Transform right = swap.transform;
        Ui.Text(right, new Vector2(0f, 1f), new Vector2(34f, -26f), new Vector2(900f, 70f), "SWAP RACE COINS", 56f, Color.white, TextAlignmentOptions.Left);
        bool can = SuiWallet.Fresh && !SuiWallet.Busy && SuiWallet.ShopKnown && SuiWallet.CanPayNetwork;
        if (ClaimCode.Last != "")
        {
            ClaimCode.Read(ClaimCode.Last, out ulong wait, out _, out _);
            Ui.Text(right, new Vector2(0f, 1f), new Vector2(34f, -130f), new Vector2(940f, 110f), wait + " race coins are on their way. Your swap is not finished yet.", 40f, Ui.Soft, TextAlignmentOptions.Left, false);
            Ui.Button(right, new Vector2(0f, 1f), new Vector2(34f, -270f), new Vector2(940f, 130f), SuiWallet.Busy ? "WAIT..." : "FINISH MY SWAP", 58f, Ui.Gold, Ui.Dark, () => Swap(0)).interactable = can;
        }
        else
        {
            int[] many = { 500, 1000, 4000 };
            for (int i = 0; i < many.Length; i++)
            {
                int coins = many[i];
                float y = -122f - i * 128f;
                Ui.Text(right, new Vector2(0f, 1f), new Vector2(34f, y), new Vector2(560f, 108f), coins + "<size=50%><color=#ADCCE6>  =  " + SuiWallet.Money2((ulong)coins * (SuiWallet.PerCoin > 0 ? SuiWallet.PerCoin : 500)) + " TEST USDC</color></size>", 78f, Ui.Gold, TextAlignmentOptions.Left);
                Ui.Button(right, new Vector2(1f, 1f), new Vector2(-34f, y), new Vector2(350f, 108f), SuiWallet.Busy ? "WAIT..." : Save.Now.coins < coins ? "TOO FEW" : "SWAP", 50f, Ui.Gold, Ui.Dark, () => Swap(coins)).interactable = can && Save.Now.coins >= coins;
            }
        }
        string say = SuiWallet.Say != "" ? SuiWallet.Say : !SuiWallet.Fresh ? Asking : !SuiWallet.ShopKnown ? "The shop on Sui is not open yet. Your wallet is ready for it." : !SuiWallet.CanPayNetwork ? "First get free test SUI. Then you can swap." : "";
        Ui.Text(right, new Vector2(0f, 0f), new Vector2(34f, 24f), new Vector2(940f, 100f), say, 34f, Color.white, TextAlignmentOptions.Left, false).name = "Say";
        Ui.Button(to, new Vector2(1f, 0f), new Vector2(-60f, 40f), new Vector2(620f, 110f), "SUI JET SKIS", 56f, Ui.Line, Ui.Dark, () => { Click(); SuiWallet.Say = ""; ShowVehicle(SuiWallet.FirstSki); Shop(); });
    }

    // You come back from the free SUI page: look by itself, so you do not have to press anything.
    void OnApplicationPause(bool away) { if (!away && pageName == "Sui" && SuiWallet.Have && !SuiWallet.Busy) LookAtSui(); }

    void SuiSay(string words)
    {
        SuiWallet.Say = words;
        if (pageName == "Sui") DrawSui();
    }

    void ShowSecret()
    {
        Transform to = NewPage("Secret");
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.6f)).transform.SetAsFirstSibling();
        Ui.Text(to, new Vector2(0f, 1f), new Vector2(60f, -36f), new Vector2(1000f, 100f), "SECRET KEY", 84f, Color.white, TextAlignmentOptions.Left);
        Ui.Text(to, Middle, new Vector2(0f, 120f), new Vector2(1400f, 260f), "With this key you can open your wallet on another phone, or in a Sui wallet like Slush.\nWhoever has it, has your jet skis. Never show it in a video or a chat!", 44f, Color.white, TextAlignmentOptions.Center, false);
        Ui.Button(to, Middle, new Vector2(0f, -110f), new Vector2(700f, 120f), "COPY MY SECRET KEY", 52f, Ui.Fire, Ui.Dark, () => { Click(); GUIUtility.systemCopyBuffer = SuiWallet.Secret; SuiWallet.Say = "Your secret key is copied. Put it in a safe place."; DrawSui(); });
        Ui.Button(to, new Vector2(0f, 0f), new Vector2(60f, 40f), new Vector2(300f, 90f), "BACK", 48f, Ui.Dark, Color.white, () => { Click(); DrawSui(); });
    }

    async void Swap(int coins)
    {
        Click();
        Task<bool> work = SuiWallet.Swap(coins);
        SuiSay(SuiWallet.Busy ? "Swapping on Sui. This takes a few seconds..." : SuiWallet.Say);
        bool good = await work;
        if (this == null) return;
        sounds.PlayOneShot(good ? buy : no, good ? 0.6f : 0.4f);
        if (pageName == "Sui") DrawSui();
    }

    async void BuySui(int model)
    {
        Click();
        Task<bool> work = SuiWallet.Buy(model);
        if (SuiWallet.Busy) SuiWallet.Say = "Buying on Sui. This takes a few seconds...";
        Shop();
        bool good = await work;
        if (this == null) return;
        if (good && Save.Now.owned.Contains(SuiWallet.FirstSki + model)) { Save.Now.vehicle = SuiWallet.FirstSki + model; Save.Now.Write(); }
        sounds.PlayOneShot(good ? buy : no, good ? 0.6f : 0.4f);
        if (pageName == "Shop") Shop();
    }

    // Only on a phone: tilt or buttons?
    public void Controls()
    {
        Transform to = NewPage("Controls");
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Title(to, "HOW DO YOU STEER?");
        string[] names = { "TILT", "BUTTONS" }, words = { "Turn your phone left and right,\nlike a steering wheel.", "Press the arrows\nwith your left thumb." };
        for (int i = 0; i < 2; i++)
        {
            bool tilt = i == 0, now = TouchButtons.Chosen && TouchButtons.Tilt == tilt;
            Image card = Ui.Box(to, Middle, new Vector2(tilt ? -330f : 330f, 10f), new Vector2(620f, 480f), now ? new Color(0.05f, 0.22f, 0.34f, 0.94f) : Ui.Dark, names[i]);
            Ui.Box(card.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(620f, 8f), tilt ? Ui.Gold : Ui.Line);
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(580f, 100f), names[i], 80f, Color.white);
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(560f, 130f), words[i], 38f, Ui.Soft, TextAlignmentOptions.Center, false);
            Ui.Button(card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(520f, 120f), now ? "YOU USE THIS" : "TAKE THIS", 52f, tilt ? Ui.Gold : Ui.Line, Ui.Dark, () => { Click(); TouchButtons.Tilt = tilt; Home(); });
        }
        Ui.Text(to, new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(1300f, 60f), "Your ride goes by itself. BOOST is on the right side.", 34f, Color.white, TextAlignmentOptions.Right, false);
    }

    // One race, just for fun. Everything is open, and it does not change your division.
    public void Quick()
    {
        Transform to = NewPage("Quick");
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Title(to, "QUICK GAME");
        string[] hard = { "EASY", "NORMAL", "HARD", "VERY HARD", "YETI KING" };
        for (int i = 0; i < GameData.Divisions.Count; i++)
        {
            DivisionInfo info = GameData.Divisions[i];
            int number = i;
            Image card = Ui.Box(to, Middle, new Vector2((i - 2) * 364f, 10f), new Vector2(344f, 600f), Ui.Dark, info.name);
            Ui.Box(card.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(344f, 8f), Color.Lerp(Ui.Line, Ui.Fire, i / 4f));
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(316f, 70f), hard[Mathf.Min(i, hard.Length - 1)], 50f, Color.white);
            string places = "";
            foreach (Place one in info.places) places += one.name + "\n";
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(310f, 220f), places, 31f, Ui.Soft, TextAlignmentOptions.Center, false);
            Ui.Text(card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(310f, 50f), "WIN = " + info.prize / 2 + " COINS", 29f, Ui.Gold);
            Ui.Button(card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(304f, 96f), "GO!", 50f, Ui.Line, Ui.Dark, () => { QuickGame.Start(number); Go(); });
        }
        Ui.Text(to, new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(1300f, 60f), "One race, just for fun. Every time you get another route.", 34f, Color.white, TextAlignmentOptions.Right, false);
    }

    // ---------------------------------------------------------------- playing with friends

    // Make a game, or join a game that a friend made? It works over a hotspot, without data.
    public void WithFriends()
    {
        Transform to = NewPage("Friends");
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Title(to, "PLAY WITH FRIENDS");
        string[] names = { "MAKE A GAME", "JOIN A GAME" }, words = { "You are the boss.\nYou choose the map and\nyou start the race.", "A friend made a game?\nThen press here.\nWe find it by ourselves." };
        for (int i = 0; i < 2; i++)
        {
            bool make = i == 0;
            Image card = Ui.Box(to, Middle, new Vector2(make ? -330f : 330f, 90f), new Vector2(620f, 440f), Ui.Dark, names[i]);
            Ui.Box(card.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(620f, 8f), make ? Ui.Gold : Ui.Line);
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(580f, 90f), names[i], 70f, Color.white);
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(560f, 150f), words[i], 36f, Ui.Soft, TextAlignmentOptions.Center, false);
            Ui.Button(card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(520f, 110f), make ? "MAKE" : "JOIN", 54f, make ? Ui.Gold : Ui.Line, Ui.Dark, () => { Click(); if (Friends.Now != null) Friends.Now.Stop(); Friends.Now = new Friends(make); Room(); });
        }
        Ui.Text(to, new Vector2(0.5f, 0f), new Vector2(150f, 160f), new Vector2(1500f, 170f), "1.  One of you turns on the HOTSPOT of the phone. No data needed!\n2.  The others connect to it with WI-FI.\n3.  One makes a game, the others join. 2 to 5 players.", 36f, Color.white, TextAlignmentOptions.Left, false);
    }

    string seen = ""; // how the room looked the last time. Something new? Then we make the page again

    void LookAtFriends()
    {
        Friends game = Friends.Now;
        if (game == null) { WithFriends(); return; }
        if (game.Connected && game.raceNumber > game.shown) { game.shown = game.raceNumber; Go(); return; } // the boss started the race!
        if (Words(game) != seen) Room();
    }

    static string Words(Friends game)
    {
        string all = game.me + " " + game.ended + game.trouble + game.division + game.computers + (game.Searching > 6f);
        foreach (Friend one in game.players) all += " " + one.racer;
        return all;
    }

    // The room: here you see who plays, and you wait for the start.
    void Room()
    {
        Friends game = Friends.Now;
        Transform to = NewPage("Room");
        seen = Words(game);
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Ui.Text(to, new Vector2(0f, 1f), new Vector2(60f, -36f), new Vector2(1200f, 100f), game.ended ? "OH NO!" : game.boss ? "YOUR GAME" : game.Connected ? "YOU ARE IN!" : "LOOKING FOR THE GAME...", 84f, Color.white, TextAlignmentOptions.Left);
        Ui.Button(to, new Vector2(0f, 0f), new Vector2(60f, 40f), new Vector2(300f, 90f), "LEAVE", 48f, Ui.Dark, Color.white, () => { Click(); if (Friends.Now != null) Friends.Now.Stop(); QuickGame.Off(); Home(); });
        if (!game.Connected)
        {
            string help = game.trouble != "" ? game.trouble : game.Searching > 6f ? "I DO NOT SEE A GAME YET.\n\nIs your Wi-Fi on, and are you connected to your friend's hotspot?\nDid your friend press MAKE A GAME?" : "One moment...";
            Ui.Box(to, Middle, new Vector2(0f, 40f), new Vector2(1500f, 420f), Ui.Dark, "Help"); // a dark board, so you can read it well
            Ui.Text(to, Middle, new Vector2(0f, 40f), new Vector2(1400f, 420f), help, 48f, game.ended ? Ui.Fire : Color.white, TextAlignmentOptions.Center, false);
            return;
        }

        for (int i = 0; i < Friends.MostPlayers; i++)
        {
            bool here = i < game.players.Count, me = i == game.me;
            Image row = Ui.Box(to, new Vector2(0f, 1f), new Vector2(60f, -170f - i * 116f), new Vector2(820f, 104f), me ? new Color(0.10f, 0.42f, 0.62f, 0.95f) : Ui.Dark, "Player");
            if (!here) { Ui.Text(row.transform, Middle, Vector2.zero, new Vector2(700f, 70f), "FREE PLACE", 38f, new Color(1f, 1f, 1f, 0.3f)); continue; }
            RacerInfo info = GameData.Racers[game.players[i].racer];
            Ui.Box(row.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(22f, 104f), info.fur);
            Ui.Text(row.transform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(400f, 80f), info.name.ToUpper(), 54f, Color.white, TextAlignmentOptions.Left);
            Ui.Text(row.transform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(330f, 70f), me ? "YOU" : i == 0 ? "THE BOSS" : "FRIEND", 38f, me ? Ui.Gold : Ui.Soft, TextAlignmentOptions.Right);
        }

        Image box = Ui.Box(to, new Vector2(1f, 1f), new Vector2(-60f, -170f), new Vector2(820f, 568f), Ui.Dark, "Choose");
        DivisionInfo map = GameData.Divisions[game.division];
        string places = "";
        foreach (Place one in map.places) places += (places == "" ? "" : "  -  ") + one.name;
        Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(500f, 90f), map.name.Replace(" DIVISION", ""), 56f, Color.white);
        Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(760f, 80f), places, 30f, Ui.Soft, TextAlignmentOptions.Center, false);
        Ui.Button(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(760f, 96f), "TAKE ANOTHER YETI", 44f, new Color(0.16f, 0.24f, 0.32f), Color.white, () => { Click(); game.NextYeti(); });
        string rivals = game.computers ? "COMPUTER YETIS: YES" : "COMPUTER YETIS: NO";
        if (!game.boss)
        {
            Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(760f, 90f), rivals, 40f, Ui.Soft);
            Ui.Text(box.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(760f, 90f), "THE BOSS STARTS THE RACE", 44f, Ui.Gold);
            return;
        }
        int maps = GameData.Divisions.Count;
        Ui.Button(box.transform, new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(110f, 90f), "<", 60f, Ui.Line, Ui.Dark, () => { Click(); game.division = (game.division + maps - 1) % maps; });
        Ui.Button(box.transform, new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(110f, 90f), ">", 60f, Ui.Line, Ui.Dark, () => { Click(); game.division = (game.division + 1) % maps; });
        Ui.Button(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(760f, 96f), rivals, 44f, new Color(0.16f, 0.24f, 0.32f), Color.white, () => { Click(); game.computers = !game.computers; });
        bool enough = game.players.Count > 1;
        Button start = Ui.Button(box.transform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(760f, 110f), enough ? "START THE RACE" : "WAITING FOR A FRIEND...", 56f, Ui.Gold, Ui.Dark, () => game.StartRace());
        start.interactable = enough;
        Ui.Text(to, new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(1300f, 60f), "Your friend: connect to the same hotspot, then WITH FRIENDS, then JOIN.", 34f, Color.white, TextAlignmentOptions.Right, false);
    }

    public void Divisions()
    {
        Transform to = NewPage("Divisions");
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Title(to, "DIVISIONS");
        Save save = Save.Now;
        for (int i = 0; i < GameData.Divisions.Count; i++)
        {
            DivisionInfo info = GameData.Divisions[i];
            int number = i;
            bool open = i < save.openDivisions, busy = save.division == i;
            Image card = Ui.Box(to, Middle, new Vector2((i - 2) * 364f, 10f), new Vector2(344f, 700f), busy ? new Color(0.05f, 0.22f, 0.34f, 0.94f) : Ui.Dark, info.name);
            Ui.Box(card.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(344f, 8f), open ? Ui.Line : new Color(0.3f, 0.35f, 0.4f));
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(316f, 110f), info.name.Replace(" DIVISION", ""), 50f, open ? Color.white : Ui.Soft);
            int medal = save.medals[i];
            Image round = Ui.Box(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(120f, 120f), medal == 0 ? new Color(1f, 1f, 1f, 0.08f) : MedalMaker.Colours[medal - 1], "Medal");
            round.sprite = Ui.Round;
            Ui.Text(round.transform, Middle, Vector2.zero, new Vector2(110f, 80f), medal == 0 ? "" : medal.ToString(), 70f, Ui.Dark);
            string places = "";
            foreach (Place one in info.places) places += one.name + "\n";
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -285f), new Vector2(310f, 210f), places, 29f, Ui.Soft, TextAlignmentOptions.Center, false);
            Ui.Text(card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(310f, 50f), "GOLD = " + info.prize + " COINS", 29f, Ui.Gold);
            Button button = Ui.Button(card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(304f, 96f), !open ? "LOCKED" : busy ? $"RACE {save.race + 1} / {GameData.RacesInDivision}" : medal > 0 ? "AGAIN" : "START", 44f, busy || (open && medal == 0) ? Ui.Line : new Color(0.16f, 0.24f, 0.32f), busy || (open && medal == 0) ? Ui.Dark : Color.white, () => { if (Save.Now.division != number) Save.Now.StartDivision(number); Go(); });
            button.interactable = open;
        }
        Ui.Text(to, new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(1300f, 60f), "3 races in every division. The best 3 get a medal, and a medal opens the next division.", 34f, Color.white, TextAlignmentOptions.Right, false);
    }

    public void Shop()
    {
        Transform to = NewPage("Shop");
        Title(to, "SHOP");
        Save save = Save.Now;
        List<VehicleInfo> vehicles = GameData.Vehicles;
        bool onSui = looking >= SuiWallet.FirstSki; // the shop has two shelves: for race coins, and on Sui
        int first = onSui ? SuiWallet.FirstSki : 0;
        if (ClaimCode.Ready) Ui.Button(to, new Vector2(0f, 1f), new Vector2(440f, -44f), new Vector2(380f, 84f), onSui ? "NORMAL SHOP" : "SUI JET SKIS", 42f, Ui.Line, Ui.Dark, () => { Click(); SuiWallet.Say = ""; ShowVehicle(onSui ? 0 : SuiWallet.FirstSki); Shop(); if (!onSui) LookAtSui(); });
        for (int i = first; i < first + 4; i++)
        {
            int number = i;
            bool mine = save.owned.Contains(i);
            Color colour = i == looking ? new Color(0.08f, 0.34f, 0.52f, 0.95f) : Ui.Dark;
            Button row = Ui.Button(to, new Vector2(0f, 1f), new Vector2(60f, -150f - (i - first) * 82f), new Vector2(760f, 74f), "", 10f, colour, Color.white, () => { Click(); ShowVehicle(number); Shop(); });
            Ui.Box(row.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(12f, 74f), vehicles[i].paint);
            Ui.Text(row.transform, new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(440f, 62f), vehicles[i].name.ToUpper(), 42f, Color.white, TextAlignmentOptions.Left);
            Ui.Text(row.transform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(260f, 62f), i == save.vehicle ? "YOUR RIDE" : mine ? "YOURS" : onSui ? SuiPrice(i) : vehicles[i].price.ToString(), 36f, i == save.vehicle ? Ui.Line : mine ? Ui.Soft : Ui.Gold, TextAlignmentOptions.Right);
        }

        VehicleInfo info = vehicles[looking];
        bool owned = save.owned.Contains(looking);
        Image box = Ui.Box(to, new Vector2(0f, 1f), new Vector2(60f, -492f), new Vector2(760f, 392f), Ui.Dark, "Upgrades");
        Ui.Text(box.transform, new Vector2(0f, 1f), new Vector2(28f, -10f), new Vector2(700f, 50f), info.words, 32f, Ui.Soft, TextAlignmentOptions.Left, false);
        float[] good = { Mathf.InverseLerp(27f, 41f, info.speed), Mathf.InverseLerp(8f, 21f, info.push), Mathf.InverseLerp(60f, 91f, info.turn), Mathf.InverseLerp(0.6f, 1.75f, info.boost) };
        float[] more = { 0.7f / 14f, 0.9f / 13f, 2.2f / 31f, 0.09f / 1.15f };
        for (int i = 0; i < 4; i++)
        {
            int what = i, level = save.Upgrade(looking, i), price = Save.UpgradePrice(level);
            float y = -68f - i * 78f;
            Ui.Text(box.transform, new Vector2(0f, 1f), new Vector2(28f, y), new Vector2(230f, 66f), Upgrades[i], 32f, Color.white, TextAlignmentOptions.Left);
            Image bar = Ui.Box(box.transform, new Vector2(0f, 1f), new Vector2(262f, y - 23f), new Vector2(260f, 20f), new Color(1f, 1f, 1f, 0.12f), "Bar");
            Ui.Box(bar.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(260f * Mathf.Clamp01(good[i] + level * more[i]), 20f), Ui.Gold);
            Ui.Box(bar.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(260f * good[i], 20f), Ui.Line);
            bool full = level >= Save.MaxUpgrade;
            Button up = Ui.Button(box.transform, new Vector2(1f, 1f), new Vector2(-22f, y - 3f), new Vector2(196f, 62f), full ? "MAX" : "+ " + price, 34f, full ? new Color(0.16f, 0.24f, 0.32f) : Ui.Gold, full ? Ui.Soft : Ui.Dark, () => Upgrade(what));
            up.interactable = owned && !full && save.coins >= price;
        }

        if (onSui && !owned) { SuiButton(to); return; }
        string words = !owned ? "BUY  " + info.price : looking == save.vehicle ? "YOU RIDE THIS ONE" : "RIDE THIS ONE";
        Button main = Ui.Button(to, new Vector2(1f, 0f), new Vector2(-60f, 40f), new Vector2(620f, 120f), words, 56f, owned ? Ui.Line : Ui.Gold, Ui.Dark, BuyOrRide);
        main.interactable = owned ? looking != save.vehicle : save.coins >= info.price;
        if (!owned && save.coins < info.price) Ui.Text(to, new Vector2(1f, 0f), new Vector2(-60f, 168f), new Vector2(620f, 44f), $"{info.price - save.coins} more coins, then it is yours", 32f, Ui.Soft);
    }

    static string SuiPrice(int vehicle)
    {
        int model = vehicle - SuiWallet.FirstSki;
        if (model >= SuiWallet.Models.Count) return "ON SUI";
        return SuiWallet.Models[model].made >= SuiWallet.Models[model].most ? "SOLD OUT" : SuiWallet.Money2(SuiWallet.Models[model].price) + " USDC";
    }

    // The big button for a jet ski on Sui that is not yours yet
    void SuiButton(Transform to)
    {
        int model = looking - SuiWallet.FirstSki;
        bool known = model < SuiWallet.Models.Count, enough = known && SuiWallet.MyUsdc >= SuiWallet.Models[model].price && SuiWallet.CanPayNetwork;
        string words = SuiWallet.Busy ? "WAIT..." : !SuiWallet.Have ? "MAKE A WALLET" : !known ? "OPENS SOON" : enough ? "BUY  " + SuiPrice(looking) : "SWAP COINS FIRST";
        Button big = Ui.Button(to, new Vector2(1f, 0f), new Vector2(-60f, 40f), new Vector2(620f, 120f), words, 56f, Ui.Gold, Ui.Dark, () => { if (SuiWallet.Have && enough) BuySui(model); else { Click(); SuiWallet.Say = ""; Sui(); } });
        big.interactable = !SuiWallet.Busy && (!SuiWallet.Have || known);
        string say = SuiWallet.Say != "" ? SuiWallet.Say : known ? $"{SuiWallet.Models[model].most - SuiWallet.Models[model].made} of {SuiWallet.Models[model].most} left" : "Testnet: play money";
        Ui.Text(to, new Vector2(1f, 0f), new Vector2(-60f, 168f), new Vector2(900f, 84f), say, 32f, Color.white, TextAlignmentOptions.BottomRight, false);
    }

    void BuyOrRide()
    {
        Save save = Save.Now;
        if (!save.owned.Contains(looking))
        {
            if (looking >= SuiWallet.FirstSki) return; // these are only for test USDC
            if (!save.Pay(GameData.Vehicles[looking].price)) { sounds.PlayOneShot(no, 0.4f); return; }
            save.owned.Add(looking);
        }
        save.vehicle = looking;
        save.Write();
        sounds.PlayOneShot(buy, 0.6f);
        Shop();
    }

    void Upgrade(int what)
    {
        Save save = Save.Now;
        int place = looking * 4 + what, level = save.upgrades[place];
        if (level >= Save.MaxUpgrade || !save.owned.Contains(looking) || !save.Pay(Save.UpgradePrice(level))) { sounds.PlayOneShot(no, 0.4f); return; }
        save.upgrades[place]++;
        save.Write();
        sounds.PlayOneShot(buy, 0.6f);
        Shop();
    }
}
