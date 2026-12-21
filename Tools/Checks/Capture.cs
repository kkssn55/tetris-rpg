using System;
using System.IO;
using System.Text;
using Starlit.Core;
using Starlit.View;
using Starlit.Tests;

internal static class Capture
{
    private static void Write(PixelCanvas canvas, string path)
    {
        using var output = File.Create(path);
        output.Write(Encoding.ASCII.GetBytes($"P6\n{Viewport.Width} {canvas.Height}\n255\n"));
        byte[] rgb = new byte[canvas.Pixels.Length * 3];
        int i = 0;
        foreach (int px in canvas.Pixels)
        {
            rgb[i++] = (byte)(px >> 16);
            rgb[i++] = (byte)(px >> 8);
            rgb[i++] = (byte)px;
        }
        output.Write(rgb);
    }

    internal static Atlas Load(string raw)
        => new Atlas(512, 512, File.ReadAllBytes(raw), File.ReadAllText("Assets/Starlit/Resources/AtlasMap.txt"), false);

    public static int Frames(string folder, int height)
    {
        var atlas = Load(Path.Combine(folder, "Atlas.rgba"));
        RulesSpec.VerifyBattlePixels(Program.ReadBalance(), atlas, height);
        var run = new GameRun(Program.ReadBalance(), 23);
        var ui = new Controls(run, height, 23);
        var view = new GameView(ui, atlas);
        void Save(string name) => Write(view.Draw(), Path.Combine(folder, name + ".ppm"));
        void Until(Phase phase)
        {
            double end = run.Elapsed + 185;
            while (run.State != phase && !run.Finished && run.Elapsed < end)
            {
                if (run.Battle == Encounter.Boss && run.CanUseSkill &&
                    (phase == Phase.Puzzle || phase == Phase.Victory))
                    ui.Act(Command.Skill);
                else if (phase == Phase.Victory && run.State == Phase.Puzzle)
                {
                    PlayPattern.CompleteBoard(run);
                    ui.Advance(.1);
                }
                else ui.Advance(1.0 / 60);
            }
            if (run.State != phase) throw new InvalidOperationException("Expected " + phase + ", got " + run.State);
        }
        ui.Advance(1.1);
        Save("intro");
        ui.Advance(4.35);
        Save("field");
        ui.Advance(2.47);
        Save("pickup");
        ui.Advance(2.3);
        Save("stored");
        Until(Phase.Ready);
        ui.Advance(1.2);
        Save("charged");
        Until(Phase.Puzzle);
        ui.Advance(.35);
        Save("opening");
        ui.Act(Command.Pause);
        Save("pause");
        ui.Act(Command.Pause);
        Until(Phase.Impact);
        ui.Advance(.5);
        Save("bloom");
        Until(Phase.Puzzle);
        ui.Advance(1.6);
        Save("triple");
        ui.Act(Command.Drop);
        ui.Advance(.09);
        Save("clear");
        ui.Advance(.32);
        Save("trail");
        ui.Advance(1.69);
        for (int i = 0; i < 5; i++)
        {
            run.Puzzle.Aim(i % 3 * 2);
            ui.Act(Command.Drop);
            ui.Advance(.6);
        }
        Save("blocks");
        Until(Phase.Impact);
        ui.Advance(.16);
        Save("arc");
        Until(Phase.Choice);
        Save("choice");
        Until(Phase.Field);
        ui.Advance(5.2);
        Save("boss");
        run.Equip(Relic.Star);
        while (!run.CanUseSkill && !run.Finished) ui.Advance(.05);
        Save("skill");
        Until(Phase.Puzzle);
        ui.Advance(1.25);
        Save("bossboard");
        ui.Advance(11.05);
        Save("free");
        PlayPattern.CompleteBoard(run);
        Until(Phase.Field);
        ui.Advance(.8);
        Save("buff");
        Until(Phase.Victory);
        Save("victory");
        ui.Act(Command.Restart);
        Until(Phase.Defeat);
        Save("defeat");
        return 0;
    }
}
