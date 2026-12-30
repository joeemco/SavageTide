use strict; sub ed { my($f,@p)=@_; local $/; open F,"<:raw",$f or die $f; my $t=<F>; close F; my $crlf=$t=~s/\r\n/\n/g;
 while(@p){ my($a,$b)=splice @p,0,2; my $i=index($t,$a); die "not found in $f: $a" if $i<0; die "twice in $f: $a" if index($t,$a,$i+1)>=0; substr($t,$i,length $a)=$b; }
 $t=~s/\n/\r\n/g if $crlf; open F,">:raw",$f; print F $t; close F; print "ok $f\n"; }
ed("Friends.cs","    public int orderRace;              // the end of which race is that?\n","    public int orderRace;              // the end of which race is that?\n    public int shown;                  // this phone already drove to this race\n",
 "                if (players[i].quiet > Gone) {","                if (players[i].quiet > Patience) {",
 "            if (bossQuiet > Gone) {","            if (bossQuiet > Patience) {",
 "    float bossQuiet;\n","    float bossQuiet;\n    float Patience { get { return raceNumber > 0 && goAt == 0 ? 40f : Gone; } } // a phone that builds the map is quiet for a while\n",
 "        me = number;\n        Mine.loaded","        if (me < 0) shown = newRace; // a race from before I came is not for me\n        me = number;\n        Mine.loaded",
 "        startWait = 0f;\n        nextState = 0f;\n","        startWait = 0f;\n        nextState = 0f;\n        nextMoments = 0f;\n",
 "        if (mine == null || raceNumber > 0 && goAt > 0 && orderRace != raceNumber) return;","        if (mine == null || (raceNumber > 0 && orderRace != raceNumber)) return; // not during a race");
ed("Phone.cs","        if (Application.isMobilePlatform) Screen","        if (!Application.isMobilePlatform) Application.runInBackground = true; // the music and your friends go on when you click on another window\n        if (Application.isMobilePlatform) Screen",
 "        SceneManager.sceneLoaded += NewScene;\n","        SceneManager.sceneLoaded += NewScene;\n        AudioSettings.OnAudioConfigurationChanged += NewSpeaker;\n",
 "        SceneManager.sceneLoaded -= NewScene;\n","        SceneManager.sceneLoaded -= NewScene;\n        AudioSettings.OnAudioConfigurationChanged -= NewSpeaker;\n",
 "    // Phone or computer?\n","    // You put headphones in, or take them out? Then all sounds stop. We start the music, the sea and the motors again.\n    void NewSpeaker(bool other)\n    {\n        foreach (AudioSource one in FindObjectsByType<AudioSource>()) if (one.loop && one.clip != null && !one.isPlaying) one.Play();\n    }\n\n    // Phone or computer?\n",
 "        if (light != Light) Choose();\n","        if (Friends.Now != null) Friends.Now.Work(Time.unscaledDeltaTime); // letters from your friends\n        if (light != Light) Choose();\n");
