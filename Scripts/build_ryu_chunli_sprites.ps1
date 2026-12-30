$ErrorActionPreference = "Stop"

$code = @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

public static class RosterOptimizer
{
    const int Cell = 256;
    const int Cols = 5;
    const int FootY = 228;
    const int CenterX = 128;

    public static void BuildAll(string ryuPath, string chunPath, string ryuOutDir, string chunOutDir, string previewPath)
    {
        Directory.CreateDirectory(ryuOutDir);
        Directory.CreateDirectory(chunOutDir);

        using (Bitmap ryuRaw = new Bitmap(ryuPath))
        using (Bitmap chunRaw = new Bitmap(chunPath))
        using (Bitmap ryuCrop = CropCleanAndTintInk(ryuRaw, true))
        using (Bitmap chunCrop = CropCleanAndTintInk(chunRaw, false))
        // EPX/Scale2x twice -> crisp smooth curves, zero fat stair-step blocks
        using (Bitmap ryuSmooth = DownsampleClean(Scale2x(Scale2x(ryuCrop)), 178))
        using (Bitmap chunSmooth = DownsampleClean(Scale2x(Scale2x(chunCrop)), 172))
        {
            Console.WriteLine("ryuSmooth: " + ryuSmooth.Width + "x" + ryuSmooth.Height);
            Console.WriteLine("chunSmooth: " + chunSmooth.Width + "x" + chunSmooth.Height);

            // Enforce crisp 1px outer silhouette contour matching roster weight
            using (Bitmap ryuFinal = HarmonizeSprite(ryuSmooth, 20, 14, 20))
            using (Bitmap chunFinal = HarmonizeSprite(chunSmooth, 20, 14, 20))
            {
                BuildFighter(ryuFinal, ryuOutDir, true, 4, 5, 5, 2, 4, 2, 2, 2, 5, 5, 4, 8, 3);
                BuildFighter(chunFinal, chunOutDir, false, 8, 6, 6, 2, 4, 2, 2, 3, 5, 5, 3, 8, 4);
            }

            // Build bold chest-up arcade portraits matching dragon-striker/red-brawler/retsu
            BuildBustPortrait(ryuCrop, Path.Combine(ryuOutDir, "portrait.png"), true);
            BuildBustPortrait(chunCrop, Path.Combine(chunOutDir, "portrait.png"), false);
        }

        // Report exact bounding boxes for FighterDefinition.cs tuning
        ReportBoxes("crane-monk (Ryu)", ryuOutDir);
        ReportBoxes("crimson-striker (Chun-Li)", chunOutDir);

        BuildPreview(ryuOutDir, chunOutDir, previewPath);
    }

    static Bitmap CropCleanAndTintInk(Bitmap src, bool flipX)
    {
        int minX = src.Width, minY = src.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
                if (src.GetPixel(x, y).A > 16)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }

