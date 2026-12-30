# draws the app cover: a stormy sea, Lofi on his bike, water that splashes, and the name
Add-Type -AssemblyName System.Drawing
$n="C:\Users\esthe\AppData\Local\Temp\claude\s\889309271378\scratchpad\race"; $S=1536; $m=256; $w=1024
$dice=New-Object Random 11
function New-Canvas { $b=New-Object Drawing.Bitmap $S,$S,([Drawing.Imaging.PixelFormat]::Format32bppArgb); $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.InterpolationMode='HighQualityBicubic'; $g.PixelOffsetMode='HighQuality'; return $b,$g }
function C($a,$r,$gr,$b) { [Drawing.Color]::FromArgb($a,$r,$gr,$b) }
function Add-Glow($g,$x,$y,$r,$col) { $p=New-Object Drawing.Drawing2D.GraphicsPath; $p.AddEllipse($x-$r,$y-$r,2*$r,2*$r); $q=New-Object Drawing.Drawing2D.PathGradientBrush $p; $q.CenterColor=$col; $q.SurroundColors=@([Drawing.Color]::FromArgb(0,$col)); $g.FillPath($q,$p); $q.Dispose(); $p.Dispose() }
function Add-Wave($g,$y,$high,$long,$shift,$top,$low) { $pts=New-Object 'Collections.Generic.List[Drawing.PointF]'; for($x=-20;$x -le $S+20;$x+=8){ $t=($x+$shift)/$long; $f=$t-[Math]::Floor($t); $h=[Math]::Pow([Math]::Abs([Math]::Sin($f*[Math]::PI)),0.7); $pts.Add((New-Object Drawing.PointF $x,($y-$high*$h))) }
  $line=$pts.ToArray(); $pts.Add((New-Object Drawing.PointF ($S+20),($S+20))); $pts.Add((New-Object Drawing.PointF -20,($S+20))); $br=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF 0,($y-$high-2)),(New-Object Drawing.PointF 0,($S+30)),$top,$low; $g.FillPolygon($br,$pts.ToArray()); $pen=New-Object Drawing.Pen (C 200 225 250 255),7; $g.DrawLines($pen,$line) }
# --- the back: sky and sea ---
$back,$g=New-Canvas
$br=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF 0,0),(New-Object Drawing.PointF 0,$S),(C 255 6 18 48),(C 255 12 120 160)
$mix=New-Object Drawing.Drawing2D.ColorBlend 4; $mix.Colors=@((C 255 8 16 46),(C 255 22 62 116),(C 255 255 138 52),(C 255 8 90 130)); $mix.Positions=@(0,0.36,0.6,1); $br.InterpolationColors=$mix; $g.FillRectangle($br,0,0,$S,$S)
Add-Glow $g 800 780 620 (C 235 255 190 90)
Add-Glow $g 800 760 300 (C 200 255 240 200)
Add-Wave $g 960 105 520 130 (C 255 20 120 160) (C 255 5 40 80)
Add-Wave $g 1060 120 640 420 (C 255 24 150 185) (C 255 4 34 74)
$g.Dispose()
# --- the front: Lofi, the splash and the name ---
$front,$g=New-Canvas
$l=[Drawing.Image]::FromFile("$n\lofi.png")
$g.DrawImage($l,0,0,$S,$S); $l.Dispose()
for($i=0;$i -lt 420;$i++){ $x=$dice.NextDouble()*$S; $edge=[Math]::Abs($x-$S/2)/($S/2); $y=1130-$dice.NextDouble()*(130+430*$edge*$edge); $r=2+[Math]::Pow($dice.NextDouble(),3)*15; $b2=New-Object Drawing.SolidBrush (C (120+$dice.Next(130)) 232 248 255); $g.FillEllipse($b2,[float]($x-$r),[float]($y-$r),[float](2*$r),[float](2.3*$r)); $b2.Dispose() }
for($i=0;$i -lt 70;$i++){ Add-Glow $g ($dice.NextDouble()*$S) (1080+$dice.NextDouble()*90) (50+$dice.NextDouble()*70) (C 120 235 250 255) }
$sh=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF 0,889),(New-Object Drawing.PointF 0,1150),(C 0 3 20 48),(C 170 3 20 48); $g.FillRectangle($sh,0,890,$S,260); $bb=New-Object Drawing.SolidBrush (C 170 3 20 48); $g.FillRectangle($bb,0,1150,$S,$S-1150)
function Add-Word($g,$word,$cx,$top,$wide,$tall,$c1,$c2) { $p=New-Object Drawing.Drawing2D.GraphicsPath; $f=New-Object Drawing.FontFamily 'Impact'; $p.AddString($word,$f,0,300,(New-Object Drawing.PointF 0,0),[Drawing.StringFormat]::GenericTypographic); $r=$p.GetBounds(); $t=New-Object Drawing.Drawing2D.Matrix; $t.Translate($cx-$wide/2,$top); $t.Scale($wide/$r.Width,$tall/$r.Height); $t.Translate(-$r.X,-$r.Y); $p.Transform($t); $k=New-Object Drawing.Drawing2D.Matrix; $k.Translate($cx,$top+$tall/2); $k.Shear(-0.14,0); $k.Translate(-$cx,-($top+$tall/2)); $p.Transform($k)
  $pen=New-Object Drawing.Pen (C 255 2 12 34),30; $pen.LineJoin='Round'; $g.DrawPath($pen,$p); $q=New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.PointF 0,($top-2)),(New-Object Drawing.PointF 0,($top+$tall+2)),$c1,$c2; $g.FillPath($q,$p) }
Add-Word $g 'SAVAGE' 768 944 660 142 (C 255 255 255 255) (C 255 150 225 255)
Add-Word $g 'TIDE' 768 1104 380 106 (C 255 255 196 70) (C 255 255 92 30)
$g.Dispose()
$back.Save("$n\Icon Back.png"); $front.Save("$n\Icon Lofi.png")
$cov=New-Object Drawing.Bitmap $w,$w; $g=[Drawing.Graphics]::FromImage($cov); $g.DrawImage($back,(New-Object Drawing.Rectangle 0,0,$w,$w),$m,$m,$w,$w,'Pixel'); $g.DrawImage($front,(New-Object Drawing.Rectangle 0,0,$w,$w),$m,$m,$w,$w,'Pixel'); $g.Dispose(); $cov.Save("$n\App Icon.png")
# a sheet: big, round, and as small as on a phone
$b=New-Object Drawing.Bitmap 1500,720; $g=[Drawing.Graphics]::FromImage($b); $g.SmoothingMode='AntiAlias'; $g.InterpolationMode='HighQualityBicubic'; $g.Clear([Drawing.Color]::FromArgb(205,210,216)); $g.DrawImage($cov,20,20,680,680)
$p=New-Object Drawing.Drawing2D.GraphicsPath; $p.AddEllipse(730,20,440,440); $g.SetClip($p); $g.DrawImage($cov,730,20,440,440); $g.ResetClip(); $g.DrawImage($cov,1200,20,192,192); $g.DrawImage($cov,1200,240,96,96); $g.DrawImage($cov,1200,360,48,48); $g.Dispose(); $b.Save("$n\sheet.png")
