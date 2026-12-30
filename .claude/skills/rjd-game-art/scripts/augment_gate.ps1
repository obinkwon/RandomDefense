# 증강 카드 차원문 틀 3장 (실버·골드·프리즘). 사용: & augment_gate.ps1 <원본 회색 틀 png> <출력폴더> [확인 시트 png]
# 회색 원본을 검정 + 6단계로 나눠 등급 색으로 바꾼다. 프리즘은 여섯 색이 비스듬히 흐르고 색 사이에 중간색이 한 단계씩 있다 (보라는 균열 색이라 안 씀).
# 프리즘 색 배치 -layout: diag(왼쪽 위 → 오른쪽 아래로 비스듬한 띠), ring(시계 방향, 돌마다 한 색)
param([string]$src,[string]$out,[string]$sheet,[string]$layout='diag')
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Collections.Generic; using System.Drawing;
public static class AugGate {
  // 보석 4개의 가운데 (112x160 그림 기준)
  static readonly int[,] Gem = { {55,15}, {12,78}, {99,78}, {55,142} };
  static bool InGem(int x,int y){ for(int i=0;i<4;i++) if(Math.Abs(x-Gem[i,0])+Math.Abs(y-Gem[i,1])<=9) return true; return false; }
  static Color[] Ramp(string s){ var p=s.Split(','); var r=new Color[p.Length]; for(int i=0;i<p.Length;i++) r[i]=ColorTranslator.FromHtml("#"+p[i]); return r; }
  public static int Stones; public static string Layout="ring";
  static int Pick(double x,double y,int n){ double v; if(Layout=="diag") v=0.5+0.52*(0.6*(x-55.5)/48.0+0.8*(y-78.5)/68.0); else { v=Math.Atan2((x-55.5)/48.0,-(y-78.5)/68.0)/(2*Math.PI); if(v<0) v+=1; } return Math.Max(0,Math.Min(n-1,(int)(v*n))); }
  public static Bitmap Make(Bitmap b, string[] ramps, string gemRamp){
    int W=b.Width,H=b.Height; var lv=new int[W,H]; // -2 투명, -1 검정, 0~5 단계
    for(int y=0;y<H;y++) for(int x=0;x<W;x++){
      int sx=x; if(Math.Abs(x-99)+Math.Abs(y-78)<=9) sx=x-87; // 오른쪽 보석은 왼쪽 보석과 같게
      var c=b.GetPixel(sx,y); int l=(c.R+c.G+c.B)/3;
      lv[x,y]= c.A==0?-2 : l<34?-1 : l<66?0 : l<102?1 : l<142?2 : l<181?3 : l<222?4 : 5;
      if(InGem(x,y) && lv[x,y]>=0 && lv[x,y]<5) lv[x,y]++;
    }
    // 돌마다 이어진 조각 → 가운데 각도로 색 고르기
    var id=new int[W,H]; var pick=new List<int>(); pick.Add(0); Stones=0;
    for(int y=0;y<H;y++) for(int x=0;x<W;x++){
      if(lv[x,y]<0||id[x,y]!=0||InGem(x,y)) continue;
      int n=pick.Count; long mx=0,my=0; int cnt=0; var q=new Queue<Point>(); q.Enqueue(new Point(x,y)); id[x,y]=n;
      while(q.Count>0){ var p=q.Dequeue(); mx+=p.X; my+=p.Y; cnt++;
        for(int k=0;k<4;k++){ int a=p.X+(k==0?1:k==1?-1:0), d=p.Y+(k==2?1:k==3?-1:0);
          if(a<0||d<0||a>=W||d>=H||lv[a,d]<0||id[a,d]!=0||InGem(a,d)) continue; id[a,d]=n; q.Enqueue(new Point(a,d)); } }
      pick.Add(Pick((double)mx/cnt,(double)my/cnt,ramps.Length)); if(cnt>40) Stones++;
    }
    var rs=new Color[ramps.Length][]; for(int i=0;i<ramps.Length;i++) rs[i]=Ramp(ramps[i]); var gr=Ramp(gemRamp);
    var o=new Bitmap(W,H,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
    for(int y=0;y<H;y++) for(int x=0;x<W;x++){ int l=lv[x,y]; if(l==-2) continue;
      o.SetPixel(x,y, l==-1?Color.FromArgb(255,1,0,0) : InGem(x,y)?gr[l] : rs[Layout=="diag"?Pick(x,y,ramps.Length):pick[id[x,y]]][l]); }
    return o;
  }
}
'@
$b=New-Object System.Drawing.Bitmap $src
$silver='2F3440,565E6C,8790A0,B4BCC8,D8DEE6,F8FCFF'
$gold='4A2A0E,8A5416,C07F1E,EDB42E,FBD964,FFF6C4'
$prism=@('5A1638,9C2C62,D84E8C,FF86B4,FFB8D4,FFF0F6',  # 분홍
         '5A2A0C,9C5416,DC8A2A,FFBE58,FFDC94,FFF8E0',  # 주황빛 금색
         '4A4A0C,80841C,B8BE34,E6EA6C,F4F6A4,FEFFE4',  # 노랑
         '0E4430,1C7C54,34B47C,74E4AC,ACF4CC,ECFFF4',  # 민트
         '0C3C54,1A6E94,30A8D0,74DCF4,B0F0FC,F0FEFF',  # 하늘
         '1C2A6A,3450A8,5880DC,90B4FC,BCD4FF,F2F8FF')  # 파랑
if($layout -eq 'diag'){ $p2=@(); for($i=0;$i -lt $prism.Count;$i++){ $p2+=$prism[$i]; if($i -lt $prism.Count-1){ $x1=$prism[$i].Split(','); $x2=$prism[$i+1].Split(','); $p2+=((0..5 | % { $q=$_; -join (0,2,4 | % { '{0:X2}' -f [int](([Convert]::ToInt32($x1[$q].Substring($_,2),16)+[Convert]::ToInt32($x2[$q].Substring($_,2),16))/2) }) }) -join ',') } }; $prism=$p2 }
$set=[ordered]@{ silver=@(@($silver),$silver); gold=@(@($gold),$gold); prism=@($prism,$silver) }
$made=@(); [AugGate]::Layout=$layout
foreach($k in $set.Keys){ $m=[AugGate]::Make($b,[string[]]$set[$k][0],$set[$k][1]); $m.Save((Join-Path $out "ui_augment_gate_$k.png")); $made+=$m; "$k stones=$([AugGate]::Stones)" }
if($sheet){ $t=New-Object System.Drawing.Bitmap 1050,480; $g=[System.Drawing.Graphics]::FromImage($t); $g.InterpolationMode='NearestNeighbor'; $g.PixelOffsetMode='Half'
  $g.Clear([System.Drawing.Color]::FromArgb(94,154,58)); for($n=0;$n -lt 3;$n++){ $g.DrawImage($made[$n],(7+350*$n),0,336,480) }; $g.Dispose(); $t.Save($sheet) }
$b.Dispose()
