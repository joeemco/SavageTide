undef $/; sub ed { my($f,$c)=@_; open F,"<",$f; $_=<F>; close F; $c->(); open F,">",$f; binmode F; print F $_; close F; print "\n"; }
ed("RobotRacer.cs",sub{
 print "a",s{Mathf\.Lerp\(0\.09f, 0\.03f, skill\)}{Mathf.Lerp(0.17f, 0.07f, skill)};
 print "b",s~0\.35f \+ 0\.45f \* skill; \}~0.35f + 0.45f * skill; mistake = Random.value < 0.08f ? (Random.value < 0.5f ? -1f : 1f) * (SkyTrack.HalfWide + 1.9f) : 0f; }~;
 print "c",s{if \(likes && ahead > -1f\) wantedLane = one\.side;}{if (likes && ahead > -1f) wantedLane = one.side + mistake; // a mistake: he drives against the side of it};
 print "d",s{    bool waited;\n}{    bool waited;\n    float mistake;\n};
});
ed("MenuRiders.cs",sub{
 print "a",s{public float round, longWay,}{public float round, middle, longWay,};
 print "b",s{    float middle; // the middle of their round\n}{};
 print "c",s{        middle = where \+ 50f;\n}{};
 print "d",s{one\.longWay = i % 2 == 0 \? 36f : 27f; // a big round and a small round\n            one\.wide = i % 2 == 0 \? 0\.72f : 0\.42f;}{bool big = i % 2 == 0; // a big round and a small round\n            one.middle = where + (big ? 44f : 27f);\n            one.longWay = big ? 34f : 18f;\n            one.wide = big ? 0.75f : 0.55f;};
 print "e",s{float distance = middle \+}{float distance = one.middle +};
 print "f",s{route\.Rough\(middle\)}{route.Rough(one.middle)};
});
