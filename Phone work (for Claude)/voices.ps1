Add-Type -AssemblyName System.Speech
$out='C:\Users\esthe\AppData\Local\Temp\claude\s\015301276720\scratchpad\race\voices'
$names=@(@('Lofi','Low fye'),@('Frostbite','Frostbite'),@('Venom','Venom'),@('Blaze','Blaze'),@('Voltage','Voltage'),@('Phantom','Phantom'),@('Crimson','Crimson'))
$fmt=New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(44100,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono)
$s=New-Object System.Speech.Synthesis.SpeechSynthesizer
foreach($n in $names){ foreach($v in 'David','Zira'){ if($v -eq 'Zira'){$p='+35%'}else{$p='+25%'}
 foreach($k in 'name','love'){ if($k -eq 'name'){$t=$n[1]+'!';$r='-20%'}else{$t='We love you, '+$n[1]+'!';$r='-5%'}
  $s.SetOutputToWaveFile("$out\$($n[0]) $k $v.wav",$fmt)
  $s.SpeakSsml("<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'><voice name='Microsoft $v Desktop'><prosody pitch='$p' rate='$r' volume='x-loud'><emphasis level='strong'>$t</emphasis></prosody></voice></speak>")
  $s.SetOutputToNull() } } }
$s.Dispose()
