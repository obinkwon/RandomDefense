# 픽셀 그림 기본 도구 (PowerShell 5.1 + System.Drawing, PIL 없음)
# 사용: & img.ps1 <명령> <인자...>   경로는 모두 절대경로 권장 (.NET은 PowerShell 현재 폴더를 모름)
#  info   src                          크기, 불투명 범위(bbox), 반투명 픽셀 수
#  blank  out [w] [h]                  빈 투명 그림 (기본 256×256)
#  crop   src out x y w h              잘라내기 (pixen 입력용, w·h는 4의 배수)
#  paste  dst src out x y [ycut]       src를 (x,y)에 붙임. ycut 이상 줄은 덮어쓰고, 위쪽은 dst가 빈 곳만 채움 (ycut 0 = 전부 덮어씀)
#  region dst src out x y w h          같은 자리 사각형을 src 픽셀로 되돌림 (머리·뒷팔 복원)
#  solid  dst src out x y w h          사각형 안에서 src가 불투명한 픽셀만 되돌림 (도구가 머리 뒤로 가게)
#  gray   dst src out x y w h          사각형 안에서 src의 회색 픽셀(장갑 등)과 그 둘레 3px 검은 선만 되돌림 (도구 위로 손 올리기)
#  skin   dst src out x y w h          사각형 안에서 src의 살색 픽셀만 되돌리고, 그 둘레 2px의 (투명·검정 아닌) 픽셀을 검게 (무기 위로 손 올리기)
#  zoom   src out x y w h k           사각형을 k배 확대한 확인용 그림 (투명은 연두 바탕)
#  diff   a b                        다른 픽셀 수와 범위
#  flip   src out                      좌우 반전 (_left)
#  mirror src out x y w h            사각형 안만 좌우 반전 (다리 바꾸기)
#  rot90  src out                      시계 방향 90° (가로 길 이펙트 → 세로 길)
#  fist   src dst out fx fy tx ty r    src의 (fx,fy) 둘레 주먹(살색+테두리)을 dst의 (tx,ty)에 붙임
#  thick  src out [ymax]               얇은(2~3px) 바깥 테두리에만 검은 2px를 바깥에 더 두름 (4px 이상인 곳은 그대로, ymax 아래 줄은 안 늘림. 기본 229 = 발바닥)
#  outline src out [px] [ymax]         두께와 상관없이 바깥 전체에 검은 px(기본 2)를 더 두름 (모서리는 둥글게, ymax 아래 줄은 안 늘림. 기본 = 그림 맨 아래 줄)
#  edge   src out [r]                  투명에서 r칸(기본 2) 안쪽 바깥 줄을 모두 검정(#010000)으로 (이펙트 외곽선을 본색 어두운 색 대신 검정으로)
#  colors src [all]                    색 개수 (all이면 색별 픽셀 수도)
#  swap   src out FROM TO               한 색(AARRGGBB 16진수)을 다른 색으로 모두 바꿈 (색 줄이기 뒤 검정을 FF010000으로 맞출 때)
#  pal    src out C1,C2,...            모든 픽셀을 고른 색(AARRGGBB, 쉼표로) 중 가장 가까운 색으로 (자동 색 줄이기가 작은 색을 지울 때 직접 고름)
#  parts  src [out maxpx]              떨어진 조각 목록(픽셀 수·범위). out을 주면 maxpx 이하 조각을 지워 저장 (이펙트 조각 8개 이하 맞추기)
#  map    src x0 y0 x1 y1             글자 지도 (B 검정, s 살색, w 나무, m 쇠, o 기타, . 투명) 로 픽셀 확인
param([string]$cmd, [Parameter(ValueFromRemainingArguments=$true)][string[]]$rest)
Add-Type -AssemblyName System.Drawing
function Full($p){ return [IO.Path]::GetFullPath($p) }
function Load($p){ $b=[System.Drawing.Bitmap]::FromFile((Full $p)); $c=New-Object System.Drawing.Bitmap $b.Width,$b.Height,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb); $g=[System.Drawing.Graphics]::FromImage($c); $g.DrawImageUnscaled($b,0,0); $g.Dispose(); $b.Dispose(); return $c }
function Save($bmp,$p){ $bmp.Save((Full $p),[System.Drawing.Imaging.ImageFormat]::Png) }
function IsSkin($c){ return ($c.A -gt 0 -and $c.R -gt 170 -and $c.G -gt 110 -and $c.B -lt 170 -and $c.R -gt $c.B+40 -and $c.G -lt 225) }
function IsBlack($c){ return ($c.A -gt 0 -and $c.R -lt 30 -and $c.G -lt 30 -and $c.B -lt 30) }
switch($cmd){
 'info' { $b=Load $rest[0]; $minx=9999;$miny=9999;$maxx=-1;$maxy=-1;$semi=0
   for($y=0;$y -lt $b.Height;$y++){for($x=0;$x -lt $b.Width;$x++){$a=$b.GetPixel($x,$y).A; if($a -gt 0){ if($a -lt 255){$semi++}; if($x -lt $minx){$minx=$x};if($x -gt $maxx){$maxx=$x};if($y -lt $miny){$miny=$y};if($y -gt $maxy){$maxy=$y}}}}
   "size $($b.Width)x$($b.Height) bbox x$minx-$maxx y$miny-$maxy semi=$semi" }
 'blank' { $w= if($rest.Count -gt 1){[int]$rest[1]}else{256}; $h= if($rest.Count -gt 2){[int]$rest[2]}else{256}
   Save (New-Object System.Drawing.Bitmap $w,$h,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)) $rest[0] }
 'crop' { $b=Load $rest[0]; $x=[int]$rest[2];$y=[int]$rest[3];$w=[int]$rest[4];$h=[int]$rest[5]
   $o=New-Object System.Drawing.Bitmap $w,$h,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
   for($j=0;$j -lt $h;$j++){for($i=0;$i -lt $w;$i++){$sx=$x+$i;$sy=$y+$j; if($sx -ge 0 -and $sy -ge 0 -and $sx -lt $b.Width -and $sy -lt $b.Height){$o.SetPixel($i,$j,$b.GetPixel($sx,$sy))}}}
   Save $o $rest[1] }
 'paste' { $d=Load $rest[0]; $sb=Load $rest[1]; $x=[int]$rest[3];$y=[int]$rest[4]; $yc= if($rest.Count -gt 5){[int]$rest[5]}else{-1}
   for($j=0;$j -lt $sb.Height;$j++){for($i=0;$i -lt $sb.Width;$i++){$dx=$x+$i;$dy=$y+$j; if($dx -lt 0 -or $dy -lt 0 -or $dx -ge $d.Width -or $dy -ge $d.Height){continue}
     $p=$sb.GetPixel($i,$j)
     if($dy -ge $yc){ $d.SetPixel($dx,$dy,$p) } elseif($d.GetPixel($dx,$dy).A -eq 0 -and $p.A -gt 0){ $d.SetPixel($dx,$dy,$p) } }}
   Save $d $rest[2] }
 'region' { $d=Load $rest[0]; $sb=Load $rest[1]; $x=[int]$rest[3];$y=[int]$rest[4];$w=[int]$rest[5];$h=[int]$rest[6]
   for($j=$y;$j -lt $y+$h;$j++){for($i=$x;$i -lt $x+$w;$i++){$d.SetPixel($i,$j,$sb.GetPixel($i,$j))}}
   Save $d $rest[2] }
 'solid' { $d=Load $rest[0]; $sb=Load $rest[1]; $x=[int]$rest[3];$y=[int]$rest[4];$w=[int]$rest[5];$h=[int]$rest[6]
   for($j=$y;$j -lt $y+$h;$j++){for($i=$x;$i -lt $x+$w;$i++){ $c=$sb.GetPixel($i,$j); if($c.A -gt 0){ $d.SetPixel($i,$j,$c) } }}
   Save $d $rest[2] }
 'gray' { $d=Load $rest[0]; $sb=Load $rest[1]; $x=[int]$rest[3];$y=[int]$rest[4];$w=[int]$rest[5];$h=[int]$rest[6]; $g=@{}
   for($j=$y;$j -lt $y+$h;$j++){for($i=$x;$i -lt $x+$w;$i++){ $c=$sb.GetPixel($i,$j); if($c.A -gt 0 -and $c.R -gt 60 -and [math]::Abs($c.R-$c.G) -lt 14 -and [math]::Abs($c.G-$c.B) -lt 16){ $d.SetPixel($i,$j,$c); $g["$i,$j"]=1 } }}
   for($j=$y;$j -lt $y+$h;$j++){for($i=$x;$i -lt $x+$w;$i++){ $c=$sb.GetPixel($i,$j); if($c.A -gt 0 -and $c.R -lt 40 -and $c.G -lt 40 -and $c.B -lt 40){ $near=$false
     for($b=-3;$b -le 3;$b++){for($a=-3;$a -le 3;$a++){ if($g.ContainsKey("$($i+$a),$($j+$b)")){$near=$true} }}; if($near){ $d.SetPixel($i,$j,$c) } } }}
   Save $d $rest[2] }
 'skin' { $d=Load $rest[0]; $sb=Load $rest[1]; $x=[int]$rest[3];$y=[int]$rest[4];$w=[int]$rest[5];$h=[int]$rest[6]; $g=@{}; $blk=[System.Drawing.Color]::FromArgb(255,1,0,0)
   $cand=@{}; for($j=$y;$j -lt $y+$h;$j++){for($i=$x;$i -lt $x+$w;$i++){ if(IsSkin ($sb.GetPixel($i,$j))){ $cand["$i,$j"]=1 } }}
   $seen=@{}; foreach($st in @($cand.Keys)){ if($seen.ContainsKey($st)){continue}; $comp=New-Object System.Collections.ArrayList; $q=New-Object System.Collections.Queue; $q.Enqueue($st); $seen[$st]=1
     while($q.Count -gt 0){ $cur=$q.Dequeue(); [void]$comp.Add($cur); $xy=$cur.Split(','); foreach($nb in @("$([int]$xy[0]+1),$($xy[1])","$([int]$xy[0]-1),$($xy[1])","$($xy[0]),$([int]$xy[1]+1)","$($xy[0]),$([int]$xy[1]-1)")){ if($cand.ContainsKey($nb) -and -not $seen.ContainsKey($nb)){ $seen[$nb]=1; $q.Enqueue($nb) } } }
     if($comp.Count -ge 24){ foreach($p in $comp){ $xy=$p.Split(','); $d.SetPixel([int]$xy[0],[int]$xy[1],$sb.GetPixel([int]$xy[0],[int]$xy[1])); $g[$p]=1 } } }
   foreach($key in @($g.Keys)){ $xy=$key.Split(','); $px=[int]$xy[0]; $py=[int]$xy[1]
     for($b=-2;$b -le 2;$b++){for($a=-2;$a -le 2;$a++){ if([math]::Abs($a)+[math]::Abs($b) -gt 3 -or $g.ContainsKey("$($px+$a),$($py+$b)")){continue}; $c=$d.GetPixel($px+$a,$py+$b); if($c.A -gt 0 -and -not (IsBlack $c) -and -not (IsSkin $c)){ $d.SetPixel($px+$a,$py+$b,$blk) } }} }
   Save $d $rest[2] }
 'zoom' { $sb=Load $rest[0]; $x=[int]$rest[2];$y=[int]$rest[3];$w=[int]$rest[4];$h=[int]$rest[5];$k=[int]$rest[6]
   $o=New-Object System.Drawing.Bitmap ($w*$k),($h*$k); for($j=0;$j -lt $h*$k;$j++){for($i=0;$i -lt $w*$k;$i++){ $c=$sb.GetPixel($x+[math]::Floor($i/$k),$y+[math]::Floor($j/$k)); if($c.A -eq 0){$c=[System.Drawing.Color]::FromArgb(255,200,230,200)}; $o.SetPixel($i,$j,$c) }}
   Save $o $rest[1] }
 'diff' { $a=Load $rest[0]; $b=Load $rest[1]; $n=0; $minx=999;$maxx=-1;$miny=999;$maxy=-1
   for($y=0;$y -lt $a.Height;$y++){for($x=0;$x -lt $a.Width;$x++){ if($a.GetPixel($x,$y).ToArgb() -ne $b.GetPixel($x,$y).ToArgb()){$n++; if($x -lt $minx){$minx=$x};if($x -gt $maxx){$maxx=$x};if($y -lt $miny){$miny=$y};if($y -gt $maxy){$maxy=$y}}}}
   "diff $n px  x$minx-$maxx y$miny-$maxy" }
 'mirror' { $b=Load $rest[0]; $x=[int]$rest[2];$y=[int]$rest[3];$w=[int]$rest[4];$h=[int]$rest[5]; $c=Load $rest[0]
   for($j=$y;$j -lt $y+$h;$j++){for($i=0;$i -lt $w;$i++){$b.SetPixel($x+$i,$j,$c.GetPixel($x+$w-1-$i,$j))}}
   Save $b $rest[1] }
 'flip' { $b=Load $rest[0]; $b.RotateFlip([System.Drawing.RotateFlipType]::RotateNoneFlipX); Save $b $rest[1] }
 'outline' { $b=Load $rest[0]; $W=$b.Width; $H=$b.Height; $r= if($rest.Count -gt 2){[int]$rest[2]}else{2}
   $op=New-Object 'bool[]' ($W*$H); $oc=$null; $ym=-1
   for($y=0;$y -lt $H;$y++){for($x=0;$x -lt $W;$x++){$c=$b.GetPixel($x,$y); if($c.A -gt 0){$op[$y*$W+$x]=$true; $ym=$y; if(-not $oc -and (IsBlack $c)){$oc=$c}}}}
   if($rest.Count -gt 3){$ym=[int]$rest[3]}; if(-not $oc){$oc=[System.Drawing.Color]::FromArgb(255,20,16,20)}; $n=0
   for($y=0;$y -le [math]::Min($H-1,$ym);$y++){for($x=0;$x -lt $W;$x++){ if($op[$y*$W+$x]){continue}; $hit=$false
     for($j=-$r;$j -le $r -and -not $hit;$j++){for($i=-$r;$i -le $r;$i++){ if($i*$i+$j*$j -gt $r*$r+1){continue}; $sx=$x+$i;$sy=$y+$j
       if($sx -ge 0 -and $sy -ge 0 -and $sx -lt $W -and $sy -lt $H -and $op[$sy*$W+$sx]){$hit=$true;break} }}
     if($hit){ $b.SetPixel($x,$y,$oc); $n++ } }}
   Save $b $rest[1]; "added $n" }
 'thick' {$b=Load $rest[0]; $W=$b.Width; $H=$b.Height; $ym= if($rest.Count -gt 2){[int]$rest[2]}else{229}
   $op=New-Object 'bool[]' ($W*$H); $col=New-Object 'bool[]' ($W*$H); $oc=$null
   for($y=0;$y -lt $H;$y++){for($x=0;$x -lt $W;$x++){$c=$b.GetPixel($x,$y); if($c.A -gt 0){$op[$y*$W+$x]=$true; if(IsBlack $c){ if(-not $oc){$oc=$c} }else{$col[$y*$W+$x]=$true}}}}
   if(-not $oc){$oc=[System.Drawing.Color]::FromArgb(255,20,16,20)}; $n=0
   function Near($arr,$x,$y,$r){ for($j=[math]::Max(0,$y-$r);$j -le [math]::Min($H-1,$y+$r);$j++){for($i=[math]::Max(0,$x-$r);$i -le [math]::Min($W-1,$x+$r);$i++){ if($arr[$j*$W+$i]){return $true} }}; return $false }
   for($y=0;$y -le [math]::Min($H-1,$ym);$y++){for($x=0;$x -lt $W;$x++){ if($op[$y*$W+$x]){continue}
     $d= if(Near $op $x $y 1){1}elseif(Near $op $x $y 2){2}else{0}; if($d -eq 0){continue}
     if(Near $col $x $y ($d+3)){ $b.SetPixel($x,$y,$oc); $n++ } }}
   Save $b $rest[1]; "added $n" }
 'rot90' { $b=Load $rest[0]; $b.RotateFlip([System.Drawing.RotateFlipType]::Rotate90FlipNone); Save $b $rest[1] }
 'fist' { $sb=Load $rest[0]; $d=Load $rest[1]; $fx=[int]$rest[3]; $fy=[int]$rest[4]; $tx=[int]$rest[5]; $ty=[int]$rest[6]; $r=[int]$rest[7]
   $skin=@{}
   for($y=$fy-$r;$y -le $fy+$r;$y++){ for($x=$fx-$r;$x -le $fx+$r;$x++){ if(IsSkin $sb.GetPixel($x,$y)){ $skin["$x,$y"]=1 } } }
   for($y=$fy-$r-3;$y -le $fy+$r+3;$y++){ for($x=$fx-$r-3;$x -le $fx+$r+3;$x++){
     $c=$sb.GetPixel($x,$y); $ok=$skin.ContainsKey("$x,$y")
     if(-not $ok -and (IsBlack $c)){ for($j=-3;$j -le 3 -and -not $ok;$j++){ for($i=-3;$i -le 3;$i++){ if($skin.ContainsKey("$($x+$i),$($y+$j)")){$ok=$true;break} } } }
     if($ok){ $d.SetPixel($x-$fx+$tx,$y-$fy+$ty,$c) } } }
   Save $d $rest[2] }
 'map' { $b=Load $rest[0]; $x0=[int]$rest[1];$y0=[int]$rest[2];$x1=[int]$rest[3];$y1=[int]$rest[4]
   for($y=$y0;$y -le $y1;$y++){ $l="$y "; for($x=$x0;$x -le $x1;$x++){ $c=$b.GetPixel($x,$y); $k='.'
     if($c.A -gt 0){ if(IsBlack $c){$k='B'} elseif(IsSkin $c){$k='s'} elseif($c.R -lt 150 -and $c.G -lt 90 -and $c.B -lt 40){$k='w'} elseif([math]::Abs($c.R-$c.G) -lt 12 -and [math]::Abs($c.G-$c.B) -lt 14){$k='m'} else {$k='o'} }
     $l+=$k }; $l } }
 'edge' { $b=Load $rest[0]; $W=$b.Width; $H=$b.Height; $r= if($rest.Count -gt 2){[int]$rest[2]}else{2}; $blk=[System.Drawing.Color]::FromArgb(255,1,0,0); $n=0
   $d=New-Object 'int[]' ($W*$H); for($i=0;$i -lt $W*$H;$i++){ $d[$i]= if($b.GetPixel($i%$W,[math]::Floor($i/$W)).A -gt 0){999}else{0} }
   for($k=1;$k -le $r;$k++){ for($y=0;$y -lt $H;$y++){for($x=0;$x -lt $W;$x++){ if($d[$y*$W+$x] -ne 999){continue}
     foreach($o in @(@(1,0),@(-1,0),@(0,1),@(0,-1))){ $sx=$x+$o[0];$sy=$y+$o[1]; if($sx -lt 0 -or $sy -lt 0 -or $sx -ge $W -or $sy -ge $H -or $d[$sy*$W+$sx] -eq $k-1){$d[$y*$W+$x]=-$k;break} } }}
     for($i=0;$i -lt $W*$H;$i++){ if($d[$i] -eq -$k){$d[$i]=$k; $x=$i%$W;$y=[math]::Floor($i/$W); if($b.GetPixel($x,$y).ToArgb() -ne $blk.ToArgb()){$b.SetPixel($x,$y,$blk);$n++}} } }
   Save $b $rest[1]; "blackened $n" }
 'swap' { $b=Load $rest[0]; $f=[Convert]::ToInt32($rest[2],16); $to=[System.Drawing.Color]::FromArgb([Convert]::ToInt32($rest[3],16)); $n=0
   for($y=0;$y -lt $b.Height;$y++){for($x=0;$x -lt $b.Width;$x++){ if($b.GetPixel($x,$y).ToArgb() -eq $f){$b.SetPixel($x,$y,$to);$n++} }}
   Save $b $rest[1]; "swapped $n" }
 'parts' { $b=Load $rest[0]; $W=$b.Width; $H=$b.Height; $lab=New-Object 'int[]' ($W*$H); $id=0; $list=@()
   for($s0=0;$s0 -lt $W*$H;$s0++){ if($lab[$s0] -ne 0 -or $b.GetPixel($s0%$W,[math]::Floor($s0/$W)).A -eq 0){continue}; $id++; $q=New-Object System.Collections.Generic.Queue[int]; $q.Enqueue($s0); $lab[$s0]=$id; $px=@()
     while($q.Count){ $i=$q.Dequeue(); $px+=$i; $x=$i%$W;$y=[math]::Floor($i/$W); foreach($o in @(@(1,0),@(-1,0),@(0,1),@(0,-1))){ $sx=$x+$o[0];$sy=$y+$o[1]; if($sx -lt 0 -or $sy -lt 0 -or $sx -ge $W -or $sy -ge $H){continue}; $j=$sy*$W+$sx; if($lab[$j] -eq 0 -and $b.GetPixel($sx,$sy).A -gt 0){$lab[$j]=$id;$q.Enqueue($j)} } }
     $list+=,@($id,$px) }
   $mx= if($rest.Count -gt 2){[int]$rest[2]}else{-1}; $del=0
   foreach($c in $list){ $xs=$c[1]|%{$_%$W}; $ys=$c[1]|%{[math]::Floor($_/$W)}; $m1=($xs|measure -Min -Max); $m2=($ys|measure -Min -Max)
     "part $($c[0]) px $($c[1].Count) x$($m1.Minimum)-$($m1.Maximum) y$($m2.Minimum)-$($m2.Maximum)"
     if($c[1].Count -le $mx){ foreach($i in $c[1]){ $b.SetPixel($i%$W,[math]::Floor($i/$W),[System.Drawing.Color]::Transparent) }; $del++ } }
   if($rest.Count -gt 1){ Save $b $rest[1]; "deleted $del (px <= $mx)" } }
 'pal' { $b=Load $rest[0]; $pals=$rest[2].Split(',') | % { [System.Drawing.Color]::FromArgb([Convert]::ToInt32($_,16)) }; $n=0
   for($y=0;$y -lt $b.Height;$y++){for($x=0;$x -lt $b.Width;$x++){ $c=$b.GetPixel($x,$y); if($c.A -eq 0){continue}; $best=$null;$bd=1e9
     foreach($p in $pals){ $dd=[math]::Pow($c.R-$p.R,2)*0.3+[math]::Pow($c.G-$p.G,2)*0.59+[math]::Pow($c.B-$p.B,2)*0.11; if($dd -lt $bd){$bd=$dd;$best=$p} }
     if($best.ToArgb() -ne $c.ToArgb()){$b.SetPixel($x,$y,$best);$n++} }}
   Save $b $rest[1]; "mapped $n" }
 'colors' { $b=Load $rest[0]; $h=@{}; for($y=0;$y -lt $b.Height;$y++){for($x=0;$x -lt $b.Width;$x++){$c=$b.GetPixel($x,$y); if($c.A -gt 0){$h[$c.ToArgb()]=1+$h[$c.ToArgb()]}}}
   "colors $($h.Count)"; if($rest.Count -gt 1){ $h.GetEnumerator() | Sort-Object Value -Descending | ForEach-Object { '{0:X8} {1}' -f $_.Key,$_.Value } } }
 default { "명령: info blank crop paste region solid diff flip mirror fist map edge swap colors" }
}
