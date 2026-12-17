# 직업 무기(도구)를 직접 그려 주먹에 붙이는 도구. 장면마다 같은 모양이 나온다.
# 사용:
#  & tool.ps1 put <src> <out> <무기> <각도> <gx> <gy> <mode> [skinsrc] [r] [tail] [frontv]
#     무기    : pickaxe·hammer(모양 계산, 각도 자유) 또는 weapons\<이름>.txt (3px 칸 그림, 각도 0/90/180/270)
#     각도    : 시계 방향, 0 = 손잡이 위·날 위쪽 (pickaxe), 칸 그림은 파일 머리말 기준. 음수 대신 330 같은 값
#     gx gy   : 256 그림에서 주먹(쥐는 곳) 좌표
#     mode    : front(앞에) / behind(빈 곳에만) / mixed(쥐는 곳에서 frontv 픽셀 안쪽만 앞, 나머지는 뒤)
#     skinsrc : 붙인 뒤 이 그림의 살색 픽셀을 주먹 둘레 r 안에 다시 덮음 (주먹이 손잡이를 쥔 모양)
#     tail    : 손잡이 꼬리 길이(쥐는 곳 아래, 픽셀). 기본 16. 두 손이면 44 정도로 두 주먹을 지나게
#  & tool.ps1 build <job.json> <workdir>
#     jobs\<직업>.json의 frames를 차례로 만든다 (src·out은 workdir 기준 파일 이름)
#  & tool.ps1 preview <무기> <각도들 쉼표> <out>   빈 그림에 각도별로 그려 모양 확인
param([string]$cmd, [Parameter(ValueFromRemainingArguments=$true)][string[]]$rest)
Add-Type -AssemblyName System.Drawing
$Here=Split-Path -Parent $MyInvocation.MyCommand.Path
function Full($p){ return [IO.Path]::GetFullPath($p) }
function Load($p){ $b0=[System.Drawing.Bitmap]::FromFile((Full $p)); $b=New-Object System.Drawing.Bitmap $b0; $b0.Dispose(); return $b }
function IsSkin($c){ return ($c.A -gt 0 -and $c.R -gt 170 -and $c.G -gt 110 -and $c.B -lt 170 -and $c.R -gt $c.B+40 -and $c.G -lt 225) }
$Pal=@{
 'B'=[System.Drawing.Color]::FromArgb(255,0,0,0);
 'L'=[System.Drawing.Color]::FromArgb(255,126,72,13);
 'D'=[System.Drawing.Color]::FromArgb(255,82,32,1);
 'H'=[System.Drawing.Color]::FromArgb(255,210,214,220);
 'M'=[System.Drawing.Color]::FromArgb(255,150,152,156);
 'N'=[System.Drawing.Color]::FromArgb(255,84,86,92);
 'Y'=[System.Drawing.Color]::FromArgb(255,242,194,48);
 'O'=[System.Drawing.Color]::FromArgb(255,214,146,36);
 'R'=[System.Drawing.Color]::FromArgb(255,150,90,20);
 'K'=[System.Drawing.Color]::FromArgb(255,60,34,10)
}
# ---- pickaxe: 모양 계산 (v = 손잡이 방향, u = 옆) ----
function PickShade($u,$v,$tailLen){
  $VH=50; $CY=18; $RO=40; $AMAX=62
  if([math]::Abs($u) -le 3.5 -and $v -ge -$tailLen -and $v -le $VH){ if($u -lt 0){ return 'L' } else { return 'D' } }
  if([math]::Abs($u) -le 6 -and $v -ge $VH-10 -and $v -le $VH+4){ return 'M' }
  $dv=$v-$CY; $r=[math]::Sqrt($u*$u+$dv*$dv); if($r -lt 1){ return $null }
  $th=[math]::Atan2($u,$dv)*180/[math]::PI
  if([math]::Abs($th) -le $AMAX){ $f=1-[math]::Abs($th)/$AMAX; $t=1.5+8.5*[math]::Pow($f,0.6); $ri=$RO-$t
    if($r -le $RO -and $r -ge $ri){ $k=($r-$ri)/$t; if($k -gt 0.66){ return 'H' } elseif($k -gt 0.28){ return 'M' } else { return 'N' } } }
  return $null }
