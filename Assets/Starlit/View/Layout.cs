using System;
using Starlit.Core;

namespace Starlit.View
{
    public readonly struct Box
    {
        public readonly int X, Y, W, H;
        public int CenterX => X + W / 2;
        public int CenterY => Y + H / 2;

        public Box(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            W = width;
            H = height;
        }

        public bool Contains(int x, int y) => x >= X && y >= Y && x < X + W && y < Y + H;
    }

    // Physical pixels are bottom-up. The game's pixel grid is top-down.
    public readonly struct Viewport
    {
        public const int Width = 270, MinHeight = 432, MaxHeight = 600;
        public readonly int Height;
        public readonly Box Screen;

        public Viewport(int left, int bottom, int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentException("Empty safe area");
            Height = Math.Max(MinHeight, Math.Min(MaxHeight, (int)Math.Round((double)height * Width / width)));
            double scale = Math.Min((double)width / Width, (double)height / Height);
            int w = Math.Max(1, (int)Math.Round(Width * scale));
            int h = Math.Max(1, (int)Math.Round(Height * scale));
            Screen = new Box(left + (width - w) / 2, bottom + (height - h) / 2, w, h);
        }

        public bool Map(int sx, int sy, out int x, out int y)
        {
            x = (sx - Screen.X) * Width / Screen.W;
            y = Height - 1 - (sy - Screen.Y) * Height / Screen.H;
            return Screen.Contains(sx, sy);
        }
    }

    public sealed class Layout
    {
        public int Height { get; }
        // The actors and HUD never move when the charge deck becomes a puzzle.
        public int Deck => Height / 3;
        public int Floor => Deck - 13;
        public int Middle => Deck + (Height - Deck) / 2;
        public int CellWidth { get; }
        public int CellHeight { get; }
        public Box Grid { get; }
        public Box Pause => new Box(230, 6, 34, 34);
        private int ItemStep => 57 + (Height - Deck - 288) / 6;
        public Box Item(int index) => new Box(10 + 63 * (index % 4),
            Height - 6 - (2 - index / 4) * ItemStep, 60, ItemStep - 5);
        public Box Skill => new Box(10, Item(0).Y - 48, 249, 41);
        public Box Left => new Box(10, Height - 46, 48, 39);
        public Box Right => new Box(63, Height - 46, 48, 39);
        public Box Turn => new Box(116, Height - 46, 56, 39);
        public Box Drop => new Box(177, Height - 46, 83, 39);
        public Box Option(int n) => new Box(22, Middle - 61 + n * 58, 226, 52);
        public Box Retry => new Box(46, Middle + 67, 178, 46);
        public Box Resume => new Box(46, Middle - 49, 178, 46);
        public Box Sound => new Box(46, Middle + 9, 178, 46);

        public Layout(int height, Confirmed rules)
        {
            Height = height;
            int available = height - Deck - 102;
            CellHeight = Math.Min(28, available / rules.rows);
            CellWidth = Math.Min(162 / rules.columns, CellHeight + 6);
            int gridHeight = CellHeight * rules.rows;
            Grid = new Box(13, Deck + 35 + (available - gridHeight) / 2,
                CellWidth * rules.columns, gridHeight);
        }

        public int EnemyX(Enemy e)
        {
            if (e == null) return 135;
            if (e.IsBoss) return 211;
            int target = 102 + e.Slot * 41;
            return target + (int)Math.Round((249 - target) * Math.Pow(1 - e.Approach, 2));
        }

        public int EnemyY(Enemy e) => Floor - (e == null ? 24 : e.IsBoss ? 42 : (e.Id % 2 == 0 ? 16 : 28));

        public void DropPoint(Pickup pickup, double duration, out int x, out int y)
        {
            double t = Math.Min(1, pickup.Age / duration);
            double progress = Math.Max(0, (t - 0.35) / 0.65);
            progress *= progress;
            int fromX = EnemyX(pickup.Source), fromY = EnemyY(pickup.Source);
            x = fromX + (int)((23 - fromX) * progress);
            y = fromY + (int)((Deck + 20 - fromY) * progress - Math.Sin(t * Math.PI) * 36);
        }
    }
}
