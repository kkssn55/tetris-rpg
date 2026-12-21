using System;
using Starlit.Core;

namespace Starlit.Tests
{
    internal static class PlayPattern
    {
        // A QA player evaluates only the current stone, with no access to future draws.
        public static (int Column, int Turns) BestMove(Balance b, PuzzleSession p)
        {
            if (p.Guided) return (p.Column, 0);
            var grid = p.Board;
            var original = new byte[grid.Width, grid.Height];
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++) original[x, y] = (byte)grid[x, y];
            var result = (p.Column, 0);
            int best = int.MinValue;
            var shape = p.Current;
            for (int rotation = 0; rotation < 4; rotation++, shape = shape.Turn())
            {
                for (int x = 0; x <= grid.Width - shape.Width; x++)
                {
                    var model = new Board(b.confirmed, original);
                    if (!model.TryDrop(shape, x, out var move)) continue;
                    int rank = 90 * move.Lines - 2 * move.Y;
                    if (move.Lines == b.confirmed.tripleRows) rank += 200;
                    int last = -1;
                    for (int col = 0; col < grid.Width; col++)
                    {
                        int top = 0;
                        for (int row = grid.Height - 1; row >= 0; row--)
                        {
                            if (model[col, row] != 0) top = Math.Max(top, row + 1);
                            else if (top > 0) rank -= 15;
                        }
                        if (last >= 0) rank -= Math.Abs(last - top);
                        last = top;
                        rank -= top * top;
                    }
                    if (rank <= best) continue;
                    best = rank;
                    result = (x, rotation);
                }
            }
            return result;
        }
        public static void CompleteBoard(GameRun run)
        {
            for (int i = 0; i < run.Settings.confirmed.pieceLimit && run.State == Phase.Puzzle; i++)
            {
                var plan = BestMove(run.Settings, run.Puzzle);
                for (int k = 0; k < plan.Turns; k++) run.Puzzle.Rotate();
                run.Puzzle.Aim(plan.Column);
                if (!run.Drop()) break;
            }
        }
    }
}