        int w = maxX - minX + 1;
        int h = maxY - minY + 1;
        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int sx = flipX ? (maxX - x) : (minX + x);
                Color c = src.GetPixel(sx, minY + y);
                if (c.A <= 128)
                {
                    dst.SetPixel(x, y, Color.Transparent);
                }
                else
                {
                    // Soften pure black (0,0,0) into warm deep arcade ink (~19,14,19)
                    int r = c.R, g = c.G, b = c.B;
                    if (r < 28 && g < 28 && b < 28)
                    {
                        r = Math.Max(r, 18);
                        g = Math.Max(g, 13);
                        b = Math.Max(b, 19);
                    }
                    dst.SetPixel(x, y, Color.FromArgb(255, r, g, b));
                }
            }
        }
        return dst;
    }

    static bool SameColor(Color a, Color b)
    {
        return a.A == b.A && Math.Abs(a.R - b.R) <= 4 && Math.Abs(a.G - b.G) <= 4 && Math.Abs(a.B - b.B) <= 4;
    }

    // Classic EPX / Scale2x algorithm: rounds staircase corners while preserving crisp pixel edges
    static Bitmap Scale2x(Bitmap src)
    {
        int w = src.Width, h = src.Height;
        Bitmap dst = new Bitmap(w * 2, h * 2, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color p = src.GetPixel(x, y);
                Color a = y > 0 ? src.GetPixel(x, y - 1) : p;
                Color b = x < w - 1 ? src.GetPixel(x + 1, y) : p;
                Color c = x > 0 ? src.GetPixel(x - 1, y) : p;
                Color d = y < h - 1 ? src.GetPixel(x, y + 1) : p;

                Color p1 = p, p2 = p, p3 = p, p4 = p;
                if (!SameColor(c, b) && !SameColor(a, d))
                {
                    if (SameColor(a, c)) p1 = a;
                    if (SameColor(a, b)) p2 = b;
                    if (SameColor(c, d)) p3 = c;
                    if (SameColor(b, d)) p4 = d;
                }
                dst.SetPixel(x * 2, y * 2, p1);
                dst.SetPixel(x * 2 + 1, y * 2, p2);
                dst.SetPixel(x * 2, y * 2 + 1, p3);
                dst.SetPixel(x * 2 + 1, y * 2 + 1, p4);
            }
        }
        return dst;
    }

    static Bitmap DownsampleClean(Bitmap src, int targetHeight)
    {
        float ratio = (float)targetHeight / src.Height;
        int tw = Math.Max(1, (int)Math.Round(src.Width * ratio));
        Bitmap dst = new Bitmap(tw, targetHeight, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(dst))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.DrawImage(src, new Rectangle(0, 0, tw, targetHeight), new Rectangle(0, 0, src.Width, src.Height), GraphicsUnit.Pixel);
        }
        // Clean semi-transparent halo fringe so silhouette stays crisp like arcade sprites
        for (int y = 0; y < targetHeight; y++)
            for (int x = 0; x < tw; x++)
            {
                Color c = dst.GetPixel(x, y);
                if (c.A < 130) dst.SetPixel(x, y, Color.Transparent);
                else dst.SetPixel(x, y, Color.FromArgb(255, c.R, c.G, c.B));
            }
        return dst;
    }

    // Ensures fine crisp 1px dark outer contour + slight sunset-stage warm highlight balance
    static Bitmap HarmonizeSprite(Bitmap src, int inkR, int inkG, int inkB)
    {
        int w = src.Width, h = src.Height;
        Bitmap dst = new Bitmap(w + 2, h + 2, PixelFormat.Format32bppArgb);
        // Slightly reduce oversaturated pure white & crush harsh blacks
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = src.GetPixel(x, y);
                if (c.A == 0) continue;
                int r = (int)Math.Min(252, c.R * 0.96f + 6);
                int g = (int)Math.Min(248, c.G * 0.95f + 4);
                int b = (int)Math.Min(250, c.B * 0.94f + 5);
                if (c.R < 34 && c.G < 34 && c.B < 34)
                {
                    r = inkR; g = inkG; b = inkB;
                }
                dst.SetPixel(x + 1, y + 1, Color.FromArgb(255, r, g, b));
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

    static Point CellOrigin(int idx)
    {
        return new Point((idx % Cols) * Cell, (idx / Cols) * Cell);
    }

    static void ConfigureCrispGraphics(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.SmoothingMode = SmoothingMode.HighQuality;
    }

    static void DrawSprite(Graphics g, Bitmap sprite, int cellIdx,
        float dx, float dy, float scaleX, float scaleY, float angleDeg, float tintWhite)
    {
        Point origin = CellOrigin(cellIdx);
        float drawW = sprite.Width * scaleX;
        float drawH = sprite.Height * scaleY;
        float footAnchorX = origin.X + CenterX + dx;
        float footAnchorY = origin.Y + FootY + dy;

        GraphicsState state = g.Save();
        ConfigureCrispGraphics(g);
        g.TranslateTransform(footAnchorX, footAnchorY);
        if (Math.Abs(angleDeg) > 0.01f) g.RotateTransform(angleDeg);

        RectangleF dest = new RectangleF(-drawW * 0.5f, -drawH, drawW, drawH);
        if (tintWhite > 0.01f)
        {
            using (Bitmap tinted = TintBitmap(sprite, tintWhite))
                g.DrawImage(tinted, dest, new RectangleF(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
        }
        else
        {
            g.DrawImage(sprite, dest, new RectangleF(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
        }
        g.Restore(state);
    }

    static Bitmap TintBitmap(Bitmap src, float amount)
    {
        Bitmap dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
            {
                Color c = src.GetPixel(x, y);
                if (c.A == 0) continue;
                int r = (int)Math.Min(255, c.R + (255 - c.R) * amount);
                int gg = (int)Math.Min(255, c.G + (255 - c.G) * amount);
                int b = (int)Math.Min(255, c.B + (255 - c.B) * amount);
                dst.SetPixel(x, y, Color.FromArgb(c.A, r, gg, b));
            }
        return dst;
    }

    static void DrawGlow(Graphics g, int cellIdx, int cx, int cy, int rx, int ry, Color outer, Color inner)
    {
        Point origin = CellOrigin(cellIdx);
        using (GraphicsPath gp = new GraphicsPath())
        {
            gp.AddEllipse(origin.X + cx - rx, origin.Y + cy - ry, rx * 2, ry * 2);
            using (PathGradientBrush pgb = new PathGradientBrush(gp))
            {
                pgb.CenterColor = Color.FromArgb(235, inner);
                pgb.SurroundColors = new Color[] { Color.FromArgb(0, outer) };
                g.FillPath(pgb, gp);
            }
        }
        using (SolidBrush core = new SolidBrush(Color.FromArgb(210, inner)))
        {
            int crx = Math.Max(4, rx / 2);
            int cry = Math.Max(4, ry / 2);
            g.FillEllipse(core, origin.X + cx - crx, origin.Y + cy - cry, crx * 2, cry * 2);
        }
    }

    static void DrawSwoosh(Graphics g, int cellIdx, int x0, int y0, int w, int h, Color c, int alpha)
    {
        Point origin = CellOrigin(cellIdx);
        int cy = y0 + h / 2;
        using (GraphicsPath gp = new GraphicsPath())
        {
            gp.AddPolygon(new Point[] {
                new Point(origin.X + x0, origin.Y + cy),
                new Point(origin.X + x0 + w / 3, origin.Y + y0),
                new Point(origin.X + x0 + w, origin.Y + cy),
                new Point(origin.X + x0 + w / 3, origin.Y + y0 + h)
            });
            using (SolidBrush br = new SolidBrush(Color.FromArgb(alpha, c)))
                g.FillPath(br, gp);
        }
        using (SolidBrush core = new SolidBrush(Color.FromArgb(Math.Min(255, alpha + 30), Color.White)))
        {
            g.FillEllipse(core, origin.X + x0 + w / 5, origin.Y + cy - Math.Max(1, h / 5), Math.Max(4, w * 3 / 5), Math.Max(2, h * 2 / 5));
        }
    }

    static void SaveSheet(Bitmap bmp, string dir, string fileName)
    {
        string target = Path.Combine(dir, fileName);
        if (File.Exists(target)) File.Delete(target);
        bmp.Save(target, ImageFormat.Png);
        bmp.Dispose();
    }

    static void BuildFighter(Bitmap sprite, string outDir, bool isRyu,
        int idleF, int walkFwdF, int walkBwdF, int crouchF, int jumpF,
        int blockHiF, int blockLoF, int hitF, int lightF, int heavyF,
        int specChargeF, int specF, int koF)
    {
        Color accent = isRyu ? Color.FromArgb(56, 189, 248) : Color.FromArgb(96, 165, 250);
        Color accentInner = Color.FromArgb(224, 247, 255);
        Color heavyGold = Color.FromArgb(250, 204, 21);

        // 1. idle
        {
            Bitmap sheet = NewSheet(idleF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < idleF; i++)
                {
                    float t = (float)i / idleF * (float)(Math.PI * 2.0);
                    float bob = (float)Math.Sin(t) * 2.0f;
                    float sy = 1.0f + (float)Math.Sin(t) * 0.02f;
                    float sx = 1.0f - (float)Math.Sin(t) * 0.012f;
                    DrawSprite(g, sprite, i, 0f, bob, sx, sy, 0f, 0f);
                }
            }
            SaveSheet(sheet, outDir, "idle.png");
        }
        // 2. walk-forward
        {
            Bitmap sheet = NewSheet(walkFwdF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < walkFwdF; i++)
                {
                    float p = (float)i / walkFwdF;
                    float hop = -(float)Math.Abs(Math.Sin(p * Math.PI * 2.0)) * 8f;
                    float tilt = -4f - (float)Math.Sin(p * Math.PI * 2.0) * 2f;
                    DrawSprite(g, sprite, i, -4f, hop, 1.02f, 0.99f, tilt, 0f);
                }
            }
            SaveSheet(sheet, outDir, "walk-forward.png");
        }
        // 3. walk-backward
        {
            Bitmap sheet = NewSheet(walkBwdF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < walkBwdF; i++)
                {
                    float p = (float)i / walkBwdF;
                    float hop = -(float)Math.Abs(Math.Sin(p * Math.PI * 2.0)) * 6f;
                    float tilt = 3.5f + (float)Math.Sin(p * Math.PI * 2.0) * 2f;
                    DrawSprite(g, sprite, i, 4f, hop, 1.0f, 1.0f, tilt, 0f);
                }
            }
            SaveSheet(sheet, outDir, "walk-backward.png");
        }
        // 4. crouch
        {
            Bitmap sheet = NewSheet(crouchF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < crouchF; i++)
                {
                    DrawSprite(g, sprite, i, 0f, 0f, i == 0 ? 1.05f : 1.11f, i == 0 ? 0.80f : 0.70f, 0f, 0f);
                }
            }
            SaveSheet(sheet, outDir, "crouch.png");
        }
        // 5. jump
        {
            Bitmap sheet = NewSheet(jumpF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                float[] dys = { 0f, -22f, -36f, -12f };
                float[] sxs = { 1.05f, 0.96f, 0.96f, 1.03f };
                float[] sys = { 0.87f, 1.05f, 1.06f, 0.95f };
                float[] angs = { -2f, -6f, -8f, 3f };
                for (int i = 0; i < jumpF; i++)
                {
                    int k = Math.Min(i, 3);
                    DrawSprite(g, sprite, i, 0f, dys[k], sxs[k], sys[k], angs[k], 0f);
                }
            }
            SaveSheet(sheet, outDir, "jump.png");
        }
        // 6. block-high
        {
            Bitmap sheet = NewSheet(blockHiF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < blockHiF; i++)
                {
                    DrawSprite(g, sprite, i, 8f + i * 2f, 0f, 0.98f, 0.98f, 5f, 0f);
                    DrawSwoosh(g, i, 64, 74 + i * 6, 14, 80, accent, 195);
                }
            }
            SaveSheet(sheet, outDir, "block-high.png");
        }
        // 7. block-low
        {
            Bitmap sheet = NewSheet(blockLoF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < blockLoF; i++)
                {
                    DrawSprite(g, sprite, i, 7f + i * 2f, 0f, 1.08f, 0.72f, 4f, 0f);
                    DrawSwoosh(g, i, 64, 126 + i * 4, 14, 68, accent, 195);
                }
            }
            SaveSheet(sheet, outDir, "block-low.png");
        }
        // 8. hit-high
        {
            Bitmap sheet = NewSheet(hitF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < hitF; i++)
                {
                    DrawSprite(g, sprite, i, 10f + i * 7f, -4f, 0.96f, 1.02f, 10f + i * 5f, i == 0 ? 0.50f : 0.16f);
                }
            }
            SaveSheet(sheet, outDir, "hit-high.png");
        }
        // 9. light-punch
        {
            Bitmap sheet = NewSheet(lightF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                float[] dxs = { 8f, -8f, -14f, -5f, 0f };
                float[] angs = { 3f, -7f, -10f, -4f, 0f };
                float[] sxs = { 0.98f, 1.05f, 1.07f, 1.02f, 1.0f };
                for (int i = 0; i < lightF; i++)
                {
                    int k = Math.Min(i, 4);
                    DrawSprite(g, sprite, i, dxs[k], 0f, sxs[k], 0.98f, angs[k], 0f);
                    if (i == 1 || i == 2)
                    {
                        DrawSwoosh(g, i, 6, 98, 54, 14, Color.FromArgb(248, 250, 252), 230);
                        DrawSwoosh(g, i, 12, 114, 42, 8, accent, 200);
                    }
                }
            }
            SaveSheet(sheet, outDir, "light-punch.png");
        }
        // 10. heavy-kick
        {
            Bitmap sheet = NewSheet(heavyF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                float[] dxs = { 14f, -10f, -16f, -5f, 0f };
                float[] dys = { 0f, -8f, -10f, -4f, 0f };
                float[] angs = { 5f, -11f, -14f, -5f, 0f };
                float[] sxs = { 1.0f, 1.08f, 1.10f, 1.04f, 1.0f };
                for (int i = 0; i < heavyF; i++)
                {
                    int k = Math.Min(i, 4);
                    if (i == 1 || i == 2) DrawGlow(g, i, 36, 130, 32, 22, heavyGold, Color.White);
                    DrawSprite(g, sprite, i, dxs[k], dys[k], sxs[k], 0.96f, angs[k], 0f);
                    if (i == 1 || i == 2) DrawSwoosh(g, i, 6, 122, 58, 16, heavyGold, 235);
                }
            }
            SaveSheet(sheet, outDir, "heavy-kick.png");
        }
        // 11. special-charge
        {
            Bitmap sheet = NewSheet(specChargeF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < specChargeF; i++)
                {
                    float p = (float)(i + 1) / specChargeF;
                    DrawGlow(g, i, CenterX, 146, (int)(54 + p * 36), (int)(66 + p * 40), accent, accentInner);
                    float shake = (i % 2 == 0) ? -3f : 3f;
                    DrawSprite(g, sprite, i, shake, 0f, 1.05f, 0.87f + p * 0.05f, 0f, 0.10f + p * 0.12f);
                }
            }
            SaveSheet(sheet, outDir, "special-charge.png");
        }
        // 12. special
        {
            Bitmap sheet = NewSheet(specF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < specF; i++)
                {
                    if (isRyu)
                    {
                        if (i < 2)
                        {
                            DrawGlow(g, i, CenterX + 2, 134, 28 + i * 12, 28 + i * 12, accent, accentInner);
                            DrawSprite(g, sprite, i, 18f - i * 4f, 0f, 1.04f, 0.92f, 5f - i * 3f, 0f);
                        }
                        else if (i <= 6)
                        {
                            int blastX = Math.Max(32, 62 - (i - 2) * 8);
                            DrawSprite(g, sprite, i, 14f, -2f, 1.07f, 0.96f, -9f, 0f);
                            DrawGlow(g, i, blastX, 114, 30, 24, accent, accentInner);
                            DrawSwoosh(g, i, blastX + 10, 108, 40, 10, accent, 215);
                            DrawSwoosh(g, i, blastX + 16, 120, 28, 7, accentInner, 195);
                        }
                        else
                        {
                            DrawSprite(g, sprite, i, 6f, 0f, 1.02f, 0.98f, -3f, 0f);
                        }
                    }
                    else
                    {
                        float dx = (i >= 1 && i <= 6) ? (i % 2 == 0 ? 10f : 18f) : 10f;
                        float ang = (i >= 1 && i <= 6) ? (i % 2 == 0 ? -10f : -5f) : 0f;
                        DrawSprite(g, sprite, i, dx, (i % 2 == 0 ? -5f : 0f), 1.06f, 0.96f, ang, 0f);
                        if (i >= 1 && i <= 6)
                        {
                            int baseY = 128 + ((i * 23) % 52);
                            DrawGlow(g, i, 44, baseY + 8, 24, 16, accent, accentInner);
                            DrawSwoosh(g, i, 6, baseY, 72, 14, accent, 235);
                            DrawSwoosh(g, i, 14, (baseY + 24 > 205 ? baseY - 22 : baseY + 24), 62, 10, accentInner, 225);
                            DrawSwoosh(g, i, 10, (baseY + 42 > 215 ? baseY - 36 : baseY + 42), 52, 9, heavyGold, 200);
                        }
                    }
                }
            }
            SaveSheet(sheet, outDir, "special.png");
        }
        // 13. knockdown
        {
            Bitmap sheet = NewSheet(koF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < koF; i++)
                {
                    float t = koF <= 1 ? 1f : (float)i / (koF - 1);
                    float ang = 28f + t * 62f;
                    float rad = ang * (float)Math.PI / 180f;
                    float drawH = sprite.Height;
                    float drawW = sprite.Width;
                    float rotH = Math.Abs((float)Math.Cos(rad)) * drawH + Math.Abs((float)Math.Sin(rad)) * drawW;

                    Point origin = CellOrigin(i);
                    GraphicsState state = g.Save();
                    ConfigureCrispGraphics(g);
                    g.TranslateTransform(origin.X + CenterX, origin.Y + FootY - rotH * 0.5f);
                    g.RotateTransform(ang);
                    RectangleF dest = new RectangleF(-drawW * 0.5f, -drawH * 0.5f, drawW, drawH);
                    if (i == 0)
                    {
                        using (Bitmap tinted = TintBitmap(sprite, 0.35f))
                            g.DrawImage(tinted, dest, new RectangleF(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
                    }
                    else
                    {
                        g.DrawImage(sprite, dest, new RectangleF(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
                    }
                    g.Restore(state);
                }
            }
            SaveSheet(sheet, outDir, "knockdown.png");
        }
    }

    // Tight chest-up arcade bust portrait matching red-brawler / dragon-striker / retsu
    static void BuildBustPortrait(Bitmap rawCrop, string outPath, bool isRyu)
    {
        const int size = 512;
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        Random rand = new Random(isRyu ? 17 : 53);

        // Deep purple mottled vignette matching dragon-striker (22,12,39) & retsu (24,13,43)
        for (int y = 0; y < size; y += 2)
        {
            for (int x = 0; x < size; x += 2)
            {
                float nx = (x - size * 0.5f) / (size * 0.58f);
                float ny = (y - size * 0.44f) / (size * 0.60f);
                float dist = (float)Math.Sqrt(nx * nx + ny * ny);
                float v = Math.Max(0f, Math.Min(1f, 1f - dist * 0.88f));
                // Soft cloudy mottled texture (matching reference portraits)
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

        // Crop upper ~64% (head + shoulders + raised glove/torso) to match chest-up bust framing!
        int bustH = (int)Math.Round(rawCrop.Height * (isRyu ? 0.64f : 0.62f));
        Bitmap bust = new Bitmap(rawCrop.Width, bustH, PixelFormat.Format32bppArgb);
        using (Graphics gb = Graphics.FromImage(bust))
        {
            gb.DrawImage(rawCrop, new Rectangle(0, 0, rawCrop.Width, bustH), new Rectangle(0, 0, rawCrop.Width, bustH), GraphicsUnit.Pixel);
        }

        // 3x EPX smooth upscale -> silky crisp arcade curves without blurry mush!
        using (Bitmap s1 = Scale2x(bust))
        using (Bitmap s2 = Scale2x(s1))
        using (Bitmap s3 = Scale2x(s2))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            ConfigureCrispGraphics(g);
            // Scale to fill ~94% of portrait width/height cleanly like red-brawler & dragon-striker
            float targetScale = Math.Min((size * 0.96f) / s3.Width, (size * 0.96f) / s3.Height);
            float drawW = s3.Width * targetScale;
            float drawH = s3.Height * targetScale;
            float dx = (size - drawW) * 0.5f + (isRyu ? 6f : 0f);
            float dy = size - drawH + 8f; // flush to bottom edge like roster bust portraits!

            // Subtle crisp dark drop shadow (zero bright blue halo!)
            using (Bitmap sh = new Bitmap(s3.Width, s3.Height, PixelFormat.Format32bppArgb))
            {
                for (int sy = 0; sy < s3.Height; sy += 2)
                    for (int sx = 0; sx < s3.Width; sx += 2)
                        if (s3.GetPixel(sx, sy).A > 128)
                            for (int py = 0; py < 2; py++)
                                for (int px = 0; px < 2; px++)
                                    if (sx + px < s3.Width && sy + py < s3.Height)
                                        sh.SetPixel(sx + px, sy + py, Color.FromArgb(95, 6, 3, 14));
                g.DrawImage(sh, new RectangleF(dx + 8f, dy + 6f, drawW, drawH), new RectangleF(0, 0, s3.Width, s3.Height), GraphicsUnit.Pixel);
            }

            // Draw subtle warm gold/orange rim edge on top-left matching dragon-striker / red-brawler!
            using (Bitmap rim = new Bitmap(s3.Width, s3.Height, PixelFormat.Format32bppArgb))
            {
                for (int sy = 1; sy < s3.Height; sy++)
                    for (int sx = 1; sx < s3.Width; sx++)
                        if (s3.GetPixel(sx, sy).A > 128 && (s3.GetPixel(sx - 1, sy).A < 100 || s3.GetPixel(sx, sy - 1).A < 100))
                            rim.SetPixel(sx, sy, Color.FromArgb(145, 255, 200, 110));
                g.DrawImage(rim, new RectangleF(dx - 2f, dy - 1f, drawW, drawH), new RectangleF(0, 0, s3.Width, s3.Height), GraphicsUnit.Pixel);
            }

            g.DrawImage(s3, new RectangleF(dx, dy, drawW, drawH), new RectangleF(0, 0, s3.Width, s3.Height), GraphicsUnit.Pixel);
        }
        bust.Dispose();

        if (File.Exists(outPath)) File.Delete(outPath);
        bmp.Save(outPath, ImageFormat.Png);
        bmp.Dispose();
    }

    static void ReportBoxes(string label, string dir)
    {
        Console.WriteLine("=== BOXES: " + label + " ===");
        string[] files = { "idle", "walk-forward", "crouch", "jump", "block-high", "block-low", "hit-high", "light-punch", "heavy-kick", "special-charge", "special", "knockdown" };
        foreach (string name in files)
        {
            string p = Path.Combine(dir, name + ".png");
            using (Bitmap bmp = new Bitmap(p))
            {
                int minX = Cell, minY = Cell, maxX = -1, maxY = -1;
                for (int y = 0; y < Cell; y++)
                    for (int x = 0; x < Cell; x++)
                        if (bmp.GetPixel(x, y).A > 20)
                        {
                            if (x < minX) minX = x;
                            if (y < minY) minY = y;
                            if (x > maxX) maxX = x;
                            if (y > maxY) maxY = y;
                        }
                Console.WriteLine(string.Format("  {0,-15} R({1},{2},{3},{4})", name, minX, minY, maxX - minX + 1, maxY - minY + 1));
            }
        }
    }

    static void BuildPreview(string ryuDir, string chunDir, string outPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));
        string[] actions = { "idle", "light-punch", "heavy-kick", "special-charge", "special", "knockdown" };
        int w = (actions.Length + 1) * 160;
        int h = 2 * 180;
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(255, 24, 18, 42));
            ConfigureCrispGraphics(g);
            string[] dirs = { ryuDir, chunDir };
            string[] names = { "RYU", "CHUN-LI" };
            int[] sampleFrames = { 0, 2, 2, 2, 3, 2 };
            for (int r = 0; r < 2; r++)
            {
                int ry = r * 180;
                using (Bitmap port = new Bitmap(Path.Combine(dirs[r], "portrait.png")))
                    g.DrawImage(port, new Rectangle(10, ry + 10, 140, 140));
                using (Font fnt = new Font("Arial", 11, FontStyle.Bold))
                    g.DrawString(names[r] + " bust", fnt, Brushes.Gold, 10, ry + 154);
                for (int c = 0; c < actions.Length; c++)
                {
                    int cx = (c + 1) * 160;
                    using (Bitmap sheet = new Bitmap(Path.Combine(dirs[r], actions[c] + ".png")))
                    {
                        int frame = Math.Min(sampleFrames[c], Math.Max(0, (sheet.Width / Cell) - 1));
                        g.DrawRectangle(Pens.DarkSlateBlue, cx + 6, ry + 6, 148, 148);
                        g.DrawImage(sheet, new Rectangle(cx + 6, ry + 6, 148, 148), new Rectangle(frame * Cell, 0, Cell, Cell), GraphicsUnit.Pixel);
                    }
                    using (Font fnt = new Font("Arial", 10, FontStyle.Regular))
                        g.DrawString(actions[c], fnt, Brushes.White, cx + 10, ry + 156);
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

[RosterOptimizer]::BuildAll(
    "C:\Users\ADMIN\.gemini\antigravity\brain\0f13180d-af2b-4c62-afb8-4896fe83bf0f\.user_uploaded\media_1798517998484_ace826a5.png",
    "C:\Users\ADMIN\.gemini\antigravity\brain\0f13180d-af2b-4c62-afb8-4896fe83bf0f\.user_uploaded\media_1798518002024_61a19958.png",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Assets\GameAssets\Fighters\crane-monk",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Assets\GameAssets\Fighters\crimson-striker",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Temp\opt_preview.png"
)

# Set filterMode: 1 (Bilinear) to match every other fighter in the roster smoothly!
foreach ($dir in @("Assets\GameAssets\Fighters\crane-monk", "Assets\GameAssets\Fighters\crimson-striker")) {
    Get-ChildItem $dir -Filter "*.png.meta" | ForEach-Object {
        $text = Get-Content $_.FullName -Raw
        $updated = $text -replace 'filterMode:\s*0', 'filterMode: 1'
        if ($updated -ne $text) {
            Set-Content -Path $_.FullName -Value $updated -NoNewline
        }
    }
}

Write-Host "OPTIMIZE GEN COMPLETE."
