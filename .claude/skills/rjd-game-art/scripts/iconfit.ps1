# 아이콘 맞춤: 32x32 가운데에 놓고, 가장 비슷한 색끼리 합쳐 정한 색 수 이하로 줄인다. 거의 검은 색은 #010000.
# 사용: & iconfit.ps1 <원본 png> <출력 png> [색 수, 기본 12]
param([string]$src,[string]$out,[int]$max=12)
Add-Type -AssemblyName System.Drawing
if(-not ('IconFit' -as [type])){ Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Collections.Generic; using System.Drawing;
public static class IconFit {
  public static Bitmap Run(Bitmap b,int max){
    int W=b.Width,H=b.Height,x0=W,y0=H,x1=-1,y1=-1; var cnt=new Dictionary<int,int>(); var px=new int[W,H];
    for(int y=0;y<H;y++) for(int x=0;x<W;x++){ var c=b.GetPixel(x,y); if(c.A<128) continue;
      if(c.R<30&&c.G<30&&c.B<30) c=Color.FromArgb(255,1,0,0); int v=Color.FromArgb(255,c.R,c.G,c.B).ToArgb(); px[x,y]=v;
      cnt[v]=cnt.ContainsKey(v)?cnt[v]+1:1; x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y); }
    int black=Color.FromArgb(255,1,0,0).ToArgb(); var map=new Dictionary<int,int>(); foreach(int k in cnt.Keys) map[k]=k;
    while(cnt.Count>max){ double best=1e18; int from=0,to=0; var ks=new List<int>(cnt.Keys);
      for(int i=0;i<ks.Count;i++) for(int j=0;j<ks.Count;j++){ if(i==j||ks[i]==black||ks[j]==black) continue; if(cnt[ks[i]]>cnt[ks[j]]) continue;
        Color a=Color.FromArgb(ks[i]),c=Color.FromArgb(ks[j]); double d=2*Math.Pow(a.R-c.R,2)+4*Math.Pow(a.G-c.G,2)+3*Math.Pow(a.B-c.B,2);
        d*=(double)cnt[ks[i]]*cnt[ks[j]]/(cnt[ks[i]]+cnt[ks[j]]); if(d<best){best=d;from=ks[i];to=ks[j];} }
      cnt[to]+=cnt[from]; cnt.Remove(from); foreach(int k in new List<int>(map.Keys)) if(map[k]==from) map[k]=to; }
    var o=new Bitmap(32,32,System.Drawing.Imaging.PixelFormat.Format32bppArgb); int ox=(32-(x1-x0+1))/2, oy=(32-(y1-y0+1))/2;
    for(int y=y0;y<=y1;y++) for(int x=x0;x<=x1;x++) if(px[x,y]!=0&&ox+x-x0<32&&oy+y-y0<32) o.SetPixel(ox+x-x0,oy+y-y0,Color.FromArgb(map[px[x,y]]));
    return o; }
}
'@ }
$b=New-Object System.Drawing.Bitmap $src; $o=[IconFit]::Run($b,$max); $b.Dispose(); $o.Save($out); $o.Dispose()
