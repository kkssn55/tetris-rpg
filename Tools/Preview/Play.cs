using System;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using Starlit.Core;
using Starlit.View;

[assembly: SupportedOSPlatform("browser")]

[JsonSourceGenerationOptions(IncludeFields = true)]
[JsonSerializable(typeof(Balance))]
internal partial class RulesJson : JsonSerializerContext {}

public static partial class Play
{
    static Controls controls;
    static GameView view;
    static byte[] buffer;
    static readonly StringBuilder sounds = new StringBuilder(12);
    [JSExport] public static void Start(string settings, byte[] rgba, string map, int height, int seed)
    {
        var b = JsonSerializer.Deserialize(settings, RulesJson.Default.Balance);
        var atlas = new Atlas(512, 512, rgba, map, false);
        var run = new GameRun(b, seed);
        controls = new Controls(run, height, seed);
        view = new GameView(controls, atlas);
        Resize(height);
        controls.Click += () => Add(Cue.Tap);
        run.Feedback += (c, e, val) => Add(c);
    }

    [JSExport] public static void Resize(int h)
    {
        controls.Resize(h);
        buffer = new byte[Viewport.Width*h*4];
    }

    static void Add(Cue cue)
    {
        if (!controls.Muted && cue != Cue.Hit) sounds.Append((char)('A'+(int)cue));
    }

    [JSExport] public static string Cues()
    {
        string outbox = sounds.ToString();
        sounds.Clear();
        return outbox;
    }

    [JSExport] public static byte[] Sound(int id)
    {
        var raw = Chimes.Synthesize((Cue)id);
        if (raw == null) return Array.Empty<byte>();
        var result = new byte[4 * raw.Length];
        Buffer.BlockCopy(raw, 0, result, 0, result.Length);
        return result;
    }

    [JSExport] public static byte[] Frame(double dt)
    {
        controls.Advance(dt);
        view.Draw().CopyToTexture(buffer);
        return buffer;
    }

    [JSExport] public static void Action(int command) => controls.Act((Command)command);

    [JSExport] public static void Pointer(int type, int x, int y)
    {
        switch (type)
        {
            case 0: controls.Down(x, y); break;
            case 1: controls.Move(x); break;
            case 2: controls.Up(x, y); break;
            case 3: controls.Cancel(); break;
            case 4: controls.Pause(); break;
        }
    }
    [JSExport] public static string State()
    {
        var r = controls.Run;
        return (controls.Paused ? "Pause" : r.State.ToString()) + "-" + r.Casts + "-" +
            (r.Puzzle?.Placed ?? 0) + "-" + r.Equipped + "-" + r.Battle + (r.CanUseSkill ? "-Armed" : "");
    }
    public static void Main() {}
}
