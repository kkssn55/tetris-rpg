using System;
using Starlit.Core;

namespace Starlit.View
{
    public enum Command { Left, Right, Rotate, Drop, Pause, Restart, Skill }

    // Touch, mouse and keyboard use the same actions and the same hit boxes as rendering.
    public sealed class Controls
    {
        public GameRun Run { get; }
        public Layout Layout { get; private set; }
        public bool Paused { get; private set; }
        public bool Muted { get; private set; }
        public int Preview { get; private set; } = -1;
        public double InvalidUntil { get; private set; }
        public event Action Click;
        public event Action Reset;
        private int seed;
        private double previewUntil;
        private PuzzleSession dragging;
        private int dragPlacement;

        public Controls(GameRun run, int height, int seed)
        {
            Run = run;
            this.seed = seed;
            Resize(height);
        }

        public void Resize(int height)
        {
            Cancel();
            Layout = new Layout(height, Run.Settings.confirmed);
        }

        public void Advance(double dt)
        {
            if (Paused) return;
            var state = Run.State;
            Run.Advance(dt);
            if (Run.State != state) Cancel();
            if (Run.Elapsed >= previewUntil || Run.State != Phase.Field) Preview = -1;
        }

        public void Cancel() => dragging = null;

        public void Pause()
        {
            if (Run.Finished) return;
            Cancel();
            Paused = true;
        }

        private void Restart()
        {
            Paused = false;
            Cancel();
            Preview = -1;
            InvalidUntil = 0;
            Run.Restart(++seed);
            Reset?.Invoke();
        }

        public void Act(Command command)
        {
            if (command == Command.Pause && !Run.Finished)
            {
                Cancel();
                Paused = !Paused;
                Click?.Invoke();
                return;
            }
            if (command == Command.Restart && (Run.Finished || Paused))
            {
                Restart();
                Click?.Invoke();
                return;
            }
            if (Paused) return;
            if (command == Command.Skill)
            {
                if (Run.UseSkill()) { Preview = -1; Cancel(); }
                return;
            }
            if (Run.State != Phase.Puzzle) return;
            var p = Run.Puzzle;
            if (command == Command.Drop)
            {
                if (!Run.Drop()) InvalidUntil = Run.Elapsed + 0.7;
                return;
            }
            if (p.Guided) return;
            switch (command)
            {
                case Command.Left: p.Aim(p.Column - 1); break;
                case Command.Right: p.Aim(p.Column + 1); break;
                case Command.Rotate: p.Rotate(); break;
                default: return;
            }
            Click?.Invoke();
        }

        public void Down(int x, int y)
        {
            Cancel();
            var l = Layout;
            if (Paused || Run.Finished)
            {
                if (l.Retry.Contains(x, y)) Act(Command.Restart);
                else if (Paused && l.Resume.Contains(x, y)) Act(Command.Pause);
                else if (Paused && l.Sound.Contains(x, y))
                {
                    Muted = !Muted;
                    Click?.Invoke();
                }
                return;
            }
            if (l.Pause.Contains(x, y))
            {
                Act(Command.Pause);
                return;
            }
            switch (Run.State)
            {
                case Phase.Choice:
                    for (int i = 0; i < 3; i++)
                        if (l.Option(i).Contains(x, y)) { Run.Choose((Upgrade)i); return; }
                    break;
                case Phase.Field:
                case Phase.Ready:
                    if (l.Skill.Contains(x, y)) { Act(Command.Skill); return; }
                    for (int i = 0; i < Run.Settings.confirmed.itemCount; i++)
                    {
                        if (!l.Item(i).Contains(x, y)) continue;
                        if (!Run.Equip((Relic)i))
                        {
                            Preview = i;
                            previewUntil = Run.Elapsed + 2.2;
                        }
                        Click?.Invoke();
                        return;
                    }
                    if (Run.State != Phase.Field) return;
                    for (int i = Run.Field.Drops.Count - 1; i >= 0; i--)
                    {
                        l.DropPoint(Run.Field.Drops[i], Run.Settings.prototype.combat.pickupSeconds,
                            out int px, out int py);
                        if (Math.Abs(x - px) < 18 && Math.Abs(y - py) < 18) { Run.Collect(i); return; }
                    }
                    break;
                case Phase.Puzzle:
                    if (l.Grid.Contains(x, y))
                    {
                        dragging = Run.Puzzle;
                        dragPlacement = dragging.Placed;
                        Move(x);
                    }
                    else if (l.Left.Contains(x, y)) Act(Command.Left);
                    else if (l.Right.Contains(x, y)) Act(Command.Right);
                    else if (l.Turn.Contains(x, y)) Act(Command.Rotate);
                    else if (l.Drop.Contains(x, y)) Act(Command.Drop);
                    break;
            }
        }

        private bool ValidDrag => !Paused && dragging != null && Run.State == Phase.Puzzle &&
                                  Run.Puzzle == dragging && dragging.Placed == dragPlacement;

        public void Move(int x)
        {
            if (ValidDrag)
                dragging.Aim((x - Layout.Grid.X) / Layout.CellWidth - (dragging.Current.Width - 1) / 2);
        }

        public void Up(int x, int y)
        {
            if (ValidDrag && Layout.Grid.Contains(x, y))
            {
                Move(x);
                Act(Command.Drop);
            }
            Cancel();
        }
    }
}
