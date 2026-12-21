# 도박사 올인 이펙트 3종(동전·돈다발·돈주머니) 32x32 4장씩: PixelLab 조각(weapons\allin_coin·cash·bag·bag_small·bill.png)을 옮기고 겹쳐서 만든다.
# 사용: allin.ps1 <scripts\weapons> <출력폴더>   (좌표는 아래 표에서 고침. 색은 이펙트마다 검정 포함 16색 이하, 검정은 #010000)
param([string]$src,[string]$out)
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Collections.Generic; using System.Drawing;
public class AI1 {
 public static Color K=Color.FromArgb(255,1,0,0);
 public static Bitmap Load(string p){ using(var a=new Bitmap(p)){ var b=new Bitmap(a.Width,a.Height); for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++){var c=a.GetPixel(x,y); if(c.A>=128) b.SetPixel(x,y,c.R+c.G+c.B<60?K:Color.FromArgb(255,c));} return Trim(b);} }
 public static Bitmap Trim(Bitmap b){ int x0=99,y0=99,x1=-1,y1=-1; for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A>0){x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);} return b.Clone(new Rectangle(x0,y0,x1-x0+1,y1-y0+1),b.PixelFormat); }
 static int L(Color c){return c.R*3+c.G*6+c.B;}
 static bool Bl(Color c){return c.R+c.G+c.B<4;}
 // 밝기 순서로 다른 그림의 색에 맞춤
 public static void Match(Bitmap b,Bitmap r){ var pal=new List<Color>(); for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){var c=r.GetPixel(x,y); if(c.A>0&&!Bl(c)&&Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B))>30)pal.Add(c);} pal.Sort((p,q)=>L(p)-L(q));
  var own=new List<Color>(); for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){var c=b.GetPixel(x,y); if(c.A>0&&!Bl(c))own.Add(c);} own.Sort((p,q)=>L(p)-L(q));
  for(int y=0;y<b.Height;y++)for(int x=0;x<b.Width;x++){var c=b.GetPixel(x,y); if(c.A==0||Bl(c))continue; int i=own.FindLastIndex(o=>o.ToArgb()==c.ToArgb())+own.FindIndex(o=>o.ToArgb()==c.ToArgb()); b.SetPixel(x,y,pal[Math.Min(pal.Count-1,(int)((long)i*pal.Count/(2*own.Count)))]);} }
 // 동전이 도는 모습: 가로만 줄이고(안쪽 색을 최근접으로) 검은 선 다시 두름
 public static Bitmap Turn(Bitmap b,int w){ var r=new Bitmap(w+2,b.Height); int iw=b.Width-2; for(int y=1;y<b.Height-1;y++){ int l=99,h=-1; for(int x=0;x<b.Width;x++)if(b.GetPixel(x,y).A>0&&!Bl(b.GetPixel(x,y))){l=Math.Min(l,x);h=Math.Max(h,x);} if(h<0)continue; int n=Math.Max(1,(int)Math.Round((h-l+1)*(double)w/iw)); if((n&1)!=(w&1))n++; n=Math.Min(n,w); int s=1+(w-n)/2; for(int i=0;i<n;i++)r.SetPixel(s+i,y,b.GetPixel(l+(int)((i+0.5)*(h-l+1)/n),y)); } return Line(r); }
 public static Bitmap Line(Bitmap r){ var o=(Bitmap)r.Clone(); for(int y=0;y<r.Height;y++)for(int x=0;x<r.Width;x++){ if(r.GetPixel(x,y).A>0)continue; for(int d=0;d<4;d++){int X=x+(d==0?1:d==1?-1:0),Y=y+(d==2?1:d==3?-1:0); if(X>=0&&Y>=0&&X<r.Width&&Y<r.Height&&r.GetPixel(X,Y).A>0){o.SetPixel(x,y,K);break;}} } return o; }
 public static Bitmap Text(string s,Dictionary<char,Color> m){ var q=s.Split('/'); var b=new Bitmap(q[0].Length+2,q.Length+2); for(int y=0;y<q.Length;y++)for(int x=0;x<q[y].Length;x++)if(q[y][x]!='.')b.SetPixel(x+1,y+1,m[q[y][x]]); return Line(b); }
 public static Bitmap Flip(Bitmap b){var r=(Bitmap)b.Clone(); r.RotateFlip(RotateFlipType.RotateNoneFlipX); return r;}
 public static void Put(Bitmap d,Bitmap s,int cx,int bottom){ int l=cx-s.Width/2,t=bottom-s.Height+1; for(int y=0;y<s.Height;y++)for(int x=0;x<s.Width;x++){var c=s.GetPixel(x,y); int X=l+x,Y=t+y; if(c.A>0){ if(X<0||Y<0||X>31||Y>31)Console.WriteLine("OUT "+X+","+Y); else d.SetPixel(X,Y,c);} } }
 public static int Reduce(Bitmap[] f,int max){ for(;;){ var n=new Dictionary<int,int>(); foreach(var b in f)for(int y=0;y<32;y++)for(int x=0;x<32;x++){var c=b.GetPixel(x,y); if(c.A>0){int k=c.ToArgb(); n[k]=n.ContainsKey(k)?n[k]+1:1;}} if(n.Count<=max)return n.Count;
   var ks=new List<int>(n.Keys); double best=1e18; int from=0,to=0; foreach(int a in ks)foreach(int c in ks){ if(a==c||n[a]>n[c])continue; var p=Color.FromArgb(a);var q=Color.FromArgb(c); if(Bl(p)||Bl(q))continue; double e=(p.R-q.R)*(p.R-q.R)*3+(p.G-q.G)*(p.G-q.G)*4+(p.B-q.B)*(p.B-q.B)*2; e*=Math.Sqrt(n[a]); if(e<best){best=e;from=a;to=c;} }
   foreach(var b in f)for(int y=0;y<32;y++)for(int x=0;x<32;x++)if(b.GetPixel(x,y).ToArgb()==from)b.SetPixel(x,y,Color.FromArgb(to)); } }
}
"@
$c=[AI1]::Load("$src\allin_coin.png"); $k=[AI1]::Load("$src\allin_cash.png"); $b=[AI1]::Load("$src\allin_bag.png"); $s=[AI1]::Load("$src\allin_bag_small.png"); $n=[AI1]::Load("$src\allin_bill.png")
[AI1]::Match($n,$k)
$m=New-Object 'Collections.Generic.Dictionary[char,Drawing.Color]'
$m['w']=[Drawing.Color]::FromArgb(255,255,232,150); $m['y']=[Drawing.Color]::FromArgb(255,250,194,60); $m['o']=[Drawing.Color]::FromArgb(255,205,126,24)
$m['l']=[Drawing.Color]::FromArgb(255,140,230,120); $m['g']=[Drawing.Color]::FromArgb(255,62,150,72); $m['d']=[Drawing.Color]::FromArgb(255,34,98,66)
$c4=[AI1]::Text('.wy./wyyo/yyyo/.oo.',$m); $c3=[AI1]::Text('wy/yo',$m); $bl=[AI1]::Text('lggggg/gglldg/gddddd',$m); $bs=[AI1]::Text('lggg/gddd',$m)
function F{ New-Object Drawing.Bitmap 32,32 }
function Rays($f,$list){ foreach($r in $list){ $f.SetPixel($r[0],$r[1],$m[[char]$r[2]]) } }
# 동전(1배): 모로 선 동전 -> 반쯤 돈 동전 -> 앞면 + 짧은 빛살 -> 작은 금 조각
$A=(F),(F),(F),(F)
[AI1]::Put($A[0],[AI1]::Turn($c,3),16,30); [AI1]::Put($A[1],[AI1]::Turn($c,8),16,26); [AI1]::Put($A[2],$c,16,23)
Rays $A[2] @(@(16,4,'y'),@(16,5,'y'),@(16,3,'w'),@(16,2,'w'),@(5,8,'w'),@(6,9,'y'),@(7,10,'y'),@(27,8,'w'),@(26,9,'y'),@(25,10,'y'),@(3,16,'w'),@(4,16,'y'),@(5,16,'y'),@(28,16,'w'),@(27,16,'y'),@(26,16,'y'),@(5,24,'w'),@(6,23,'y'),@(7,22,'y'),@(27,24,'w'),@(26,23,'y'),@(25,22,'y'))
foreach($p in @(16,6),@(5,12),@(27,12),@(8,24),@(24,24)){ [AI1]::Put($A[3],$c3,$p[0],$p[1]) }
# 돈다발(2배): 지폐 한 장 -> 돈다발 -> 지폐가 양옆으로 튀어 오름 -> 작은 지폐 조각
$B2=(F),(F),(F),(F); $nf=[AI1]::Flip($n)
[AI1]::Put($B2[0],$n,16,28); [AI1]::Put($B2[1],$k,16,29)
[AI1]::Put($B2[2],$nf,7,15); [AI1]::Put($B2[2],$n,25,15); [AI1]::Put($B2[2],$bl,16,6); [AI1]::Put($B2[2],$k,16,30)
[AI1]::Put($B2[3],$bl,16,6); [AI1]::Put($B2[3],[AI1]::Flip($bl),5,12); [AI1]::Put($B2[3],$bl,27,12); [AI1]::Put($B2[3],$bs,9,22); [AI1]::Put($B2[3],[AI1]::Flip($bs),23,22)
# 돈주머니(3배): 작은 주머니 -> 불룩한 주머니 -> 동전이 솟구침 -> 동전이 사방으로
$C2=(F),(F),(F),(F); [AI1]::Match($s,$b)
[AI1]::Put($C2[0],$s,16,30); [AI1]::Put($C2[1],$b,16,30)
foreach($p in @(16,6),@(9,9),@(23,9)){ [AI1]::Put($C2[2],$c4,$p[0],$p[1]) }; foreach($p in @(4,15),@(28,15)){ [AI1]::Put($C2[2],$c4,$p[0],$p[1]) }; [AI1]::Put($C2[2],$b,16,31)
foreach($p in @(16,5),@(6,9),@(26,9),@(3,20),@(29,20),@(10,25),@(22,25)){ [AI1]::Put($C2[3],$c3,$p[0],$p[1]) }
$sets=@{coin=$A;cash=$B2;bag=$C2}; foreach($t in $sets.Keys){ $q=[AI1]::Reduce([Drawing.Bitmap[]]$sets[$t],16); for($i=0;$i -lt 4;$i++){ $sets[$t][$i].Save("$out\fx_gambler_allin_${t}_$($i+1).png",[Drawing.Imaging.ImageFormat]::Png) }; "$t colors=$q" }
