using System;
using System.Linq;
using Starlit.Core;
using Starlit.Mobile;
using Starlit.View;

static void Check(bool test, string message)
{
    if (!test) throw new Exception(message);
}

static void Tap(MobileGame g, Box button)
{
    var area = g.Area;
    int x = area.X + button.CenterX * area.W / Viewport.Width;
    int y = area.Y + button.CenterY * area.H / g.Ui.Layout.Height;
    g.Pointer(x, y, true, false);
    g.Pointer(x, y, false, true);
}

foreach (var b in new[] { new Box(0, 0, 1080, 1920), new Box(12, 55, 379, 785),
                          new Box(0, 77, 828, 1106), new Box(0, 98, 1290, 2800) })
{
    var game = new MobileGame();
    game.Resize(b.X, b.Y, b.W, b.H);
    var ui = game.Ui;
    var a = game.Area;
    Check(b.Contains(a.X, a.Y) && b.Contains(a.X + a.W - 1, a.Y + a.H - 1), "Safe area");
    Check(game.Frame().Pixels.Distinct().Count() > 200, "Rendered art");
    game.Pointer(a.X - 1, a.Y, true, false);
    Check(!ui.Paused, "Ignore gutter");
    Tap(game, ui.Layout.Pause);
    Check(ui.Paused, "Pause");
    game.Frame();
    Tap(game, ui.Layout.Resume);
    double before = ui.Run.Elapsed;
    game.Frame();
    Check(!ui.Paused && ui.Run.Elapsed == before, "Do not count time paused");
    ui.Advance(14);
    Check(ui.Run.CanUseSkill && ui.Run.Battle == Encounter.Elite, "Ready elite");
    Tap(game, ui.Layout.Skill);
    Check(ui.Run.State == Phase.Puzzle, "Skill");
    Tap(game, ui.Layout.Grid);
    Check(ui.Run.Puzzle.Lines == 1, "Tap and land");
    game.Suspend();
    Tap(game, ui.Layout.Retry);
    Check(ui.Run.State == Phase.Field && !ui.Paused && ui.Run.Elapsed == 0, "Restart");
}
foreach (var cue in Enum.GetValues<Cue>())
{
    var data = MobileGame.Wave(cue);
    if (cue == Cue.Hit) continue;
    Check(data != null && data.AsSpan(0, 4).SequenceEqual("RIFF"u8), "WAVE header");
    Check(BitConverter.ToInt32(data, 24) == Chimes.Rate, "PCM rate");
    Check(BitConverter.ToInt32(data, 40) == data.Length - 44, "PCM sample count");
}
Console.WriteLine("PASS shared mobile assets, four safe areas, top-down taps, pause, skill, restart and sound");
