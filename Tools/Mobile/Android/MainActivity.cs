using System;
using System.Collections.Generic;
using System.IO;
using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.Media;
using Android.OS;
using Android.Views;
using Starlit.Core;
using Starlit.View;
using Canvas = Android.Graphics.Canvas;
using ScreenView = Android.Views.View;

namespace Starlit.Mobile;

[Activity(Name = "com.example.starlitgrove.playtest.MainActivity", MainLauncher = true,
          Exported = true, ScreenOrientation = ScreenOrientation.Portrait)]
public sealed class MainActivity : Activity
{
    private Surface surface;

    protected override void OnCreate(Bundle state)
    {
        base.OnCreate(state);
        surface = new Surface(this);
        SetContentView(surface);
    }

    protected override void OnPause()
    {
        surface?.Suspend();
        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        surface?.Resume();
    }

    protected override void OnDestroy()
    {
        surface?.Release();
        base.OnDestroy();
    }
}

internal sealed class Surface : ScreenView
{
    private readonly MobileGame game = new();
    private readonly Paint paint = new() { FilterBitmap = false, AntiAlias = false };
    private readonly Rect destination = new();
    private readonly Dictionary<Cue, int> clips = new();
    private readonly SoundPool audio;
    private Bitmap bitmap;
    private int[] pixels;
    private int pointer = -1;
    private bool suspended;

    public Surface(Activity context) : base(context)
    {
        SetBackgroundColor(Color.Rgb(11, 16, 36));
        using var attributes = new AudioAttributes.Builder()
            .SetUsage(AudioUsageKind.Game).SetContentType(AudioContentType.Sonification).Build();
        audio = new SoundPool.Builder().SetAudioAttributes(attributes).SetMaxStreams(8).Build();
        foreach (var cue in Enum.GetValues<Cue>())
        {
            byte[] wave = MobileGame.Wave(cue);
            if (wave == null) continue;
            string file = System.IO.Path.Combine(context.CacheDir.AbsolutePath, $"cue-{(int)cue}.wav");
            File.WriteAllBytes(file, wave);
            clips.Add(cue, audio.Load(file, 1));
        }
        game.Sound = cue => { if (clips.TryGetValue(cue, out int id)) audio.Play(id, 1, 1, 1, 0, 1); };
        game.Silence = audio.AutoPause;
    }

    private void ResizeGame(int width, int height, WindowInsets insets)
    {
        int left = 0, top = 0;
        // Android 15+ lays out content edge-to-edge. Older versions fit the decor automatically.
        if (OperatingSystem.IsAndroidVersionAtLeast(35) && insets != null)
        {
            var safe = insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
            left = safe.Left;
            top = safe.Top;
            width -= safe.Left + safe.Right;
            height -= safe.Top + safe.Bottom;
        }
        if (width <= 0 || height <= 0) return;
        game.Resize(left, top, width, height);
        var b = game.Area;
        destination.Set(b.X, b.Y, b.X + b.W, b.Y + b.H);
        int h = game.Ui.Layout.Height;
        if (bitmap?.Height == h) return;
        bitmap?.Dispose();
        bitmap = Bitmap.CreateBitmap(Viewport.Width, h, Bitmap.Config.Argb8888);
        pixels = new int[Viewport.Width * h];
    }

    protected override void OnSizeChanged(int w, int h, int previousW, int previousH)
    {
        base.OnSizeChanged(w, h, previousW, previousH);
        ResizeGame(w, h, RootWindowInsets);
    }

    public override WindowInsets OnApplyWindowInsets(WindowInsets insets)
    {
        ResizeGame(Width, Height, insets);
        return base.OnApplyWindowInsets(insets);
    }

    protected override void OnDraw(Canvas canvas)
    {
        if (suspended || bitmap == null) return;
        var frame = game.Frame();
        var rgb = frame.Pixels;
        for (int i = 0; i < rgb.Length; i++) pixels[i] = rgb[i] | unchecked((int)0xff000000);
        bitmap.SetPixels(pixels, 0, Viewport.Width, 0, 0, Viewport.Width, frame.Height);
        canvas.DrawBitmap(bitmap, null, destination, paint);
        if (!game.Ui.Paused && !game.Ui.Run.Finished) PostInvalidateOnAnimation();
    }

    public override bool OnTouchEvent(MotionEvent evt)
    {
        if (suspended) return false;
        var action = evt.ActionMasked;
        if (action == MotionEventActions.Cancel)
        {
            pointer = -1;
            game.Ui.Cancel();
            return true;
        }
        bool down = action == MotionEventActions.Down;
        bool up = action == MotionEventActions.Up || action == MotionEventActions.PointerUp;
        if (down) pointer = evt.GetPointerId(evt.ActionIndex);
        if (up && pointer != evt.GetPointerId(evt.ActionIndex)) return true;
        int i = evt.FindPointerIndex(pointer);
        if (i >= 0 && (down || up || action == MotionEventActions.Move))
        {
            game.Pointer((int)evt.GetX(i), (int)evt.GetY(i), down, up);
            Invalidate();
        }
        if (up) pointer = -1;
        return true;
    }

    public void Suspend()
    {
        pointer = -1;
        suspended = true;
        game.Suspend();
    }

    public void Resume()
    {
        suspended = false;
        Invalidate();
    }

    public void Release()
    {
        suspended = true;
        audio.Release();
        audio.Dispose();
        bitmap?.Dispose();
        destination.Dispose();
        paint.Dispose();
    }
}
