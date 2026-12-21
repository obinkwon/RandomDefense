param($cardPng,$out,[string]$angles)
# 카드 부채 만들기: card.png(1px 칸)를 2px 칸으로 아래 가운데를 축으로 각도별 회전해 한 장으로 합친다 (뒤에 그린 카드가 위). 예: fan.ps1 weapons\card.png weapons\card_fan.png "318,339,0,21,42" → grip 32 48 scale 1
Add-Type -AssemblyName System.Drawing
$b0=[System.Drawing.Bitmap]::FromFile($cardPng); $src=New-Object System.Drawing.Bitmap $b0; $b0.Dispose()
$CS=2; $PX0=5.0; $PY0=13.5; $N=64; $OX=32; $OY=48
$o=New-Object System.Drawing.Bitmap $N,$N,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
foreach($as in $angles.Split(',')){ $a=[double]$as*[math]::PI/180; $sa=[math]::Sin($a); $ca=[math]::Cos($a)
  for($y=0;$y -lt $N;$y++){ for($x=0;$x -lt $N;$x++){
    $dx=($x-$OX+0.5)/$CS; $dy=($y-$OY+0.5)/$CS
    $sx=[math]::Floor($dx*$ca+$dy*$sa+$PX0); $sy=[math]::Floor(-$dx*$sa+$dy*$ca+$PY0)
    if($sx -lt 0 -or $sy -lt 0 -or $sx -ge $src.Width -or $sy -ge $src.Height){continue}
    $c=$src.GetPixel($sx,$sy); if($c.A -lt 128){continue}; $o.SetPixel($x,$y,$c) } } }
$o.Save($out,[System.Drawing.Imaging.ImageFormat]::Png); "fan -> $out (grip $OX $OY scale 1)"

