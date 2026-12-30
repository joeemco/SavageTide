undef $/; my $d="."; sub ed { my($f,$c)=@_; open F,"<",$f; $_=<F>; close F; $c->(); open F,">",$f; binmode F; print F $_; close F; print "\n"; }
ed("RaceManager.cs",sub{
 print "a",s/if \(save\.division >= 0 && save\.race/if (!QuickGame.Any && save.division >= 0 && save.race/;
 print "b",s/if \(save\.division < 0\) save\.StartDivision/if (!QuickGame.Any && save.division < 0) save.StartDivision/;
 print "c",s/division = GameData\.Divisions\[save\.division\];\n        int seed = division\.seed \+ save\.race \* 101;/division = GameData.Divisions[QuickGame.Any ? QuickGame.division : save.division];\n        raceNumber = QuickGame.Any ? 0 : save.race;\n        int seed = QuickGame.Any ? QuickGame.seed : division.seed + raceNumber * 101;/;
 print "d",s/i < save\.race; i\+\+\) \{ Place one/i < raceNumber; i++) { Place one/;
 print "e",s/save\.race \* 0\.35f/raceNumber * 0.35f/;
 print "f",s/    int lastCount = 9, placeNow = -1;/    int lastCount = 9, placeNow = -1, raceNumber;/;
 print "g",s/(        air\.Show\(route, You\.distance\);\n        Weather\(\);\n    \})/        if (QuickGame.lesson)\n        {\n            for (int i = 1; i < bikes.Count; i++) { bikes[i].PutAt(route, map, 5f, (i - 3.5f) * 4f); bikes[i].gameObject.SetActive(false); } \/\/ you are alone\n            racing = true;\n            gameObject.AddComponent<Tutorial>().Begin(this, canvas);\n        }\n$1/;
 print "h",s/(        for \(int i = 0; i < bikes\.Count; i\+\+\)\n        \{\n)(            if \(!racing && !over\) \{ bikes)/$1            if (QuickGame.lesson && i > 0) continue;\n$2/;
 print "i",s/(        for \(int i = 0; i < bikes\.Count; i\+\+\)\n        \{\n)(            bikes\[i\]\.Step)/$1            if (QuickGame.lesson && i > 0) continue;\n$2/;
 print "j",s/        for \(int i = 0; i < finished\.Count; i\+\+\) save\.points\[finished\[i\]\] \+= GameData\.Points\[i\];\n/        if (!QuickGame.Any) { for (int i = 0; i < finished.Count; i++) save.points[finished[i]] += GameData.Points[i]; save.race++; } \/\/ a quick game does not count for the medal\n/;
 print "k",s/        save\.race\+\+;\n        save\.Write/        save.Write/;
 print "l",s/(        Time\.timeScale = 1f;\n)(        SceneManager\.LoadScene\(save\.race)/$1        if (QuickGame.Any) { QuickGame.NewRoute(); SceneManager.LoadScene("Race"); return; }\n$2/;
 print "m",s/(    public void ToMenu\(\))/    public void LessonSound() { sounds.Play("stunt", 0.8f); }\n\n$1/;
});
ed("RaceScreen.cs",sub{
 print "a",s/hint\.alpha = Mathf\.Clamp01\(9f - race\.clock\);/hint.alpha = QuickGame.lesson ? 0f : Mathf.Clamp01(9f - race.clock);/;
 print "b",s/(Ui\.Text\(row\.transform, new Vector2\(1f, 0\.5f\), new Vector2\(-190f)/if (!QuickGame.Any) $1/;
 print "c",s/(Ui\.Text\(row\.transform, new Vector2\(1f, 0\.5f\), new Vector2\(-20f)/if (!QuickGame.Any) $1/;
 print "d",s/bool last = Save\.Now\.race/bool last = !QuickGame.Any && Save.Now.race/;
 print "e",s/last \? "TO THE MEDALS" : "NEXT RACE"/last ? "TO THE MEDALS" : QuickGame.Any ? "AGAIN" : "NEXT RACE"/;
 print "f",s/(namePlate\.anchoredPosition = new Vector2\([^;]*?), -150f\);/$1, QuickGame.lesson ? -400f : -150f);/;
 print "g",s/(\$?"\{race\.division\.name\}[^"]*"|race\.division\.name \+ [^;]*?RacesInDivision(?: \+ "")?)/(QuickGame.lesson ? "LESSON" : QuickGame.on ? "QUICK GAME" : $1)/;
});
ed("MainMenu.cs",sub{
 print "a",s/(    void Start\(\)\n    \{\n)/$1        QuickGame.Off();\n/;
 my $new=<<'X';
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(84f, -62f), new Vector2(620f, 104f), "QUICK GAME", 56f, Ui.Gold, Ui.Dark, () => { Click(); Quick(); });
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(84f, -178f), new Vector2(302f, 100f), "DIVISIONS", 44f, Ui.Dark, Color.white, () => { Click(); Divisions(); });
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(402f, -178f), new Vector2(302f, 100f), "SHOP", 44f, Ui.Dark, Color.white, () => { Click(); Shop(); });
        bool learned = PlayerPrefs.GetInt("yeti lesson", 0) == 1; // did you do the lesson? If not, the button is blue
        Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(84f, -290f), new Vector2(Application.isMobilePlatform ? 620f : 302f, 100f), "HOW TO PLAY", 40f, learned ? Ui.Dark : Ui.Line, learned ? Color.white : Ui.Dark, () => { QuickGame.StartLesson(); Go(); });
X
 print "b",s/        Ui\.Button\(to, new Vector2\(0f, 0\.5f\), new Vector2\(84f, -80f\)[^\n]*\n        Ui\.Button\(to, new Vector2\(0f, 0\.5f\), new Vector2\(84f, -198f\)[^\n]*\n/$new/;
 print "c",s/new Vector2\(84f, -316f\), new Vector2\(620f, 104f\), "STOP", 56f/new Vector2(402f, -290f), new Vector2(302f, 100f), "STOP", 40f/;
 print "d",s/new Vector2\(84f, 60f\), new Vector2\(620f, 150f\), "RACE"/new Vector2(84f, 78f), new Vector2(620f, 150f), "RACE"/;
 my $q=<<'X';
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

X
 print "e",s/(    public void Divisions\(\)\n)/$q$1/;
});
ed("RobotRacer.cs",sub{
 print "a",s/(        lane = Mathf\.MoveTowards\(lane, wantedLane)/        if (bike.wait > 0f) { waited = true; bike.gas = 0f; return; }\n        if (waited) { waited = false; lane = bike.side; likes = false; } \/\/ he crashed: now he drives past it\n$1/;
 print "b",s/    SkyTrack seen; bool likes;/    bool waited;\n    SkyTrack seen; bool likes;/;
 print "c",s/(        if \(bike\.sky != null\) \{ bike\.gas = 1f; bike\.steer = 0f; return; \}\n)/        \/\/ He drives past a road in the sky: stay on the free side, also when others push him.\n        if (seen != null && !(likes && seen.distance > bike.distance) && bike.distance > seen.distance - 60f && bike.distance < seen.end + 4f)\n        {\n            if (seen.passLeft > -width && (bike.side < seen.side || seen.passRight >= width)) target = Mathf.Clamp(target, -width, seen.passLeft);\n            else if (seen.passRight < width) target = Mathf.Clamp(target, seen.passRight, width);\n        }\n$1/;
});
ed("WaterBike.cs",sub{ print "a",s/Mathf\.Abs\(side - one\.side\) > SkyTrack\.HalfWide \+ 0\.4f/Mathf.Abs(side - one.side) > SkyTrack.HalfWide + (isYou ? 0.6f : 1.6f)/; });
