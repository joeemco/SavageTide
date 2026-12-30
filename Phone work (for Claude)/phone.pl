undef $/; sub ed { my($f,$c)=@_; open F,"<",$f or die $f; $_=<F>; close F; s/\r\n/\n/g; $c->(); open F,">",$f; binmode F; print F $_; close F; print " $f\n"; }
ed("RaceManager.cs",sub{
 print "a",s~        if \(TouchButtons\.Use\) touch = TouchButtons\.Make\(canvas\);\n~        screenRect = canvas;\n        if (TouchButtons.Use) touch = TouchButtons.Make(canvas);\n        if (Application.isMobilePlatform) Screen.orientation = Screen.orientation; // tilt must not turn the picture around\n~;
 print "b",s~    TouchButtons touch;\n~    TouchButtons touch;\n    RectTransform screenRect;\n~;
 print "c",s~            if \(touch\.left\.Held\) steer -= 1f;\n            if \(touch\.right\.Held\) steer \+= 1f;\n            boost \|= touch\.boost\.Held; slow \|= touch\.brake\.Held; trick \|= touch\.trick\.Held;\n~            steer += touch.Steer(dt); // tilt or buttons\n            boost |= touch.boost.Held; trick |= touch.trick.Held;\n            if (you.inAir) down |= touch.brake.Held; else slow |= touch.brake.Held; // SLOW in the air = dive\n~;
 print "d",s~steer < 0f \? 3 : steer > 0f \? 4~steer < -0.35f ? 3 : steer > 0.35f ? 4~;
 print "e",s~(    public void LessonSound\(\))~    // You changed tilt or buttons: make the buttons new.\n    public void ChangeSteering()\n    {\n        TouchButtons.Tilt = !TouchButtons.Tilt;\n        int layer = touch.transform.GetSiblingIndex();\n        Destroy(touch.gameObject);\n        touch = TouchButtons.Make(screenRect);\n        touch.transform.SetSiblingIndex(layer);\n    }\n\n$1~;
});
ed("RaceScreen.cs",sub{
 print "a",s~TouchButtons\.Use \? "" : "ARROWS~TouchButtons.Use ? (TouchButtons.Tilt ? "TILT YOUR PHONE TO STEER" : "") : "ARROWS~;
 print "b",s~("MENU", 56f, Ui\.Dark, Color\.white, race\.ToMenu\);\n)(    \}\n\n    public void ShowResult)~$1        if (TouchButtons.Use && UnityEngine.InputSystem.Accelerometer.current != null) Ui.Button(page.transform, Middle, new Vector2(0f, -320f), new Vector2(560f, 110f), TouchButtons.Tilt ? "STEER: TILT" : "STEER: BUTTONS", 50f, Ui.Dark, Ui.Gold, () => { race.ChangeSteering(); ShowPause(true); });\n$2~;
});
ed("Tutorial.cs",sub{
 print "a",s~"PRESS THE LEFT ARROW"~tilt ? "TILT YOUR PHONE TO THE LEFT" : "PRESS THE LEFT ARROW"~;
 print "b",s~"PRESS THE RIGHT ARROW"~tilt ? "TILT YOUR PHONE TO THE RIGHT" : "PRESS THE RIGHT ARROW"~;
 print "c",s~"PRESS BRAKE"~"PRESS SLOW"~;
 print "d",s~"YOU GO BY YOURSELF\. JUST LOOK!"~"YOUR RIDE GOES BY ITSELF. JUST LOOK!"~;
 print "e",s~if \(ramp != null && !TouchButtons\.Use\) // the phone has no button for this~if (ramp != null)~;
 print "f",s~HOLD THE DOWN ARROW!", ""~HOLD THE DOWN ARROW!", "DRIVE OVER THE RAMP. IN THE AIR, PRESS SLOW TO DIVE!"~;
 print "g",s~(        You\.Happened \+= what => heard)~        bool touch = TouchButtons.Use, tilt = touch && TouchButtons.Tilt;\n$1~;
 print "h",s~new Vector2\(1240f, 210f\), Ui\.Dark, "Lesson"~new Vector2(1240f, touch ? 140f : 210f), Ui.Dark, "Lesson"~;
 print "i",s~new Vector2\(24f, -150f\), new Vector2\(220f, 44f\)~new Vector2(24f, touch ? -88f : -150f), new Vector2(220f, 44f)~;
 print "j",s~Ui\.Button\(canvas, new Vector2\(1f, 0f\), new Vector2\(-40f, 36f\), new Vector2\(300f, 80f\), "SKIP"~Ui.Button(canvas, touch ? Vector2.one : new Vector2(1f, 0f), touch ? new Vector2(-40f, -170f) : new Vector2(-40f, 36f), new Vector2(300f, 80f), "SKIP"~;
});
ed("MainMenu.cs",sub{
 print "a",s~        Home\(\);\n        Camera\(1f\);~        if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.AutoRotation;\n        if (TouchButtons.Use && !TouchButtons.Chosen) Controls(); else Home(); // the first time on a phone: how do you want to steer?\n        Camera(1f);~;
 print "b",s~Application\.isMobilePlatform \? 620f : 302f~302f~;
 print "c",s~        if \(!Application\.isMobilePlatform\) (Ui\.Button\(to, [^\n]*"STOP")~        if (TouchButtons.Use) Ui.Button(to, new Vector2(0f, 0.5f), new Vector2(402f, -290f), new Vector2(302f, 100f), TouchButtons.Tilt ? "STEER: TILT" : "STEER: BUTTONS", 40f, Ui.Dark, Ui.Gold, () => { Click(); Controls(); });\n        else $1~;
 my $page=<<'X';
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

X
 print "d",s~(    // One race, just for fun\. Everything)~$page$1~;
});
ed("YetiRider.cs",sub{ print "a",s~(    public void Hair\(int layers\)\n    \{\n)~$1        if (Phone.Light) layers = Mathf.Max(2, (layers + 1) / 2); // a phone gets less hair, or it is too slow\n~; });
ed("BayRiders.cs",sub{ print "a",s~const int Groups = 2, InGroup = 4;~const int InGroup = 4;\n    static int Groups { get { return Phone.Light ? 1 : 2; } }~; });
ed("MenuRiders.cs",sub{ print "a",s~    const int HowMany = 5; // more~    static int HowMany { get { return Phone.Light ? 3 : 5; } } // more~; print "b",s~new Rider\[HowMany\]~new Rider[5]~; });
