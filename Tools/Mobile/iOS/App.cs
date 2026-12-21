using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AVFoundation;
using CoreAnimation;
using CoreGraphics;
using Foundation;
using Starlit.Core;
using Starlit.View;
using UIKit;

namespace Starlit.Mobile;

public static class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Starlit starting UIKit");
        UIApplication.Main(args, null, typeof(AppDelegate));
    }
}

[Register("StarlitAppDelegate")]
public sealed class AppDelegate : UIApplicationDelegate { }

[Register("StarlitScene")]
[Preserve(AllMembers = true)]
public sealed class GameScene : UIWindowSceneDelegate
{
    public override UIWindow Window { get; set; }
    private GameSurface surface;

    public override void WillConnect(UIScene scene, UISceneSession session, UISceneConnectionOptions options)
    {
        if (scene is not UIWindowScene windowScene) return;
        surface = new GameSurface();
        Window = new UIWindow(windowScene)
        {
            RootViewController = new UIViewController { View = surface }
        };
        Window.MakeKeyAndVisible();
        Console.WriteLine("Starlit scene ready");
    }

    public override void WillResignActive(UIScene scene) => surface?.Suspend();
    public override void DidBecomeActive(UIScene scene) => surface?.Resume();

    public override void DidDisconnect(UIScene scene)
    {
        surface?.Stop();
        surface = null;
        Window = null;
    }
}

internal sealed class GameSurface : UIView
{
    private readonly MobileGame game = new();
    private readonly Dictionary<Cue, AVAudioPlayer> sounds = new();
    private readonly CADisplayLink display;
    private CGBitmapContext bitmap;

    public GameSurface()
    {
        Opaque = true;
        MultipleTouchEnabled = false;
        BackgroundColor = UIColor.FromRGB(11, 16, 36);
        // Keep the first frame independent of audio server startup.
        game.Sound = Play;
        game.Silence = () => { foreach (var sound in sounds.Values) sound.Stop(); };
        display = CADisplayLink.Create(SetNeedsDisplay);
        display.PreferredFrameRateRange = CAFrameRateRange.Create(30, 60, 60);
        display.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
    }

    private void Play(Cue cue)
    {
        if (!sounds.TryGetValue(cue, out var sound))
        {
            byte[] wave = MobileGame.Wave(cue);
            if (wave == null) return;
            using var data = NSData.FromArray(wave);
            sound = AVAudioPlayer.FromData(data);
            if (sound == null) return;
            sounds.Add(cue, sound);
        }
        sound.CurrentTime = 0;
        sound.Play();
    }

    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        var insets = SafeAreaInsets;
        int x = (int)Math.Ceiling(insets.Left);
        int y = (int)Math.Ceiling(insets.Top);
        int w = (int)Math.Floor(Bounds.Width - insets.Right) - x;
        int h = (int)Math.Floor(Bounds.Height - insets.Bottom) - y;
        if (w <= 0 || h <= 0) return;
        game.Resize(x, y, w, h);
        int height = game.Ui.Layout.Height;
        if (bitmap?.Height != height)
        {
            bitmap?.Dispose();
            using var color = CGColorSpace.CreateDeviceRGB();
            bitmap = new CGBitmapContext(IntPtr.Zero, Viewport.Width, height, 8, Viewport.Width * 4, color,
                CGBitmapFlags.ByteOrder32Little | CGBitmapFlags.NoneSkipFirst);
        }
        SetNeedsDisplay();
    }

    public override void Draw(CGRect rect)
    {
        if (bitmap == null) return;
        var screen = UIGraphics.GetCurrentContext();
        screen.SetFillColor(BackgroundColor.CGColor);
        screen.FillRect(Bounds);
        var b = game.Area;
        int[] rgb = game.Frame().Pixels;
        Marshal.Copy(rgb, 0, bitmap.Data, rgb.Length);
        using var image = bitmap.ToImage();
        screen.SaveState();
        screen.InterpolationQuality = CGInterpolationQuality.None;
        screen.TranslateCTM(b.X, b.Y + b.H);
        screen.ScaleCTM(1, -1);
        screen.DrawImage(new CGRect(0, 0, b.W, b.H), image);
        screen.RestoreState();
        display.Paused = game.Ui.Paused || game.Ui.Run.Finished;
    }

    private void Forward(NSSet touches, bool down, bool up)
    {
        if (touches.AnyObject is not UITouch touch) return;
        var point = touch.LocationInView(this);
        game.Pointer((int)point.X, (int)point.Y, down, up);
        SetNeedsDisplay();
    }

    public override void TouchesBegan(NSSet touches, UIEvent evt) => Forward(touches, true, false);
    public override void TouchesMoved(NSSet touches, UIEvent evt) => Forward(touches, false, false);
    public override void TouchesEnded(NSSet touches, UIEvent evt) => Forward(touches, false, true);
    public override void TouchesCancelled(NSSet touches, UIEvent evt) => game.Ui.Cancel();

    public void Suspend()
    {
        display.Paused = true;
        game.Suspend();
    }

    public void Resume() => SetNeedsDisplay();

    public void Stop()
    {
        display.Invalidate();
        display.Dispose();
        foreach (var player in sounds.Values) player.Dispose();
        sounds.Clear();
        bitmap?.Dispose();
        bitmap = null;
    }
}