ed("WaterBike.cs","    public bool DoingTrick { get { return trick != 0; } }\n",
"    public bool DoingTrick { get { return trick != 0; } }
    public Vector3 Motion { get { return sky != null || !inAir ? velocity : velocity + Vector3.up * upSpeed; } } // also up and down

    // This racer is a friend on another phone. We do not drive him, we only put him where his phone says he is.
    // A letter is always a little bit old, so we guess how far he went since then.
    public void Follow(Moment m, double now, float dt)
    {
        float late = Mathf.Clamp((float)(now - m.when), 0f, 0.4f), soft = 1f - Mathf.Exp(-9f * dt);
        Vector3 want = m.spot + m.speed * late, spot = transform.position + m.speed * dt;
        spot = (want - spot).sqrMagnitude > 144f ? want : Vector3.Lerp(spot, want, soft);
        transform.SetPositionAndRotation(spot, Quaternion.Slerp(transform.rotation, m.turn, soft));
        model.localRotation = Quaternion.Slerp(model.localRotation, m.pose, 1f - Mathf.Exp(-16f * dt));
        model.localPosition = m.air ? Vector3.up * 0.8f - model.localRotation * Vector3.up * 0.8f : Vector3.zero;
        velocity = m.speed;
        speed = m.speed.magnitude;
        heading = m.turn.eulerAngles.y;
        distance = m.distance + (m.sky < 0 ? Vector3.Dot(m.speed, route.Ahead(m.distance)) * late : 0f);
        side = Vector3.Dot(spot - route.At(distance), route.Right(distance));
        hint = Mathf.RoundToInt(distance / Route.Step);
        steer = steerNow = Mathf.Clamp(m.steer, -1f, 1f);
        boosting = m.boost;
        sky = m.sky >= 0 && m.sky < map.skies.Count ? map.skies[m.sky] : null;
        if (inAir && !m.air && sky == null) Tell(\"splash\");
        inAir = m.air;
        rider.lean = steer;
        rider.air = Mathf.MoveTowards(rider.air, inAir ? 1f : 0f, dt * 5f);
        rider.tuck = Mathf.MoveTowards(rider.tuck, boosting ? 1f : 0f, dt * 5f);
    }

    // What the other phones must know about this racer.
    public Moment Report(double now, float finish)
    {
        return new Moment { when = now, spot = transform.position, speed = Motion, turn = transform.rotation, pose = model.localRotation, distance = distance, steer = steerNow, finish = finish, air = inAir, boost = boosting, sky = sky == null ? -1 : map.skies.IndexOf(sky) };
    }
");
ed("RaceManager.cs","    bool paused;\n","    bool paused, leaving;

    // Playing with friends? In your own list you are always number 0, so we must know which yeti every number is.
    Friends friends;
    readonly List<int> who = new List<int>();
    readonly bool[] away = new bool[7];      // these do not race
    float sinceFirst, sinceAll;
    public bool WithFriends { get { return friends != null; } }
    public bool Boss { get { return friends != null && friends.boss; } }
    public bool Away(int i) { return away[i]; }
    public int HowMany { get { int all = 0; for (int i = 0; i < bikes.Count; i++) if (!away[i]) all++; return all; } }
    bool Mine(int i) { return friends == null || i == 0 || (friends.boss && friends.PlayerOf(who[i]) == null); } // do I drive number i? The boss also drives the computers
",
"        Save save = Save.Now;\n        if (!QuickGame.Any && save.division >= 0","        Save save = Save.Now;
        friends = Friends.Now != null && Friends.Now.Connected && Friends.Now.shown > 0 && !QuickGame.lesson ? Friends.Now : null;
        if (friends != null) { QuickGame.Start(friends.division); QuickGame.seed = friends.seed; }
        if (!QuickGame.Any && save.division >= 0",
"        air.Show(route, You.distance);\n        Weather();\n    }\n","        air.Show(route, You.distance);\n        Weather();\n        if (friends != null) friends.Loaded();\n    }\n",
"        racers = GameData.Racers;\n","        who.Clear();
        if (friends != null) who.Add(friends.Mine.racer); // you first, then all the others
        for (int i = 0; i < 7; i++) if (!who.Contains(i)) who.Add(i);
        racers = new List<RacerInfo>();
        foreach (int one in who) racers.Add(GameData.Racers[one]);
",
"            VehicleInfo vehicle = GameData.Vehicles[i == 0 ? save.vehicle : 0];\n","            Friend friend = friends == null || i == 0 ? null : friends.PlayerOf(who[i]);
            bool person = i == 0 || friend != null;
            VehicleInfo vehicle = GameData.Vehicles[i == 0 ? save.vehicle : friend != null ? friend.vehicle : 0];
",
"MakeVehicle(thing.transform, i == 0 ? vehicle.shape : info.shape, i == 0 ? vehicle.paint : info.paint, i == 0 ? vehicle.paint2 : info.paint2,","MakeVehicle(thing.transform, person ? vehicle.shape : info.shape, person ? vehicle.paint : info.paint, person ? vehicle.paint2 : info.paint2,",
"            float lane = ((i + 3) % 7 - 3) * 5.4f;\n","            float lane = ((who[i] + 3) % 7 - 3) * 5.4f;\n",
"        foreach (RobotRacer robot in robots) { robot.you = You;","        if (friends != null) for (int i = 1; i < 7; i++) if (!friends.Races(who[i])) SendAway(i);\n        foreach (RobotRacer robot in robots) { robot.you = You;",
"    void WhenHappened(int number","    // He does not race, or he left.
    void SendAway(int i)
    {
        away[i] = true;
        bikes[i].sky = null;
        bikes[i].PutAt(route, map, 5f, (i - 3.5f) * 4f);
        bikes[i].gameObject.SetActive(false);
    }

    // Everything for a race with friends that is not driving.
    void WithFriendsWork(float dt)
    {
        if (friends.ended && !over && !leaving) { leaving = true; screen.Say(friends.trouble, Ui.Fire, 4f); Invoke(nameof(ToMenu), 3f); }
        if (friends.raceNumber > friends.shown) { friends.shown = friends.raceNumber; Again(); return; } // the boss starts a new race
        if (friends.ended || over) return;

        for (int i = 1; i < bikes.Count; i++)
        {
            if (away[i] || times[i] >= 0f || friends.Races(who[i])) continue;
            screen.Say(racers[i].name.ToUpper() + \" LEFT THE GAME\", Ui.Fire);
            SendAway(i);
        }
        for (int i = 0; i < bikes.Count; i++) if (!away[i] && Mine(i)) friends.Put(who[i], bikes[i].Report(friends.Clock, times[i]));

        if (!racing) return;
        if (!friends.boss) { if (friends.orderRace == friends.raceNumber) End(); return; }
        // The boss waits until all the people are at the finish. But not longer than 45 seconds.
        bool all = true, one = false;
        for (int i = 0; i < bikes.Count; i++)
        {
            if (friends.PlayerOf(who[i]) == null) continue;
            if (times[i] >= 0f) one = true; else all = false;
        }
        if (one) sinceFirst += dt;
        if (all) sinceAll += dt;
        if (sinceAll > 3.2f || sinceFirst > 45f) End();
    }

    void WhenHappened(int number",
"        Waves.Tick(dt);\n\n        if (!racing && !over)\n        {\n            countdown -= dt;\n","        Waves.Tick(dt);
        if (friends != null)
        {
            WithFriendsWork(dt);
            bool ready = friends.goAt > 0;
            if (!racing && !over) { countdown = ready ? (float)(friends.goAt - friends.Clock) + dt : 9f; if (!ready) screen.Say(\"WAITING FOR YOUR FRIENDS...\", Color.white); }
            // The waves must be the same on every phone, and the lava too.
            float sea = 40f + (float)(friends.Clock - friends.goAt);
            if (ready) Waves.clock = Mathf.Abs(sea - Waves.clock) > 0.4f ? sea : Mathf.Lerp(Waves.clock, sea, dt * 2f);
        }

        if (!racing && !over)
        {
            countdown -= dt;
",
"        else clock += dt;\n","        else clock = friends != null && !over ? (float)(friends.Clock - friends.goAt) : clock + dt;\n",
"            if (QuickGame.lesson && i > 0) continue;\n            if (!racing && !over) {","            if ((QuickGame.lesson && i > 0) || away[i] || !Mine(i)) continue;\n            if (!racing && !over) {",
"bikes[i].gas = 0.35f; bikes[i].wantBoost","bikes[i].gas = bikes[i].distance > route.FinishLine + 90f ? 0f : 0.35f; bikes[i].wantBoost",
"            if (QuickGame.lesson && i > 0) continue;\n            bikes[i].Step(dt);\n            if (times[i] < 0f && racing","            if ((QuickGame.lesson && i > 0) || away[i]) continue;
            if (Mine(i)) bikes[i].Step(dt);
            else if (friends.Get(who[i], out Moment moment))
            {
                bikes[i].Follow(moment, friends.Clock, dt);
                if (moment.finish >= 0f && times[i] < 0f && racing) Finish(i, moment.finish);
            }
            if (Mine(i) && times[i] < 0f && racing",
"bikes[i].distance >= route.FinishLine) Finish(i);","bikes[i].distance >= route.FinishLine) Finish(i, clock);",
"        for (int i = 0; i < bikes.Count; i++)\n            for (int j = i + 1; j < bikes.Count; j++)\n            {\n","        for (int i = 0; i < bikes.Count; i++)\n            for (int j = i + 1; j < bikes.Count; j++)\n            {\n                if (away[i] || away[j]) continue;\n                bool mine = Mine(i), mineToo = Mine(j); // a friend moves himself, on his own phone\n",
"                bikes[i].transform.position -= push;\n                bikes[j].transform.position += push;\n","                if (mine) bikes[i].transform.position -= push;\n                if (mineToo) bikes[j].transform.position += push;\n",
"                bikes[i].velocity -= to * hit * 0.55f;\n                bikes[j].velocity += to * hit * 0.55f;\n","                if (mine) bikes[i].velocity -= to * hit * 0.55f;\n                if (mineToo) bikes[j].velocity += to * hit * 0.55f;\n",
"i++) if (i != number && (times","i++) if (i != number && !away[i] && (times",
"    void Finish(int number)\n    {\n        times[number] = clock;\n        finished.Add(number);\n","    void Finish(int number, float time)\n    {\n        times[number] = time;\n        finished.Add(number);\n        finished.Sort((a, b) => times[a].CompareTo(times[b]));\n",
"        Invoke(nameof(End), 3.2f);\n","        if (friends == null) Invoke(nameof(End), 3.2f); else screen.Say(\"WAIT FOR YOUR FRIENDS\", Ui.Gold, 6f);\n",
"        over = true;\n        // Who","        if (over) return;\n        over = true;\n        if (friends != null && !friends.boss) // the boss already knows who won\n        {\n            finished.Clear();\n            foreach (int one in friends.order) { int i = who.IndexOf(one); if (away[i]) continue; finished.Add(i); times[i] = friends.endTimes[one]; }\n        }\n        // Who",
"if (!finished.Contains(i)) rest.Add(i);","if (!finished.Contains(i) && !away[i]) rest.Add(i);",
"        Save save = Save.Now;\n        int place","        if (friends != null && friends.boss)\n        {\n            List<int> best = new List<int>();\n            float[] all = new float[7];\n            foreach (int i in finished) { best.Add(who[i]); all[who[i]] = times[i]; }\n            friends.TellOrder(best, all);\n        }\n        Save save = Save.Now;\n        int place",
"        Time.timeScale = 1f;\n        if (QuickGame.Any) {","        Time.timeScale = 1f;\n        if (friends != null) { if (friends.boss) friends.StartRace(); return; } // everybody drives to the new race\n        if (QuickGame.Any) {",
"    public void Again()","    public void Leave() { if (friends != null) friends.Stop(); ToMenu(); }\n\n    public void Again()",
"        paused = now;\n        Time.timeScale","        if (friends != null) { screen.ShowPause(now); return; } // your friends do not stop, so you cannot stop the time\n        paused = now;\n        Time.timeScale");
ed("RaceScreen.cs","            dots.Insert(0, dot.rectTransform);\n","            dots.Insert(0, dot.rectTransform);\n            dot.gameObject.SetActive(!race.Away(i));\n",
"QuickGame.lesson ? \"LESSON\" :","QuickGame.lesson ? \"LESSON\" : race.WithFriends ? \"WITH FRIENDS\" :",
"Color colour) { message.text = words; message.color = colour; messageTime = 1.4f; }","Color colour, float seconds = 1.4f) { message.text = words; message.color = colour; messageTime = seconds; }",
"\"<size=45%> / 7</size>\"","\"<size=45%> / \" + race.HowMany + \"</size>\"",
"        message.transform.localScale = Vector3.one * (1f + Mathf.Max(0f, messageTime - 1.2f) * 1.5f);\n","        message.transform.localScale = Vector3.one * (1f + Mathf.Clamp(messageTime - 1.2f, 0f, 0.2f) * (messageTime > 1.41f ? 0f : 1.5f));\n");
ed("RaceScreen.cs","new Vector2(900f, 150f), \"PAUSE\", 130f, Color.white);\n        Ui.Button(page.transform, Middle, new Vector2(0f, 70f), new Vector2(560f, 110f), \"GO ON\"","new Vector2(1500f, 150f), race.WithFriends ? \"YOUR FRIENDS DRIVE ON!\" : \"PAUSE\", race.WithFriends ? 84f : 130f, Color.white);\n        Ui.Button(page.transform, Middle, new Vector2(0f, 70f), new Vector2(560f, 110f), \"GO ON\"",
"        Ui.Button(page.transform, Middle, new Vector2(0f, -60f), new Vector2(560f, 110f), \"START AGAIN\"","        if (!race.WithFriends) Ui.Button(page.transform, Middle, new Vector2(0f, -60f), new Vector2(560f, 110f), \"START AGAIN\"",
"new Vector2(560f, 110f), \"MENU\", 56f, Ui.Dark, Color.white, race.ToMenu);","new Vector2(560f, 110f), race.WithFriends ? \"LEAVE\" : \"MENU\", 56f, Ui.Dark, Color.white, race.Leave);",
"race.racers[one].name.ToUpper(), 44f, Color.white, TextAlignmentOptions.Left);","race.racers[one].name.ToUpper() + (race.WithFriends && one == 0 ? \"  (YOU)\" : \"\"), 44f, Color.white, TextAlignmentOptions.Left);",
"        Ui.Button(page.transform, new Vector2(0.5f, 0f), new Vector2(300f, 40f), new Vector2(560f, 110f), last ? \"TO THE MEDALS\" : QuickGame.Any ? \"AGAIN\" : \"NEXT RACE\", 56f, Ui.Line, Ui.Dark, race.Next);\n        Ui.Button(page.transform, new Vector2(0.5f, 0f), new Vector2(-300f, 40f), new Vector2(560f, 110f), \"MENU AND SHOP\"",
"        bool wait = race.WithFriends && !race.Boss; // only the one who made the game can start the next race\n        Button next = Ui.Button(page.transform, new Vector2(0.5f, 0f), new Vector2(300f, 40f), new Vector2(560f, 110f), last ? \"TO THE MEDALS\" : wait ? \"WAIT FOR THE NEXT RACE\" : QuickGame.Any ? \"AGAIN\" : \"NEXT RACE\", 56f, Ui.Line, Ui.Dark, race.Next);\n        next.interactable = !wait;\n        Ui.Button(page.transform, new Vector2(0.5f, 0f), new Vector2(-300f, 40f), new Vector2(560f, 110f), race.WithFriends ? \"BACK TO THE ROOM\" : \"MENU AND SHOP\"");
ed("MainMenu.cs","        Save save = Save.Now;\n        if (save.division >= 0 && save.race >= GameData.RacesInDivision) {","        Save save = Save.Now;\n        if (Friends.Now == null && save.division >= 0 && save.race >= GameData.RacesInDivision) {",
"        if (TouchButtons.Use && !TouchButtons.Chosen) Controls(); else Home();","        if (Friends.Now != null) Room(); // you come back from a race with friends\n        else if (TouchButtons.Use && !TouchButtons.Chosen) Controls(); else Home();",
"        Waves.Tick(Time.deltaTime);\n        if (stand == null) return;\n","        Waves.Tick(Time.deltaTime);\n        if (pageName == \"Room\") LookAtFriends();\n        if (stand == null) return;\n",
"new Vector2(84f, -62f), new Vector2(620f, 104f), \"QUICK GAME\", 56f, Ui.Gold, Ui.Dark, () => { Click(); Quick(); });\n","new Vector2(84f, -62f), new Vector2(302f, 104f), \"QUICK GAME\", 48f, Ui.Gold, Ui.Dark, () => { Click(); Quick(); });\n        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(402f, -62f), new Vector2(302f, 104f), \"WITH FRIENDS\", 48f, Ui.Gold, Ui.Dark, () => { Click(); WithFriends(); });\n",
"    public void Divisions()\n","    // ---------------------------------------------------------------- playing with friends

    // Make a game, or join a game that a friend made? It works over a hotspot, without data.
    public void WithFriends()
    {
        Transform to = NewPage(\"Friends\");
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Title(to, \"PLAY WITH FRIENDS\");
        string[] names = { \"MAKE A GAME\", \"JOIN A GAME\" }, words = { \"You are the boss.\\nYou choose the map and\\nyou start the race.\", \"A friend made a game?\\nThen press here.\\nWe find it by ourselves.\" };
        for (int i = 0; i < 2; i++)
        {
            bool make = i == 0;
            Image card = Ui.Box(to, Middle, new Vector2(make ? -330f : 330f, 90f), new Vector2(620f, 440f), Ui.Dark, names[i]);
            Ui.Box(card.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(620f, 8f), make ? Ui.Gold : Ui.Line);
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(580f, 90f), names[i], 70f, Color.white);
            Ui.Text(card.transform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(560f, 150f), words[i], 36f, Ui.Soft, TextAlignmentOptions.Center, false);
            Ui.Button(card.transform, new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(520f, 110f), make ? \"MAKE\" : \"JOIN\", 54f, make ? Ui.Gold : Ui.Line, Ui.Dark, () => { Click(); if (Friends.Now != null) Friends.Now.Stop(); Friends.Now = new Friends(make); Room(); });
        }
        Ui.Text(to, new Vector2(0.5f, 0f), new Vector2(150f, 160f), new Vector2(1500f, 170f), \"1.  One of you turns on the HOTSPOT of the phone. No data needed!\\n2.  The others connect to it with WI-FI.\\n3.  One makes a game, the others join. 2 to 5 players.\", 36f, Color.white, TextAlignmentOptions.Left, false);
    }

    string seen = \"\"; // how the room looked the last time. Something new? Then we make the page again

    void LookAtFriends()
    {
        Friends game = Friends.Now;
        if (game == null) { WithFriends(); return; }
        if (game.Connected && game.raceNumber > game.shown) { game.shown = game.raceNumber; Go(); return; } // the boss started the race!
        if (Words(game) != seen) Room();
    }

    static string Words(Friends game)
    {
        string all = game.me + \" \" + game.ended + game.trouble + game.division + game.computers + (game.Searching > 6f);
        foreach (Friend one in game.players) all += \" \" + one.racer;
        return all;
    }

    // The room: here you see who plays, and you wait for the start.
    void Room()
    {
        Friends game = Friends.Now;
        Transform to = NewPage(\"Room\");
        seen = Words(game);
        Ui.Full(to, new Color(0f, 0.03f, 0.06f, 0.45f)).transform.SetAsFirstSibling();
        Ui.Text(to, new Vector2(0f, 1f), new Vector2(60f, -36f), new Vector2(1200f, 100f), game.ended ? \"OH NO!\" : game.boss ? \"YOUR GAME\" : game.Connected ? \"YOU ARE IN!\" : \"LOOKING FOR THE GAME...\", 84f, Color.white, TextAlignmentOptions.Left);
        Ui.Button(to, new Vector2(0f, 0f), new Vector2(60f, 40f), new Vector2(300f, 90f), \"LEAVE\", 48f, Ui.Dark, Color.white, () => { Click(); if (Friends.Now != null) Friends.Now.Stop(); QuickGame.Off(); Home(); });
        if (!game.Connected)
        {
            string help = game.trouble != \"\" ? game.trouble : game.Searching > 6f ? \"I DO NOT SEE A GAME YET.\\n\\nIs your Wi-Fi on, and are you connected to your friend's hotspot?\\nDid your friend press MAKE A GAME?\" : \"One moment...\";
            Ui.Text(to, Middle, new Vector2(0f, 40f), new Vector2(1400f, 420f), help, 48f, game.ended ? Ui.Fire : Color.white, TextAlignmentOptions.Center, false);
            return;
        }

        for (int i = 0; i < Friends.MostPlayers; i++)
        {
            bool here = i < game.players.Count, me = i == game.me;
            Image row = Ui.Box(to, new Vector2(0f, 1f), new Vector2(60f, -170f - i * 116f), new Vector2(820f, 104f), me ? new Color(0.10f, 0.42f, 0.62f, 0.95f) : Ui.Dark, \"Player\");
            if (!here) { Ui.Text(row.transform, Middle, Vector2.zero, new Vector2(700f, 70f), \"FREE PLACE\", 38f, new Color(1f, 1f, 1f, 0.3f)); continue; }
            RacerInfo info = GameData.Racers[game.players[i].racer];
            Ui.Box(row.transform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(22f, 104f), info.fur);
            Ui.Text(row.transform, new Vector2(0f, 0.5f), new Vector2(50f, 0f), new Vector2(400f, 80f), info.name.ToUpper(), 54f, Color.white, TextAlignmentOptions.Left);
            Ui.Text(row.transform, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(330f, 70f), me ? \"YOU\" : i == 0 ? \"THE BOSS\" : \"FRIEND\", 38f, me ? Ui.Gold : Ui.Soft, TextAlignmentOptions.Right);
        }

        Image box = Ui.Box(to, new Vector2(1f, 1f), new Vector2(-60f, -170f), new Vector2(820f, 568f), Ui.Dark, \"Choose\");
        DivisionInfo map = GameData.Divisions[game.division];
        string places = \"\";
        foreach (Place one in map.places) places += (places == \"\" ? \"\" : \"  -  \") + one.name;
        Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(500f, 90f), map.name.Replace(\" DIVISION\", \"\"), 56f, Color.white);
        Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(760f, 80f), places, 30f, Ui.Soft, TextAlignmentOptions.Center, false);
        Ui.Button(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(760f, 96f), \"TAKE ANOTHER YETI\", 44f, new Color(0.16f, 0.24f, 0.32f), Color.white, () => { Click(); game.NextYeti(); });
        string rivals = game.computers ? \"COMPUTER YETIS: YES\" : \"COMPUTER YETIS: NO\";
        if (!game.boss)
        {
            Ui.Text(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(760f, 90f), rivals, 40f, Ui.Soft);
            Ui.Text(box.transform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(760f, 90f), \"THE BOSS STARTS THE RACE\", 44f, Ui.Gold);
            return;
        }
        int maps = GameData.Divisions.Count;
        Ui.Button(box.transform, new Vector2(0f, 1f), new Vector2(30f, -20f), new Vector2(110f, 90f), \"<\", 60f, Ui.Line, Ui.Dark, () => { Click(); game.division = (game.division + maps - 1) % maps; });
        Ui.Button(box.transform, new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(110f, 90f), \">\", 60f, Ui.Line, Ui.Dark, () => { Click(); game.division = (game.division + 1) % maps; });
        Ui.Button(box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(760f, 96f), rivals, 44f, new Color(0.16f, 0.24f, 0.32f), Color.white, () => { Click(); game.computers = !game.computers; });
        bool enough = game.players.Count > 1;
        Button start = Ui.Button(box.transform, new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(760f, 110f), enough ? \"START THE RACE\" : \"WAITING FOR A FRIEND...\", 56f, Ui.Gold, Ui.Dark, () => game.StartRace());
        start.interactable = enough;
        Ui.Text(to, new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(1300f, 60f), \"Your friend: connect to the same hotspot, then WITH FRIENDS, then JOIN.\", 34f, Color.white, TextAlignmentOptions.Right, false);
    }

    public void Divisions()
");
ed("Editor/PhoneBuilder.cs","        PlayerSettings.Android.optimizedFramePacing","        PlayerSettings.Android.forceInternetPermission = true; // or the phones may not talk to each other. It uses no data!\n        PlayerSettings.Android.optimizedFramePacing",
"        string resources = Path.Combine","        // Playing with friends over a hotspot: Android wants us to ask for these.
        string paper = Path.Combine(path, \"src\", \"main\", \"AndroidManifest.xml\"), text = File.ReadAllText(paper);
        foreach (string want in new[] { \"INTERNET\", \"ACCESS_NETWORK_STATE\", \"ACCESS_WIFI_STATE\" })
            if (!text.Contains(\"android.permission.\" + want + \"\\\"\")) text = text.Replace(\"<application\", \"<uses-permission android:name=\\\"android.permission.\" + want + \"\\\" />\\n  <application\");
        File.WriteAllText(paper, text);

        string resources = Path.Combine");
