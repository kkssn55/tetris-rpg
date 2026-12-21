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
            int cw = l.CellWidth, ch = l.CellHeight;
            var grid = l.Grid;
            int bar = l.Deck + 17;
            c.Label(12, bar, "블록", Muted);
            c.Label(45, bar, p.Placed + "/" + r.pieceLimit, White, 2);
            int clock = p.Remaining <= 3 ? Pink : Teal;
            int tenths = (int)Math.Ceiling(p.Remaining * 10 - 1e-8);
            Gauge(111, bar - 5, 78, 10, (int)Math.Ceiling(p.Remaining * 1000),
                r.timeLimitSeconds * 1000, clock);
            c.Right(242, bar, (tenths / 10) + "." + tenths % 10, clock, 2);
            c.Label(246, bar, "초", clock);

            Plate(new Box(grid.X - 5, grid.Y - 5, grid.W + 10, grid.H + 11), 0x0c1226, 0x697698);
            int landing = p.Finished ? -1 : p.Landing;
            int originX = grid.X + p.Column * cw;
            var piece = p.Current;
            int lastY = grid.Y + grid.H;
            int fallingY = lastY - (int)Math.Round((p.FallY + piece.Height) * ch);
            for (int y = 0; y < r.rows; y++)
            {
                int py = lastY - (1 + y) * ch;
                for (int x = 0; x < r.columns; x++)
                {
                    int px = grid.X + x * cw;
                    bool aim = !p.Finished && x >= p.Column && x < p.Column + piece.Width;
                    int bg = aim ? 0x293958 : (x + y) % 2 == 0 ? 0x1b2541 : 0x18213b;
                    c.Fill(px, py, cw - 1, ch - 1, bg);
                    c.Dot(px, py, 0x475473);
                    int stone = p.Board[x, y];
                    if (stone != 0) Block(px, py, cw, ch, stone - 1, false);
                    else if (aim && landing >= 0 && y >= landing && y < p.FallY &&
                             (frame / 5 + y) % 3 != 0)
                        c.Fill(px + cw / 2 - 1, py + ch / 2 - 1, 2, 2, Rim);
                }
            }
            if (landing >= 0)
            {
                int landed = lastY - (landing + piece.Height) * ch;
                if (fallingY < landed) DrawPiece(piece, originX, landed, cw, ch, true);
                DrawPiece(piece, originX, fallingY, cw, ch, false);
                int center = originX + piece.Width * cw / 2;
                int arrow = fallingY + piece.Height * ch + 4 + (frame / 10) % 3;
                if (arrow + 3 < landed)
                    for (int i = 0; i < 4; i++) c.Fill(center - 3 + i, arrow + i, 7 - 2 * i, 1, Gold);
                if (p.Grounded)
                    c.Fill(originX + 1, fallingY + piece.Height * ch - 2, piece.Width * cw - 3, 2, Gold);
            }
            else if (!p.Finished)
            {
                c.Shade(originX, grid.Y, cw * piece.Width, ch * piece.Height, Pink, 145);
                c.Center(originX + piece.Width * cw / 2, grid.Y + ch / 2, "×", White, 2);
            }

            double dropAge = p.Elapsed - p.LastDropAt + (p.Finished ? game.PhaseTime : 0);
            if (p.Placed > 0 && dropAge < .22)
            {
                var last = p.Latest;
                int px = grid.X + last.X * cw;
                int py = lastY - (last.Y + last.Piece.Height) * ch;
                int glow = (int)(120 * (1 - dropAge / .22));
                for (int i = 0; i < last.Piece.Width; i++)
                {
                    int x = px + i * cw;
                    int start = py - (int)((py - grid.Y) * (1 - dropAge / .22));
                    c.Shade(x + 5, start, cw - 10, py - start, Tiles[(int)last.Piece.Kind], glow);
                    c.Star(x + cw / 2, py, Math.Max(0, glow / 30), White);
                }
            }

            DrawRail(p);
            if (p.Finished) return;
            int hintY = (lastY + l.Drop.Y + 5) / 2;
            string hint = "판에서 끌고 떼어 놓기";
            int hintColor = Muted;
            if (p.Guided)
            {
                hint = "놓기로 " + (p.Lesson == Lesson.Triple ? "세 줄" : "한 줄") + " 완성  ·  " +
                    (int)Math.Ceiling(p.GuideRemaining) + "초 뒤 자동";
                hintColor = Gold;
            }
            else if (landing < 0 || Now < ui.InvalidUntil)
            {
                hint = "빈 곳으로 이동하거나 회전";
                hintColor = Pink;
            }
            else if (Recent(Cue.Triple, 1.65))
            {
                hint = r.tripleRows + "줄 동시 삭제! 공격력 ×" + r.tripleMultiplier;
                hintColor = Gold;
            }
            else if (Recent(Cue.Cleared, 1.25))
            {
                hint = p.Combo > 1 ? p.Combo + "콤보!  추가 피해 +" +
                    (p.Combo - 1) * settings.prototype.combat.comboBonus :
                    p.Latest.Lines == 2 ? "두 줄 동시!  추가 피해 +" + settings.prototype.combat.doubleBonus :
                    "줄 삭제! 연속 삭제로 콤보";
                hintColor = Teal;
            }
            else if (p.Lesson == Lesson.Free && p.Lines == 0)
            {
                hint = "한 줄부터 스킬 효과 발동";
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
            var grid = l.Grid;
            int x = grid.X + grid.W + 12, w = 261 - x, mid = x + w / 2;
            int y = grid.Y - 5;
            int card = grid.H / 4 + 6;
            int relic = (int)game.Equipped;
            Plate(new Box(x, y, w, card), Base);
            c.Center(mid, y + 12, "다음", Muted);
            var next = p.Next;
            int mini = Math.Min(12, (card - 23) / 3);
            if (!p.Finished && p.Placed + 1 < settings.confirmed.pieceLimit)
                DrawPiece(next, mid - next.Width * mini / 2, y + (card + 16 - next.Height * mini) / 2,
                    mini, mini, false);
            else c.Center(mid, y + (card + 16) / 2, "-", Rim, 2);

            y += card + 5;
            Plate(new Box(x, y, w, card), Base, RelicColors[relic]);
            c.Sprite(Icons[relic], mid - 12, y + card / 2 - 21);
            c.Center(mid, y + card / 2 + 13, settings.Item(game.Equipped).name, RelicColors[relic]);
            y += card + 5;
            int height = grid.Y + grid.H + 6 - y;
            Plate(new Box(x, y, w, height), Base, p.Multiplier > 1 ? Gold : Rim);
            bool compact = height < 93;
            c.Center(mid, y + 13, compact ? p.Lines + "줄  ×" + p.Multiplier : p.Lines + "줄 삭제",
                compact && p.Multiplier > 1 ? Gold : White);
            c.Center(mid, y + 30, p.Combo + "콤보", p.Combo > 1 ? Teal : Muted);
            if (height > 100) Divider(x + 8, y + 44, w - 16);
            int multY = y + (height > 100 ? height / 2 : 46);
            if (!compact) c.Center(mid, multY, "×" + p.Multiplier, p.Multiplier > 1 ? Gold : White, 2);
            c.Center(mid, y + height - 32, "공격력", Muted);
            c.Center(mid, y + height - 15, game.Field.Power(p).ToString(), Gold, 2);
        }

        // Each cleared row sends energy from the actual row position into the keeper's staff.
        // Only the single settlement cast deals damage.
        private void DrawChargeTrails()
        {
            foreach (var effect in effects)
            {
                if (effect.Cue != Cue.Triple && effect.Cue != Cue.Cleared) continue;
                double age = Now - effect.Start;
                if (age > .85) continue;
                int tone = effect.Cue == Cue.Triple ? Gold : RelicColors[(int)game.Equipped];
                var grid = l.Grid;
                for (int row = 0; row < settings.confirmed.rows; row++)
                {
                    if ((effect.Value & (1 << row)) == 0) continue;
                    int lineY = grid.Y + grid.H - row * l.CellHeight - l.CellHeight / 2;
                    if (age < .32)
                    {
                        int half = Math.Max(1, (int)(l.CellHeight * (.5 - age * 1.55)));
                        c.Shade(grid.X, lineY - half, grid.W, half * 2, White, (int)(234 * (1 - age / .32)));
                        for (int i = 0; i < 9; i++)
                            c.Star(grid.X + i * grid.W / 9 + (int)(age * 24),
                                lineY - (int)(age * ((i * 29) % 60)), 1, tone);
                    }
                    for (int k = 0; k < 3; k++)
                    {
                        double t = (age - k * .055 - .025 * (row % 3)) / .57;
                        if (t < 0 || t > 1.18) continue;
                        if (t >= 1)
                        {
                            c.Star(65, l.Floor - 33, 4, tone);
                            continue;
                        }
                        int startX = grid.X + (1 + 2 * k) * grid.W / 6;
                        for (int j = 5; j >= 0; j--)
                        {
                            double u = Math.Max(0, t - j * .017);
                            double bend = (k - 1) * Math.Sin(u * Math.PI) * 26;
                            int x = (int)(startX + (65 - startX) * u + bend);
                            int y = (int)(lineY + (l.Floor - 33 - lineY) * u * u);
                            if (j == 0) c.Star(x, y, 3, White);
                            else c.Diamond(x, y, j > 3 ? 0 : 1, tone);
                        }
                    }
                }
            }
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

        private void DrawPiece(Piece piece, int x, int y, int w, int height, bool ghost)
        {
            for (int j = 0; j < piece.Height; j++)
                for (int i = 0; i < piece.Width; i++)
                    if (piece.Has(i, j))
                        Block(x + i * w, y + (piece.Height - 1 - j) * height, w, height, (int)piece.Kind, ghost);
        }

        private void Block(int x, int y, int width, int height, int kind, bool ghost)
        {
            int tint = Tiles[kind];
            int edge = PixelCanvas.Mix(tint, White, 160);
            int dark = PixelCanvas.Mix(tint, Ink, 90);
            int w = width - 1, bh = height - 1;
            if (ghost)
            {
                int pulse = (int)(84 + 44 * Math.Sin(Now * 6));
                Bevel(x, y, w, bh, PixelCanvas.Mix(edge, White, pulse));
                Bevel(x + 2, y + 2, w - 4, bh - 4, PixelCanvas.Mix(Panel, tint, pulse));
                c.Star(x + w / 2, y + bh / 2, 2, edge);
                return;
            }
            Bevel(x, y, w, bh, dark);
            Bevel(x, y, w, bh - 2, tint);
            c.Fill(x + 2, y, w - 4, 2, edge);
            c.Fill(x, y + 2, 2, bh - 6, edge);
            c.Dot(x + 2, y + 2, White);
            if (height < 14) return;
            int cx = x + w / 2, cy = y + bh / 2;
            c.Fill(x + 2, y + bh - 4, w - 4, 2, dark);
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
