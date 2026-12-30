param($d)
Add-Type -TypeDefinition 'using System;using System.IO;public class G{public static void Go(string f,double g){byte[] b=File.ReadAllBytes(f);for(int i=44;i+1<b.Length;i+=2){short v=(short)(BitConverter.ToInt16(b,i)*g);b[i]=(byte)v;b[i+1]=(byte)(v>>8);}File.WriteAllBytes(f,b);}}'
[G]::Go("$d\Crowd.wav",0.85); [G]::Go("$d\Cheer.wav",0.70); foreach($i in 1,2,3){[G]::Go("$d\Roar $i.wav",0.70)}
