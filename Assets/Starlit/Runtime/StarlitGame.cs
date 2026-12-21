using System;
using System.Collections.Generic;
using Starlit.Core;
using Starlit.View;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Starlit.Runtime
{
    [DisallowMultipleComponent]
    public sealed class StarlitGame : MonoBehaviour
    {
        private readonly Dictionary<Cue, AudioClip> sounds = new Dictionary<Cue, AudioClip>();
        private AudioSource speaker;
        private Texture2D texture;
        private byte[] upload;
        private Controls ui;
        private GameView view;
        private Viewport viewport;
        private double lastFrame;
        private bool suspended;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            useGUILayout = false;
            var cameraComponent = gameObject.AddComponent<Camera>();
            cameraComponent.clearFlags = CameraClearFlags.SolidColor;
            cameraComponent.backgroundColor = new Color32(11, 16, 36, 255);
            cameraComponent.cullingMask = 0;
            cameraComponent.orthographic = true;
            cameraComponent.allowHDR = false;
            cameraComponent.allowMSAA = false;

            var rules = JsonUtility.FromJson<Balance>(Resources.Load<TextAsset>("Balance").text);
            var source = Resources.Load<Texture2D>("Atlas");
            var atlas = new Atlas(source.width, source.height, source.GetRawTextureData(),
                Resources.Load<TextAsset>("AtlasMap").text, true);
            int seed = Environment.TickCount;
            var run = new GameRun(rules, seed);
            ui = new Controls(run, Viewport.MinHeight, seed);
            view = new GameView(ui, atlas);
            InitAudio();
            ui.Click += () => Play(Cue.Tap);
            run.Feedback += (cue, target, amount) => Play(cue);
            Resize();
            Present();
            lastFrame = Time.realtimeSinceStartupAsDouble;
        }

        private void InitAudio()
        {
            gameObject.AddComponent<AudioListener>();
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0;
            foreach (Cue cue in Enum.GetValues(typeof(Cue)))
            {
                var pcm = Chimes.Synthesize(cue);
                if (pcm == null) continue;
                var clip = AudioClip.Create(cue.ToString(), pcm.Length, 1, Chimes.Rate, false);
                clip.SetData(pcm, 0);
                sounds.Add(cue, clip);
            }
        }

        private void Play(Cue cue)
        {
            if (ui.Muted) { speaker.Stop(); return; }
            if (sounds.TryGetValue(cue, out var clip)) speaker.PlayOneShot(clip);
        }

        private void Resize()
        {
            var safe = Screen.safeArea;
            int left = Mathf.CeilToInt(safe.xMin), bottom = Mathf.CeilToInt(safe.yMin);
            int w = Mathf.FloorToInt(safe.xMax) - left, h = Mathf.FloorToInt(safe.yMax) - bottom;
            viewport = w > 0 && h > 0 ? new Viewport(left, bottom, w, h) :
                new Viewport(0, 0, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            if (texture != null && texture.height == viewport.Height) return;
            if (texture != null) Destroy(texture);
            ui.Resize(viewport.Height);
            texture = new Texture2D(Viewport.Width, viewport.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Grove frame"
            };
            upload = new byte[Viewport.Width * viewport.Height * 4];
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double dt = Math.Max(0, now - lastFrame);
            lastFrame = now;
            if (suspended) return;
            Resize();
            Phase previous = ui.Run.State;
            ui.Advance(dt);
            // Ignore button presses from the previous screen on a timeout boundary.
            if (ui.Run.State == previous) ReadInput();
            Present();
        }

        private void ReadInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame) { ui.Act(Command.Pause); return; }
                if (keyboard.rKey.wasPressedThisFrame) { ui.Act(Command.Restart); return; }
                if (keyboard.leftArrowKey.wasPressedThisFrame) ui.Act(Command.Left);
                if (keyboard.rightArrowKey.wasPressedThisFrame) ui.Act(Command.Right);
                if (keyboard.upArrowKey.wasPressedThisFrame) ui.Act(Command.Rotate);
                if (keyboard.sKey.wasPressedThisFrame) { ui.Act(Command.Skill); return; }
                if (keyboard.spaceKey.wasPressedThisFrame) { ui.Act(Command.Drop); return; }
            }
            var touch = Touchscreen.current?.primaryTouch;
            if (touch != null && (touch.press.isPressed || touch.press.wasReleasedThisFrame ||
                                  touch.press.wasPressedThisFrame))
            {
                if (touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Canceled)
                    ui.Cancel();
                else
                    Point(touch.position.ReadValue(), touch.press.wasPressedThisFrame,
                        touch.press.isPressed, touch.press.wasReleasedThisFrame);
                return;
            }
            var mouse = Mouse.current;
            if (mouse != null)
                Point(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame,
                    mouse.leftButton.isPressed, mouse.leftButton.wasReleasedThisFrame);
        }

        private void Point(Vector2 position, bool down, bool held, bool released)
        {
            if (!viewport.Map(Mathf.FloorToInt(position.x), Mathf.FloorToInt(position.y), out int x, out int y))
            {
                if (released) ui.Cancel();
                return;
            }
            if (down) ui.Down(x, y);
            if (held) ui.Move(x);
            if (released) ui.Up(x, y);
        }

        private void Present()
        {
            view.Draw().CopyToTexture(upload);
            texture.LoadRawTextureData(upload);
            texture.Apply(false, false);
        }

        // One IMGUI draw only. Input and simulation never run during Layout/Repaint.
        private void OnGUI()
        {
            if (texture == null || Event.current.type != EventType.Repaint) return;
            var b = viewport.Screen;
            GUI.DrawTexture(new Rect(b.X, Screen.height - b.Y - b.H, b.W, b.H),
                texture, ScaleMode.StretchToFill, false);
        }

        private void OnApplicationPause(bool paused)
        {
            suspended = paused;
            lastFrame = Time.realtimeSinceStartupAsDouble;
            if (paused) ui?.Pause();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && Application.isMobilePlatform) ui?.Pause();
        }

        private void OnDestroy()
        {
            if (texture != null) Destroy(texture);
            foreach (var clip in sounds.Values) Destroy(clip);
        }
    }
}
