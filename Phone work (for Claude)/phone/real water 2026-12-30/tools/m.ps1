param($d,$src)
Add-Type -Path "$d\Mk.cs"
function Rms($f){ $b=[IO.File]::ReadAllBytes($f); $s=0.0; $n=0; $pk=0; for($i=44;$i -lt $b.Length-1;$i+=62){ $j=$i-($i%2); $v=[BitConverter]::ToInt16($b,$j)/32768.0; $s+=$v*$v; $n++; if([Math]::Abs($v) -gt $pk){$pk=[Math]::Abs($v)} }; "$([IO.Path]::GetFileName($f)) old: channels $([BitConverter]::ToInt16($b,22)) rate $([BitConverter]::ToInt32($b,24)) rms $([Math]::Round([Math]::Sqrt($s/$n),3)) peak $([Math]::Round($pk,2))" }
foreach($f in 'Crowd','Cheer','Roar 1','Roar 2','Roar 3'){ Rms "$src\$f.wav" }
$t=[Diagnostics.Stopwatch]::StartNew()
[Mk]::Crowd("$d\Crowd.wav",0.10); [Mk]::Cheer("$d\Cheer.wav",0.16,9.0); [Mk]::Roar("$d\Roar 1.wav",0.17,5.2,21); [Mk]::Roar("$d\Roar 2.wav",0.17,5.4,42); [Mk]::Roar("$d\Roar 3.wav",0.17,5.3,63)
"$($t.Elapsed.TotalSeconds) s"
