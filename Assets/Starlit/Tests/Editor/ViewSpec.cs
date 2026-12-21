using System;
using Starlit.Core;
using Starlit.View;

namespace Starlit.Tests
{
    public static partial class RulesSpec
    {
        private static void ViewportRoundTrips(Balance b)
        {
            var screens = new[]
            {
                new Box(0, 0, 1080, 1920), new Box(0, 102, 1179, 2277),
                new Box(55, 100, 970, 2260), new Box(0, 0, 2048, 2732),
                new Box(0, 0, 1920, 1080), new Box(0, 0, 720, 1760)
            };
            foreach (var safe in screens)
            {
                var v = new Viewport(safe.X, safe.Y, safe.W, safe.H);
                var r = v.Screen;
                Check(safe.Contains(r.X, r.Y) && safe.Contains(r.X + r.W - 1, r.Y + r.H - 1), "safe fit");
                Check(v.Map(r.X, r.Y, out int x, out int y) && x == 0 && y == v.Height - 1, "bottom left");
                Check(v.Map(r.X + r.W - 1, r.Y + r.H - 1, out x, out y) &&
                      x == Viewport.Width - 1 && y == 0, "top right");
                Check(!v.Map(r.X - 1, r.Y, out _, out _), "reject left gutter");
                Check(!v.Map(r.X, r.Y + r.H, out _, out _), "reject top gutter");
                var l = new Layout(v.Height, b.confirmed);
                foreach (var box in new[] { l.Drop, l.Turn, l.Left, l.Right, l.Pause, l.Grid, l.Skill,
                                             l.Option(2), l.Retry, l.Item(7), l.Item(0) })
                {
                    int sx = r.X + (int)((box.CenterX + .5) * r.W / Viewport.Width);
                    int sy = r.Y + (int)((v.Height - box.CenterY - .5) * r.H / v.Height);
                    Check(v.Map(sx, sy, out int u, out int w) && box.Contains(u, w), "tap round trip");
                }
            }
        }

        private static void AllPortraitHeights(Balance b)
        {
            for (int h = Viewport.MinHeight; h <= Viewport.MaxHeight; h++)
            {
                var l = new Layout(h, b.confirmed);
                var grid = l.Grid;
                Check(grid.W == 6 * l.CellWidth && grid.H == 10 * l.CellHeight &&
                      grid.Y >= l.Deck + 35 && grid.Y + grid.H + 20 < l.Drop.Y, "board clearance");
                Check(l.Item(7).Y + l.Item(7).H < h && l.Item(7).X + l.Item(7).W < 270, "item card");
                Equal(h / 3, l.Deck, "reserved upper third");
                Check(l.Floor - 77 >= 41 && l.Floor < l.Deck, "boss between HUD and board");
                Check(l.Skill.Y > l.Deck && l.Skill.Y + l.Skill.H < l.Item(0).Y, "skill button");
                Check(l.Option(0).Y > l.Deck && l.Retry.Y + l.Retry.H < h, "panels stay below fight");
            }
        }

        private static void Tap(Controls ui, Box box)
        {
            ui.Down(box.CenterX, box.CenterY);
            ui.Up(box.CenterX, box.CenterY);
        }

        private static void UpperFieldRejectsBoardInput(Balance b)
        {
            foreach (int height in new[] { 432, 480, 540, 600 })
            {
                var run = new GameRun(b, 7);
                var ui = new Controls(run, height, 7);
                Until(run, Phase.Ready);
                ui.Advance(1);
                var l = ui.Layout;
                Tap(ui, l.Skill);
                Equal(Phase.Puzzle, run.State, "skill button");
                Tap(ui, new Box(l.Grid.X, 41, l.Grid.W, l.Deck - 41));
                Equal(0, run.Puzzle.Placed, "field cannot place a piece");
                ui.Advance(.8);
                double position = run.Puzzle.FallY;
                Tap(ui, l.Pause);
                ui.Advance(10);
                Equal(position, run.Puzzle.FallY, "pause freezes gravity");
                Tap(ui, l.Resume);
                Tap(ui, l.Drop);
                Equal(1, run.Puzzle.Placed, "actual drop button");
                ui.Down(l.Grid.CenterX, l.Grid.CenterY);
                ui.Up(l.Grid.CenterX, l.Floor);
                Equal(1, run.Puzzle.Placed, "release on field cancels");
            }
        }

        public static void VerifyBattlePixels(Balance b, Atlas atlas, int height)
        {
            var run = new GameRun(b, 11);
            var ui = new Controls(run, height, 11);
            var view = new GameView(ui, atlas);
            // Compare at the same time, without advancing the animation by a frame.
            for (int encounter = 0; encounter < 3; encounter++)
            {
                while (!run.CanUseSkill && !run.Finished && run.Elapsed < b.confirmed.onboardingSeconds)
                {
                    ui.Advance(.05);
                    if (run.State == Phase.Choice) Tap(ui, ui.Layout.Option(0));
                }
                Check(run.CanUseSkill, "ready for pixel comparison");
                int[] field = (int[])view.Draw().Pixels.Clone();
                Tap(ui, ui.Layout.Skill);
                Equal(Phase.Puzzle, run.State, "skill opens board");
                int[] board = view.Draw().Pixels;
                int split = ui.Layout.Deck * Viewport.Width;
                int changed = 0;
                for (int i = 0; i < split; i++)
                    if (field[i] != board[i]) throw new InvalidOperationException("Battle covered at pixel " + i);
                for (int i = split; i < field.Length; i++) if (field[i] != board[i]) changed++;
                Check(changed > Viewport.Width * 80, "new control panel below unchanged battle");
                ui.Advance(b.confirmed.timeLimitSeconds);
            }
        }