function RenderPick($ang,$gx,$gy,$tailLen){
  $a=$ang*[math]::PI/180; $sa=[math]::Sin($a); $ca=[math]::Cos($a); $fill=@{}
  for($PY=[math]::Max(0,$gy-90);$PY -lt [math]::Min(256,$gy+90);$PY++){ for($PX=[math]::Max(0,$gx-90);$PX -lt [math]::Min(256,$gx+90);$PX++){
    $dx=$PX-$gx; $dy=$PY-$gy; $v=$dx*$sa-$dy*$ca; $u=$dx*$ca+$dy*$sa
    $k=PickShade $u $v $tailLen; if($k){ $fill["$PX,$PY"]=@($k,$v) } } }
  return (Outline $fill) }
# ---- hammer: 지질 망치 모양 계산 (각도 0 = 손잡이 위, +u 쪽 평평한 망치면, -u 쪽 뾰족한 끝) ----
function HammerShade($u,$v,$tailLen){
  $VH=34; $HV0=$VH-3; $HV1=$VH+9
  if([math]::Abs($u) -le 3.5 -and $v -ge -$tailLen -and $v -lt $HV0){ if($u -lt 0){ return 'L' } else { return 'D' } }
  if($v -ge $HV0 -and $v -le $HV1){ $c=($HV0+$HV1)/2; $hw=($HV1-$HV0)/2
    if($u -ge -6 -and $u -le 14){ if($u -ge 10){ return 'N' } elseif($v -gt $c+2){ return 'H' } elseif($v -lt $c-2){ return 'N' } else { return 'M' } }
    if($u -lt -6 -and $u -ge -22){ $t=($u+22)/16; $w=$hw*$t; if([math]::Abs($v-$c) -le $w+0.3){ if($v -gt $c){ return 'H' } else { return 'M' } } } }
  return $null }
function RenderHammer($ang,$gx,$gy,$tailLen){
  $a=$ang*[math]::PI/180; $sa=[math]::Sin($a); $ca=[math]::Cos($a); $fill=@{}
  for($PY=[math]::Max(0,$gy-80);$PY -lt [math]::Min(256,$gy+80);$PY++){ for($PX=[math]::Max(0,$gx-80);$PX -lt [math]::Min(256,$gx+80);$PX++){
    $dx=$PX-$gx; $dy=$PY-$gy; $v=$dx*$sa-$dy*$ca; $u=$dx*$ca+$dy*$sa
    $k=HammerShade $u $v $tailLen; if($k){ $fill["$PX,$PY"]=@($k,$v) } } }
  return (Outline $fill) }
# ---- rifle: 저격총 모양 계산 (각도 0 = 총구 오른쪽 수평, 시계 방향 = 총구가 아래로. 쥐는 곳 = 뒷손 손잡이) ----
#  v = 총구 쪽, w = 총 아래쪽. 개머리 v -46~-6, 몸통 -6~30, 나무 손잡이(앞손 v 34~58), 총열 30~98, 스코프 v 0~36 위쪽
function RifleShade($v,$w,$tailLen){
  if($v -ge -4 -and $v -le 40 -and $w -ge -18 -and $w -le -8){ if($v -le -2 -or $v -ge 37){ return 'H' }; if($w -le -16){ return 'H' } elseif($w -le -13){ return 'M' } else { return 'N' } }
  if((($v -ge 8 -and $v -le 12) -or ($v -ge 24 -and $v -le 28)) -and $w -gt -8 -and $w -lt -4){ return 'N' }
  if($v -ge 30 -and $v -le 98 -and $w -ge -3 -and $w -le 1){ if($v -ge 93){ return 'N' }; if($w -le -2){ return 'M' } else { return 'N' } }
  if($v -ge 32 -and $v -le 60 -and $w -gt 1 -and $w -le 6){ if($w -le 3){ return 'L' } else { return 'D' } }
  if($v -ge -6 -and $v -lt 32 -and $w -ge -4 -and $w -le 5){ if($w -le -2){ return 'M' } else { return 'N' } }
  if($v -ge -6 -and $v -le 4 -and $w -gt 5 -and $w -le 16 -and ($v - ($w-5)*0.4) -ge -8){ if($v -le -2){ return 'L' } else { return 'D' } }
  if($v -ge -46 -and $v -lt -6){ $lo=5+(-6-$v)*0.22; if($w -ge -4 -and $w -le $lo){ if($v -le -43){ return 'N' }; if($w -le -1){ return 'L' } else { return 'D' } } }
  return $null }
