undef $/; sub ed { my($f,$c)=@_; open F,"<",$f; $_=<F>; close F; $c->(); open F,">",$f; binmode F; print F $_; close F; print "\n"; }
ed("RaceManager.cs",sub{
 print "a",s{slow = keys\.downArrowKey\.isPressed;}{slow = keys.wKey.isPressed;\n            down = keys.downArrowKey.isPressed;};
 print "b",s{bool go = false, slow = false, boost = false, trick = false;}{bool go = false, slow = false, boost = false, trick = false, down = false;};
 print "c",s{(        you\.brake = slow \? 1f : 0f;\n)}{$1        you.dive = down && !trick ? 1f : 0f; // the nose goes down. In the air you come down faster\n};
 print "d",s{steer > 0f \? 4 : slow \? 2 : 1;}{steer > 0f ? 4 : down || slow ? 2 : 1;};
});
ed("WaterBike.cs",sub{
 print "a",s{public float gas, steer, brake;}{public float gas, steer, brake, dive; // dive = steer down};
 print "b",s{(        if \(inAir\)\n        \{\n            upSpeed -= gravity) \* dt;}{$1 * (1f + dive * 1.4f) * dt;};
 print "c",s{if \(inAir\) want = Mathf\.Clamp\(-upSpeed \* 2\.6f, -20f, 24f\);}{if (inAir) want = Mathf.Clamp(-upSpeed * 2.6f + dive * 24f, -20f, 42f);};
 print "d",s{(\(boosting \? 5f : 0f\) \+ brake \* 5f)}{$1 + dive * 5f};
});
ed("RaceScreen.cs",sub{ print "a",s{ARROW BUTTONS = DRIVE     SPACE}{ARROWS = DRIVE     W = BRAKE     SPACE}; });
ed("Tutorial.cs",sub{
 print "a",s{"HOLD THE DOWN ARROW TO BRAKE", ("[^"]*"), new\[\] \{ "DOWN" \}, new\[\] \{ Key\.DownArrow \}}{"HOLD  W  TO BRAKE", $1, new[] { "W" }, new[] { Key.W }};
 print "b",s{(        if \(ramp != null\)\n)}{        if (ramp != null && !TouchButtons.Use) // the phone has no button for this\n        {\n            Lesson one = Add("DRIVE OVER THE RAMP. IN THE AIR, HOLD THE DOWN ARROW!", "", new[] { "UP", "DOWN" }, new[] { Key.UpArrow, Key.DownArrow }, () => Hold(You.inAir && You.dive > 0.5f, 0.25f));\n            one.begin = () => Put(ramp.distance - 65f, ramp.side);\n            one.again = () => You.distance > ramp.distance + 45f && !You.inAir;\n        }\n$1};
 print "c",s{(new Vector2\(1180f, 70f\), "", )44f}{${1}42f};
});
ed("BayRiders.cs",sub{
 print "a",s{one\.jet = Jet\(one\.thing\);}{one.jet = Jet(one.thing, race.drops);};
 print "b",s{    ParticleSystem Jet\(Transform to\)}{    public static ParticleSystem Jet(Transform to, Material drops)};
 print "c",s{picture\.sharedMaterial = race\.drops;}{picture.sharedMaterial = drops;};
});
ed("MainMenu.cs",sub{ print "a",s{        Vector4\[\] nobody = new Vector4\[7\];\n        Shader\.SetGlobalVectorArray\("_Racers", nobody\);\n}{        new GameObject("Yetis behind the menu").AddComponent<MenuRiders>().Begin(this, route, Where);\n}; });
my $free=<<'X';
        FindFreeWay(width);
    }

    // Rocks, ice and lava: try many lanes and take the one with the most room. Sometimes he does not see one of them. Then: crash!
    void FindFreeWay(float width)
    {
        float best = wantedLane, bestCost = float.MaxValue;
        for (float way = -width; way <= width + 0.01f; way += Mathf.Max(0.5f, width / 12f))
        {
            float cost = Mathf.Abs(way - wantedLane) + Mathf.Abs(way - bike.side) * 0.35f;
            foreach (Block block in bike.map.blocks)
            {
                float ahead = block.distance - bike.distance;
                if (ahead < 0f || ahead > 20f + bike.speed * 1.4f || Sleeps(block)) continue;
                float room = Mathf.Abs(block.side - way) - block.size - 2.4f;
                if (room < 0f) cost += (8f - room * 6f) * (ahead < 40f ? 2f : 1f);
            }
            if (cost < bestCost) { bestCost = cost; best = way; }
        }
        if (Mathf.Abs(best - wantedLane) > width / 12f) nextThink = 0.25f;
        wantedLane = best;
    }

    // Does he miss this one? Every racer misses other ones. A good racer misses only a few.
    bool Sleeps(Block block)
    {
        float number = Mathf.Repeat(Mathf.Sin(block.distance * 12.9f + block.side * 78.2f + myNumber) * 43758f, 1f);
        return number < Mathf.Lerp(0.09f, 0.03f, skill);
    }
X
ed("RobotRacer.cs",sub{
 print "a",s{        foreach \(Block block in bike\.map\.blocks\)\n        \{.*?\n        \}\n    \}\n}{$free}s;
 print "b",s{    float lane, wantedLane,}{    float myNumber, lane, wantedLane,};
 print "c",s{(        lane = wantedLane = startLane;\n)}{$1        myNumber = startLane * 3.7f + Random.Range(0f, 100f);\n};
});
