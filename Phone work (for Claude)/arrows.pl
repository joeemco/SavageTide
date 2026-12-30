undef $/; sub ed { my($f,$c)=@_; open F,"<",$f; $_=<F>; close F; $c->(); open F,">",$f; binmode F; print F $_; close F; print "\n"; }
ed("RaceManager.cs",sub{
 print "a",s{keys\.leftArrowKey\.isPressed \|\| keys\.aKey\.isPressed}{keys.leftArrowKey.isPressed};
 print "b",s{keys\.rightArrowKey\.isPressed \|\| keys\.gKey\.isPressed}{keys.rightArrowKey.isPressed};
 print "c",s{keys\.upArrowKey\.isPressed \|\| keys\.eKey\.isPressed}{keys.upArrowKey.isPressed};
 print "d",s{keys\.downArrowKey\.isPressed \|\| keys\.cKey\.isPressed}{keys.downArrowKey.isPressed};
 print "e",s{keys\.tKey\.isPressed}{keys.eKey.isPressed};
 print "f",s{// Hold T in the air}{// Hold E in the air};
});
ed("RaceScreen.cs",sub{ print "a",s{"W = GO     A / D = STEER     SPACE = BOOST     E IN THE AIR = TRICK"}{"ARROW BUTTONS = DRIVE     SPACE = BOOST     E IN THE AIR = TRICK"}; });
ed("Tutorial.cs",sub{
 print "a",s{"HOLD  E  TO GO", ("[^"]*"), new\[\] \{ "E", "UP" \}, new\[\] \{ Key\.E, Key\.UpArrow \}}{"HOLD THE UP ARROW TO GO", $1, new[] { "UP" }, new[] { Key.UpArrow }};
 print "b",s{"HOLD  A  TO GO LEFT", ("[^"]*"), new\[\] \{ "A", "LEFT" \}, new\[\] \{ Key\.A, Key\.LeftArrow \}}{"HOLD THE LEFT ARROW TO GO LEFT", $1, new[] { "LEFT" }, new[] { Key.LeftArrow }};
 print "c",s{"HOLD  G  TO GO RIGHT", ("[^"]*"), new\[\] \{ "G", "RIGHT" \}, new\[\] \{ Key\.G, Key\.RightArrow \}}{"HOLD THE RIGHT ARROW TO GO RIGHT", $1, new[] { "RIGHT" }, new[] { Key.RightArrow }};
 print "d",s{"HOLD  C  TO BRAKE", ("[^"]*"), new\[\] \{ "C", "DOWN" \}, new\[\] \{ Key\.C, Key\.DownArrow \}}{"HOLD THE DOWN ARROW TO BRAKE", $1, new[] { "DOWN" }, new[] { Key.DownArrow }};
 print "e",s{"HOLD  E  AND  SPACE  FOR BOOST!", ("[^"]*"), new\[\] \{ "E", "SPACE" \}, new\[\] \{ Key\.E, Key\.Space \}}{"HOLD THE UP ARROW AND SPACE FOR BOOST!", $1, new[] { "UP", "SPACE" }, new[] { Key.UpArrow, Key.Space }};
 print "f",s{HOLD  T  FOR A TRICK}{HOLD  E  FOR A TRICK};
 print "g",s{new\[\] \{ "E", "T" \}, new\[\] \{ Key\.E, Key\.T \}}{new[] { "UP", "E" }, new[] { Key.UpArrow, Key.E }};
 print "h",s{new\[\] \{ "E", "A", "G" \}, new\[\] \{ Key\.E, Key\.A, Key\.G \}}{new[] { "LEFT", "UP", "RIGHT" }, new[] { Key.LeftArrow, Key.UpArrow, Key.RightArrow }};
 print "i",s{                float wide = lesson\.keys\[i\]\.Length > 1 \? 190f : 90f;}{                string key = lesson.keys[i];\n                int turn = System.Array.IndexOf(new[] { "RIGHT", "UP", "LEFT", "DOWN" }, key); // is it an arrow? Then we draw an arrow\n                float wide = key == "SPACE" ? 320f : 100f;};
 print "j",s{\(i - \(lesson\.keys\.Length - 1\) \* 0\.5f\) \* 210f, -108f}{(i - (lesson.keys.Length - 1) * 0.5f) * (lesson.keys.Contains("SPACE") ? 240f : 130f), -108f};
 print "k",s{                Ui\.Text\(cap\.transform, new Vector2\(0\.5f, 0\.5f\), Vector2\.zero, new Vector2\(wide, 70f\), lesson\.keys\[i\], 40f, Ui\.Dark\);}{                if (turn < 0) Ui.Text(cap.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(wide, 70f), key, 40f, Ui.Dark);\n                else\n                {\n                    Image arrow = Ui.Box(cap.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f), Ui.Dark, "Arrow");\n                    arrow.sprite = Ui.Arrow;\n                    arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn * 90f);\n                }};
 print "l",s{using System\.Collections\.Generic;\n}{using System.Collections.Generic;\nusing System.Linq;\n};
});
ed("Ui.cs",sub{ my $n=<<'X';
    static Sprite arrow;
    public static Sprite Arrow // a white arrow that points to the right
    {
        get
        {
            if (arrow != null) return arrow;
            const int S = 128;
            Texture2D picture = new Texture2D(S, S, TextureFormat.RGBA32, true);
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                float up = Mathf.Abs(y - S * 0.5f + 0.5f);
                float stick = Mathf.Min(Mathf.Min(x - 10f, 72f - x), 13f - up), head = Mathf.Min(x - 60f, (118f - x) * 0.70f - up * 0.80f);
                picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(stick, head) + 0.5f)));
            }
            picture.Apply();
            return arrow = Sprite.Create(picture, new Rect(0f, 0f, S, S), Vector2.one * 0.5f);
        }
    }

X
 print "a",s{(    // corner: \(0,0\) = left under)}{$n$1}; });