function RenderRifle($ang,$gx,$gy,$tailLen){
  $a=$ang*[math]::PI/180; $sa=[math]::Sin($a); $ca=[math]::Cos($a); $fill=@{}
  for($PY=[math]::Max(0,$gy-110);$PY -lt [math]::Min(256,$gy+110);$PY++){ for($PX=[math]::Max(0,$gx-110);$PX -lt [math]::Min(256,$gx+110);$PX++){
    $dx=$PX-$gx; $dy=$PY-$gy; $v=$dx*$ca+$dy*$sa; $w=-$dx*$sa+$dy*$ca
    $k=RifleShade ([math]::Round($v)) ([math]::Round($w)) $tailLen; if($k){ $fill["$PX,$PY"]=@($k,[math]::Abs($v)) } } }
  return (Outline $fill) }
# ---- 칸 그림: weapons\*.txt (첫 줄 'grip gx gy' 는 3px 확대 후 픽셀 좌표, 나머지는 칸 줄) ----
function RenderCells($file,$ang,$gx,$gy){
  $lines=Get-Content (Full $file) | ?{ $_.Trim() -ne '' -and -not $_.StartsWith('#') }
  $hd=$lines[0].Split(' '); $GXs=[int]$hd[1]; $GYs=[int]$hd[2]; $art=$lines[1..($lines.Count-1)]
  $rot=[int]$ang % 360; $fill=@{}
  for($r=0;$r -lt $art.Count;$r++){ for($c=0;$c -lt $art[$r].Length;$c++){ $ch=[string]$art[$r][$c]; if(-not $Pal.ContainsKey($ch)){continue}
    foreach($dy in 0,1,2){ foreach($dx in 0,1,2){ $sx=$c*3+$dx; $sy=$r*3+$dy; $rx=$sx-$GXs; $ry=$sy-$GYs
      switch($rot){ 0 {$ox=$rx;$oy=$ry} 90 {$ox=-$ry;$oy=$rx} 180 {$ox=-$rx;$oy=-$ry} 270 {$ox=$ry;$oy=-$rx} }
      $fill["$($gx+$ox),$($gy+$oy)"]=@($ch,(-$ry)) } } } }
  return $fill }
# ---- PNG 무기: weapons\<이름>.png (PixelLab 작은 그림, 1px 칸) + <이름>.grip ('grip x y scale s', 원본 픽셀 좌표) ----
#  각도 0 = 원본 그대로 세움, 시계 방향. 칸 단위로 최근접 회전 후 s배, 바깥에 검은 2px 더 두름 (바깥선 4px)
function RenderPng($name,$ang,$gx,$gy){
  $src=Load (Join-Path $Here "weapons\$name.png"); $hd=@(Get-Content (Join-Path $Here "weapons\$name.grip"))[0].Split(' ')
  $WX=[double]$hd[1]; $WY=[double]$hd[2]; $S=[int]$hd[4]
  $a=[double]$ang*[math]::PI/180; $sa=[math]::Sin($a); $ca=[math]::Cos($a); $fill=@{}; $R=[int]([math]::Max($src.Width,$src.Height)*$S*1.5)
  for($PY=$gy-$R;$PY -le $gy+$R;$PY++){ for($PX=$gx-$R;$PX -le $gx+$R;$PX++){
    $dx=($PX-$gx+0.5)/$S; $dy=($PY-$gy+0.5)/$S; $sx=[math]::Floor($dx*$ca+$dy*$sa+$WX); $sy=[math]::Floor(-$dx*$sa+$dy*$ca+$WY)
    if($sx -lt 0 -or $sy -lt 0 -or $sx -ge $src.Width -or $sy -ge $src.Height){continue}
    $c=$src.GetPixel($sx,$sy); if($c.A -lt 128){continue}
    $fill["$PX,$PY"]=@([System.Drawing.Color]::FromArgb(255,$c.R,$c.G,$c.B),($WY-$sy)) } }
  $out=@{}
  foreach($key in @($fill.Keys)){ $xy=$key.Split(','); $PX=[int]$xy[0]; $PY=[int]$xy[1]
    for($j=-2;$j -le 2;$j++){ for($i=-2;$i -le 2;$i++){ if([math]::Abs($i)+[math]::Abs($j) -gt 3){continue}; $nk="$($PX+$i),$($PY+$j)"; if(-not $fill.ContainsKey($nk) -and -not $out.ContainsKey($nk)){ $out[$nk]=@('B',$fill[$key][1]) } } } }
  foreach($k in $out.Keys){ $fill[$k]=$out[$k] }; return $fill }
