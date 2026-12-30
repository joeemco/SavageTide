using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

// One player in the game with friends.
public class Friend
{
    public int racer;            // which yeti is he? 0 = Lofi
    public int vehicle;          // which ride from the shop
    public int[] upgrades = new int[4];
    public int loaded;           // the number of the last race his phone has ready
    public float quiet;          // so many seconds we heard nothing from him
    public EndPoint address;     // where his phone is (only the boss knows this)
    public uint secret;          // a number that only his phone has, so we know it is really him
    public double echo;          // we send this back, so he can measure how long a message travels
}

// Where is a racer right now, and what is he doing? Every phone sends this 20 times in one second.
public struct Moment
{
    public double when;          // the time of the boss
    public Vector3 spot, speed;
    public Quaternion turn, pose; // how the ride is turned, and how it leans or flips
    public float distance, steer, finish;
    public bool air, boost;
    public int sky;              // on which road in the sky? -1 = none
}

// This makes the phones talk to each other, over a hotspot or over the same Wi-Fi. It needs no data and no internet.
// One phone is the BOSS (he makes the game). All the others only talk to the boss, and the boss tells everybody everything.
public class Friends
{
    public const int MostPlayers = 5, Yetis = 7;
    const int Door = 47811;            // the number of the door where the boss listens
    const uint Word = 0x41573031;      // every message starts with this word, so we know it is from our game
    const float Gone = 7f;             // so many seconds of silence = he left

    public static Friends Now;         // the game with friends that is going on (or nothing)
    public static bool Playing { get { return Now != null && Now.raceNumber > 0; } }

    public readonly bool boss;
    public readonly List<Friend> players = new List<Friend>();  // the boss is always the first one
    public int me = -1;                // which one in the list am I?
    public string trouble = "";        // something went wrong? Then the words are in here
    public bool ended;                 // the boss is gone, or it did not work

    // What the boss chose
    public int division, seed = 5, raceNumber;
    public bool computers;             // do computer yetis race too?
    public double goAt;                // when does the race start? 0 = we still wait for a phone
    public readonly List<int> order = new List<int>();     // the end of the race: the yetis, the best one first
    public readonly float[] endTimes = new float[Yetis];
    public int orderRace;              // the end of which race is that?
    public int shown;                  // this phone already drove to this race

    readonly Moment[] moments = new Moment[Yetis];
    readonly bool[] has = new bool[Yetis];

    readonly Socket socket;
    readonly byte[] letter = new byte[1400];
    readonly MemoryStream paper = new MemoryStream(1400);
    readonly BinaryWriter pen;
    EndPoint bossAddress;
    float nextState, nextHello, nextMoments;
    readonly uint secret;
    double clockOffset, bestTrip = 99;
    float searching;

