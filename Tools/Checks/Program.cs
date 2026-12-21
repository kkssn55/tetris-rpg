using System;
using System.IO;
using System.Text.Json;
using Starlit.Core;
using Starlit.Tests;

internal static class Program
{
    public static Balance ReadBalance() => JsonSerializer.Deserialize<Balance>(
        File.ReadAllText("Assets/Starlit/Resources/Balance.json"),
        new JsonSerializerOptions { IncludeFields = true });

    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--trace") return Simulation.Trace();
        if (args.Length == 2 && args[0] == "--simulate") return Simulation.Run(int.Parse(args[1]));
        if (args.Length == 3 && args[0] == "--capture") return Capture.Frames(args[1], int.Parse(args[2]));
        int failed = 0;
        foreach (var test in RulesSpec.Cases)
        {
            try
            {
                var settings = ReadBalance();
                settings.Validate();
                test.Value(settings);
                Console.WriteLine("PASS " + test.Key);
            }
            catch (Exception error)
            {
                failed++;
                Console.Error.WriteLine("FAIL " + test.Key + ": " + error);
            }
        }
        Console.WriteLine($"{RulesSpec.Cases.Count - failed}/{RulesSpec.Cases.Count} passed");
        return failed == 0 ? 0 : 1;
    }
}
