$ErrorActionPreference = "Stop"

$code = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public class Box
{
    public int X0, Y0, X1, Y1;
    public int W { get { return X1 - X0 + 1; } }
    public int H { get { return Y1 - Y0 + 1; } }
    public int Area;
}

public static class DualSheetExtractor
{
    const int Cell = 256;
    const int Cols = 5;
    const int FootY = 228;
    const int CenterX = 128;

    static List<Box> FindColumns(Bitmap src, int x0, int x1, int y0, int y1, int alphaThresh, int mergeGap, int minArea)
    {
        int w = x1 - x0 + 1;
        bool[] hasPx = new bool[w];
        for (int x = x0; x <= x1; x++)
        {
            int cnt = 0;
            for (int y = y0; y <= y1; y++)
            {
                if (src.GetPixel(x, y).A > alphaThresh) cnt++;
            }
            if (cnt >= 2) hasPx[x - x0] = true;
        }

        // Merge narrow gaps belonging to the same pose/arc
        List<int[]> segs = new List<int[]>();
        int i = 0;
        while (i < w)
        {
            if (!hasPx[i]) { i++; continue; }
            int s = i;
            int lastPx = i;
            while (i < w)
            {
                if (hasPx[i]) { lastPx = i; i++; }
                else if (i - lastPx <= mergeGap) { i++; }
                else break;
            }
            segs.Add(new int[] { x0 + s, x0 + lastPx });
        }

        List<Box> boxes = new List<Box>();
        foreach (int[] seg in segs)
        {
            int bx0 = seg[1], bx1 = seg[0], by0 = y1, by1 = y0, area = 0;
            for (int y = y0; y <= y1; y++)
                for (int x = seg[0]; x <= seg[1]; x++)
                    if (src.GetPixel(x, y).A > alphaThresh)
                    {
                        if (x < bx0) bx0 = x;
                        if (x > bx1) bx1 = x;
                        if (y < by0) by0 = y;
                        if (y > by1) by1 = y;
                        area++;
                    }
            if (area >= minArea && bx1 >= bx0 && by1 >= by0)
            {
                boxes.Add(new Box { X0 = bx0, Y0 = by0, X1 = bx1, Y1 = by1, Area = area });
            }
        }
        return boxes;
    }

    static List<Box> ExtractRowFrames(Bitmap src, int x0, int x1, int y0, int y1, string label, int mergeGap, int minArea)
    {
        List<Box> boxes = FindColumns(src, x0, x1, y0, y1, 45, mergeGap, minArea);
        Console.WriteLine(string.Format("  {0,-22} -> {1} frames (y={2}..{3}, x={4}..{5})", label, boxes.Count, y0, y1, x0, x1));
        for (int i = 0; i < boxes.Count; i++)
        {
            Box b = boxes[i];
            Console.WriteLine(string.Format("      [{0}] ({1},{2})-({3},{4}) {5}x{6} area={7}", i, b.X0, b.Y0, b.X1, b.Y1, b.W, b.H, b.Area));
        }
        return boxes;
    }

    static Bitmap CropFrame(Bitmap src, Box b, bool flipX)
    {
        Bitmap dst = new Bitmap(b.W, b.H, PixelFormat.Format32bppArgb);
        for (int y = 0; y < b.H; y++)
        {
            for (int x = 0; x < b.W; x++)
            {
                int sx = flipX ? (b.X1 - x) : (b.X0 + x);
                int sy = b.Y0 + y;
                Color c = src.GetPixel(sx, sy);
                if (c.A <= 20)
                {
                    dst.SetPixel(x, y, Color.Transparent);
                }
                else
                {
                    // Mild halo cleanup on faint anti-aliased white fringes from sheet export
                    int a = c.A > 200 ? 255 : c.A;
                    int r = c.R, g = c.G, bl = c.B;
                    if (r < 24 && g < 24 && bl < 24) { r = Math.Max(r, 16); g = Math.Max(g, 12); bl = Math.Max(bl, 18); }
                    dst.SetPixel(x, y, Color.FromArgb(a, r, g, bl));
                }
            }
        }
        return dst;
    }

