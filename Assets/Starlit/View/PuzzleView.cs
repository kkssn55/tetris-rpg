using System;
using Starlit.Core;

namespace Starlit.View
{
    public sealed partial class GameView
    {
        private static readonly int[] Tiles = { 0xf49a4d, 0x28c6ac, 0x9673eb, 0x4cadf4 };

        private void DrawPuzzle()
        {
            var p = game.Puzzle;
            var r = settings.confirmed;
            int cell = l.Cell;
            var grid = l.Grid;
            // The frozen field is still visible behind the board.
            c.Fill(0, 0, 270, h, Base);
            c.Sprite("valley", 0, l.Floor - 370);
            c.Shade(0, 0, 270, h, Ink, 198);

            c.Label(13, 23, "별돌 퍼즐", White);
            c.Label(79, 23, "NO." + (game.Casts + 1).ToString("00"), Gold);
            int clock = p.Remaining <= 3 ? Pink : Teal;
            int tenths = (int)Math.Ceiling(p.Remaining * 10 - 1e-8);
            c.Right(206, 23, (tenths / 10) + "." + tenths % 10, clock, 2);
            c.Label(211, 23, "초", clock);
            PauseIcon();
            Gauge(10, 43, 250, 10, (int)Math.Ceiling(p.Remaining * 1000), r.timeLimitSeconds * 1000, clock);
            int titleY = (53 + grid.Y - 4) / 2;
            c.Label(12, titleY, "블록", Muted);
            c.Label(48, titleY, p.Placed + "/" + r.pieceLimit, White, 2);
            if (p.Guided)
                c.Right(257, titleY, "첫 수 도움 " + (int)Math.Ceiling(p.GuideRemaining) + "초", Gold);
            else
                c.Right(257, titleY, r.tripleRows + "줄 동시 삭제 ×" + r.tripleMultiplier, Gold);

            Plate(new Box(grid.X - 5, grid.Y - 5, grid.W + 10, grid.H + 11), 0x0c1226, 0x697698);
            int landing = p.Landing;
            int originX = grid.X + p.Column * cell;
            var piece = p.Current;
            int lastY = grid.Y + grid.H;
            for (int y = 0; y < r.rows; y++)
            {
                int py = lastY - (1 + y) * cell;
                for (int x = 0; x < r.columns; x++)
                {
                    int px = grid.X + x * cell;
                    bool aim = x >= p.Column && x < p.Column + piece.Width;
                    int bg = aim ? 0x293958 : (x + y) % 2 == 0 ? 0x1b2541 : 0x18213b;
                    c.Fill(px, py, cell - 1, cell - 1, bg);
                    c.Dot(px, py, 0x475473);
                    int stone = p.Board[x, y];
                    if (stone != 0) Block(px, py, cell, stone - 1, false);
                    else if (aim && landing >= 0 && y >= landing && (frame / 5 + y) % 3 != 0)
                        c.Fill(px + cell / 2 - 1, py + cell / 2 - 1, 2, 2, Rim);
                }
            }
            if (landing >= 0)
            {
                int landed = lastY - (landing + piece.Height) * cell;
                DrawPiece(piece, originX, landed, cell, true);
                if (landed >= grid.Y + piece.Height * cell)
                {
                    DrawPiece(piece, originX, grid.Y, cell, false);
                    int center = originX + piece.Width * cell / 2;
                    int arrow = grid.Y + piece.Height * cell + 4 + (frame / 10) % 3;
                    for (int i = 0; i < 4; i++) c.Fill(center - 3 + i, arrow + i, 7 - 2 * i, 1, Gold);
                }
            }
            else
            {
                c.Shade(originX, grid.Y, cell * piece.Width, cell * piece.Height, Pink, 145);
                c.Center(originX + piece.Width * cell / 2, grid.Y + cell / 2, "×", White, 2);
            }

            double dropAge = p.Elapsed - p.LastDropAt;
            if (p.Placed > 0 && dropAge < .22)
            {
                var last = p.Latest;
                int px = grid.X + last.X * cell;
                int py = lastY - (last.Y + last.Piece.Height) * cell;
                int glow = (int)(120 * (1 - dropAge / .22));
                for (int i = 0; i < last.Piece.Width; i++)
                {
                    int x = px + i * cell;
                    int start = grid.Y + (int)((py - grid.Y) * dropAge / .22);
                    c.Shade(x + 5, start, cell - 10, py - start, Tiles[(int)last.Piece.Kind], glow);
                    c.Star(x + cell / 2, py, Math.Max(0, glow / 30), White);
                }
            }
            foreach (var effect in effects)
            {
                if (effect.Cue != Cue.Triple && effect.Cue != Cue.Cleared) continue;
                double age = Now - effect.Start;
                if (age > .36) continue;
                for (int y = 0; y < r.rows; y++)
                {
                    if ((effect.Value & (1 << y)) == 0) continue;
                    int lineY = lastY - y * cell - cell / 2;
                    int half = Math.Max(1, (int)(cell * (.5 - age * 1.39)));
                    c.Shade(grid.X, lineY - half, grid.W, half * 2, White, (int)(235 * (1 - age / .36)));
                    for (int i = 0; i < 9; i++)
                        c.Star(grid.X + (int)(i * 17 + age * 24), lineY - (int)(age * ((i * 29) % 60)), 1, Gold);
                }
            }

            DrawRail(p);
            int hintY = (lastY + l.Drop.Y) / 2;
            string hint = "판에서 끌고 떼어 놓기";
            int hintColor = Muted;
            if (p.Guided)
            {
                hint = p.Lesson == Lesson.Triple ? "놓기를 눌러 세 줄 완성!" : "놓기를 눌러 한 줄 완성!";
                hintColor = Gold;
            }
            else if (landing < 0 || Now < ui.InvalidUntil)
            {
                hint = "빈 곳으로 이동하거나 회전";
                hintColor = Pink;
            }
            else if (p.Lesson == Lesson.Free && p.Lines == 0 && p.Elapsed < 4)
            {
                hint = "한 줄부터 아이템 효과 발동";
                hintColor = Teal;
            }
            else if (Recent(Cue.Triple, 1.65))
            {
                hint = r.tripleRows + "줄 동시 삭제! 공격력 ×" + r.tripleMultiplier;
                hintColor = Gold;
            }
            else if (Recent(Cue.Cleared, 1.05))
            {
                hint = "줄 삭제! 공격력이 올랐어요";
                hintColor = Teal;
            }
            c.Center(135, hintY, hint, hintColor);
            ArrowButton(l.Left, -1, !p.Guided);
            ArrowButton(l.Right, 1, !p.Guided);
            Button(l.Turn, "회전", false, !p.Guided);
            Button(l.Drop, "놓기", landing >= 0, landing >= 0);
        }