        private static void DragAndCancel(Balance b)
        {
            var g = new GameRun(b, 6);
            var ui = new Controls(g, 480, 6);
            Until(g, Phase.Puzzle);
            var l = ui.Layout;
            int x = l.Grid.X + 1, y = l.Grid.CenterY;
            ui.Down(x, y);
            ui.Advance(5);
            ui.Up(x, y);
            Equal(1, g.Puzzle.Placed, "assist must not release the next piece");
            var original = g.Puzzle.Current;
            Tap(ui, l.Turn);
            Equal(original.Turn(), g.Puzzle.Current, "rotate button");
            Tap(ui, l.Left);
            int col = g.Puzzle.Column;
            Tap(ui, l.Right);
            Equal(col + 1, g.Puzzle.Column, "arrow buttons");
            ui.Down(x, y);
            ui.Move(x + l.Grid.W - 2);
            Equal(g.Puzzle.Board.Width - g.Puzzle.Current.Width, g.Puzzle.Column, "rightmost drag");
            ui.Up(0, 0);
            Equal(1, g.Puzzle.Placed, "outside cancels");
            ui.Down(x, y);
            ui.Resize(432);
            ui.Up(x, y);
            Equal(1, g.Puzzle.Placed, "resize cancels");
            ui.Down(ui.Layout.Grid.CenterX, y);
            ui.Move(x);
            ui.Up(x, y);
            Equal(2, g.Puzzle.Placed, "one drop on release");
            Check(g.Puzzle.Board[0, 1] != 0 || g.Puzzle.Board[0, 0] != 0, "drag landed at left");
            ui.Down(x, y);
            ui.Advance(10);
            ui.Up(x, y);
            Equal(Phase.Impact, g.State, "timeout during drag");
            Equal(1, g.Casts, "cast once");
        }

        private static void PauseAndReplay(Balance b)
        {
            var g = new GameRun(b, 9);
            var ui = new Controls(g, 600, 9);
            Until(g, Phase.Puzzle);
            double before = g.Puzzle.Remaining;
            Tap(ui, ui.Layout.Pause);
            ui.Advance(300);
            Equal(before, g.Puzzle.Remaining, "deliberate pause");
            Tap(ui, ui.Layout.Sound);
            Check(ui.Muted && ui.Paused, "mute without resume");
            Tap(ui, ui.Layout.Resume);
            ui.Advance(1);
            Check(!ui.Paused && g.Puzzle.Remaining < before, "resume");
            ui.Pause();
            Tap(ui, ui.Layout.Retry);
            Equal(Phase.Field, g.State, "pause restart");
            Check(ui.Muted && !ui.Paused && g.Elapsed == 0, "sound survives replay");
            ui.Advance(300);
            Equal(Phase.Defeat, g.State, "idle result");
            Tap(ui, ui.Layout.Retry);
            Equal(0, g.Field.Kills, "end panel restart");
        }

        private static void ItemCardAndPickupHitBoxes(Balance b)
        {
            var g = new GameRun(b, 8);
            var ui = new Controls(g, 540, 8);
            var l = ui.Layout;
            Tap(ui, l.Item(6));
            Equal(6, ui.Preview, "locked preview");
            Equal(Relic.Bloom, g.Equipped, "preview cannot alter lesson");
            while (g.Field.Drops.Count == 0 && g.Elapsed < 5) ui.Advance(.02);
            Equal(-1, ui.Preview, "preview timeout");
            l.DropPoint(g.Field.Drops[0], b.prototype.combat.pickupSeconds, out int x, out int y);
            ui.Down(x, y);
            Equal(1, g.Field.Charge, "pickup hit box");
            Until(g, Phase.Choice);
            Tap(ui, l.Option(2));
            Equal(Upgrade.Lantern, g.Chosen.Value, "chosen card");
            for (int i = 0; i < b.confirmed.itemCount; i++)
            {
                Tap(ui, l.Item(i));
                Equal((Relic)i, g.Equipped, "equip by tap");
            }
        }

        private static void TextureRoundTrip(Balance b)
        {
            byte[] raw = { 0, 0, 255, 255, 0, 0, 0, 0, 255, 0, 0, 255, 0, 255, 0, 255 };
            var atlas = new Atlas(2, 2, raw, "sample 0 0 2 2", true);
            var canvas = new PixelCanvas(atlas, Viewport.MinHeight);
            canvas.Fill(0, 0, 2, 2, 0xffaa11);
            canvas.Sprite("sample", 0, 0);
            Equal(0xff0000, canvas.Pixels[0], "red at top");
            Equal(0x00ff00, canvas.Pixels[1], "green at right");
            Equal(0x0000ff, canvas.Pixels[Viewport.Width], "blue below");
            Equal(0xffaa11, canvas.Pixels[Viewport.Width + 1], "alpha cutout");
            var output = new byte[canvas.Pixels.Length * 4];
            canvas.CopyToTexture(output);
            int start = (canvas.Height - 1) * Viewport.Width * 4;
            Equal((byte)255, output[start], "texture top red");
            Equal((byte)255, output[start + 3], "opaque");
            Equal((byte)255, output[start - 4 * Viewport.Width + 2], "texture lower blue");
        }

        private static void SynthesizedCues(Balance b)
        {
            foreach (Cue cue in Enum.GetValues(typeof(Cue)))
            {
                var pcm = Chimes.Synthesize(cue);
                if (cue == Cue.Hit) continue;
                Check(pcm != null && pcm.Length > 0, "missing cue " + cue);
                float peak = 0;
                foreach (float sample in pcm) peak = Math.Max(peak, Math.Abs(sample));
                Check(peak > .01 && peak < 1 && pcm[0] == 0 && Math.Abs(pcm[pcm.Length - 1]) < .01,
                    "audio envelope " + cue);
            }
        }
    }
}