    static double Watch { get { return Time.realtimeSinceStartupAsDouble; } }
    public double Clock { get { return Watch + clockOffset; } } // the same time on every phone
    public bool Connected { get { return !ended && me >= 0; } }
    public Friend Mine { get { return me >= 0 && me < players.Count ? players[me] : null; } }
    public float Searching { get { return searching; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { if (Now != null) Now.Stop(); Now = null; }

    // boss = true: I make the game. boss = false: I look for somebody who made one.
    public Friends(bool boss, int door = Door)
    {
        this.boss = boss;
        this.door = door;
        pen = new BinaryWriter(paper);
        secret = (uint)UnityEngine.Random.Range(1, int.MaxValue);
        socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false };
        try
        {
            UseWifi();
            socket.EnableBroadcast = true;
            // On Windows a closed phone gives an error on the next message. We do not want that.
            if (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor) socket.IOControl(-1744830452, new byte[] { 0, 0, 0, 0 }, null);
            socket.Bind(new IPEndPoint(IPAddress.Any, boss ? door : 0));
        }
        catch (Exception)
        {
            trouble = boss ? "SOMEBODY ELSE ON THIS DEVICE ALREADY MADE A GAME" : "THIS DEVICE CANNOT TALK TO OTHERS";
            ended = true;
        }
        if (!boss) return;
        players.Add(new Friend { secret = secret });
        me = 0;
    }

    readonly int door;

    public void Stop()
    {
        if (!ended && boss) for (int k = 0; k < 3; k++) foreach (Friend one in players) if (one.address != null) { Begin('X'); Send(one.address); }
        if (!ended && !boss && bossAddress != null) for (int k = 0; k < 3; k++) { Begin('B'); pen.Write(secret); Send(bossAddress); }
        ended = true;
        try { socket.Close(); } catch (Exception) { }
        if (Now == this) Now = null;
    }

    // ---------------------------------------------------------------- what the boss can do

    // How many yetis race? Everybody who is here, and the computers if the boss wants them.
    public bool Races(int racer)
    {
        foreach (Friend one in players) if (one.racer == racer) return true;
        return computers;
    }

    public Friend PlayerOf(int racer)
    {
        foreach (Friend one in players) if (one.racer == racer) return one;
        return null;
    }

    public void StartRace()
    {
        if (!boss) return;
        seed = UnityEngine.Random.Range(1, 9999);
        goAt = 0;
        order.Clear();
        for (int i = 0; i < Yetis; i++) has[i] = false;
        raceNumber++;
        startWait = 0f;
        nextState = 0f;
        nextMoments = 0f;
    }

    float startWait;

    // The boss says who is first, second, third ... so that everybody sees the same list.
    public void TellOrder(List<int> best, float[] times)
    {
        order.Clear();
        order.AddRange(best);
        Array.Copy(times, endTimes, Yetis);
        orderRace = raceNumber;
        nextState = 0f;
    }

    // ---------------------------------------------------------------- what everybody can do

    // I want to be the next yeti that nobody has.
    public void NextYeti()
    {
        Friend mine = Mine;
        if (mine == null || (raceNumber > 0 && orderRace != raceNumber)) return; // not during a race
        if (boss) mine.racer = FreeYeti(mine.racer + 1, mine);
        else { wantYeti++; nextHello = 0f; }
    }

    int wantYeti;
    readonly Dictionary<uint, int> yetiWishes = new Dictionary<uint, int>();

    int FreeYeti(int from, Friend who)
    {
        for (int i = 0; i < Yetis; i++)
        {
            int number = (from + i) % Yetis;
            bool free = true;
            foreach (Friend one in players) if (one != who && one.racer == number) free = false;
            if (free) return number;
        }
        return 0;
    }

    public void Loaded() { if (Mine != null) Mine.loaded = raceNumber; nextHello = 0f; }

    // My own yeti (and for the boss also the computers): this is where he is.
    public void Put(int racer, Moment moment) { if (racer < 0 || racer >= Yetis) return; moments[racer] = moment; has[racer] = true; }

    public bool Get(int racer, out Moment moment) { moment = moments[racer]; return has[racer]; }

    // ---------------------------------------------------------------- the post office: call this in every picture

    public void Work(float dt)
    {
        if (ended) return;
        Read();
        if (ended) return;
        if (boss)
        {
            for (int i = players.Count - 1; i > 0; i--)
            {
                players[i].quiet += dt;
                if (players[i].quiet > Patience) { players.RemoveAt(i); nextState = 0f; }
            }
            // Everybody ready? Then we start in 4 seconds. We do not wait forever for a slow phone.
            if (raceNumber > 0 && goAt == 0)
            {
                startWait += dt;
                bool all = true;
                foreach (Friend one in players) if (one.loaded != raceNumber) all = false;
                if (all || (startWait > 25f && Mine.loaded == raceNumber)) { goAt = Clock + 4.2; nextState = 0f; }
            }
            nextState -= dt;
            if (nextState <= 0f) { nextState = 0.2f; for (int i = 1; i < players.Count; i++) SendState(players[i], i); }
            nextMoments -= dt;
            if (raceNumber > 0 && nextMoments <= 0f) { nextMoments = 0.05f; for (int i = 1; i < players.Count; i++) SendMoments(players[i].address, players[i].racer); }
            return;
        }
        if (bossAddress != null)
        {
            bossQuiet += dt;
            if (bossQuiet > Patience) { trouble = "THE CONNECTION IS GONE"; ended = true; return; }
        }
        nextHello -= dt;
        if (nextHello <= 0f)
        {
            if (me < 0) { nextHello = 1f; Look(); }
            else { nextHello = 0.25f; SendHello(bossAddress); }
        }
        if (me < 0) { searching += dt; return; }
        nextMoments -= dt;
        if (raceNumber > 0 && nextMoments <= 0f && has[Mine.racer]) { nextMoments = 0.05f; SendMoments(bossAddress, -1); }
    }

    float bossQuiet;
    float Patience { get { return raceNumber > 0 && goAt == 0 ? 40f : Gone; } } // a phone that builds the map is quiet for a while

    // Where is the boss? We knock on every door of this hotspot: 254 little messages. That works on every phone.
    void Look()
    {
        SendHello(new IPEndPoint(IPAddress.Loopback, door)); // maybe the boss is on this same device (for tests)
        SendHello(new IPEndPoint(IPAddress.Broadcast, door));
        foreach (IPAddress mine in MyAddresses())
        {
            byte[] four = mine.GetAddressBytes();
            for (int i = 1; i < 255; i++)
            {
                four[3] = (byte)i;
                SendHello(new IPEndPoint(new IPAddress(four), door));
            }
        }
    }

    // The addresses of this phone inside a hotspot or a home. They start with 192.168, with 10 or with 172.16 - 172.31.
    public static List<IPAddress> MyAddresses()
    {
        List<IPAddress> all = new List<IPAddress>();
        void Add(IPAddress one)
        {
            if (one == null || one.AddressFamily != AddressFamily.InterNetwork || all.Contains(one) || all.Count > 4) return;
            byte[] b = one.GetAddressBytes();
            if (b[0] == 192 && b[1] == 168 || b[0] == 10 || b[0] == 172 && b[1] >= 16 && b[1] < 32) all.Add(one);
        }
        foreach (IPAddress one in phoneAddresses) Add(one);
        try
        {
            foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
            {
                string name = card.Name.ToLowerInvariant();
                if (card.OperationalStatus == OperationalStatus.Down || name.StartsWith("rmnet") || name.StartsWith("ccmni") || name.StartsWith("tun")) continue; // that is the data of the SIM card, we do not need it
                foreach (UnicastIPAddressInformation one in card.GetIPProperties().UnicastAddresses) Add(one.Address);
            }
        }
        catch (Exception) { }
        return all;
    }

    static readonly List<IPAddress> phoneAddresses = new List<IPAddress>();

    // Android likes to send everything over the SIM card if the Wi-Fi has no internet. But our friend is on the Wi-Fi! So we say: use the Wi-Fi.
    // Is the hotspot of this phone on? Then the friends come to us, and we must not do that.
    static void UseWifi()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        phoneAddresses.Clear();
        try
        {
            // All the doors of this phone, without the SIM card.
            using (AndroidJavaClass cards = new AndroidJavaClass("java.net.NetworkInterface"))
            {
                AndroidJavaObject list = cards.CallStatic<AndroidJavaObject>("getNetworkInterfaces");
                while (list != null && list.Call<bool>("hasMoreElements"))
                {
                    AndroidJavaObject card = list.Call<AndroidJavaObject>("nextElement");
                    string name = card.Call<string>("getName").ToLowerInvariant();
                    if (name.StartsWith("rmnet") || name.StartsWith("ccmni") || name.StartsWith("tun") || name.StartsWith("lo") || !card.Call<bool>("isUp")) continue;
                    AndroidJavaObject all = card.Call<AndroidJavaObject>("getInetAddresses");
                    while (all.Call<bool>("hasMoreElements"))
                        if (IPAddress.TryParse(all.Call<AndroidJavaObject>("nextElement").Call<string>("getHostAddress"), out IPAddress found) && found.AddressFamily == AddressFamily.InterNetwork) phoneAddresses.Add(found);
                }
            }
        }
        catch (Exception) { }
        try
        {
            using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject app = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject manager = app.Call<AndroidJavaObject>("getSystemService", "connectivity"))
            {
                AndroidJavaObject wifi = null;
                List<IPAddress> guest = new List<IPAddress>(); // our addresses as a guest of somebody's Wi-Fi
                foreach (AndroidJavaObject net in manager.Call<AndroidJavaObject[]>("getAllNetworks"))
                {
                    AndroidJavaObject can = manager.Call<AndroidJavaObject>("getNetworkCapabilities", net);
                    if (can == null || !can.Call<bool>("hasTransport", 1)) continue; // 1 = Wi-Fi
                    wifi = net;
                    AndroidJavaObject list = manager.Call<AndroidJavaObject>("getLinkProperties", net).Call<AndroidJavaObject>("getLinkAddresses");
                    for (int i = 0; i < list.Call<int>("size"); i++)
                        if (IPAddress.TryParse(list.Call<AndroidJavaObject>("get", i).Call<AndroidJavaObject>("getAddress").Call<string>("getHostAddress"), out IPAddress found) && found.AddressFamily == AddressFamily.InterNetwork) guest.Add(found);
                }
                bool hotspot = false;
                foreach (IPAddress one in phoneAddresses) if (one.GetAddressBytes()[0] == 192 && !guest.Contains(one)) hotspot = true;
                foreach (IPAddress one in guest) if (!phoneAddresses.Contains(one)) phoneAddresses.Add(one);
                if (wifi != null && !hotspot) manager.Call<bool>("bindProcessToNetwork", wifi);
            }
        }
        catch (Exception) { }
#endif
    }

    // ---------------------------------------------------------------- writing letters

    void Begin(char kind) { paper.SetLength(0); pen.Write(Word); pen.Write((byte)kind); }

    void Send(EndPoint to)
    {
        if (to == null) return;
        pen.Flush();
        try { socket.SendTo(paper.GetBuffer(), 0, (int)paper.Length, SocketFlags.None, to); }
        catch (SocketException) { } // nobody there. We just try again later
        catch (ObjectDisposedException) { ended = true; }
    }

    // "Hello, I want to play" and later "hello, I am still here".
    void SendHello(EndPoint to)
    {
        Save save = Save.Now;
        Begin('H');
        pen.Write(secret);
        pen.Write((byte)save.vehicle);
        for (int i = 0; i < 4; i++) pen.Write((byte)save.Upgrade(save.vehicle, i));
        pen.Write((byte)wantYeti);
        pen.Write(Mine == null ? 0 : Mine.loaded);
        pen.Write(Watch);
        Send(to);
    }

    // The boss tells everything about the game, again and again. So it does not matter if one letter gets lost.
    void SendState(Friend to, int number)
    {
        Begin('S');
        pen.Write(to.secret);
        pen.Write((byte)number);
        pen.Write(to.echo);
        pen.Write(Watch);
        pen.Write((byte)players.Count);
        foreach (Friend one in players)
        {
            pen.Write((byte)one.racer);
            pen.Write((byte)one.vehicle);
            for (int i = 0; i < 4; i++) pen.Write((byte)one.upgrades[i]);
            pen.Write(one.loaded);
        }
        pen.Write((byte)division);
        pen.Write(seed);
        pen.Write(raceNumber);
        pen.Write(computers);
        pen.Write(goAt);
        pen.Write(orderRace);
        pen.Write((byte)order.Count);
        foreach (int one in order) { pen.Write((byte)one); pen.Write(endTimes[one]); }
        Send(to.address);
    }

    // The boss sends all the yetis (not the one of that phone). The others send only their own.
    void SendMoments(EndPoint to, int not)
    {
        Begin('M');
        pen.Write(secret);
        pen.Write(raceNumber);
        int count = 0;
        for (int i = 0; i < Yetis; i++) if (Goes(i, not)) count++;
        pen.Write((byte)count);
        for (int i = 0; i < Yetis; i++)
        {
            if (!Goes(i, not)) continue;
            Moment m = moments[i];
            pen.Write((byte)i);
            pen.Write(m.when);
            Pen(m.spot); Pen(m.speed); Pen(m.turn); Pen(m.pose);
            pen.Write(m.distance); pen.Write(m.steer); pen.Write(m.finish);
            pen.Write((byte)((m.air ? 1 : 0) | (m.boost ? 2 : 0)));
            pen.Write((sbyte)m.sky);
        }
        Send(to);
    }

    bool Goes(int racer, int not) { return has[racer] && racer != not && (boss || racer == Mine.racer); }

    void Pen(Vector3 v) { pen.Write(v.x); pen.Write(v.y); pen.Write(v.z); }
    void Pen(Quaternion q) { pen.Write((short)(q.x * 32000f)); pen.Write((short)(q.y * 32000f)); pen.Write((short)(q.z * 32000f)); pen.Write((short)(q.w * 32000f)); }

    // ---------------------------------------------------------------- reading letters

    void Read()
    {
        for (int k = 0; k < 300; k++)
        {
            int size;
            EndPoint from = new IPEndPoint(IPAddress.Any, 0);
            try
            {
                if (socket.Available <= 0) return;
                size = socket.ReceiveFrom(letter, ref from);
            }
            catch (SocketException) { continue; }
            catch (ObjectDisposedException) { ended = true; return; }
            if (size < 5) continue;
            // A broken or strange letter must never stop the game.
            try { using (BinaryReader eyes = new BinaryReader(new MemoryStream(letter, 0, size))) if (eyes.ReadUInt32() == Word) Open((char)eyes.ReadByte(), eyes, from); }
            catch (Exception e) when (e is IOException || e is ArgumentException) { }
            if (ended) return;
        }
    }

    void Open(char kind, BinaryReader eyes, EndPoint from)
    {
        if (boss)
        {
            uint who = eyes.ReadUInt32();
            Friend one = null;
            foreach (Friend each in players) if (each.address != null && each.secret == who) one = each;
            if (kind == 'H') Hello(who, one, eyes, from);
            else if (one == null) return;
            else if (kind == 'M') ReadMoments(eyes, one);
            else if (kind == 'B') { players.Remove(one); nextState = 0f; }
            return;
        }
        if (kind == 'S') { if (eyes.ReadUInt32() == secret) ReadState(eyes, from); }
        else if (kind == 'F') { if (me < 0) trouble = "THIS GAME IS FULL, OR THEY ARE RACING. WE KEEP TRYING"; }
        else if (bossAddress == null || !from.Equals(bossAddress)) return; // only the boss may tell us things
        else if (kind == 'M') { eyes.ReadUInt32(); bossQuiet = 0f; ReadMoments(eyes, null); }
        else if (kind == 'X') { trouble = "THE GAME IS OVER. THE ONE WHO MADE IT LEFT"; ended = true; }
    }

    void Hello(uint who, Friend one, BinaryReader eyes, EndPoint from)
    {
        int vehicle = Mathf.Clamp(eyes.ReadByte(), 0, GameData.Vehicles.Count - 1);
        int[] better = new int[4];
        for (int i = 0; i < 4; i++) better[i] = Mathf.Clamp(eyes.ReadByte(), 0, Save.MaxUpgrade);
        int wish = eyes.ReadByte(), loaded = eyes.ReadInt32();
        double sent = eyes.ReadDouble();
        bool busy = raceNumber > 0 && orderRace != raceNumber;
        if (one == null)
        {
            if (players.Count >= MostPlayers || busy) { Begin('F'); Send(from); return; }
            one = new Friend { secret = who, address = from };
            one.racer = FreeYeti(1, one);
            players.Add(one);
            yetiWishes[who] = wish;
        }
        one.address = from;
        one.quiet = 0f;
        one.loaded = loaded;
        one.echo = sent;
        if (busy) return; // during a race nobody changes his yeti or his ride
        one.vehicle = vehicle;
        one.upgrades = better;
        if (yetiWishes[who] != wish) { yetiWishes[who] = wish; one.racer = FreeYeti(one.racer + 1, one); }
        nextState = Mathf.Min(nextState, 0.05f);
    }

    void ReadState(BinaryReader eyes, EndPoint from)
    {
        int number = eyes.ReadByte();
        double echo = eyes.ReadDouble(), bossTime = eyes.ReadDouble();
        int count = eyes.ReadByte();
        if (count > MostPlayers || number >= count) return;
        List<Friend> all = new List<Friend>();
        for (int i = 0; i < count; i++)
        {
            Friend one = new Friend { racer = Mathf.Clamp(eyes.ReadByte(), 0, Yetis - 1), vehicle = Mathf.Clamp(eyes.ReadByte(), 0, GameData.Vehicles.Count - 1) };
            for (int k = 0; k < 4; k++) one.upgrades[k] = Mathf.Clamp(eyes.ReadByte(), 0, Save.MaxUpgrade);
            one.loaded = eyes.ReadInt32();
            all.Add(one);
        }
        int newDivision = Mathf.Clamp(eyes.ReadByte(), 0, GameData.Divisions.Count - 1), newSeed = eyes.ReadInt32(), newRace = eyes.ReadInt32();
        bool newComputers = eyes.ReadBoolean();
        double newGo = eyes.ReadDouble();
        int newOrderRace = eyes.ReadInt32(), rows = eyes.ReadByte();
        if (rows > Yetis || newRace < raceNumber) return; // an old letter that came too late

        int myLoaded = Mine == null ? 0 : Mine.loaded;
        bossAddress = from;
        bossQuiet = 0f;
        trouble = "";
        players.Clear();
        players.AddRange(all);
        if (me < 0) shown = newRace; // a race from before I came is not for me
        me = number;
        Mine.loaded = Mathf.Max(myLoaded, Mine.loaded);
        division = newDivision; seed = newSeed; computers = newComputers; goAt = newGo;
        if (newRace != raceNumber) for (int i = 0; i < Yetis; i++) has[i] = false;
        raceNumber = newRace;
        order.Clear();
        for (int i = 0; i < rows; i++) { int racer = Mathf.Clamp(eyes.ReadByte(), 0, Yetis - 1); endTimes[racer] = eyes.ReadSingle(); if (!order.Contains(racer)) order.Add(racer); }
        orderRace = newOrderRace;

        // What time is it on the phone of the boss? The letter that travelled the shortest time knows it best.
        double trip = Watch - echo;
        if (echo > 0 && trip >= 0 && trip < bestTrip) { bestTrip = trip; clockOffset = bossTime + trip * 0.5 - Watch; }
        else bestTrip += 0.0005; // clocks are never exactly the same, so after a while we measure again
    }

    void ReadMoments(BinaryReader eyes, Friend sender)
    {
        int race = eyes.ReadInt32(), count = eyes.ReadByte();
        if (race != raceNumber || count > Yetis) return;
        for (int k = 0; k < count; k++)
        {
            int racer = eyes.ReadByte();
            Moment m = new Moment { when = eyes.ReadDouble(), spot = Eyes3(eyes), speed = Eyes3(eyes), turn = Eyes4(eyes), pose = Eyes4(eyes), distance = eyes.ReadSingle(), steer = eyes.ReadSingle(), finish = eyes.ReadSingle() };
            int bits = eyes.ReadByte();
            m.air = (bits & 1) != 0; m.boost = (bits & 2) != 0;
            m.sky = eyes.ReadSByte();
            if (racer >= Yetis || float.IsNaN(m.spot.sqrMagnitude + m.speed.sqrMagnitude + m.distance + m.steer + m.finish) || m.spot.sqrMagnitude > 1e9f) continue;
            if (sender != null ? racer != sender.racer : Mine != null && racer == Mine.racer) continue; // you can only move your own yeti
            if (has[racer] && m.when <= moments[racer].when) continue; // an old letter
            moments[racer] = m;
            has[racer] = true;
        }
        if (sender != null) sender.quiet = 0f;
    }

    static Vector3 Eyes3(BinaryReader eyes) { return new Vector3(eyes.ReadSingle(), eyes.ReadSingle(), eyes.ReadSingle()); }
    static Quaternion Eyes4(BinaryReader eyes)
    {
        Quaternion q = new Quaternion(eyes.ReadInt16() / 32000f, eyes.ReadInt16() / 32000f, eyes.ReadInt16() / 32000f, eyes.ReadInt16() / 32000f);
        return Mathf.Abs(q.x) + Mathf.Abs(q.y) + Mathf.Abs(q.z) + Mathf.Abs(q.w) < 0.1f ? Quaternion.identity : q.normalized;
    }
}
