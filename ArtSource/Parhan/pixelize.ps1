param([string]$Svg, [string]$OutNative, [string]$OutScaled, [int]$W = 480, [int]$H = 270, [int]$Scale = 4)

$edge = @("C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe", "C:\Program Files\Microsoft\Edge\Application\msedge.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
$raw = Join-Path $env:TEMP "pixel_raw.png"
if (Test-Path $raw) { Remove-Item $raw }
& $edge --headless=new --disable-gpu --hide-scrollbars --force-device-scale-factor=1 --user-data-dir="$env:TEMP\edge-render" --screenshot="$raw" --window-size="$W,$H" ([Uri]$Svg).AbsoluteUri 2>$null | Out-Null
for ($i = 0; $i -lt 20 -and -not (Test-Path $raw); $i++) { Start-Sleep -Milliseconds 300 }

# Palette = every hex colour used in the SVG
$hex = [regex]::Matches((Get-Content $Svg -Raw), '#([0-9a-fA-F]{6})\b') | ForEach-Object { $_.Groups[1].Value.ToLower() } | Sort-Object -Unique

Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Drawing; using System.Drawing.Imaging; using System.Drawing.Drawing2D;
public static class Pix {
  public static int Snap(string rawPath, string outNative, string outScaled, string[] pal, int w, int h, int scale) {
    int[] pr = new int[pal.Length], pg = new int[pal.Length], pb = new int[pal.Length];
    for (int i = 0; i < pal.Length; i++) { int v = Convert.ToInt32(pal[i], 16); pr[i] = (v >> 16) & 255; pg[i] = (v >> 8) & 255; pb[i] = v & 255; }
    var used = new System.Collections.Generic.HashSet<int>();
    using (var src = new Bitmap(rawPath))
    using (var dst = new Bitmap(w, h, PixelFormat.Format24bppRgb)) {
      for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) {
        Color c = src.GetPixel(x, y); int best = 0; int bd = int.MaxValue;
        for (int i = 0; i < pal.Length; i++) { int dr = c.R - pr[i], dg = c.G - pg[i], db = c.B - pb[i]; int d = dr*dr*3 + dg*dg*4 + db*db*2; if (d < bd) { bd = d; best = i; } }
        used.Add(best); dst.SetPixel(x, y, Color.FromArgb(pr[best], pg[best], pb[best]));
      }
      dst.Save(outNative, ImageFormat.Png);
      using (var big = new Bitmap(w * scale, h * scale, PixelFormat.Format24bppRgb))
      using (var g = Graphics.FromImage(big)) {
        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(dst, new Rectangle(0, 0, w * scale, h * scale));
        big.Save(outScaled, ImageFormat.Png);
      }
    }
    return used.Count;
  }
}
"@
$n = [Pix]::Snap($raw, $OutNative, $OutScaled, [string[]]$hex, $W, $H, $Scale)
"palette $($hex.Count) colours, $n used -> $OutScaled"
