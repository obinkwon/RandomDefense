# 글자 그림 -> 1px 칸 PNG
param($src,$out)
Add-Type -AssemblyName System.Drawing
$pal=New-Object System.Collections.Hashtable ([StringComparer]::Ordinal); foreach($kv in 'B=010000','g=2F6B34','G=4C9A45','l=86C95C','y=F2D36B','o=C98A2E','w=E8F4EE','L=9A5A22','D=5E3212','m=9AA0A6','r=C8303A','d=7E1A22'){ $p=$kv.Split('='); $pal[$p[0]]=$p[1] }
$L=@(Get-Content $src | ?{$_ -ne '' -and $_[0] -ne '#'})
$w=($L|%{$_.Length}|measure -Maximum).Maximum
$b=New-Object System.Drawing.Bitmap $w,$L.Count,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
for($y=0;$y -lt $L.Count;$y++){for($x=0;$x -lt $L[$y].Length;$x++){$c=[string]$L[$y][$x]; if($pal.ContainsKey($c)){ $b.SetPixel($x,$y,[System.Drawing.ColorTranslator]::FromHtml('#'+$pal[$c])) } }}
$b.Save($out)
