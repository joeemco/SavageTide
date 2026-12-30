use strict; sub ed { my($f,@p)=@_; local $/; open F,"<:raw",$f or die $f; my $t=<F>; close F; my $crlf=$t=~s/\r\n/\n/g;
 while(@p){ my($a,$b)=splice @p,0,2; my $i=index($t,$a); die "not found in $f: $a" if $i<0; die "twice in $f: $a" if index($t,$a,$i+1)>=0; substr($t,$i,length $a)=$b; }
 $t=~s/\n/\r\n/g if $crlf; open F,">:raw",$f; print F $t; close F; print "ok $f\n"; }
ed("Phone.cs","    float sharpBefore, shadowBefore;","    UpscalingFilterSelection filterBefore;\n    float sharpBefore, shadowBefore;",
 "sharpBefore = paint.renderScale; shadowBefore","filterBefore = paint.upscalingFilter; sharpBefore = paint.renderScale; shadowBefore",
 "paint.renderScale = sharpBefore; paint","paint.upscalingFilter = filterBefore; paint.renderScale = sharpBefore; paint",
 "        if (paint != null) paint.renderScale = light ? 0.68f : Mathf.Min(Most, sharpBefore);\n",
 "        if (paint != null)\n        {\n            paint.upscalingFilter = UpscalingFilterSelection.Linear; // makes the picture bigger in a soft way, without little squares\n            paint.renderScale = light ? 0.62f : Mathf.Min(Most, sharpBefore);\n        }\n        Glow();\n",
 "return Light ? 0.5f : 0.6f;","return Light ? 0.45f : 0.6f;",
 "        if (Level < 2) return;\n        foreach (Volume one in FindObjectsByType<Volume>(FindObjectsSortMode.None))\n            if (one.profile.TryGet(out Bloom bloom)) bloom.active = false;\n",
 "        if (Level < 2 && !light) return;\n        foreach (Volume one in FindObjectsByType<Volume>())\n        {\n            if (!one.profile.TryGet(out Bloom bloom)) continue;\n            if (light) { bloom.downscale.Override(BloomDownscaleMode.Quarter); bloom.maxIterations.Override(4); } // a phone makes the glow from a smaller picture\n            if (Level >= 2) bloom.active = false;\n        }\n");
ed("YetiRider.cs","Mathf.Max(2, (layers + 1) / 2)","Mathf.Max(2, layers / 2)");
ed("RaceScreen.cs","        clock.text = Ui.Clock(race.times[0] >= 0f ? race.times[0] : race.clock);\n        coins.text = \"COINS  \" + you.coins;\n        speed.text = Mathf.RoundToInt(you.speed * 3.6f) + \"<size=50%> KM/H</size>\";\n",
 "        if (Time.frameCount % (Phone.Light ? 5 : 1) == 0) // new letters are work, so a phone writes them only 12 times in a second\n        {\n            clock.text = Ui.Clock(race.times[0] >= 0f ? race.times[0] : race.clock);\n            coins.text = \"COINS  \" + you.coins;\n            speed.text = Mathf.RoundToInt(you.speed * 3.6f) + \"<size=50%> KM/H</size>\";\n        }\n");
ed("Floating.cs","    float turned;\n\n    void OnEnable() { turned = transform.position.x * 13f; }\n","    float turned;\n    Renderer picture;\n\n    void OnEnable() { turned = transform.position.x * 13f; picture = GetComponentInChildren<Renderer>(); }\n",
 "        if (x * x + z * z > 200f * 200f) return; // too far away, nobody sees it swim\n","        float far = x * x + z * z, most = Phone.Light ? 130f : 200f;\n        if (Phone.Light && picture != null) picture.enabled = far < most * most; // a phone does not draw the very small ones far away\n        if (far > most * most) return; // too far away, nobody sees it swim\n");
