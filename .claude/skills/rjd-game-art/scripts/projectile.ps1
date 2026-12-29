# Ranged basic-attack projectiles: fx_<job>_shot.png, 10 jobs, 1 frame each, facing right.
# 원거리 기본공격 투사체. 손을 떠난 물건을 공격 그림(256, 2배 그림)에서 떼어 절반 크기로 줄이고 캔버스 가운데에 놓는다.
# Usage: projectile.ps1 <Preview\assets> <scripts\weapons> <out>
param([string]$assets, [string]$weapons, [string]$out)
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Imaging;
public static class Shot {
  static readonly Color Blk = Color.FromArgb(255, 1, 0, 0);
  // pieces: srcX, srcY, w, h (source px), dstX, dstY (output px, relative)
  public static string Make(string src, int[][] pieces, int step, int size, string dst) {
    int odd = 0; var t = new Bitmap(128, 128, PixelFormat.Format32bppArgb);
    using (var b = new Bitmap(src)) foreach (var p in pieces)
      for (int y = 0; y < p[3]; y += step) for (int x = 0; x < p[2]; x += step) {
        if (p[0]+x >= b.Width || p[1]+y >= b.Height) continue;
        Color c = b.GetPixel(p[0]+x, p[1]+y);
        if (step == 2) for (int k = 1; k < 4; k++) if (b.GetPixel(p[0]+x+k%2, p[1]+y+k/2).ToArgb() != c.ToArgb()) { odd++; break; }
        if (c.A == 0) continue;
        if (c.R < 30 && c.G < 30 && c.B < 30) c = Blk;
        t.SetPixel(p[4]+x/step, p[5]+y/step, Color.FromArgb(255, c));
      }
    int a = 999, d = 999, e = -1, f = -1;
    for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) if (t.GetPixel(x,y).A > 0) { a = Math.Min(a,x); e = Math.Max(e,x); d = Math.Min(d,y); f = Math.Max(f,y); }
    int w = e-a+1, h = f-d+1;
    using (var o = new Bitmap(size, size, PixelFormat.Format32bppArgb)) {
      for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Color c = t.GetPixel(a+x, d+y); if (c.A > 0) o.SetPixel((size-w)/2+x, (size-h)/2+y, c); }
      o.Save(dst, ImageFormat.Png);
    }
    t.Dispose(); return w + "x" + h + " in " + size + ", uneven blocks " + odd;
  }
}
'@
$assets = [IO.Path]::GetFullPath($assets); $weapons = [IO.Path]::GetFullPath($weapons); $out = [IO.Path]::GetFullPath($out)
$u = "$weapons\shot_src"
function Shot($job, $src, $pieces, $step, $size) { "$job " + [Shot]::Make($src, [int[][]]$pieces, $step, $size, "$out\fx_${job}_shot.png") }
Shot 'archer' "$u\unit_archer_6f_4.png" @(@(208,154,26,12,0,1), @(224,154,8,12,13,1), @(234,152,22,18,17,0)) 2 32
Shot 'scientist' "$u\unit_scientist_6f_4.png" @(,@(212,136,32,26,0,0)) 2 32
Shot 'jeweler' "$u\unit_jeweler_6f_4.png" @(@(216,138,18,14,0,0), @(216,152,38,26,0,6), @(220,184,18,16,1,17)) 2 32
Shot 'chef' "$u\unit_chef_6f_4.png" @(,@(234,118,20,20,0,0)) 2 32
Shot 'seed_researcher' "$u\unit_seed_researcher_6f_4.png" @(,@(228,146,22,26,0,0)) 2 32
Shot 'magician' "$u\unit_magician_6f_5.png" @(,@(222,152,32,24,0,0)) 2 32
Shot 'demolition_expert' "$u\unit_demolition_expert_6f_4.png" @(,@(198,102,52,40,0,0)) 2 48
# 벌 한 마리(20x14)를 세 번 놓는다.
Shot 'beekeeper' "$u\unit_beekeeper_6f_4.png" @(@(234,140,20,14,13,6), @(215,124,20,14,3,0), @(223,160,20,14,0,11)) 2 32
Shot 'geologist' "$weapons\stone.png" @(,@(0,0,24,24,0,0)) 1 32
# 저격수 빛줄기는 찌르기 궤적 3번 장.
Shot 'sniper' "$assets\effects\fx_melee_thrust_3.png" @(,@(0,0,64,64,0,0)) 1 32
