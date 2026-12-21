using System;
using Starlit.Core;
using Starlit.View;
using Starlit.Tests;

// Reproducible play patterns, not a model of human win rates.
internal static class Simulation
{
    public static int Run(int seeds)
    {
        Balance b = Program.ReadBalance();
        int runs = 0;
        double slowest = 0, longest = 0;
        Console.WriteLine("Setup               field only    random drops     planned drops    (wins / games)");
        foreach (Upgrade upgrade in Enum.GetValues(typeof(Upgrade)))
        {
            foreach (Relic item in Enum.GetValues(typeof(Relic)))
            {
                Console.Write($"{upgrade,-9} {item,-8}");
                for (int pattern = 0; pattern <= 2; pattern++)
                {
                    int total = pattern == 0 ? 1 : seeds, wins = 0;
                    for (int seed = 0; seed < total; seed++)
                    {
                        var run = Play(b, seed, pattern, upgrade, item);
                        if (!run.Finished || run.Timeline.Count != Enum.GetValues(typeof(Milestone)).Length ||
                            run.Chosen != upgrade || run.Equipped != item)
                            throw new Exception($"Stalled or incomplete: {upgrade} {item} {pattern} {seed}");
                        double boss = run.Timeline[(int)Milestone.MiniBoss].At;
                        slowest = Math.Max(slowest, boss);
                        longest = Math.Max(longest, run.Elapsed);
                        if (boss > b.confirmed.onboardingSeconds) throw new Exception("Late boss");
                        if (run.State == Phase.Victory) wins++;
                        runs++;
                    }
                    Console.Write($"       {wins,4}/{total,-4}");
                }
                Console.WriteLine();
            }
        }
        Console.WriteLine($"Runs: {runs}, slowest boss: {slowest:F2}s, longest run: {longest:F2}s");
        return 0;
    }

    private static GameRun Play(Balance b, int seed, int pattern, Upgrade upgrade, Relic item)
    {
        var run = new GameRun(b, seed);
        var ui = new Controls(run, 480, seed);
        var random = new Random(seed);
        double next = 0;
        while (!run.Finished && run.Elapsed < 360)
        {
            ui.Advance(.2);
            if (run.State == Phase.Choice && run.PhaseTime >= 2)
            {
                Tap(ui, ui.Layout.Option((int)upgrade));
                Tap(ui, ui.Layout.Item((int)item));
            }
            if (pattern != 0 && run.CanUseSkill) Tap(ui, ui.Layout.Skill);
            if (pattern == 0 || run.State != Phase.Puzzle || run.Elapsed < next || run.PhaseTime < 1.1)
                continue;
            var p = run.Puzzle;
            if (!p.Guided && pattern == 1)
            {
                if (random.Next(2) == 1) ui.Act(Command.Rotate);
                int x = ui.Layout.Grid.X + random.Next(ui.Layout.Grid.W);
                ui.Down(x, ui.Layout.Grid.CenterY);
                ui.Up(x, ui.Layout.Grid.CenterY);
            }
            else
            {
                var plan = PlayPattern.BestMove(b, p);
                for (int i = 0; i < plan.Turns; i++) ui.Act(Command.Rotate);
                p.Aim(plan.Column);
                Tap(ui, ui.Layout.Drop);
            }
            next = run.Elapsed + 1.3;
        }
        return run;
    }

    internal static void Tap(Controls ui, Box b)
    {
        ui.Down(b.CenterX, b.CenterY);
        ui.Up(b.CenterX, b.CenterY);
    }

    public static int Trace()
    {
        var run = new GameRun(Program.ReadBalance(), 0);
        run.Advance(300);
        foreach (var m in run.Timeline) Console.WriteLine($"{m.At,6:F2}s  {m.Step}");
        Console.WriteLine($"{run.Elapsed,6:F2}s  {run.State}  ({run.Casts} casts, {run.TotalLines} rows)");
        return 0;
    }
}
