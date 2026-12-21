using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Starlit.View
{
    // The texture is read once on load. One opaque RGB frame is uploaded per repaint.
    public sealed class Atlas
    {
        private readonly Dictionary<string, Box> sprites = new Dictionary<string, Box>();
        private readonly Dictionary<char, Box> glyphs = new Dictionary<char, Box>();
        internal readonly int[] Pixels;
        internal readonly int Width;
        public Box this[string key] => sprites[key];

        public Atlas(int width, int height, byte[] rgba, string map, bool bottomUp)
        {
            if (rgba.Length != width * height * 4) throw new ArgumentException("Atlas must be RGBA32");
            Width = width;
            Pixels = new int[width * height];
            for (int y = 0; y < height; y++)
            {
                int src = (bottomUp ? height - y - 1 : y) * width * 4;
                for (int x = 0; x < width; x++, src += 4)
                    Pixels[y * width + x] = rgba[src + 3] == 0 ? -1 :
                        (rgba[src] << 16) | (rgba[src + 1] << 8) | rgba[src + 2];
            }
            using (var reader = new StringReader(map))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length == 0) continue;
                    var entry = line.Split(' ');
                    var box = new Box(Number(entry[1]), Number(entry[2]), Number(entry[3]), Number(entry[4]));
                    if (box.X + box.W > width || box.Y + box.H > height)
                        throw new ArgumentException("Out of bounds: " + entry[0]);
                    if (entry[0][0] == 'u') glyphs.Add((char)Number(entry[0].Substring(1)), box);
                    else sprites.Add(entry[0], box);
                }
            }
        }

        private static int Number(string s) => int.Parse(s, CultureInfo.InvariantCulture);
        internal Box Glyph(char ch) => glyphs.TryGetValue(ch, out var tile) ? tile : glyphs['?'];
    }

    public sealed class PixelCanvas
    {
        private const int Width = Viewport.Width;
        private readonly Atlas atlas;
        public int[] Pixels { get; }
        public int Height { get; }

        public PixelCanvas(Atlas source, int height)
        {
            atlas = source;
            Height = height;
            Pixels = new int[Width * height];
        }

        public void CopyToTexture(byte[] rgba)
        {
            if (rgba.Length != Pixels.Length * 4) throw new ArgumentException("Frame size mismatch");
            for (int y = 0; y < Height; y++)
            {
                int dst = (Height - 1 - y) * Width * 4;
                for (int i = y * Width, end = i + Width; i < end; i++)
                {
                    int color = Pixels[i];
                    rgba[dst++] = (byte)(color >> 16);
                    rgba[dst++] = (byte)(color >> 8);
                    rgba[dst++] = (byte)color;
                    rgba[dst++] = 255;
                }
            }
        }

        public void Dot(int x, int y, int color)
        {
            if ((uint)x < Width && (uint)y < Height) Pixels[y * Width + x] = color;
        }

        public void Fill(int x, int y, int w, int h, int color)
        {
            int endY = Math.Min(y + h, Height);
            int endX = Math.Min(x + w, Width);
            int startX = Math.Max(0, x);
            for (int j = Math.Max(0, y); j < endY; j++)
                for (int i = j * Width + startX, end = j * Width + endX; i < end; i++)
                    Pixels[i] = color;
        }

        public static int Mix(int a, int b, int alpha)
        {
            int inverse = 256 - alpha;
            long rb = (long)(a & 0xff00ff) * inverse + (long)(b & 0xff00ff) * alpha;
            int green = (a & 0xff00) * inverse + (b & 0xff00) * alpha;
            return ((int)(rb >> 8) & 0xff00ff) | ((green >> 8) & 0xff00);
        }

        public void Shade(int x, int y, int w, int h, int color, int alpha)
        {
            int endY = Math.Min(y + h, Height), endX = Math.Min(x + w, Width);
            int startX = Math.Max(0, x);
            for (int j = Math.Max(0, y); j < endY; j++)
                for (int i = j * Width + startX, end = j * Width + endX; i < end; i++)
                    Pixels[i] = Mix(Pixels[i], color, alpha);
        }

        public void Line(int x, int y, int xx, int yy, int color)
        {
            int dx = Math.Abs(xx - x), sx = x < xx ? 1 : -1;
            int dy = -Math.Abs(yy - y), sy = y < yy ? 1 : -1;
            int error = dx + dy;
            while (true)
            {
                Dot(x, y, color);
                if (x == xx && y == yy) break;
                int e = 2 * error;
                if (e >= dy) { error += dy; x += sx; }
                if (e <= dx) { error += dx; y += sy; }
            }
        }

        public void Star(int x, int y, int radius, int color)
        {
            Fill(x - radius, y, 2 * radius + 1, 1, color);
            Fill(x, y - radius, 1, 2 * radius + 1, color);
        }

        public void Diamond(int x, int y, int r, int color)
        {
            for (int j = -r; j <= r; j++)
            {
                int t = r - Math.Abs(j);
                Fill(x - t, y + j, t * 2 + 1, 1, color);
            }
        }

        public void Sprite(string name, int x, int y, int tint = -1)
            => Blit(atlas[name], x, y, tint, 1);

        public void Blit(Box source, int x, int y, int tint = -1, int scale = 1)
        {
            if (scale == 1)
            {
                int endY = Math.Min(source.H, Height - y);
                int left = Math.Max(0, -x), right = Math.Min(source.W, Width - x);
                for (int j = Math.Max(0, -y); j < endY; j++)
                {
                    int from = (source.Y + j) * atlas.Width + source.X;
                    int dst = (y + j) * Width + x;
                    for (int i = left; i < right; i++)
                    {
                        int pixel = atlas.Pixels[from + i];
                        if (pixel >= 0) Pixels[dst + i] = tint < 0 ? pixel : tint;
                    }
                }
                return;
            }
            for (int j = 0; j < source.H; j++)
                for (int i = 0; i < source.W; i++)
                {
                    int pixel = atlas.Pixels[(source.Y + j) * atlas.Width + source.X + i];
                    if (pixel >= 0)
                        Fill(x + i * scale, y + j * scale, scale, scale, tint < 0 ? pixel : tint);
                }
        }

        public int Measure(string text, int scale = 1)
        {
            int width = 0;
            foreach (char c in text) width += c == ' ' ? 5 : atlas.Glyph(c).W + 1;
            return Math.Max(0, width - 1) * scale;
        }

        public void Label(int x, int centerY, string text, int color, int scale = 1, bool shadow = false)
        {
            if (shadow) Label(x, centerY + scale, text, 0x0c1025, scale);
            foreach (char c in text)
            {
                if (c == ' ') { x += 5 * scale; continue; }
                var source = atlas.Glyph(c);
                Blit(source, x, centerY - source.H * scale / 2, color, scale);
                x += (source.W + 1) * scale;
            }
        }

        public void Center(int x, int y, string text, int color, int scale = 1, bool shadow = false)
            => Label(x - Measure(text, scale) / 2, y, text, color, scale, shadow);

        public void Right(int x, int y, string text, int color, int scale = 1, bool shadow = false)
            => Label(x - Measure(text, scale), y, text, color, scale, shadow);
    }
}
