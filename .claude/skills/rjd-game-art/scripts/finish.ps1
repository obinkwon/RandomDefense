# 직업 그림 마무리: 미리보기 assets에 저장 + _left 반전 + 얼굴 + 검사 + 확인 시트 한 장
# 사용: & finish.ps1 <직업id> <workdir> idle=<파일> attack1=<파일> ... [-sheet <out.png>] [-noface]
#   파일은 workdir 기준. 주어진 장면만 저장한다 (예: attack2만 고쳤으면 attack2=... 하나만).
#   검사: 반투명 픽셀 0, 발바닥 y=229. 어긋나면 WARN 줄을 출력한다.
#   얼굴: idle이 주어졌고 -noface가 없으면 256 그림 (80,66) 96×96을 절반으로 줄여 _face.png (48×48)
#   시트: 저장한 장면들을 한 줄로 이어 붙인 확인용 그림 (Read로 한 번만 보면 됨)
param([Parameter(Mandatory=$true)][string]$job, [Parameter(Mandatory=$true)][string]$work, [Parameter(ValueFromRemainingArguments=$true)][string[]]$items)
Add-Type -AssemblyName System.Drawing
$Root=(Resolve-Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\..\..\..')).Path
$Units=Join-Path $Root 'Design\Preview\assets\units'
$sheet=$null; $noface=$false; $frames=[ordered]@{}
for($i=0;$i -lt $items.Count;$i++){ $it=$items[$i]
  if($it -eq '-sheet'){ $sheet=$items[$i+1]; $i++; continue }
  if($it -eq '-noface'){ $noface=$true; continue }
  $kv=$it.Split('=',2); $frames[$kv[0]]=Join-Path $work $kv[1] }
foreach($k in $frames.Keys){
  $dst=Join-Path $Units "unit_${job}_$k.png"; Copy-Item $frames[$k] $dst -Force
  $b0=[System.Drawing.Bitmap]::FromFile($dst); $b=New-Object System.Drawing.Bitmap $b0; $b0.Dispose()
  $semi=0; $bot=-1; for($y=0;$y -lt $b.Height;$y++){for($x=0;$x -lt $b.Width;$x++){$a=$b.GetPixel($x,$y).A; if($a -gt 0){ if($a -lt 255){$semi++}; $bot=$y }}}
  $flag= if($semi -ne 0 -or $bot -ne 229){'WARN'}else{'ok'}
  "$flag $k semi=$semi bottom=$bot"
  $b.RotateFlip([System.Drawing.RotateFlipType]::RotateNoneFlipX); $b.Save((Join-Path $Units "unit_${job}_${k}_left.png"),[System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose() }
if($frames.Contains('idle') -and -not $noface){
  $b=[System.Drawing.Bitmap]::FromFile((Join-Path $Units "unit_${job}_idle.png")); $f=New-Object System.Drawing.Bitmap 48,48,([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  for($y=0;$y -lt 48;$y++){for($x=0;$x -lt 48;$x++){ $f.SetPixel($x,$y,$b.GetPixel(80+$x*2,66+$y*2)) }}; $b.Dispose()
  $f.Save((Join-Path $Units "unit_${job}_face.png"),[System.Drawing.Imaging.ImageFormat]::Png); "ok face" }
if($sheet){
  $names=@('idle','attack1','attack2','attack3','attack4') | ?{ Test-Path (Join-Path $Units "unit_${job}_$_.png") }
  $o=New-Object System.Drawing.Bitmap (256*$names.Count),256; $g=[System.Drawing.Graphics]::FromImage($o); $g.Clear([System.Drawing.Color]::FromArgb(255,200,225,200)); $g.InterpolationMode='NearestNeighbor'
  $i=0; foreach($n in $names){ $im=[System.Drawing.Bitmap]::FromFile((Join-Path $Units "unit_${job}_$n.png")); $g.DrawImage($im,$i*256,0,256,256); $im.Dispose(); $i++ }
  $o.Save([IO.Path]::GetFullPath($sheet),[System.Drawing.Imaging.ImageFormat]::Png); "sheet -> $sheet ($($names -join ', '))" }
