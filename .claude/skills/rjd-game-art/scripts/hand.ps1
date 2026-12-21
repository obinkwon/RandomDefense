# 무기 위로 손 올리기: src의 (sx,sy)에서 검은 선 안쪽 살색을 채워 찾고, 둘레 px만큼 검은 선까지 함께 dst에 덮는다. 무기와 손이 닿는 곳은 검은 선을 긋는다.
# 사용: hand.ps1 <dst> <src> <out> <sx> <sy> [px=2] [r=16]   (r = 씨앗점에서 옮길 최대 거리)
param($dst,$src,$out,[int]$sx,[int]$sy,[int]$px=2,[int]$r=16)
Add-Type -AssemblyName System.Drawing
function Load($p){ $a=[Drawing.Bitmap]::FromFile($p); $b=New-Object Drawing.Bitmap $a; $a.Dispose(); $b }
$d=Load $dst; $f=Load $src; $seen=@{}; $q=New-Object Collections.Queue; $q.Enqueue(@($sx,$sy)); $seen["$sx,$sy"]=1; $hand=@()
while($q.Count){ $p=$q.Dequeue(); $hand+=,$p; foreach($o in @(1,0),@(-1,0),@(0,1),@(0,-1)){ $x=$p[0]+$o[0];$y=$p[1]+$o[1]; $k="$x,$y"
  if($seen.ContainsKey($k) -or [math]::Abs($x-$sx) -gt $r -or [math]::Abs($y-$sy) -gt $r){continue}; $c=$f.GetPixel($x,$y)
  if($c.A -gt 0 -and $c.R -gt 100 -and $c.B -gt 35 -and $c.R -gt $c.G -and $c.G -gt $c.B){ $seen[$k]=1; $q.Enqueue(@($x,$y)) } } }
foreach($p in $hand){ for($j=-$px;$j -le $px;$j++){for($i=-$px;$i -le $px;$i++){ $x=$p[0]+$i;$y=$p[1]+$j; $c=$f.GetPixel($x,$y); if($c.A -gt 0 -and ($c.R+$c.G+$c.B) -lt 60){ $d.SetPixel($x,$y,$c) } elseif($d.GetPixel($x,$y).ToArgb() -ne $c.ToArgb()){ $d.SetPixel($x,$y,[Drawing.Color]::FromArgb(255,1,0,0)) } }} }
foreach($p in $hand){ $d.SetPixel($p[0],$p[1],$f.GetPixel($p[0],$p[1])) }
$d.Save($out); "hand $($hand.Count)px -> $out"

