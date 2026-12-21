using System;

namespace Starlit.Core
{
    public enum Shape { Single, Pair, Corner, Bar }

    // A single placement is one group of one to three connected stones.
    // Bit 0 is the lower-left cell. Rotate the bounding box around that origin.
    public readonly struct Piece
    {
        public readonly Shape Kind;
        public readonly int Width, Height;
        private readonly int mask;
        private const int Stride = 3;

        public static readonly Piece Bar = new Piece(Shape.Bar);

        public Piece(Shape kind)
        {
            Kind = kind;
            switch (kind)
            {
                case Shape.Single: Width = 1; Height = 1; mask = 1; break;
                case Shape.Pair: Width = 2; Height = 1; mask = 3; break;
                case Shape.Corner: Width = 2; Height = 2; mask = 11; break;
                case Shape.Bar: Width = 1; Height = 3; mask = 73; break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private Piece(Shape kind, int width, int height, int bits)
        {
            Kind = kind;
            Width = width;
            Height = height;
            mask = bits;
        }

        public bool Has(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height &&
                                         (mask & (1 << (y * Stride + x))) != 0;

        public Piece Turn()
        {
            int rotated = 0;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (Has(x, y)) rotated |= 1 << ((Width - 1 - x) * Stride + y);
            return new Piece(Kind, Height, Width, rotated);
        }
    }

    public readonly struct Placement
    {
        public readonly Piece Piece;
        public readonly int X, Y, Lines, ClearedMask;

        internal Placement(Piece piece, int x, int y, int lines, int clearedMask)
        {
            Piece = piece;
            X = x;
            Y = y;
            Lines = lines;
            ClearedMask = clearedMask;
        }
    }

    public sealed class Board
    {
        private readonly byte[,] cells;
        public int Width { get; }
        public int Height { get; }
        public int this[int x, int y] => cells[x, y];

        public Board(Confirmed rules, byte[,] initial = null)
        {
            Width = rules.columns;
            Height = rules.rows;
            if (initial != null && (initial.GetLength(0) != Width || initial.GetLength(1) != Height))
                throw new ArgumentException("Invalid initial grid dimensions");
            cells = initial == null ? new byte[Width, Height] : (byte[,])initial.Clone();
        }

        internal bool Fits(Piece piece, int left, int bottom)
        {
            if (piece.Width <= 0 || left < 0 || left > Width - piece.Width ||
                bottom < 0 || bottom > Height - piece.Height) return false;
            for (int y = 0; y < piece.Height; y++)
                for (int x = 0; x < piece.Width; x++)
                    if (piece.Has(x, y) && cells[left + x, bottom + y] != 0) return false;
            return true;
        }

        // Never teleport a stone through an overhang or a blocked ceiling.
        public int LandingY(Piece piece, int left) => LandingY(piece, left, Height - piece.Height);

        internal int LandingY(Piece piece, int left, int y)
        {
            if (!Fits(piece, left, y)) return -1;
            while (y > 0 && Fits(piece, left, y - 1)) y--;
            return y;
        }

        public bool TryDrop(Piece piece, int left, out Placement placement)
            => TryDropFrom(piece, left, Height - piece.Height, out placement);

        internal bool TryDropFrom(Piece piece, int left, int startY, out Placement placement)
        {
            int bottom = LandingY(piece, left, startY);
            placement = default;
            if (bottom < 0) return false;
            for (int y = 0; y < piece.Height; y++)
                for (int x = 0; x < piece.Width; x++)
                    if (piece.Has(x, y)) cells[left + x, bottom + y] = (byte)(1 + (int)piece.Kind);

            // Stable compaction: inspect each original row once, including adjacent full rows.
            int write = 0, mask = 0;
            for (int read = 0; read < Height; read++)
            {
                bool full = true;
                for (int x = 0; x < Width; x++)
                    if (cells[x, read] == 0) { full = false; break; }
                if (full)
                {
                    mask |= 1 << read;
                    continue;
                }
                if (write != read)
                    for (int x = 0; x < Width; x++) cells[x, write] = cells[x, read];
                write++;
            }
            for (int y = write; y < Height; y++)
                for (int x = 0; x < Width; x++) cells[x, y] = 0;
            placement = new Placement(piece, left, bottom, Height - write, mask);
            return true;
        }
    }
}