        private void DrawRail(PuzzleSession p)
        {
            int x = 181, y = l.Grid.Y;
            int relic = (int)game.Equipped;
            int mid = x + 38;
            Plate(new Box(x, y - 5, 76, 70), Base);
            c.Center(mid, y + 10, "다음", Muted);
            var next = p.Next;
            int mini = 11;
            if (p.Placed + 1 < settings.confirmed.pieceLimit)
                DrawPiece(next, mid - next.Width * mini / 2, y + 40 - next.Height * mini / 2, mini, false);
            else c.Center(mid, y + 39, "-", Rim, 2);

            Plate(new Box(x, y + 70, 76, 68), Base, RelicColors[relic]);
            c.Sprite(Icons[relic], mid - 12, y + 78);
            c.Center(mid, y + 118, settings.Item(game.Equipped).name, RelicColors[relic]);
            int height = l.Grid.H - 137;
            int top = y + 143;
            Plate(new Box(x, top, 76, height), Base, p.Multiplier > 1 ? Gold : Rim);
            c.Center(mid, top + 16, "삭제", Muted);
            c.Center(mid, top + 36, p.Lines + "줄", White);
            Divider(x + 8, top + 49, 60);
            c.Center(mid, top + 65, "×" + p.Multiplier, p.Multiplier > 1 ? Gold : White, 2);
            c.Center(mid, top + height - 29, "공격력", Muted);
            c.Center(mid, top + height - 12, game.Field.Power(p.Lines, p.Multiplier).ToString(), Gold, 2);
        }

        private void ArrowButton(Box b, int direction, bool active)
        {
            Button(b, "", false, active);
            for (int i = -7; i <= 7; i++)
            {
                int px = b.CenterX + direction * (4 - Math.Abs(i));
                c.Fill(px - 2, b.CenterY - 2 + i, 4, 1, active ? White : Rim);
            }
        }

        private void DrawPiece(Piece piece, int x, int y, int size, bool ghost)
        {
            for (int j = 0; j < piece.Height; j++)
                for (int i = 0; i < piece.Width; i++)
                    if (piece.Has(i, j))
                        Block(x + i * size, y + (piece.Height - 1 - j) * size, size, (int)piece.Kind, ghost);
        }

        private void Block(int x, int y, int size, int kind, bool ghost)
        {
            int tint = Tiles[kind];
            int edge = PixelCanvas.Mix(tint, White, 160);
            int dark = PixelCanvas.Mix(tint, Ink, 90);
            int w = size - 1;
            if (ghost)
            {
                int pulse = (int)(84 + 44 * Math.Sin(Now * 6));
                Bevel(x, y, w, w, PixelCanvas.Mix(edge, White, pulse));
                Bevel(x + 2, y + 2, w - 4, w - 4, PixelCanvas.Mix(Panel, tint, pulse));
                c.Star(x + w / 2, y + w / 2, 2, edge);
                return;
            }
            Bevel(x, y, w, w, dark);
            Bevel(x, y, w, w - 2, tint);
            c.Fill(x + 2, y, w - 4, 2, edge);
            c.Fill(x, y + 2, 2, w - 6, edge);
            c.Dot(x + 2, y + 2, White);
            if (size < 14) return;
            int cx = x + w / 2, cy = y + w / 2;
            c.Fill(x + 2, y + w - 4, w - 4, 2, dark);
            switch (kind)
            {
                case 0: c.Diamond(cx, cy, 4, dark); c.Diamond(cx, cy - 1, 2, edge); break;
                case 1: c.Star(cx, cy, 4, dark); c.Star(cx, cy - 1, 2, edge); break;
                case 2: c.Fill(cx - 3, cy - 3, 7, 7, dark); c.Fill(cx - 2, cy - 2, 5, 5, tint); break;
                case 3: c.Fill(cx - 1, cy - 4, 3, 9, dark); c.Fill(cx - 1, cy - 4, 1, 8, edge); break;
            }
        }
    }
}
