$ErrorActionPreference = "Stop"

$code = @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class SpriteSheetGen
{
    const int Cell = 256;
    const int Cols = 5;
    const int FootY = 227;
    const int CenterX = 128;

    public static void BuildAll(string ryuPath, string chunPath, string ryuOutDir, string chunOutDir, string previewPath)
    {
        Directory.CreateDirectory(ryuOutDir);
        Directory.CreateDirectory(chunOutDir);

        using (Bitmap ryuRaw = new Bitmap(ryuPath))
        using (Bitmap chunRaw = new Bitmap(chunPath))
        using (Bitmap ryuCrop = CropAndFlip(ryuRaw, true))
        using (Bitmap chunCrop = CropAndFlip(chunRaw, false))
        {
            BuildFighter(ryuCrop, ryuOutDir, true, 4, 5, 5, 2, 4, 2, 2, 2, 5, 5, 4, 8, 3);
            BuildFighter(chunCrop, chunOutDir, false, 8, 6, 6, 2, 4, 2, 2, 3, 5, 5, 3, 8, 4);

            BuildPortrait(ryuCrop, Path.Combine(ryuOutDir, "portrait.png"), true);
            BuildPortrait(chunCrop, Path.Combine(chunOutDir, "portrait.png"), false);
        }

        BuildPreview(ryuOutDir, chunOutDir, previewPath);
    }

    static Bitmap CropAndFlip(Bitmap src, bool flipX)
    {
        int minX = src.Width, minY = src.Height, maxX = -1, maxY = -1;
        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                if (src.GetPixel(x, y).A > 16)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }
        int w = maxX - minX + 1;
        int h = maxY - minY + 1;
        Bitmap dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int sx = flipX ? (maxX - x) : (minX + x);
                int sy = minY + y;
                Color c = src.GetPixel(sx, sy);
                dst.SetPixel(x, y, c.A > 128 ? Color.FromArgb(255, c.R, c.G, c.B) : Color.Transparent);
            }
        }
        return dst;
    }

    static Bitmap NewSheet(int frameCount)
    {
        int rows = Math.Max(1, (frameCount + Cols - 1) / Cols);
        Bitmap bmp = new Bitmap(Cols * Cell, rows * Cell, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
        }
        return bmp;
    }

    static Point CellOrigin(int idx)
    {
        return new Point((idx % Cols) * Cell, (idx / Cols) * Cell);
    }

    static void ConfigurePixelGraphics(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.None;
        g.CompositingQuality = CompositingQuality.HighSpeed;
    }

    static void DrawSprite(Graphics g, Bitmap sprite, int cellIdx,
        float dx, float dy, float scaleX, float scaleY,
        float angleDeg, float tintWhite, int baseScale, float pivotBottomRatio)
    {
        Point origin = CellOrigin(cellIdx);
        float drawW = sprite.Width * baseScale * scaleX;
        float drawH = sprite.Height * baseScale * scaleY;

        float footAnchorX = origin.X + CenterX + dx;
        float footAnchorY = origin.Y + FootY + dy;

        GraphicsState state = g.Save();
        ConfigurePixelGraphics(g);

        float rotPivotY = footAnchorY - drawH * pivotBottomRatio;
        g.TranslateTransform(footAnchorX, rotPivotY);
        if (Math.Abs(angleDeg) > 0.01f) g.RotateTransform(angleDeg);

        RectangleF dest = new RectangleF(-drawW * 0.5f, -drawH * (1f - pivotBottomRatio), drawW, drawH);

        if (tintWhite > 0.01f)
        {
            using (Bitmap tinted = TintBitmap(sprite, tintWhite))
            {
                g.DrawImage(tinted, dest, new RectangleF(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
            }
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
        {
            for (int x = 0; x < src.Width; x++)
            {
                Color c = src.GetPixel(x, y);
                if (c.A == 0) continue;
                int r = (int)Math.Min(255, c.R + (255 - c.R) * amount);
                int gg = (int)Math.Min(255, c.G + (255 - c.G) * amount);
                int b = (int)Math.Min(255, c.B + (255 - c.B) * amount);
                dst.SetPixel(x, y, Color.FromArgb(c.A, r, gg, b));
            }
        }
        return dst;
    }

    static void DrawPixelBurst(Graphics g, int cellIdx, int cx, int cy, int rx, int ry, Color outer, Color inner)
    {
        Point origin = CellOrigin(cellIdx);
        int step = 3;
        for (int y = -ry; y <= ry; y += step)
        {
            for (int x = -rx; x <= rx; x += step)
            {
                float nx = (float)x / Math.Max(1, rx);
                float ny = (float)y / Math.Max(1, ry);
                float d = nx * nx + ny * ny;
                if (d <= 1.0f)
                {
                    Color col = d < 0.36f ? inner : outer;
                    int alpha = d < 0.36f ? 245 : (int)(210 * (1.0f - (d - 0.36f) / 0.64f));
                    using (SolidBrush br = new SolidBrush(Color.FromArgb(Math.Max(40, Math.Min(255, alpha)), col)))
                    {
                        g.FillRectangle(br, origin.X + cx + x, origin.Y + cy + y, step, step);
                    }
                }
            }
        }
    }

    static void DrawSlashStreak(Graphics g, int cellIdx, int x0, int y0, int w, int h, Color c, int alpha)
    {
        Point origin = CellOrigin(cellIdx);
        // Tapered pixel-stepped arcade swoosh (pointed tips, crisp core)
        int step = 3;
        int cy = y0 + h / 2;
        using (SolidBrush brOuter = new SolidBrush(Color.FromArgb(alpha, c)))
        using (SolidBrush brCore = new SolidBrush(Color.FromArgb(Math.Min(255, alpha + 30), Color.White)))
        {
            for (int x = 0; x < w; x += step)
            {
                float t = (float)x / Math.Max(1, w - step);
                float taper = (float)Math.Sin(t * Math.PI); // 0 at tips, 1 in middle
                int hh = Math.Max(step, (int)Math.Round(h * taper / step) * step);
                int px = Math.Max(origin.X, Math.Min(origin.X + Cell - step, origin.X + x0 + x));
                int py = Math.Max(origin.Y, Math.Min(origin.Y + Cell - hh, origin.Y + cy - hh / 2));
                g.FillRectangle(brOuter, px, py, step, hh);
                if (hh >= step * 3)
                {
                    int ch = Math.Max(step, hh / 3 / step * step);
                    g.FillRectangle(brCore, px, origin.Y + cy - ch / 2, step, ch);
                }
            }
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
        Color accentInner = isRyu ? Color.FromArgb(224, 247, 255) : Color.FromArgb(239, 246, 255);
        Color heavyGold = Color.FromArgb(250, 204, 21);

        // 1. idle
        {
            Bitmap sheet = NewSheet(idleF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < idleF; i++)
                {
                    float t = (float)i / idleF * (float)(Math.PI * 2.0);
                    float bob = (float)Math.Round(Math.Sin(t) * 2.0);
                    float sy = 1.0f + (float)Math.Sin(t) * 0.025f;
                    float sx = 1.0f - (float)Math.Sin(t) * 0.015f;
                    DrawSprite(g, sprite, i, 0f, bob, sx, sy, 0f, 0f, 3, 0f);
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
                    float hop = -(float)Math.Abs(Math.Sin(p * Math.PI * 2.0)) * 9f;
                    float tilt = -4.5f - (float)Math.Sin(p * Math.PI * 2.0) * 2.5f;
                    DrawSprite(g, sprite, i, -4f, hop, 1.02f, 0.99f, tilt, 0f, 3, 0f);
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
                    float hop = -(float)Math.Abs(Math.Sin(p * Math.PI * 2.0)) * 7f;
                    float tilt = 4f + (float)Math.Sin(p * Math.PI * 2.0) * 2f;
                    DrawSprite(g, sprite, i, 4f, hop, 1.0f, 1.0f, tilt, 0f, 3, 0f);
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
                    float sy = i == 0 ? 0.80f : 0.70f;
                    float sx = i == 0 ? 1.06f : 1.12f;
                    DrawSprite(g, sprite, i, 0f, 0f, sx, sy, 0f, 0f, 3, 0f);
                }
            }
            SaveSheet(sheet, outDir, "crouch.png");
        }

        // 5. jump
        {
            Bitmap sheet = NewSheet(jumpF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                float[] dys = { 0f, -24f, -38f, -12f };
                float[] sxs = { 1.06f, 0.96f, 0.96f, 1.03f };
                float[] sys = { 0.86f, 1.05f, 1.06f, 0.95f };
                float[] angs = { -2f, -6f, -8f, 3f };
                for (int i = 0; i < jumpF; i++)
                {
                    int k = Math.Min(i, 3);
                    DrawSprite(g, sprite, i, 0f, dys[k], sxs[k], sys[k], angs[k], 0f, 3, 0f);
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
                    DrawSprite(g, sprite, i, 6f + i * 2f, 0f, 0.98f, 0.98f, 5f, 0f, 3, 0f);
                    DrawSlashStreak(g, i, 64, 72 + i * 6, 9, 84, accent, 200);
                    DrawSlashStreak(g, i, 73, 84 + i * 6, 6, 60, accentInner, 180);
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
                    DrawSprite(g, sprite, i, 5f + i * 2f, 0f, 1.09f, 0.72f, 4f, 0f, 3, 0f);
                    DrawSlashStreak(g, i, 64, 126 + i * 4, 9, 72, accent, 200);
                    DrawSlashStreak(g, i, 73, 136 + i * 4, 6, 50, accentInner, 180);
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
                    float tint = i == 0 ? 0.55f : 0.18f;
                    DrawSprite(g, sprite, i, 10f + i * 8f, -4f, 0.96f, 1.02f, 10f + i * 5f, tint, 3, 0f);
                }
            }
            SaveSheet(sheet, outDir, "hit-high.png");
        }

        // 9. light-punch
        {
            Bitmap sheet = NewSheet(lightF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                float[] dxs = { 8f, -10f, -16f, -6f, 0f };
                float[] angs = { 3f, -7f, -10f, -4f, 0f };
                float[] sxs = { 0.98f, 1.05f, 1.07f, 1.02f, 1.0f };
                for (int i = 0; i < lightF; i++)
                {
                    int k = Math.Min(i, 4);
                    DrawSprite(g, sprite, i, dxs[k], 0f, sxs[k], 0.98f, angs[k], 0f, 3, 0f);
                    if (i == 1 || i == 2)
                    {
                        DrawSlashStreak(g, i, 6, 98, 50, 12, Color.FromArgb(248, 250, 252), 230);
                        DrawSlashStreak(g, i, 12, 114, 38, 6, accent, 200);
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
                float[] dxs = { 14f, -12f, -18f, -6f, 0f };
                float[] dys = { 0f, -8f, -10f, -4f, 0f };
                float[] angs = { 5f, -12f, -15f, -6f, 0f };
                float[] sxs = { 1.0f, 1.08f, 1.10f, 1.04f, 1.0f };
                for (int i = 0; i < heavyF; i++)
                {
                    int k = Math.Min(i, 4);
                    if (i == 1 || i == 2)
                    {
                        DrawPixelBurst(g, i, 34, 128, 24, 16, heavyGold, Color.White);
                    }
                    DrawSprite(g, sprite, i, dxs[k], dys[k], sxs[k], 0.96f, angs[k], 0f, 3, 0f);
                    if (i == 1 || i == 2)
                    {
                        DrawSlashStreak(g, i, 6, 122, 54, 15, heavyGold, 235);
                    }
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
                    DrawPixelBurst(g, i, CenterX, 144, (int)(44 + p * 34), (int)(54 + p * 40), accent, accentInner);
                    float shake = (i % 2 == 0) ? -3f : 3f;
                    DrawSprite(g, sprite, i, shake, 0f, 1.06f, 0.86f + p * 0.06f, 0f, 0.14f + p * 0.14f, 3, 0f);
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
                            DrawPixelBurst(g, i, CenterX + 2, 132, 22 + i * 10, 22 + i * 10, accent, accentInner);
                            DrawSprite(g, sprite, i, 18f - i * 4f, 0f, 1.04f, 0.92f, 5f - i * 3f, 0f, 3, 0f);
                        }
                        else if (i <= 6)
                        {
                            int blastX = Math.Max(30, 62 - (i - 2) * 8);
                            DrawSprite(g, sprite, i, 12f, -2f, 1.07f, 0.96f, -9f, 0f, 3, 0f);
                            DrawPixelBurst(g, i, blastX, 114, 24, 20, accent, accentInner);
                            DrawSlashStreak(g, i, blastX + 10, 108, 36, 9, accent, 210);
                            DrawSlashStreak(g, i, blastX + 16, 120, 26, 6, accentInner, 195);
                        }
                        else
                        {
                            DrawSprite(g, sprite, i, 6f, 0f, 1.02f, 0.98f, -3f, 0f, 3, 0f);
                        }
                    }
                    else
                    {
                        float dx = (i >= 1 && i <= 6) ? (i % 2 == 0 ? 8f : 16f) : 10f;
                        float ang = (i >= 1 && i <= 6) ? (i % 2 == 0 ? -11f : -5f) : 0f;
                        DrawSprite(g, sprite, i, dx, (i % 2 == 0 ? -5f : 0f), 1.06f, 0.96f, ang, 0f, 3, 0f);
                        if (i >= 1 && i <= 6)
                        {
                            int baseY = 128 + ((i * 23) % 52);
                            DrawSlashStreak(g, i, 6, baseY, 72, 12, accent, 235);
                            DrawSlashStreak(g, i, 12, (baseY + 24 > 205 ? baseY - 22 : baseY + 24), 62, 9, accentInner, 225);
                            DrawSlashStreak(g, i, 10, (baseY + 42 > 215 ? baseY - 36 : baseY + 42), 52, 9, heavyGold, 200);
                            DrawPixelBurst(g, i, 42, baseY + 6, 16, 12, accent, accentInner);
                        }
                    }
                }
            }
            SaveSheet(sheet, outDir, "special.png");
        }

        // 13. knockdown (centered inside cell, flat resting cleanly at FootY)
        {
            Bitmap sheet = NewSheet(koF);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                for (int i = 0; i < koF; i++)
                {
                    float t = koF <= 1 ? 1f : (float)i / (koF - 1);
                    float ang = 28f + t * 62f; // 28 -> 90 degrees
                    float rad = ang * (float)Math.PI / 180f;
                    float drawH = sprite.Height * 3f;
                    float drawW = sprite.Width * 3f;
                    // Vertical height of rotated bounding box so bottom edge sits strictly on FootY
                    float rotH = Math.Abs((float)Math.Cos(rad)) * drawH + Math.Abs((float)Math.Sin(rad)) * drawW;
                    float centerOffsetFromFoot = -rotH * 0.5f;

                    Point origin = CellOrigin(i);
                    GraphicsState state = g.Save();
                    ConfigurePixelGraphics(g);
                    g.TranslateTransform(origin.X + CenterX, origin.Y + FootY + centerOffsetFromFoot);
                    g.RotateTransform(ang);
                    RectangleF dest = new RectangleF(-drawW * 0.5f, -drawH * 0.5f, drawW, drawH);
                    if (i == 0)
                    {
                        using (Bitmap tinted = TintBitmap(sprite, 0.35f))
                        {
                            g.DrawImage(tinted, dest, new RectangleF(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
                        }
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

    static void BuildPortrait(Bitmap sprite, string outPath, bool isRyu)
    {
        const int size = 512;
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        Random rand = new Random(isRyu ? 42 : 99);

        for (int y = 0; y < size; y += 2)
        {
            for (int x = 0; x < size; x += 2)
            {
                float nx = (x - size * 0.5f) / (size * 0.55f);
                float ny = (y - size * 0.42f) / (size * 0.58f);
                float dist = (float)Math.Sqrt(nx * nx + ny * ny);
                float v = Math.Max(0f, Math.Min(1f, 1f - dist * 0.85f));
                float n = (float)(rand.NextDouble() * 14.0 - 7.0);

                int r = (int)Math.Max(10, Math.Min(255, 22 + v * 34 + n));
                int gg = (int)Math.Max(8, Math.Min(255, 13 + v * 20 + n * 0.6f));
                int b = (int)Math.Max(20, Math.Min(255, 44 + v * 52 + n * 1.2f));
                Color col = Color.FromArgb(255, r, gg, b);
                for (int py = 0; py < 2; py++)
                    for (int px = 0; px < 2; px++)
                        if (x + px < size && y + py < size)
                            bmp.SetPixel(x + px, y + py, col);
            }
        }

        using (Graphics g = Graphics.FromImage(bmp))
        {
            ConfigurePixelGraphics(g);

            Color glowCol = isRyu ? Color.FromArgb(70, 56, 189, 248) : Color.FromArgb(70, 96, 165, 250);
            for (int rad = 220; rad >= 60; rad -= 16)
            {
                int a = (int)(10 + (220 - rad) * 0.14);
                using (SolidBrush br = new SolidBrush(Color.FromArgb(Math.Min(45, a), glowCol.R, glowCol.G, glowCol.B)))
                {
                    g.FillEllipse(br, size / 2 - rad, size / 2 - rad - 10, rad * 2, rad * 2);
                }
            }

            int scale = 7;
            int drawW = sprite.Width * scale;
            int drawH = sprite.Height * scale;
            int dx = (size - drawW) / 2;
            int dy = size - drawH - 28;
            if (dy < 24) dy = (size - drawH) / 2;

            using (Bitmap shadow = new Bitmap(sprite.Width, sprite.Height, PixelFormat.Format32bppArgb))
            {
                for (int sy = 0; sy < sprite.Height; sy++)
                    for (int sx = 0; sx < sprite.Width; sx++)
                        if (sprite.GetPixel(sx, sy).A > 128)
                            shadow.SetPixel(sx, sy, Color.FromArgb(115, 8, 4, 18));
                g.DrawImage(shadow, new Rectangle(dx + 10, dy + 12, drawW, drawH),
                    new Rectangle(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
            }

            g.DrawImage(sprite, new Rectangle(dx, dy, drawW, drawH),
                new Rectangle(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
        }

        if (File.Exists(outPath)) File.Delete(outPath);
        bmp.Save(outPath, ImageFormat.Png);
        bmp.Dispose();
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
            ConfigurePixelGraphics(g);

            string[] dirs = { ryuDir, chunDir };
            string[] names = { "RYU", "CHUN-LI" };
            int[] sampleFrames = { 0, 2, 2, 2, 3, 2 };

            for (int r = 0; r < 2; r++)
            {
                int ry = r * 180;
                using (Bitmap port = new Bitmap(Path.Combine(dirs[r], "portrait.png")))
                {
                    g.DrawImage(port, new Rectangle(10, ry + 10, 140, 140));
                }
                using (Font fnt = new Font("Arial", 11, FontStyle.Bold))
                {
                    g.DrawString(names[r] + " portrait", fnt, Brushes.Gold, 10, ry + 154);
                }
                for (int c = 0; c < actions.Length; c++)
                {
                    int cx = (c + 1) * 160;
                    using (Bitmap sheet = new Bitmap(Path.Combine(dirs[r], actions[c] + ".png")))
                    {
                        int frame = Math.Min(sampleFrames[c], Math.Max(0, (sheet.Width / Cell) - 1));
                        Rectangle src = new Rectangle(frame * Cell, 0, Cell, Cell);
                        g.DrawRectangle(Pens.DarkSlateBlue, cx + 6, ry + 6, 148, 148);
                        g.DrawImage(sheet, new Rectangle(cx + 6, ry + 6, 148, 148), src, GraphicsUnit.Pixel);
                    }
                    using (Font fnt = new Font("Arial", 10, FontStyle.Regular))
                    {
                        g.DrawString(actions[c], fnt, Brushes.White, cx + 10, ry + 156);
                    }
                }
            }
        }
        bmp.Save(outPath, ImageFormat.Png);
        bmp.Dispose();
    }
}
'@

Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing

[SpriteSheetGen]::BuildAll(
    "C:\Users\ADMIN\.gemini\antigravity\brain\0f13180d-af2b-4c62-afb8-4896fe83bf0f\.user_uploaded\media_1798517998484_ace826a5.png",
    "C:\Users\ADMIN\.gemini\antigravity\brain\0f13180d-af2b-4c62-afb8-4896fe83bf0f\.user_uploaded\media_1798518002024_61a19958.png",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Assets\GameAssets\Fighters\crane-monk",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Assets\GameAssets\Fighters\crimson-striker",
    "C:\Users\ADMIN\Desktop\pokemon\Street_Fight\Temp\ryu_chunli_preview.png"
)

foreach ($dir in @("Assets\GameAssets\Fighters\crane-monk", "Assets\GameAssets\Fighters\crimson-striker")) {
    Get-ChildItem $dir -Filter "*.png.meta" | ForEach-Object {
        $text = Get-Content $_.FullName -Raw
        $updated = $text -replace 'filterMode:\s*1', 'filterMode: 0'
        if ($updated -ne $text) {
            Set-Content -Path $_.FullName -Value $updated -NoNewline
        }
    }
}

Write-Host "DONE! Generated Ryu (crane-monk slot) and Chun-Li (crimson-striker slot) sheets + portraits + set filterMode=Point."
