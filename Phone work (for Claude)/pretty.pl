use strict; sub ed { my($f,@p)=@_; local $/; open F,"<:raw",$f or die $f; my $t=<F>; close F; my $crlf=$t=~s/\r\n/\n/g;
 while(@p){ my($a,$b)=splice @p,0,2; my $i=index($t,$a); die "not found in $f: $a" if $i<0; die "twice in $f: $a" if index($t,$a,$i+1)>=0; substr($t,$i,length $a)=$b; }
 $t=~s/\n/\r\n/g if $crlf; open F,">:raw",$f; print F $t; close F; print "ok $f\n"; }
ed("Phone.cs","// Every second it counts the pictures. Too slow? Then it draws a little less sharp.\n// Still too slow? Then it switches the shadows off, and after that the glow. Fast again? Then it draws sharper.\n",
 "// Every second it counts the pictures. Too slow? Then it draws a little less sharp. Fast again? Then it draws sharper.\n// But the game must stay beautiful: it never goes below \"Least\", and the shadows, the glow and the hair always stay.\n",
 "    public static int Level;         // 0 = everything, 1 = no shadows, 2 = also no glow\n","",
 "return Light ? 0.45f : 0.6f; } }   // how sharp","return Light ? 0.65f : 0.85f; } }   // how sharp",
 "return Light ? 0.85f : 1f;","return Light ? 0.9f : 1f;",
 "    float sharpBefore, shadowBefore; // we give these back at the end\n","    float sharpBefore; // we give this back at the end\n",
 "        Level = 0;\n","",
 " sharpBefore = paint.renderScale; shadowBefore = paint.shadowDistance; }"," sharpBefore = paint.renderScale; }",
 "paint.renderScale = sharpBefore; paint.shadowDistance = shadowBefore; }","paint.renderScale = sharpBefore; }",
 "light ? 0.62f :","light ? 0.8f :",
 "            else if (Level < 2) { Level++; if (Level == 1) paint.shadowDistance = 0f; Glow(); }\n","",
 "        if (Level < 2 && !light) return;\n","        if (!light) return;\n",
 "            if (light) { bloom","            bloom",
 "maxIterations.Override(4); }","maxIterations.Override(4);",
 "            if (Level >= 2) bloom.active = false;\n","");
ed("YetiRider.cs","Mathf.Max(2, layers / 2)","Mathf.Max(3, (layers + 1) / 2)");
ed("Spray.cs","near *= 0.6f; // a phone gets fewer drops","near *= 0.8f; // a phone gets a few drops less","Phone.Light ? 200 : 420","Phone.Light ? 300 : 420");
ed("Floating.cs","Phone.Light ? 130f : 200f","200f");