function Outline($fill){ $out=@{}
  foreach($key in @($fill.Keys)){ $xy=$key.Split(','); $PX=[int]$xy[0]; $PY=[int]$xy[1]
    for($j=-3;$j -le 3;$j++){ for($i=-3;$i -le 3;$i++){ $nk="$($PX+$i),$($PY+$j)"; if(-not $fill.ContainsKey($nk) -and -not $out.ContainsKey($nk)){ $out[$nk]=@('B',$fill[$key][1]) } } } }
  foreach($k in $out.Keys){ $fill[$k]=$out[$k] }; return $fill }
function Put($src,$out,$weapon,$ang,$gx,$gy,$mode,$skinsrc,$rad,$tail,$frontv){
  $f=Load $src
  if($weapon -eq 'pickaxe'){ $fill=RenderPick ([double]$ang) $gx $gy $tail } elseif($weapon -eq 'rifle'){ $fill=RenderRifle ([double]$ang) $gx $gy $tail } elseif($weapon -eq 'hammer'){ $fill=RenderHammer ([double]$ang) $gx $gy $tail } elseif(Test-Path (Join-Path $Here "weapons\$weapon.png")){ $fill=RenderPng $weapon $ang $gx $gy } else { $fill=RenderCells (Join-Path $Here "weapons\$weapon.txt") $ang $gx $gy }
  foreach($key in $fill.Keys){ $xy=$key.Split(','); $PX=[int]$xy[0]; $PY=[int]$xy[1]; if($PX -lt 0 -or $PY -lt 0 -or $PX -ge 256 -or $PY -ge 256){continue}
    $v=$fill[$key][1]; $fr=($mode -eq 'front') -or ($mode -eq 'mixed' -and $v -lt $frontv)
    $col=$fill[$key][0]; if($col -is [string]){ $col=$Pal[$col] }
    if($fr -or $f.GetPixel($PX,$PY).A -eq 0){ $f.SetPixel($PX,$PY,$col) } }
  if($skinsrc){ $sk=Load $skinsrc
    for($PY=$gy-$rad;$PY -le $gy+$rad;$PY++){ for($PX=$gx-$rad;$PX -le $gx+$rad;$PX++){ if($PX -lt 0 -or $PY -lt 0 -or $PX -ge 256 -or $PY -ge 256){continue}
      $c=$sk.GetPixel($PX,$PY); if(IsSkin $c){ $f.SetPixel($PX,$PY,$c) } } } }
  $f.Save((Full $out),[System.Drawing.Imaging.ImageFormat]::Png) }
switch($cmd){
 'put' { $sk= if($rest.Count -gt 7 -and $rest[7]){$rest[7]}else{$null}; $rad= if($rest.Count -gt 8){[int]$rest[8]}else{14}
   $tail= if($rest.Count -gt 9){[int]$rest[9]}else{16}; $fv= if($rest.Count -gt 10){[int]$rest[10]}else{30}
   Put $rest[0] $rest[1] $rest[2] $rest[3] ([int]$rest[4]) ([int]$rest[5]) $rest[6] $sk $rad $tail $fv }
 'build' { $job=Get-Content (Full $rest[0]) -Raw -Encoding UTF8 | ConvertFrom-Json; $wd=$rest[1]
   foreach($fr in $job.frames){ if(-not $fr.angle -and $fr.angle -ne 0){ continue }
     $sk= if($fr.skin){ Join-Path $wd $fr.skin }else{ $null }
     $rad= if($fr.r){[int]$fr.r}else{14}; $tail= if($fr.tail){[int]$fr.tail}else{16}; $fv= if($fr.frontv){[int]$fr.frontv}else{30}
     Put (Join-Path $wd $fr.src) (Join-Path $wd $fr.out) $job.weapon $fr.angle ([int]$fr.grip[0]) ([int]$fr.grip[1]) $fr.mode $sk $rad $tail $fv
     "$($fr.name) -> $($fr.out)" } }
 'preview' { $angs=$rest[1].Split(','); $o=New-Object System.Drawing.Bitmap 256,256,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb); $tmp=Join-Path $env:TEMP 'tool_preview.png'
   $o.Save($tmp); $i=0
   foreach($an in $angs){ $gx=50+$i*80; Put $tmp $tmp $rest[0] $an $gx 170 'front' $null 14 16 30; $i++ }
   Copy-Item $tmp (Full $rest[2]) -Force; "preview -> $($rest[2])" }
 default { "명령: put build preview" }
}
