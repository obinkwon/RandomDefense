# 마술사 '링 연결 마술' 이펙트 4장 만들기 (128x128, 몸 앞 fx_magician_link_N + 몸 뒤 fx_magician_link_back_N)
# 사용: & rings.ps1 <출력폴더>
#   링 모양은 PixelLab으로 만든 경호원 고리(fx_bodyguard_guard_2, 80x35)를 은색으로 바꾼 것.
#   기울기는 세로줄을 밀어서(shear) 만들고, 검은 테두리 2px는 다시 두른다.
param([Parameter(Mandatory=$true)][string]$out)
$Root=(Resolve-Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..\..\..\..')).Path
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Collections.Generic;
public class R { public double cx,cy,sl; public int cut; public R(double x,double y,double s,int c){cx=x;cy=y;sl=s;cut=c;} }
public static class Rings {
  const int N=128;
  static Dictionary<int,Color> pal=new Dictionary<int,Color>{
    {0xFFFBE8,Color.FromArgb(255,247,249,252)},{0xFFE98A,Color.FromArgb(255,214,219,226)},{0xF8C838,Color.FromArgb(255,176,183,193)},
    {0xE0961E,Color.FromArgb(255,136,143,155)},{0x9A5A10,Color.FromArgb(255,84,90,102)}};
  static Color K=Color.FromArgb(255,1,0,0);
  // 앞(half=1)은 타원 아래쪽, 뒤(half=0)는 위쪽
  // 링 가운데 줄(타원)에서 가장 가까운 각도. 조각을 링에 직각으로 끊어 끝이 뾰족해지지 않게 한다
  static double Near(double u,double v){ double best=1e9; int bt=0; for(int t=0;t<360;t++){ double a=t*Math.PI/180,dx=u-36*Math.Cos(a),dy=v-14*Math.Sin(a),d=dx*dx+dy*dy; if(d<best){best=d;bt=t;} } return bt; }
  static void Draw(Bitmap src,Color[,] dst,R r,int half,Func<int,int,bool> keep){
    var f=new Color[N,N];
    for(int y=49;y<=81;y++) for(int x=24;x<=103;x++){ var c=src.GetPixel(x,y); Color m;
      if(c.A==0||!pal.TryGetValue(c.ToArgb()&0xFFFFFF,out m)) continue;
      double u=x-63.5,v=y-64;
      if(r.cut>0){ if((Near(u,v)+r.cut)%120>30) continue; }
      int X=(int)Math.Floor(u+r.cx+0.5),Y=(int)Math.Floor(v+r.cy+u*r.sl+0.5);
      if(X>=0&&Y>=0&&X<N&&Y<N) f[X,Y]=m; }
    for(int y=0;y<N;y++) for(int x=0;x<N;x++){ if(!keep(x,y)) continue; double hv=y-r.cy-(x-r.cx)*r.sl; if((hv>=0?1:0)!=half) continue;
      if(f[x,y].A>0){ dst[x,y]=f[x,y]; continue; }
      bool e=false; for(int j=-2;j<=2&&!e;j++) for(int i=-2;i<=2;i++){ if(i*i+j*j>5) continue; int a=x+i,b=y+j; if(a>=0&&b>=0&&a<N&&b<N&&f[a,b].A>0){e=true;break;} }
      if(e) dst[x,y]=K; } }
  static Bitmap Bmp(Color[,] d){ var b=new Bitmap(N,N); for(int y=0;y<N;y++) for(int x=0;x<N;x++) if(d[x,y].A>0) b.SetPixel(x,y,d[x,y]); return b; }
  public static void Make(string srcPath,string outDir){
    using(var src=new Bitmap(srcPath)){
      var F=new R[][]{
        new[]{ new R(64,64,0,0) },
        new[]{ new R(64,44,-0.15,0), new R(64,64,0,0), new R(64,82,0.15,0) },
        new[]{ new R(61,62,-0.38,0), new R(64,67,0,0), new R(67,62,0.38,0) },
        new[]{ new R(60,52,-0.38,20), new R(68,78,0.38,75) } };
      for(int k=0;k<4;k++) for(int half=0;half<2;half++){
        var d=new Color[N,N]; var L=F[k];
        for(int i=0;i<L.Length;i++) Draw(src,d,L[i],half,(x,y)=>true);
        // 왼쪽 절반은 순서를 뒤집어, 왼쪽에서는 위 링이, 오른쪽에서는 아래 링이 앞으로 와 서로 걸려 보이게
        for(int i=L.Length-1;i>=0;i--) Draw(src,d,L[i],half,(x,y)=>x<64);
        using(var b=Bmp(d)) b.Save(System.IO.Path.Combine(outDir,"fx_magician_link_"+(half==0?"back_":"")+(k+1)+".png")); } } }
}
'@
[Rings]::Make((Join-Path $Root 'Design\Preview\assets\effects\fx_bodyguard_guard_2.png'), $out)
