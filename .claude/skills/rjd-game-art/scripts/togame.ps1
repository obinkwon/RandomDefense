# 미리보기 256(보스 384) 그림(직업은 대기 1장 + 공격 6장, 적은 5장)을 게임용으로: 절반(2px 칸 → 1px, 최근접), 몸 가운데(캔버스 가운데, 256이면 x=128) 기준 좌우 같게 자르고,
# 위 2px·발 아래 4px 여백, .meta의 spritePivot y = 4/높이. 대기는 따로, 공격 1~6(이동 1~4)은 같은 영역으로 자른다.
# 사용: & togame.ps1 <직업id>          (Design\Preview\assets\units\unit_<id>_6f_idle·1~6.png → Assets\Art\Sprites\Units\<id>_idle·attack1~6.png)
#       & togame.ps1 <적id> -enemy     (Design\Preview\assets\units\enemy_<id>_*.png → Assets\Art\Sprites\Enemy\<id>_*.png, move1~4)
# .meta가 없으면 같은 폴더의 다른 .meta를 본떠 새 GUID로 만든다 (만든 GUID를 출력).
param([Parameter(Mandatory=$true)][string]$job, [switch]$enemy)
Add-Type -AssemblyName System.Drawing
$Root=(Resolve-Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\..\..\..')).Path
$Src=Join-Path $Root 'Design\Preview\assets\units'
if($enemy){ $Dst=Join-Path $Root 'Assets\Art\Sprites\Enemy'; $Pre="enemy_${job}_"; $Sets=@(@('idle'),@('move1','move2','move3','move4')) }
else { $Dst=Join-Path $Root 'Assets\Art\Sprites\Units'; $Pre="unit_${job}_6f_"; $Sets=@(@('idle'),@('attack1','attack2','attack3','attack4','attack5','attack6')) }
function Load($p){ $b0=[System.Drawing.Bitmap]::FromFile($p); $b=New-Object System.Drawing.Bitmap $b0; $b0.Dispose(); return $b }
function Convert-Set($names){
  $bs=@{}; $reach=0; $top=999; $feet=0
  foreach($n in $names){ $b=Load (Join-Path $Src ($Pre+($n -replace '^attack','')+'.png')); $bs[$n]=$b; $S=$b.Width; $C=$S/2
    for($y=0;$y -lt $S;$y++){ for($x=0;$x -lt $S;$x++){ if($b.GetPixel($x,$y).A -gt 0){
      $r=[math]::Max($C-1-$x,$x-$C); if($r -gt $reach){$reach=$r}; if($y -lt $top){$top=$y}; if($y -gt $feet){$feet=$y} } } } }
  $hw=[math]::Ceiling(($reach+1)/2)+2; $L=$C-2*$hw; $T=$top-4; if($T % 2){ $T-- }
  $h=[int](($feet+1-$T)/2)+4; $w=2*$hw
  foreach($n in $names){ $b=$bs[$n]; $o=New-Object System.Drawing.Bitmap $w,$h,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    for($j=0;$j -lt $h;$j++){ for($i=0;$i -lt $w;$i++){ $sx=$L+2*$i; $sy=$T+2*$j
      if($sx -ge 0 -and $sy -ge 0 -and $sx -lt $S -and $sy -lt $S){ $o.SetPixel($i,$j,$b.GetPixel($sx,$sy)) } } }
    $out=Join-Path $Dst "${job}_$n.png"; $o.Save($out,[System.Drawing.Imaging.ImageFormat]::Png)
    $meta="$out.meta"; $py=[math]::Round(4/$h,4); $note=""
    if(-not (Test-Path $meta)){
      $tpl=Get-ChildItem $Dst -Filter '*.png.meta' | Where-Object { $_.FullName -ne $meta } | Select-Object -First 1
      $mt=[IO.File]::ReadAllText($tpl.FullName); $g=[guid]::NewGuid().ToString('N')
      $mt=[regex]::Replace($mt,'guid: [0-9a-f]{32}',"guid: $g"); [IO.File]::WriteAllText($meta,$mt); $note=" new guid $g" }
    $mt=[IO.File]::ReadAllText($meta); $mt=[regex]::Replace($mt,'spritePivot: \{x: [^,]+, y: [^}]+\}',"spritePivot: {x: 0.5, y: $py}"); [IO.File]::WriteAllText($meta,$mt)
    "$n ${w}x$h pivotY $py$note" } }
foreach($s in $Sets){ Convert-Set $s }
