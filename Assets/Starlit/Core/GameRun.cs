using System;
using System.Collections.Generic;

namespace Starlit.Core
{
    public enum Phase { Field, Ready, Puzzle, Impact, Choice, Victory, Defeat }
    public enum Milestone
    {
        AutoAttack, FirstPickup, FirstPuzzle, FirstCast, TripleClear, TripleCast,
        ChoiceOffered, Upgraded, MiniBoss
    }

    public readonly struct Progress
    {
        public readonly Milestone Step;
        public readonly double At;
        public Progress(Milestone step, double at) { Step = step; At = at; }
    }

    public sealed class GameRun
    {
        private readonly List<Progress> milestones = new List<Progress>();
        private Random random;
        private double fieldElapsed;
        public Balance Settings { get; }
        public IReadOnlyList<Progress> Timeline => milestones;
        public Combat Field { get; private set; }
        public Phase State { get; private set; }
        public PuzzleSession Puzzle { get; private set; }
        public double Elapsed { get; private set; }
        public double PhaseTime { get; private set; }
        public int Casts { get; private set; }
        public int TotalLines { get; private set; }
        public int LastPower { get; private set; }
        public int Triples { get; private set; }
        public Relic Equipped { get; private set; }
        public Upgrade? Chosen { get; private set; }
        public bool UsedAutoChoice { get; private set; }
        public bool Finished => State == Phase.Victory || State == Phase.Defeat;
        public bool CanEquip => (State == Phase.Field || State == Phase.Ready) && Chosen.HasValue;
        public event Action<Cue, Enemy, int> Feedback;

        public GameRun(Balance settings, int seed)
        {
            Settings = settings;
            settings.Validate();
            Restart(seed);
        }

        public void Restart(int seed)
        {
            if (Puzzle != null) Puzzle.Dropped -= OnPlacement;
            random = new Random(seed);
            milestones.Clear();
            Field = new Combat(Settings, Signal);
            Puzzle = null;
            Equipped = Relic.Bloom;
            Chosen = null;
            Elapsed = fieldElapsed = 0;
            Casts = TotalLines = LastPower = Triples = 0;
            UsedAutoChoice = false;
            Enter(Phase.Field);
        }

        private void Enter(Phase state)
        {
            State = state;
            PhaseTime = 0;
        }

        private void Mark(Milestone step)
        {
            if (milestones.Count == (int)step) milestones.Add(new Progress(step, Elapsed));
        }

        private void Signal(Cue cue, Enemy enemy, int amount)
        {
            if (cue == Cue.Shot) Mark(Milestone.AutoAttack);
            if (cue == Cue.Collected) Mark(Milestone.FirstPickup);
            Feedback?.Invoke(cue, enemy, amount);
        }

        public bool Collect(int index)
        {
            if (State != Phase.Field || !Field.Collect(index)) return false;
            if (Field.Charged) Ready();
            return true;
        }

        public bool Equip(Relic relic)
        {
            if (!CanEquip || (int)relic < 0 || (int)relic >= Settings.confirmed.itemCount) return false;
            Equipped = relic;
            return true;
        }

        private void Ready()
        {
            Field.GatherWave();
            Enter(Phase.Ready);
        }

        private void OpenPuzzle()
        {
            Field.PreparePuzzle();
            Lesson lesson = Casts == 0 ? Lesson.Open : Casts == 1 ? Lesson.Triple : Lesson.Free;
            Puzzle = new PuzzleSession(Settings, lesson, random);
            Puzzle.Dropped += OnPlacement;
            Enter(Phase.Puzzle);
            Mark(Milestone.FirstPuzzle);
            Signal(Cue.BoardOpened, null, Casts);
        }

        private void OnPlacement(Placement result)
        {
            TotalLines += result.Lines;
            bool triple = result.Lines == Settings.confirmed.tripleRows;
            if (triple)
            {
                Triples++;
                Mark(Milestone.TripleClear);
            }
            Signal(triple ? Cue.Triple : result.Lines > 0 ? Cue.Cleared : Cue.Placed, null, result.ClearedMask);
        }

        public bool Drop()
        {
            if (State != Phase.Puzzle || !Puzzle.Drop()) return false;
            if (Puzzle.Finished) ResolvePuzzle();
            return true;
        }

        private void ResolvePuzzle()
        {
            Puzzle.Dropped -= OnPlacement;
            LastPower = Field.Power(Puzzle.Lines, Puzzle.Multiplier);
            Enter(Phase.Impact);
            Field.Cast(Equipped, LastPower, Puzzle.Lines > 0);
            Casts++;
            if (Casts == 1) Mark(Milestone.FirstCast);
            if (Casts == 2 && Puzzle.Multiplier == Settings.confirmed.tripleMultiplier)
                Mark(Milestone.TripleCast);
        }

        private bool CheckEnd()
        {
            if (!Field.Won && !Field.Lost) return false;
            Enter(Field.Won ? Phase.Victory : Phase.Defeat);
            Signal(Field.Won ? Cue.Win : Cue.Loss, null, 0);
            return true;
        }

        private void EndImpact()
        {
            if (CheckEnd()) return;
            fieldElapsed = 0;
            if (Casts == 2)
            {
                Enter(Phase.Choice);
                Mark(Milestone.ChoiceOffered);
            }
            else
            {
                if (Casts == 1) Equipped = Relic.Arc;
                Enter(Phase.Field);
            }
        }

        public bool Choose(Upgrade upgrade)
        {
            if (State != Phase.Choice || (uint)upgrade > (uint)Upgrade.Lantern) return false;
            Chosen = upgrade;
            Mark(Milestone.Upgraded);
            Signal(Cue.Upgrade, null, (int)upgrade);
            Equipped = Relic.Bloom;
            Enter(Phase.Field);
            Field.StartBoss(upgrade);
            Mark(Milestone.MiniBoss);
            return true;
        }

        // Counts foreground game time. Small substeps prevent missed attacks on long frames.
        // Only the field clock drives attacks, pickups and temporary buffs.
        public void Advance(double seconds)
        {
            if (seconds < 0 || double.IsInfinity(seconds) || double.IsNaN(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            var tuning = Settings.prototype;
            while (seconds > 1e-10 && !Finished)
            {
                double dt = Math.Min(seconds, 1.0 / 60);
                if (State == Phase.Puzzle) dt = Math.Min(dt, Puzzle.Remaining);
                seconds -= dt;
                Elapsed += dt;
                PhaseTime += dt;
                switch (State)
                {
                    case Phase.Field:
                        fieldElapsed += dt;
                        Field.Tick(dt);
                        if (CheckEnd()) break;
                        if (Field.Boss == null && fieldElapsed >= tuning.tutorial.supplySeconds)
                            Field.Supply();
                        if (Field.Charged) Ready();
                        break;
                    case Phase.Ready:
                        Field.MoveIntoFormation(dt);
                        if (PhaseTime + 1e-9 >= tuning.combat.fullGaugeSeconds) OpenPuzzle();
                        break;
                    case Phase.Puzzle:
                        Puzzle.Advance(dt);
                        if (Puzzle.Finished) ResolvePuzzle();
                        break;
                    case Phase.Impact:
                        if (PhaseTime + 1e-9 >= tuning.combat.castSeconds) EndImpact();
                        break;
                    case Phase.Choice:
                        if (PhaseTime + 1e-9 >= tuning.tutorial.choiceSeconds)
                        {
                            UsedAutoChoice = true;
                            Choose(Upgrade.Blade);
                        }
                        break;
                }
            }
        }
    }
}
