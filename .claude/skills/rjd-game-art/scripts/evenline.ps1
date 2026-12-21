# 바깥 테두리를 최소 px 두께로 맞춤: 색 있는(검정 아닌) 픽셀에서 px 안쪽의 투명 칸만 검정으로 채운다. 이미 px 이상인 곳은 그대로.
# 사용: evenline.ps1 <src> <out> [px=4] [ymax=229]   (발바닥 ymax 아래로는 안 늘림). thick은 2px씩 더해 3px인 곳이 5px가 되므로, 두께가 섞인 그림은 이것을 쓴다.
param($src,$out,[int]$px=4,[int]$ymax=229)
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System.Drawing;
public static class EvenLine{ public static int Run(string s,string o,int px,int ymax){ Bitmap a=new Bitmap(s),b=new Bitmap(a); a.Dispose(); var r=(Bitmap)b.Clone(); int n=0,lim=px*px+2;
 for(int y=0;y<b.Height&&y<=ymax;y++)for(int x=0;x<b.Width;x++){ if(b.GetPixel(x,y).A!=0)continue; bool hit=false;
  for(int j=-px;j<=px&&!hit;j++)for(int i=-px;i<=px;i++){ if(i*i+j*j>lim)continue; int X=x+i,Y=y+j; if(X<0||Y<0||X>=b.Width||Y>=b.Height)continue; var c=b.GetPixel(X,Y); if(c.A>0&&c.R+c.G+c.B>=75){hit=true;break;} }
  if(hit){r.SetPixel(x,y,Color.FromArgb(255,1,0,0));n++;} }
 b.Dispose(); r.Save(o); r.Dispose(); return n; } }
"@
"filled $([EvenLine]::Run($src,$out,$px,$ymax)) px -> $out"
