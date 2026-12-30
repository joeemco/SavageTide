undef $/; sub ed { my($f,$c)=@_; open F,"<",$f; $_=<F>; close F; $c->(); open F,">",$f; binmode F; print F $_; close F; print "\n"; }
my $new=<<'X';
        foreach (SkyTrack one in bike.map.skies)
        {
            float ahead = one.distance - bike.distance;
            if (ahead < -(one.end - one.distance) - 4f || ahead > 150f) continue;
            bool left = one.passLeft > -width, right = one.passRight < width; // on which side is there room?
            if (seen != one) { seen = one; likes = (!left && !right) || Random.value < 0.35f + 0.45f * skill; }
            // Yes: go to the middle of the road. No: pass it on the side with room.
            if (likes && ahead > -1f) wantedLane = one.side;
            else wantedLane = left && (!right || Mathf.Abs(bike.side - one.passLeft) < Mathf.Abs(bike.side - one.passRight)) ? Mathf.Min(wantedLane, one.passLeft) : Mathf.Max(wantedLane, one.passRight);
        }
X
ed("RobotRacer.cs",sub{ print "a",s/        foreach \(SkyTrack one in bike\.map\.skies\)\n        \{.*?\n        \}\n/$new/s; print "b",s/0\.72f \+ 0\.28f \* skill\) continue;/0.82f + 0.17f * skill) continue;/; });
ed("RaceScreen.cs",sub{ print "c",s/race\.division\.name \+ "   RACE " \+ Mathf\.Min\(Save\.Now\.race \+ 1, GameData\.RacesInDivision\)\) \+ " \/ " \+ GameData\.RacesInDivision,/race.division.name + "   RACE " + Mathf.Min(Save.Now.race + 1, GameData.RacesInDivision) + " \/ " + GameData.RacesInDivision),/; });
