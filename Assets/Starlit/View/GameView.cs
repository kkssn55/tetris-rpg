using System;
using System.Collections.Generic;
using Starlit.Core;

namespace Starlit.View
{
    public sealed partial class GameView
    {
        private const int Ink = 0x0b1024, Base = 0x141c34, Panel = 0x202c49, Rim = 0x495977;
        private const int White = 0xfff3d3, Muted = 0xb0c1d8, Gold = 0xffcc64, Teal = 0x61edce;
        private const int Orange = 0xf79247, Pink = 0xff6f85, Blue = 0x74cfff;
        private static readonly int[] RelicColors =
            { 0xff9250, 0xffda59, 0x6bf397, 0xffb966, 0x70e0ff, 0xde82f6, 0x50ebcc, 0xff7783 };
        private static readonly string[] Icons =
            { "relic0", "relic1", "relic2", "relic3", "relic4", "relic5", "relic6", "relic7" };

        private readonly Controls ui;
        private readonly Atlas atlas;
        private readonly GameRun game;
        private readonly Balance settings;
        private readonly List<Effect> effects = new List<Effect>(32);
        private PixelCanvas c;
        private Layout l => ui.Layout;
        private double Now => game.Elapsed;
        private int frame => (int)(Now * 60);
        private int h => l.Height;

        private readonly struct Effect
        {
            public readonly Cue Cue;
            public readonly Enemy Enemy;
            public readonly double Start;
            public readonly int Value;

            public Effect(Cue cue, Enemy enemy, double start, int value)
            {
                Cue = cue;
                Enemy = enemy;
                Start = start;
                Value = value;
            }
        }

        public GameView(Controls ui, Atlas atlas)
        {
            this.ui = ui;
            this.atlas = atlas;
            game = ui.Run;
            settings = game.Settings;
            game.Feedback += (cue, target, value) => effects.Add(new Effect(cue, target, Now, value));
            ui.Reset += effects.Clear;
        }

        public PixelCanvas Draw()
        {
            if (c == null || c.Height != h) c = new PixelCanvas(atlas, h);
            int old = 0;
            while (old < effects.Count && Now - effects[old].Start > 1.8) old++;
            if (old != 0) effects.RemoveRange(0, old);

            DrawWorld();
            BeginDeck();
            switch (game.State)
            {
                case Phase.Puzzle:
                case Phase.Impact:
                    DrawPuzzle();
                    if (game.State == Phase.Impact) DrawImpact();
                    DrawChargeTrails();
                    break;
                case Phase.Choice: DrawChoice(); break;
                case Phase.Victory:
                case Phase.Defeat: DrawEnd(); break;
                default:
                    DrawDeck();
                    DrawPickups();
                    break;
            }
            DrawHeroBar();
            if (ui.Paused) DrawPause();
            return c;
        }

        private void Bevel(int x, int y, int w, int height, int fill)
        {
            c.Fill(x + 2, y, w - 4, height, fill);
            c.Fill(x, y + 2, w, height - 4, fill);
            c.Fill(x + 1, y + 1, w - 2, height - 2, fill);
        }

        private void Plate(Box box, int bg = Panel, int edge = Rim, bool raised = false)
        {
            int x = box.X, y = box.Y, w = box.W, height = box.H;
            Bevel(x, y + (raised ? 2 : 1), w, height, Ink);
            Bevel(x, y, w, height - 1, Ink);
            Bevel(x + 1, y + 1, w - 2, height - 3, edge);
            Bevel(x + 2, y + 2, w - 4, height - 5, bg);
            c.Fill(x + 4, y + 2, w - 8, 1, PixelCanvas.Mix(bg, White, raised ? 65 : 21));
            if (raised) c.Fill(x + 3, y + height - 6, w - 6, 3, PixelCanvas.Mix(bg, Ink, 72));
        }

        private void Button(Box box, string label, bool primary, bool enabled = true)
        {
            Plate(box, primary ? 0xffbd57 : enabled ? 0x334667 : 0x1a253d,
                  primary ? 0xffed99 : enabled ? 0x7182a2 : 0x334361, true);
            c.Center(box.CenterX, box.CenterY - 2, label, primary ? 0x452039 : enabled ? White : Rim);
        }

        private void PauseIcon()
        {
            if (game.Finished) return;
            var b = l.Pause;
            Plate(b, Base, 0x716380);
            c.Fill(b.X + 11, b.Y + 10, 4, 13, Gold);
            c.Fill(b.X + 19, b.Y + 10, 4, 13, Gold);
        }

        private void Divider(int x, int y, int width)
        {
            c.Fill(x, y, width, 1, Rim);
            c.Diamond(x + width / 2, y, 3, Base);
            c.Diamond(x + width / 2, y, 1, Gold);
        }

        private void Heading(int y, string text, int color)
        {
            c.Center(135, y + 3, text, Ink, 2);
            c.Center(135, y + 1, text, 0x9a5146, 2);
            c.Center(135, y, text, color, 2);
            int offset = c.Measure(text, 2) / 2 + 15;
            c.Star(135 - offset, y, 3, color);
            c.Star(135 + offset, y, 3, color);
        }

        private void Gauge(int x, int y, int width, int height, int value, int max, int color)
        {
            Bevel(x, y, width, height, Ink);
            int w = Math.Min(width - 4, Math.Max(0, value * (width - 4) / max));
            if (w == 0 && value > 0) w = 1;
            c.Fill(x + 2, y + 2, w, height - 4, color);
            c.Fill(x + 2, y + 2, w, 1, PixelCanvas.Mix(color, White, 115));
            c.Fill(x + 2, y + height - 3, w, 1, PixelCanvas.Mix(color, Ink, 75));
        }

        private static string Clock(double seconds) => ((int)seconds / 60).ToString("00") + ":" +
                                                       ((int)seconds % 60).ToString("00");

        private bool Recent(Cue cue, double seconds, Enemy target = null)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                var f = effects[i];
                if (Now - f.Start > seconds) return false;
                if (cue == f.Cue && (target == null || f.Enemy == target)) return true;
            }
            return false;
        }
    }
}