    static Bitmap NewSheet(int frameCount)
    {
        int rows = Math.Max(1, (frameCount + Cols - 1) / Cols);
        Bitmap bmp = new Bitmap(Cols * Cell, rows * Cell, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp)) g.Clear(Color.Transparent);
        return bmp;
    }

    static void DrawIntoCell(Graphics g, Bitmap frame, int cellIdx, float scale, int footOffsetY, int shiftX)
    {
        int cx = (cellIdx % Cols) * Cell;
        int cy = (cellIdx / Cols) * Cell;
        float dw = frame.Width * scale;
        float dh = frame.Height * scale;
        // Clamp extreme wide frames (e.g. Shoryuken/Spinning Kick/Knockdown) gently so they stay inside 256x256
        float effScale = scale;
        if (dw > 244f) { effScale = Math.Min(effScale, 244f / frame.Width); }
        if (dh > 236f) { effScale = Math.Min(effScale, 236f / frame.Height); }
        dw = frame.Width * effScale;
        dh = frame.Height * effScale;

        float dx = cx + CenterX + shiftX - dw * 0.5f;
        float dy = cy + FootY + footOffsetY - dh;
        if (dx < cx + 2) dx = cx + 2;
        if (dx + dw > cx + Cell - 2) dx = cx + Cell - 2 - dw;
        if (dy < cy + 2) dy = cy + 2;
        if (dy + dh > cy + Cell - 2) dy = cy + Cell - 2 - dh;

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.DrawImage(frame, new RectangleF(dx, dy, dw, dh), new RectangleF(0, 0, frame.Width, frame.Height), GraphicsUnit.Pixel);
    }

    static void SaveActionSheet(Bitmap src, List<Box> boxes, string outPath, float scale, bool flipX, bool reverseOrder, int[] footOffsets)
    {
        int count = boxes.Count;
        Bitmap sheet = NewSheet(count);
        using (Graphics g = Graphics.FromImage(sheet))
        {
            for (int i = 0; i < count; i++)
            {
                int bi = reverseOrder ? (count - 1 - i) : i;
                using (Bitmap fr = CropFrame(src, boxes[bi], flipX))
                {
                    int offY = (footOffsets != null && i < footOffsets.Length) ? footOffsets[i] : 0;
                    DrawIntoCell(g, fr, i, scale, offY, 0);
                }
            }
        }
        if (File.Exists(outPath)) File.Delete(outPath);
        sheet.Save(outPath, ImageFormat.Png);
        sheet.Dispose();
    }

    static void SaveCompositeSpecialHadouken(Bitmap src, List<Box> boxes, string outPath, float scale)
    {
        // Frames 0..6 are Ryu casting; frame 7 (if present) is the detached blue Hadouken projectile!
        bool hasProj = boxes.Count >= 8;
        int count = Math.Min(boxes.Count, 7);
        Bitmap sheet = NewSheet(count);
        using (Graphics g = Graphics.FromImage(sheet))
        {
            Bitmap proj = hasProj ? CropFrame(src, boxes[boxes.Count - 1], true) : null;
            for (int i = 0; i < count; i++)
            {
                using (Bitmap fr = CropFrame(src, boxes[i], true))
                {
                    // Shift caster slightly right on firing frames so projectile fits cleanly in front (west)
                    int shiftX = (i >= 4 && proj != null) ? 26 : 0;
                    DrawIntoCell(g, fr, i, scale, 0, shiftX);
                }
                if (proj != null && i >= 5)
                {
                    int cx = (i % Cols) * Cell;
                    int cy = (i / Cols) * Cell;
                    float pw = proj.Width * (scale * 0.92f);
                    float ph = proj.Height * (scale * 0.92f);
                    float px = cx + (i == 5 ? 18f : 4f);
                    float py = cy + 102f;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(proj, new RectangleF(px, py, pw, ph), new RectangleF(0, 0, proj.Width, proj.Height), GraphicsUnit.Pixel);
                }
            }
            if (proj != null) proj.Dispose();
        }
        if (File.Exists(outPath)) File.Delete(outPath);
        sheet.Save(outPath, ImageFormat.Png);
        sheet.Dispose();
    }

    static float MedianHeight(List<Box> boxes)
    {
        List<int> hs = new List<int>();
        foreach (Box b in boxes) hs.Add(b.H);
        hs.Sort();
        return hs[hs.Count / 2];
    }

    public static void AnalyzeAndExtract(string sheetPath, string ryuDir, string chunDir, string previewPath)
    {
        using (Bitmap src = new Bitmap(sheetPath))
        {
            // ========== RYU (LEFT HALF: x=0..762) ==========
            Console.WriteLine("=== RYU (LEFT) ===");
            List<Box> rIdle = ExtractRowFrames(src, 0, 405, 66, 159, "idle", 2, 400);
            List<Box> rWalk = ExtractRowFrames(src, 405, 762, 66, 159, "walk", 2, 400);
            List<Box> rJump = ExtractRowFrames(src, 0, 558, 302, 395, "jump", 0, 350);
            // Split merged jump pair (153..286) at its thinnest vertical alpha column
            for (int ji = rJump.Count - 1; ji >= 0; ji--)
            {
                if (rJump[ji].W > 100)
                {
                    Box mb = rJump[ji];
                    int bestX = (mb.X0 + mb.X1) / 2;
                    int bestCnt = int.MaxValue;
                    for (int x = mb.X0 + 35; x <= mb.X1 - 35; x++)
                    {
                        int c = 0;
                        for (int y = mb.Y0; y <= mb.Y1; y++)
                            if (src.GetPixel(x, y).A > 45) c++;
                        if (c < bestCnt) { bestCnt = c; bestX = x; }
                    }
                    Box left = new Box { X0 = mb.X0, Y0 = mb.Y0, X1 = bestX - 1, Y1 = mb.Y1, Area = mb.Area / 2 };
                    Box right = new Box { X0 = bestX + 1, Y0 = mb.Y0, X1 = mb.X1, Y1 = mb.Y1, Area = mb.Area / 2 };
                    rJump.RemoveAt(ji);
                    rJump.Insert(ji, right);
                    rJump.Insert(ji, left);
                    Console.WriteLine("      Split merged jump frame at x=" + bestX + " -> now " + rJump.Count + " frames");
                }
            }
            List<Box> rCrouch = ExtractRowFrames(src, 558, 762, 302, 395, "crouch", 2, 400);
            List<Box> rBlock = ExtractRowFrames(src, 0, 412, 432, 520, "block", 3, 400);
            List<Box> rHit = ExtractRowFrames(src, 412, 762, 432, 520, "hit", 2, 400);
            List<Box> rLight = ExtractRowFrames(src, 0, 406, 556, 632, "light", 0, 300);
            List<Box> rHeavy = ExtractRowFrames(src, 0, 762, 661, 744, "heavy", 3, 300);
            List<Box> rHadou = ExtractRowFrames(src, 0, 762, 773, 840, "hadouken", 1, 250);
            List<Box> rShoryu = ExtractRowFrames(src, 0, 762, 859, 939, "shoryuken", 4, 300);
            List<Box> rKo = ExtractRowFrames(src, 0, 762, 970, 1014, "knockdown", 3, 250);

            // ========== CHUN-LI (RIGHT HALF: x=772..1535) ==========
            Console.WriteLine("=== CHUN-LI (RIGHT) ===");
            List<Box> cIdle = ExtractRowFrames(src, 772, 1165, 63, 159, "idle", 2, 400);
            List<Box> cWalk = ExtractRowFrames(src, 1165, 1535, 63, 159, "walk", 2, 400);
            List<Box> cJump = ExtractRowFrames(src, 772, 1305, 305, 398, "jump", 2, 400);
            List<Box> cCrouch = ExtractRowFrames(src, 1305, 1535, 305, 398, "crouch", 2, 400);
            List<Box> cBlock = ExtractRowFrames(src, 772, 1152, 433, 520, "block", 3, 400);
            List<Box> cHit = ExtractRowFrames(src, 1152, 1535, 433, 520, "hit", 2, 400);
            List<Box> cLight = ExtractRowFrames(src, 772, 1175, 557, 631, "light", 2, 300);
            List<Box> cHeavy = ExtractRowFrames(src, 772, 1535, 664, 745, "heavy", 3, 300);
            List<Box> cFire = ExtractRowFrames(src, 772, 1535, 775, 839, "fireball", 1, 250);
            List<Box> cSpin = ExtractRowFrames(src, 772, 1535, 864, 946, "spinning_kick", 4, 300);
            List<Box> cKo = ExtractRowFrames(src, 772, 1535, 970, 1018, "knockdown", 3, 250);

            // Uniform per-fighter scale matching Dragon Striker (~189px) / Red Brawler (~199px) / Psylocke (~174px)
            float rScale = 186f / MedianHeight(rIdle);
            float cScale = 182f / MedianHeight(cIdle);
            Console.WriteLine(string.Format("Uniform scales -> Ryu: {0:F3} (idle medH={1}), Chun-Li: {2:F3} (idle medH={3})",
                rScale, MedianHeight(rIdle), cScale, MedianHeight(cIdle)));

            // Save Ryu sheets (flipX=true to face WEST natively)
            SaveActionSheet(src, rIdle, Path.Combine(ryuDir, "idle.png"), rScale, true, false, null);
            SaveActionSheet(src, rWalk, Path.Combine(ryuDir, "walk-forward.png"), rScale, true, false, null);
            SaveActionSheet(src, rWalk, Path.Combine(ryuDir, "walk-backward.png"), rScale, true, true, null);
            SaveActionSheet(src, rCrouch, Path.Combine(ryuDir, "crouch.png"), rScale, true, false, null);
            SaveActionSheet(src, rJump, Path.Combine(ryuDir, "jump.png"), rScale, true, false, null);
            SaveActionSheet(src, rBlock, Path.Combine(ryuDir, "block-high.png"), rScale, true, false, null);
            SaveActionSheet(src, rCrouch, Path.Combine(ryuDir, "block-low.png"), rScale, true, false, null);
            SaveActionSheet(src, rHit, Path.Combine(ryuDir, "hit-high.png"), rScale, true, false, null);
            SaveActionSheet(src, rLight, Path.Combine(ryuDir, "light-punch.png"), rScale, true, false, null);
            SaveActionSheet(src, rHeavy, Path.Combine(ryuDir, "heavy-kick.png"), rScale, true, false, null);
            SaveActionSheet(src, rHadou.GetRange(0, Math.Min(3, rHadou.Count)), Path.Combine(ryuDir, "special-charge.png"), rScale, true, false, null);
            SaveCompositeSpecialHadouken(src, rHadou, Path.Combine(ryuDir, "special.png"), rScale);
            SaveActionSheet(src, rKo, Path.Combine(ryuDir, "knockdown.png"), rScale, true, false, null);

            // Save Chun-Li sheets (flipX=true to face WEST natively)
            SaveActionSheet(src, cIdle, Path.Combine(chunDir, "idle.png"), cScale, true, false, null);
            SaveActionSheet(src, cWalk, Path.Combine(chunDir, "walk-forward.png"), cScale, true, false, null);
            SaveActionSheet(src, cWalk, Path.Combine(chunDir, "walk-backward.png"), cScale, true, true, null);
            SaveActionSheet(src, cCrouch, Path.Combine(chunDir, "crouch.png"), cScale, true, false, null);
            SaveActionSheet(src, cJump, Path.Combine(chunDir, "jump.png"), cScale, true, false, null);
            SaveActionSheet(src, cBlock, Path.Combine(chunDir, "block-high.png"), cScale, true, false, null);
            SaveActionSheet(src, cCrouch, Path.Combine(chunDir, "block-low.png"), cScale, true, false, null);
            SaveActionSheet(src, cHit, Path.Combine(chunDir, "hit-high.png"), cScale, true, false, null);
            SaveActionSheet(src, cLight, Path.Combine(chunDir, "light-punch.png"), cScale, true, false, null);
            SaveActionSheet(src, cHeavy, Path.Combine(chunDir, "heavy-kick.png"), cScale, true, false, null);
            SaveActionSheet(src, cFire.GetRange(0, Math.Min(3, cFire.Count)), Path.Combine(chunDir, "special-charge.png"), cScale, true, false, null);
            SaveActionSheet(src, cSpin, Path.Combine(chunDir, "special.png"), cScale, true, false, null);
            SaveActionSheet(src, cKo, Path.Combine(chunDir, "knockdown.png"), cScale, true, false, null);

            // Also refresh bust portraits from the higher-res idle[0] frames!
            using (Bitmap rBustSrc = CropFrame(src, rIdle[0], true))
            using (Bitmap cBustSrc = CropFrame(src, cIdle[0], true))
            {
                SaveBustPortrait(rBustSrc, Path.Combine(ryuDir, "portrait.png"), 17, 0.56f, 6f);
                SaveBustPortrait(cBustSrc, Path.Combine(chunDir, "portrait.png"), 53, 0.54f, 0f);
            }

            // Build clean contact sheet preview showing every extracted action
            BuildFullPreview(ryuDir, chunDir, previewPath);
        }
    }

    static void SaveBustPortrait(Bitmap rawFrame, string outPath, int seed, float cropRatio, float offsetX)
    {
        const int size = 512;
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        Random rand = new Random(seed);
        for (int y = 0; y < size; y += 2)
        {
            for (int x = 0; x < size; x += 2)
            {
                float nx = (x - size * 0.5f) / (size * 0.58f);
                float ny = (y - size * 0.44f) / (size * 0.60f);
                float dist = (float)Math.Sqrt(nx * nx + ny * ny);
                float v = Math.Max(0f, Math.Min(1f, 1f - dist * 0.88f));
                float mottle = (float)(Math.Sin(x * 0.045) * Math.Cos(y * 0.05) * 6.0 + Math.Sin((x + y) * 0.025) * 4.5);
                float n = (float)(rand.NextDouble() * 8.0 - 4.0);
                int r = (int)Math.Max(10, Math.Min(255, 19 + v * 34 + mottle + n));
                int gg = (int)Math.Max(6, Math.Min(255, 10 + v * 19 + mottle * 0.6f + n * 0.5f));
                int b = (int)Math.Max(22, Math.Min(255, 36 + v * 46 + mottle * 1.25f + n));
                Color col = Color.FromArgb(255, r, gg, b);
                for (int py = 0; py < 2; py++)
                    for (int px = 0; px < 2; px++)
                        if (x + px < size && y + py < size)
                            bmp.SetPixel(x + px, y + py, col);
            }
        }
        int bustH = (int)Math.Round(rawFrame.Height * cropRatio);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            float sc = Math.Min((size * 0.96f) / rawFrame.Width, (size * 0.96f) / bustH);
            float dw = rawFrame.Width * sc;
            float dh = bustH * sc;
            float dx = (size - dw) * 0.5f + offsetX;
            float dy = size - dh + 6f;

            using (Bitmap sh = new Bitmap(rawFrame.Width, bustH, PixelFormat.Format32bppArgb))
            {
                for (int sy = 0; sy < bustH; sy++)
                    for (int sx = 0; sx < rawFrame.Width; sx++)
                        if (rawFrame.GetPixel(sx, sy).A > 120)
                            sh.SetPixel(sx, sy, Color.FromArgb(90, 6, 3, 14));
                g.DrawImage(sh, new RectangleF(dx + 8f, dy + 6f, dw, dh), new RectangleF(0, 0, rawFrame.Width, bustH), GraphicsUnit.Pixel);
            }
            using (Bitmap rim = new Bitmap(rawFrame.Width, bustH, PixelFormat.Format32bppArgb))
            {
                for (int sy = 1; sy < bustH; sy++)
                    for (int sx = 1; sx < rawFrame.Width; sx++)
                        if (rawFrame.GetPixel(sx, sy).A > 120 && (rawFrame.GetPixel(sx - 1, sy).A < 80 || rawFrame.GetPixel(sx, sy - 1).A < 80))
                            rim.SetPixel(sx, sy, Color.FromArgb(140, 255, 200, 110));
                g.DrawImage(rim, new RectangleF(dx - 2f, dy - 1f, dw, dh), new RectangleF(0, 0, rawFrame.Width, bustH), GraphicsUnit.Pixel);
            }
            g.DrawImage(rawFrame, new RectangleF(dx, dy, dw, dh), new RectangleF(0, 0, rawFrame.Width, bustH), GraphicsUnit.Pixel);
        }
        if (File.Exists(outPath)) File.Delete(outPath);
        bmp.Save(outPath, ImageFormat.Png);
        bmp.Dispose();
    }

    static void BuildFullPreview(string ryuDir, string chunDir, string outPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        string[] actions = { "idle", "walk-forward", "crouch", "jump", "block-high", "hit-high", "light-punch", "heavy-kick", "special-charge", "special", "knockdown" };
        int tile = 110;
        int w = actions.Length * tile + 120;
        int h = 2 * (tile + 34);
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(255, 22, 16, 38));
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            string[] dirs = { ryuDir, chunDir };
            string[] names = { "RYU", "CHUN-LI" };
            int[] sample = { 0, 1, 2, 3, 4, 2, 2, 4, 2, 5, 5 };

            for (int r = 0; r < 2; r++)
            {
                int ry = r * (tile + 34);
                using (Font f = new Font("Arial", 13, FontStyle.Bold))
                    g.DrawString(names[r], f, Brushes.Gold, 12, ry + 42);
                for (int c = 0; c < actions.Length; c++)
                {
                    int cx = 110 + c * tile;
                    string p = Path.Combine(dirs[r], actions[c] + ".png");
                    if (!File.Exists(p)) continue;
                    using (Bitmap sh = new Bitmap(p))
                    {
                        int cols = sh.Width / Cell;
                        int rows = sh.Height / Cell;
                        int total = cols * rows;
                        int idx = Math.Min(sample[c], total - 1);
                        int fx = (idx % cols) * Cell;
                        int fy = (idx / cols) * Cell;
                        g.DrawRectangle(Pens.DarkSlateBlue, cx + 2, ry + 4, tile - 6, tile - 6);
                        g.DrawImage(sh, new Rectangle(cx + 2, ry + 4, tile - 6, tile - 6), new Rectangle(fx, fy, Cell, Cell), GraphicsUnit.Pixel);
                    }
                    using (Font f = new Font("Arial", 8, FontStyle.Regular))
                        g.DrawString(actions[c], f, Brushes.White, cx + 4, ry + tile + 4);
                }
            }
        }
        if (File.Exists(outPath)) File.Delete(outPath);
        bmp.Save(outPath, ImageFormat.Png);
        bmp.Dispose();
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing

[DualSheetExtractor]::AnalyzeAndExtract(
    "C:\Users\ADMIN\.gemini\antigravity\brain\0f13180d-af2b-4c62-afb8-4896fe83bf0f\.user_uploaded\media_1798519285879_fb614687.png",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Assets\GameAssets\Fighters\crane-monk",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Assets\GameAssets\Fighters\crimson-striker",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Temp\extracted_full_preview.png"
)
Write-Host "EXTRACT DONE."
