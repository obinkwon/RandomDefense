# 기본공격 공통 궤적 (휘두르기 fx_melee_swing_1~3, 찌르기 fx_melee_thrust_1~3)
# 사용: & trail.ps1 <scripts\weapons> <출력폴더>
# PixelLab 원본 trail_swing.png · trail_thrust.png (64×64)의 안쪽 색만 뽑아 길이를 줄이고, 장마다 얇게 한 뒤 검정 외곽선을 다시 두른다.
# 앞쪽 끝(오른쪽)은 세 장 모두 같은 자리. 1장이 가장 굵고 3장이 가장 얇다.
param([string]$src, [string]$out)
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging;
public static class Trail {
  static readonly Color[] Pal = { Color.FromArgb(255,255,255), Color.FromArgb(255,251,220), Color.FromArgb(253,248,167) };
  static Color Near(Color c) { Color b = Pal[0]; double bd = 1e9; foreach (Color p in Pal) { double d = Math.Pow(c.R-p.R,2)*.3+Math.Pow(c.G-p.G,2)*.59+Math.Pow(c.B-p.B,2)*.11; if (d < bd) { bd = d; b = p; } } return b; }
  // 안쪽 색을 줄(휘두르기는 가로줄, 찌르기는 세로줄) 단위로 읽는다. skipA~skipB 줄은 빼서 길이를 줄인다.
  static List<Color[]> Lines(Bitmap b, bool cols, int minX, int[] skip, List<int> starts) {
    var r = new List<Color[]>();
    for (int i = 0; i < 64; i++) {
      if (Array.IndexOf(skip, i) >= 0) continue;
      var l = new List<Color>(); int st = -1;
      for (int j = 0; j < 64; j++) {
        int x = cols ? i : j, y = cols ? j : i; if (x < minX) continue;
        Color c = b.GetPixel(x, y); if (c.A == 0 || c.R + c.G + c.B < 150) continue;
        if (st < 0) st = j; l.Add(Near(c));
      }
      if (l.Count > 0) { r.Add(l.ToArray()); starts.Add(st); }
    }
    return r;
  }
  public static void Make(string src, string outPrefix, bool cols, int minX, int[] skip, double[] thick, int[] trimHead, int[] trimTail, int[] line) {
    var starts = new List<int>(); List<Color[]> ls; using (var b = new Bitmap(src)) ls = Lines(b, cols, minX, skip, starts);
    int n = ls.Count, off = (64 - n) / 2, lo = 99, hi = 0;
    for (int i = 0; i < n; i++) { lo = Math.Min(lo, starts[i]); hi = Math.Max(hi, starts[i] + ls[i].Length); }
    int shift = 32 - (lo + hi) / 2;
    for (int f = 0; f < thick.Length; f++) {
      var o = new Color[64,64]; var on = new bool[64,64];
      for (int i = trimHead[f]; i < n - trimTail[f]; i++) {
        int len = ls[i].Length, m = Math.Max(1, (int)Math.Round(len * thick[f]));
        if (cols) m = Math.Max(2, (int)Math.Round(len * thick[f] / 2) * 2);
        int s = cols ? 32 - m / 2 : starts[i] + shift + len - m;
        for (int k = 0; k < m; k++) { Color c = ls[i][Math.Min(len - 1, (int)((k + .5) * len / m))]; int x = cols ? i + off : s + k, y = cols ? s + k : i + off; o[x,y] = c; on[x,y] = true; }
      }
      int w = line[f];
      using (var g = new Bitmap(64, 64, PixelFormat.Format32bppArgb)) {
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) {
          if (on[x,y]) { g.SetPixel(x, y, o[x,y]); continue; }
          bool hit = false;
          for (int b2 = -w; b2 <= w && !hit; b2++) for (int a = -w; a <= w; a++) { if (a*a + b2*b2 > w*w + (w > 1 ? 1 : 0)) continue; int X = x+a, Y = y+b2; if (X >= 0 && Y >= 0 && X < 64 && Y < 64 && on[X,Y]) { hit = true; break; } }
          if (hit) g.SetPixel(x, y, Color.FromArgb(255, 1, 0, 0));
        }
        g.Save(outPrefix + "_" + (f + 1) + ".png", ImageFormat.Png);
      }
    }
  }
}
'@
$src = [IO.Path]::GetFullPath($src); $out = [IO.Path]::GetFullPath($out)
# 휘두르기: 비스듬한 위아래 줄을 골고루 빼서 세로 58 → 약 44px (가운데를 빼면 부메랑처럼 꺾임). x 27보다 왼쪽(별 조각)은 버린다.
$rows = 6, 9, 12, 14, 16, 18, 20, 41, 43, 45, 47, 49, 51, 54, 57
[Trail]::Make("$src\trail_swing.png", "$out\fx_melee_swing", $false, 27, [int[]]$rows, [double[]](1, 0.62, 0.35), [int[]](0, 2, 6), [int[]](0, 2, 6), [int[]](2, 2, 1))
# 찌르기: 굵기가 같은 꼬리 줄을 빼서 가로 64 → 약 50px. 뒤(꼬리)부터 짧아진다.
$cols = 8..21
[Trail]::Make("$src\trail_thrust.png", "$out\fx_melee_thrust", $true, 0, [int[]]$cols, [double[]](1, 0.62, 0.35), [int[]](0, 8, 18), [int[]](0, 0, 1), [int[]](2, 2, 1))
