using System;
using System.Collections.Generic;
using Starlit.Core;

namespace Starlit.Tests
{
    // Kept free of UnityEngine so the same cases can run on a plain .NET SDK.
    public static partial class RulesSpec
    {
        public static readonly Dictionary<string, Action<Balance>> Cases =
            new Dictionary<string, Action<Balance>>
            {
                { nameof(ViewportRoundTrips), ViewportRoundTrips },
                { nameof(AllPortraitHeights), AllPortraitHeights },
                { nameof(DragAndCancel), DragAndCancel },
                { nameof(PauseAndReplay), PauseAndReplay },
                { nameof(ItemCardAndPickupHitBoxes), ItemCardAndPickupHitBoxes },
                { nameof(TextureRoundTrip), TextureRoundTrip },
                { nameof(SynthesizedCues), SynthesizedCues },
                { nameof(TrailStoresChargeWithoutOpening), TrailStoresChargeWithoutOpening },
                { nameof(BossNeedsSkillInput), BossNeedsSkillInput },
                { nameof(GravityAndLockDelay), GravityAndLockDelay },
                { nameof(GravityObeysObstaclesAndRotation), GravityObeysObstaclesAndRotation },
                { nameof(ComboAndDoubleDamage), ComboAndDoubleDamage },
                { nameof(GravityIsFrameIndependent), GravityIsFrameIndependent },
                { nameof(UpperFieldRejectsBoardInput), UpperFieldRejectsBoardInput },
                { nameof(ConfirmedContract), ConfirmedContract },
                { nameof(BoardConservesStones), BoardConservesStones },
                { nameof(LessonsHaveTargets), LessonsHaveTargets },
                { nameof(PairedChainCanReturn), PairedChainCanReturn },
                { nameof(OnboardingAcrossFrameRates), OnboardingAcrossFrameRates },
                { nameof(InvalidCatalogIsRejected), InvalidCatalogIsRejected },
                { nameof(CannotTunePastTheDeadline), CannotTunePastTheDeadline },
                { nameof(CellsAndRotations), CellsAndRotations },
                { nameof(ObstructionIsAtomic), ObstructionIsAtomic },
                { nameof(CompactSeparatedRows), CompactSeparatedRows },
                { nameof(ExactlyThreeAtOnce), ExactlyThreeAtOnce },
                { nameof(SinglesDoNotStackIntoTriple), SinglesDoNotStackIntoTriple },
                { nameof(TenthBlockIsLast), TenthBlockIsLast },
                { nameof(TimeoutPreemptsTheNextTap), TimeoutPreemptsTheNextTap },
                { nameof(LongFrameStillUsesTheBoard), LongFrameStillUsesTheBoard },
                { nameof(RealKillAndManualPickup), RealKillAndManualPickup },
                { nameof(IdleOnboarding), IdleOnboarding },
                { nameof(FranticOnboarding), FranticOnboarding },
                { nameof(RescueUnderLethalPressure), RescueUnderLethalPressure },
                { nameof(ActualTripleDamageAndSingleCast), ActualTripleDamageAndSingleCast },
                { nameof(FullGaugeIsVisibleBeforeCountdown), FullGaugeIsVisibleBeforeCountdown },
                { nameof(PuzzleFreezesCombat), PuzzleFreezesCombat },
                { nameof(RelicSelectionIsGated), RelicSelectionIsGated },
                { nameof(AreaAndChainHaveDistinctTargets), AreaAndChainHaveDistinctTargets },
                { nameof(HealAndShieldAreDifferent), HealAndShieldAreDifferent },
                { nameof(FreezeAndPoisonUseFieldTime), FreezeAndPoisonUseFieldTime },
                { nameof(WindAndStarModifyDifferentResources), WindAndStarModifyDifferentResources },
                { nameof(EmptyBoardOnlyDealsResidualDamage), EmptyBoardOnlyDealsResidualDamage },
                { nameof(UpgradeBranches), UpgradeBranches },
                { nameof(BothEndStatesAndRestart), BothEndStatesAndRestart }
            };

        private static void Check(bool value, string detail)
        {
            if (!value) throw new InvalidOperationException(detail);
        }

        private static void Equal<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new InvalidOperationException(what + ": expected " + expected + ", got " + actual);
        }

        private static void BoardConservesStones(Balance b)
        {
            var r = b.confirmed;
            var rng = new Random(572);
            for (int trial = 0; trial < 2048; trial++)
            {
                var cells = new byte[r.columns, r.rows];
                int before = 0;
                for (int y = 0; y < r.rows; y++)
                {
                    int gap = rng.Next(r.columns);
                    for (int x = 0; x < r.columns; x++)
                        if (x != gap && rng.Next(10) < r.rows - y)
                        {
                            cells[x, y] = 1;
                            before++;
                        }
                }
                var grid = new Board(r, cells);
                var stone = new Piece((Shape)rng.Next(4));
                int turns = rng.Next(4);
                for (int i = 0; i < turns; i++) stone = stone.Turn();
                int column = rng.Next(-1, r.columns + 1);
                int landing = grid.LandingY(stone, column);
                bool placed = grid.TryDrop(stone, column, out var result);
                Equal(landing >= 0, placed, "ghost matches actual placement");
                int after = 0;
                for (int y = 0; y < r.rows; y++)
                {
                    int count = 0;
                    for (int x = 0; x < r.columns; x++)
                    {
                        if (!placed) Equal((int)cells[x, y], grid[x, y], "rejected move leaves grid intact");
                        if (grid[x, y] != 0) count++;
                    }
                    Check(count < r.columns, "no full rows left");
                    after += count;
                }
                int added = stone.Kind == Shape.Single ? 1 : stone.Kind == Shape.Pair ? 2 : 3;
                Equal(before + (placed ? added : 0) - result.Lines * r.columns, after, "stone count");
            }
        }

        private static void LessonsHaveTargets(Balance b)
        {
            var g = new GameRun(b, 7);
            int hits = 0;
            g.Feedback += (cue, target, amount) => { if (g.State == Phase.Impact && cue == Cue.Hit) hits++; };
            for (int i = 0; i < 2; i++)
            {
                Until(g, Phase.Puzzle);
                Check(g.Field.Enemies.Count >= b.prototype.tutorial.lessonTargets, "grouped targets");
                hits = 0;
                Until(g, Phase.Impact);
                Check(hits >= 2, "multiple live targets hit");
            }
        }

        private static void PairedChainCanReturn(Balance b)
        {
            var single = Stand(b);
            single.Cast(Relic.Arc, 100, true);
            Equal(900, single.Enemies[0].Health, "one target takes one strike");
            var pair = Stand(b);
            Step(pair, .6);
            Equal(2, pair.Enemies.Count, "pair");
            pair.Cast(Relic.Arc, 100, true);
            Equal(844, pair.Enemies[0].Health, "third hop returns");
            Equal(925, pair.Enemies[1].Health, "second hop");
        }

        private static void OnboardingAcrossFrameRates(Balance b)
        {
            foreach (double dt in new[] { 1.0/120, 1.0/60, 1.0/30, 1.0/15, .07, .15, 1.3, 4.55, 17.9 })
            {
                var run = new GameRun(b, 1);
                while (!run.Finished && run.Field.Boss == null && run.Elapsed < b.confirmed.onboardingSeconds)
                    run.Advance(dt);
                VerifyTimeline(run);
            }
        }

        private static void TrailStoresChargeWithoutOpening(Balance b)
        {
            var run = new GameRun(b, 12);
            Check(!run.UseSkill(), "no skill at start");
            while (!run.Field.Charged && run.Elapsed < 15) run.Advance(.02);
            Equal(Encounter.Trail, run.Battle, "stored before first gate");
            Check(run.Field.Charged && !run.CanUseSkill && !run.UseSkill(), "no ordinary encounter puzzle");
            int shots = run.Field.Shots;
            run.Advance(1.5);
            Check(run.Puzzle == null && run.Field.Shots > shots, "auto attacks continue at full charge");
            Until(run, Phase.Ready);
            Equal(Encounter.Elite, run.Battle, "actual elite wave");
            foreach (var enemy in run.Field.Enemies) Check(enemy.IsElite, "elite formation");
            Check(!run.UseSkill(), "formation in progress");
            run.Advance(b.prototype.combat.fullGaugeSeconds + .1);
            Check(run.CanUseSkill && run.UseSkill(), "manual elite activation");
            Check(!run.UseSkill() && run.Field.Charge == 0, "no repeat charge");
            Equal(0, run.AssistedSkills, "manual cast");
            Until(run, Phase.Choice);
            Equal(1, run.AssistedSkills, "only second lesson assisted");
        }

        private static void BossNeedsSkillInput(Balance b)
        {
            var run = new GameRun(b, 0);
            Until(run, Phase.Choice);
            run.Choose(Upgrade.Heart);
            Check(!run.CanUseSkill && !run.UseSkill(), "insufficient charge");
            while (!run.Field.Charged && !run.Finished) run.Advance(.05);
            int shots = run.Field.Shots;
            run.Advance(b.prototype.tutorial.skillAssistSeconds + 2);
            Equal(Phase.Field, run.State, "boss cannot auto-cast");
            Equal(2, run.Casts, "lessons only");
            Check(run.Field.Shots > shots && run.Field.Drops.Count == 0, "keeps fighting without piling up pickups");
            Check(run.Equip(Relic.Shell) && run.UseSkill(), "choose skill before firing");
            Equal(Phase.Puzzle, run.State, "manual puzzle");
            Equal(Lesson.Free, run.Puzzle.Lesson, "no tutorial rigging in boss fight");
            Check(!run.CanUseSkill && !run.Equip(Relic.Wind), "locked during play");
            run.Advance(b.confirmed.timeLimitSeconds);
            Equal(3, run.Casts, "one discharge");
            Check(!run.UseSkill(), "impact cannot spend twice");
            Equal(2, run.AssistedSkills, "boss never assisted");
        }

        private sealed class FirstGap : Random
        {
            public override int Next(int maxValue) => 0;
        }

        private static PuzzleSession StraightChannel(Balance b, string bag, int height)
        {
            b.prototype.puzzle.starterRows = height;
            b.prototype.puzzle.bag = bag;
            return new PuzzleSession(b, Lesson.Free, new FirstGap());
        }

        private static void GravityAndLockDelay(Balance b)
        {
            var p = StraightChannel(b, "Single", 0);
            var tune = b.prototype.puzzle;
            double step = tune.secondsPerRow;
            Equal(9.0, p.FallY, "spawn at top");
            p.Advance(step / 2);
            Check(Math.Abs(p.FallY - 8.5) < 1e-6, "continuous descent");
            p.Aim(1);
            p.Advance(step * 8.5);
            Check(p.Grounded && p.Placed == 0, "resting before lock");
            p.Advance(tune.lockSeconds * .9);
            p.Aim(0);
            Equal(0, p.Placed, "can reposition before lock");
            p.Advance(tune.lockSeconds * .1 + .001);
            Equal(1, p.Placed, "automatic lock");
            Equal(1, p.Board[0, 0], "new location");
            Check(p.FallY > 8 && p.FallY < 9, "next piece uses leftover time");
            p.Aim(0);
            p.Advance(8 * step + .1);
            Check(p.Grounded && p.Landing == 1, "stack supports falling piece");
            p.Aim(1);
            Check(!p.Grounded, "move off ledge during lock delay");
            p.Advance(.2);
            Check(p.FallY < 1 && p.Placed == 1, "resumes falling");
            Check(p.Drop() && p.Placed == 2 && p.Board[1, 0] == 1, "instant drop still works");
        }

        private static void GravityObeysObstaclesAndRotation(Balance b)
        {
            var p = StraightChannel(b, "Pair", 3);
            p.Rotate();
            p.Aim(0);
            p.Advance(7.5 * b.prototype.puzzle.secondsPerRow);
            Check(p.FallY > 0 && p.FallY < 1 && !p.Grounded, "inside narrow channel");
            p.Aim(4);
            Equal(0, p.Column, "cannot drag through a wall");
            p.Rotate();
            Equal(1, p.Current.Width, "illegal rotation refused");
            Check(p.Drop() && p.Lines == 2, "clear from current height");
            var blocked = StraightChannel(b, "Single", 0);
            blocked.Aim(3);
            blocked.Drop();
            blocked.Aim(0);
            blocked.Advance(8.5 * b.prototype.puzzle.secondsPerRow);
            blocked.Aim(5);
            Equal(2, blocked.Column, "large swipe sweeps intermediate columns");
        }

        private static void ComboAndDoubleDamage(Balance b)
        {
            var f = new Combat(b, (cue, target, amount) => { });
            var c = b.prototype.combat;
            var pair = StraightChannel(b, "Pair", 3);
            pair.Rotate();
            pair.Aim(0);
            pair.Drop();
            Equal(1, pair.Doubles, "simultaneous double");
            Equal(12, pair.ClearedBlocks, "two rows of six");
            Equal(c.itemBaseDamage + 2 * c.damagePerRow + c.doubleBonus, f.Power(pair), "double bonus");
            var p = StraightChannel(b, "Single", 3);
            for (int i = 1; i <= 3; i++)
            {
                p.Aim(0);
                Check(p.Drop(), "clear one row");
                Equal(i, p.Combo, "consecutive clears");
            }
            Equal(1, p.Multiplier, "three singles cannot produce triple");
            Equal(3, p.ComboSteps, "one plus two");
            int earned = c.itemBaseDamage + 3 * c.damagePerRow + 3 * c.comboBonus;
            Equal(earned, f.Power(p), "earned combo bonus");
            p.Drop();
            Equal(0, p.Combo, "empty drop breaks streak");
            Equal(3, p.BestCombo, "best persists");
            Equal(earned, f.Power(p), "earned bonus persists");
            var triple = StraightChannel(b, "Bar", 3);
            triple.Aim(0);
            triple.Drop();
            Equal(18, triple.ClearedBlocks, "matched blocks");
            Equal((c.itemBaseDamage + 3 * c.damagePerRow) * 3, f.Power(triple), "one exact triple");
        }

        private static void GravityIsFrameIndependent(Balance b)
        {
            foreach (Lesson lesson in Enum.GetValues(typeof(Lesson)))
            {
                var one = new PuzzleSession(b, lesson, new Random(37));
                var many = new PuzzleSession(b, lesson, new Random(37));
                one.Advance(15);
                for (int i = 0; i < 1800; i++) many.Advance(1.0 / 120);
                Equal(one.End, many.End, "same limit");
                Equal(one.Placed, many.Placed, "same auto-lock count");
                Equal(one.Lines, many.Lines, "same cleared rows");
                for (int y = 0; y < b.confirmed.rows; y++)
                    for (int x = 0; x < b.confirmed.columns; x++)
                        Equal(one.Board[x, y], many.Board[x, y], "same board");
            }
        }

        private static void MustReject(Balance b)
        {
            try { b.Validate(); }
            catch (ArgumentException) { return; }
            throw new InvalidOperationException("Invalid tuning accepted");
        }

        private static void ConfirmedContract(Balance b)
        {
            var r = b.confirmed;
            var board = new Board(r);
            Equal(6, board.Width, "width");
            Equal(10, board.Height, "height");
            Equal(10, r.pieceLimit, "blocks");
            Equal(15, r.timeLimitSeconds, "seconds");
            Equal(3, r.tripleRows, "simultaneous rows");
            Equal(3, r.tripleMultiplier, "multiplier");
            Equal(8, r.itemCount, "item count");
            Equal(8, b.prototype.items.Length, "catalog");
            Equal(180, r.onboardingSeconds, "onboarding");
        }

        private static void InvalidCatalogIsRejected(Balance b)
        {
            b.prototype.items[1].id = b.prototype.items[0].id;
            MustReject(b);
        }

        private static void CannotTunePastTheDeadline(Balance b)
        {
            b.prototype.tutorial.choiceSeconds = b.confirmed.onboardingSeconds;
            MustReject(b);
        }

        private static void CellsAndRotations(Balance b)
        {
            foreach (Shape shape in Enum.GetValues(typeof(Shape)))
            {
                var piece = new Piece(shape);
                var rotated = piece;
                for (int i = 0; i < 4; i++) rotated = rotated.Turn();
                Equal(piece, rotated, "four rotations");
                var board = new Board(b.confirmed);
                Check(board.TryDrop(piece, 0, out var p), "first drop");
                Equal(0, p.Y, "floor");
                Equal(piece.Height, board.LandingY(piece, 0), "stacked piece");
                Equal(-1, board.LandingY(piece, -1), "negative column");
                Equal(-1, board.LandingY(piece, board.Width - piece.Width + 1), "right boundary");
            }
        }

        private static void ObstructionIsAtomic(Balance b)
        {
            var start = new byte[6, 10];
            start[2, 9] = 2;
            var grid = new Board(b.confirmed, start);
            Check(!grid.TryDrop(Piece.Bar, 2, out _), "ceiling must block");
            Equal(2, grid[2, 9], "ceiling preserved");
            Equal(0, grid[2, 0], "cannot tunnel");
            Equal(0, grid.LandingY(Piece.Bar, 3), "neighbor is free");
        }

        private static void CompactSeparatedRows(Balance b)
        {
            var start = new byte[6, 10];
            for (int x = 1; x < 6; x++) start[x, 0] = start[x, 2] = 1;
            start[1, 1] = 2;
            start[5, 3] = 3;
            start[3, 9] = 4;
            var board = new Board(b.confirmed, start);
            Check(board.TryDrop(Piece.Bar, 0, out var p), "valid drop");
            Equal(2, p.Lines, "two rows");
            Equal(5, p.ClearedMask, "row positions");
            Equal(2, board[1, 0], "between rows");
            Equal(3, board[5, 1], "row above");
            Equal(4, board[3, 7], "top row moved");
            Equal(0, board[3, 9], "top row erased");
        }

        private static void ExactlyThreeAtOnce(Balance b)
        {
            var p = new PuzzleSession(b, Lesson.Triple, new Random(0));
            p.Aim(-100);
            p.Rotate();
            Check(p.Drop(), "guide");
            Equal(3, p.Lines, "simultaneous lines");
            Equal(3, p.Multiplier, "triple");
            Equal(1, p.Placed, "one group");
            for (int x = 0; x < p.Board.Width; x++)
                for (int y = 0; y < p.Board.Height; y++) Equal(0, p.Board[x, y], "empty board");
        }

        private static void SinglesDoNotStackIntoTriple(Balance b)
        {
            b.prototype.puzzle.opening = "Pair";
            var p = new PuzzleSession(b, Lesson.Open, new Random(8));
            p.Drop();
            for (int i = 0; i < 6; i++) { p.Aim(i % 3 * 2); p.Drop(); }
            Equal(3, p.Lines, "three individual clears");
            Equal(1, p.Multiplier, "no triple");
        }

        private static void TenthBlockIsLast(Balance b)
        {
            b.prototype.puzzle.opening = "Pair";
            var p = new PuzzleSession(b, Lesson.Open, new Random(1));
            for (int i = 0; i < 9; i++)
            {
                p.Aim(i % 3 * 2);
                Check(p.Drop() && !p.Finished, "finished early");
            }
            Check(p.Drop(), "tenth");
            Equal(EndReason.PieceLimit, p.End, "piece limit");
            p.Advance(10);
            Check(!p.Drop(), "eleventh rejected");
            Equal(10, p.Placed, "only ten");
            Equal(EndReason.PieceLimit, p.End, "first limit wins");
        }

        private static void TimeoutPreemptsTheNextTap(Balance b)
        {
            var p = new PuzzleSession(b, Lesson.Free, new Random(1));
            p.Advance(14.999);
            Check(!p.Finished, "early timeout");
            int before = p.Placed;
            Check(before > 0, "gravity should act before timeout");
            p.Advance(0.001);
            Equal(EndReason.TimeLimit, p.End, "deadline");
            Check(!p.Drop(), "late drop");
            Equal(before, p.Placed, "no extra placement on timeout");
        }

        private static void LongFrameStillUsesTheBoard(Balance b)
        {
            var p = new PuzzleSession(b, Lesson.Triple, new Random(14));
            int clears = 0;
            p.Dropped += move => clears += move.Lines;
            p.Advance(100);
            Equal(15.0, p.Elapsed, "clamped time");
            Equal(3, clears, "assisted clear");
            Check(p.UsedAssist && p.Finished, "assist then deadline");
        }

        private static void Until(GameRun run, Phase target, double maxSeconds = 90)
        {
            double deadline = run.Elapsed + maxSeconds;
            while (run.State != target && !run.Finished && run.Elapsed < deadline) run.Advance(0.05);
            Equal(target, run.State, "target phase");
        }

        private static void RealKillAndManualPickup(Balance b)
        {
            var run = new GameRun(b, 0);
            for (int i = 0; i < 1000 && run.Field.Drops.Count == 0; i++) run.Advance(0.01);
            Equal(1, run.Field.Kills, "defeated enemy");
            Equal(0, run.Field.Charge, "not yet collected");
            Check(run.Collect(0) && !run.Collect(0), "tap consumes exactly once");
            Equal(1, run.Field.Charge, "charge");
        }

        private static void VerifyTimeline(GameRun run)
        {
            var steps = (Milestone[])Enum.GetValues(typeof(Milestone));
            Equal(steps.Length, run.Timeline.Count, "complete timeline");
            double last = 0;
            for (int i = 0; i < steps.Length; i++)
            {
                Equal(steps[i], run.Timeline[i].Step, "onboarding order");
                Check(run.Timeline[i].At >= last, "time order");
                last = run.Timeline[i].At;
            }
            Check(last <= 180, "mini boss deadline");
        }

        private static void IdleOnboarding(Balance b)
        {
            var run = new GameRun(b, 1);
            run.Advance(180);
            VerifyTimeline(run);
            Check(run.UsedAutoChoice && run.Triples == 1, "idle safeguards");
        }

        private static void FranticOnboarding(Balance b)
        {
            for (int seed = 0; seed < 32; seed++)
            {
                var input = new Random(seed);
                var run = new GameRun(b, seed);
                while (run.Field.Boss == null && run.Elapsed < 180 && !run.Finished)
                {
                    run.Advance(input.NextDouble() * 0.23 + 0.01);
                    if (run.State == Phase.Puzzle)
                    {
                        run.Puzzle.Aim(input.Next(-3, 9));
                        run.Puzzle.Rotate();
                        run.Drop();
                    }
                    else if (run.State == Phase.Choice) run.Choose((Upgrade)(seed % 3));
                    else run.Collect(0);
                }
                VerifyTimeline(run);
                Check(!run.UsedAutoChoice && run.Field.Health > 0, "manual choice");
            }
        }

        private static void RescueUnderLethalPressure(Balance b)
        {
            var c = b.prototype.combat;
            c.enemyHealth = 100000;
            c.enemyDamage = 100000;
            c.shotsPerDrop = 100000;
            var run = new GameRun(b, 1);
            Until(run, Phase.Choice, b.confirmed.onboardingSeconds);
            Equal(1, run.Field.Health, "grace floor");
            Equal(2 * c.gaugeCapacity, run.Field.Collected, "real rescue pickups");
            run.Choose(Upgrade.Heart);
            VerifyTimeline(run);
            Check(run.Field.Health > 1, "heart bonus");
        }

        private static void ActualTripleDamageAndSingleCast(Balance b)
        {
            var run = new GameRun(b, 2);
            int casts = 0, damage = 0;
            run.Feedback += (cue, enemy, value) =>
            {
                if (cue == Cue.Cast) casts++;
                if (cue == Cue.Hit && casts == 2 && damage == 0) damage = value;
            };
            Until(run, Phase.Choice);
            var c = b.prototype.combat;
            int expected = (c.itemBaseDamage + 3 * c.damagePerRow) * 3;
            Equal(expected, damage, "first lightning target");
            Equal(expected, run.LastPower, "shown power");
            Equal(2, casts, "single cast per session");
            Check(!run.Drop(), "late tap rejected");
        }

        private static void FullGaugeIsVisibleBeforeCountdown(Balance b)
        {
            var run = new GameRun(b, 17);
            Until(run, Phase.Ready);
            Equal(b.prototype.combat.gaugeCapacity, run.Field.Charge, "full gauge");
            int shots = run.Field.Shots;
            run.Advance(b.prototype.combat.fullGaugeSeconds / 2);
            Equal(Phase.Ready, run.State, "hold for feedback");
            Check(run.Puzzle == null && !run.Drop(), "timer and input inactive");
            Until(run, Phase.Puzzle);
            Equal(shots, run.Field.Shots, "no field damage during transition");
            Equal(0, run.Field.Charge, "spent for one board");
            Check(run.Puzzle.Remaining > 14.9, "puzzle retains the entire budget");
        }

        private static void PuzzleFreezesCombat(Balance b)
        {
            var run = new GameRun(b, 4);
            Until(run, Phase.Puzzle);
            var enemy = run.Field.Enemies[0];
            int shots = run.Field.Shots;
            double time = enemy.AttackIn;
            run.Advance(10);
            Equal(shots, run.Field.Shots, "no auto attacks in puzzle");
            Equal(time, enemy.AttackIn, "no enemy attacks in puzzle");
            Check(run.Puzzle.Placed >= 2 && run.Puzzle.Lines == 1, "opening assist then gravity");
        }

        private static void RelicSelectionIsGated(Balance b)
        {
            var run = new GameRun(b, 5);
            Check(!run.Equip(Relic.Frost), "first relic fixed");
            Until(run, Phase.Choice);
            Check(run.Choose(Upgrade.Heart) && !run.Choose(Upgrade.Blade), "single upgrade");
            foreach (Relic relic in Enum.GetValues(typeof(Relic)))
            {
                Check(run.Equip(relic), "can equip");
                Equal(relic, run.Equipped, "selection");
            }
            Check(!run.Equip((Relic)99), "unknown relic");
            while (!run.CanUseSkill && !run.Finished) run.Advance(.05);
            Check(run.UseSkill(), "charged skill");
            Check(!run.Equip(Relic.Thorn), "locked during puzzle");
        }

        private static Combat Stand(Balance b)
        {
            var c = b.prototype.combat;
            c.heroDamage = 1;
            c.firstShotSeconds = 10;
            c.enemyHealth = 1000;
            c.enemySpawnSeconds = 0.5f;
            c.approachSeconds = 2;
            return new Combat(b, (cue, enemy, value) => { });
        }

        private static void Step(Combat f, double seconds)
        {
            for (int i = 0; i < Math.Round(seconds * 100); i++) f.Tick(0.01);
        }

        private static void AreaAndChainHaveDistinctTargets(Balance b)
        {
            var area = Stand(b);
            var chain = Stand(b);
            Step(area, 1.6);
            Step(chain, 1.6);
            Equal(4, area.Enemies.Count, "spawn cap");
            area.Cast(Relic.Bloom, 100, true);
            chain.Cast(Relic.Arc, 100, true);
            foreach (var e in area.Enemies) Equal(900, e.Health, "area damage");
            Equal(900, chain.Enemies[0].Health, "initial lightning");
            Check(chain.Enemies[1].Health > 900 && chain.Enemies[1].Health < chain.Enemies[2].Health, "falloff");
            Equal(1000, chain.Enemies[3].Health, "jump cap");
        }

        private static void HealAndShieldAreDifferent(Balance b)
        {
            var f = Stand(b);
            Step(f, 2.1);
            Check(f.Health < f.MaxHealth, "damage taken");
            f.Cast(Relic.Dew, 1, true);
            Equal(f.MaxHealth, f.Health, "heal cap");
            Equal(0, f.Shield, "no shield");
            f.Cast(Relic.Shell, 1, true);
            int shield = f.Shield;
            Step(f, 0.5);
            Check(f.Shield > 0 && f.Shield < shield, "shield is spent");
            Equal(f.MaxHealth, f.Health, "absorbed hit");
        }

        private static void FreezeAndPoisonUseFieldTime(Balance b)
        {
            var f = Stand(b);
            f.Cast(Relic.Frost, 1, true);
            f.Cast(Relic.Thorn, 1, true);
            var target = f.Enemies[0];
            int health = target.Health;
            Step(f, 3);
            Equal(0.0, target.Approach, "frozen movement");
            Equal(f.MaxHealth, f.Health, "frozen attacks");
            Equal(health - 3 * b.Item(Relic.Thorn).amount, target.Health, "poison ticks");
            Step(f, 6);
            Check(f.Frozen == 0 && target.PoisonLeft == 0 && target.Approach > 0, "effects expire");
            Equal(health - (int)b.Item(Relic.Thorn).seconds * b.Item(Relic.Thorn).amount, target.Health, "no extra ticks");
        }

        private static void WindAndStarModifyDifferentResources(Balance b)
        {
            var f = Stand(b);
            f.Cast(Relic.Wind, 1, true);
            f.Supply();
            f.Collect(0);
            Equal(b.Item(Relic.Wind).amount, f.Charge, "collection boost");
            Equal(0.0, f.Critical, "wind is not critical");
            f.Cast(Relic.Star, 1, true);
            var e = f.Enemies[0];
            Step(f, 9.99);
            int hp = e.Health;
            Step(f, 0.02);
            Equal(hp - 1, e.Health, "expired critical is normal");
            f.Cast(Relic.Star, 1, true);
            hp = e.Health;
            Step(f, 1);
            Equal(hp - b.Item(Relic.Star).amount, e.Health, "critical damage");
            Step(f, 14);
            Check(f.Wind == 0 && f.Critical == 0, "buff timers expire");
        }

        private static void EmptyBoardOnlyDealsResidualDamage(Balance b)
        {
            foreach (Relic item in Enum.GetValues(typeof(Relic)))
            {
                var f = Stand(b);
                Step(f, 2.1);
                int hp = f.Health;
                int targetHp = f.Enemies[0].Health;
                int secondHp = f.Enemies[1].Health;
                f.Cast(item, 12, false);
                Equal(hp, f.Health, "no healing");
                Equal(targetHp - 12, f.Enemies[0].Health, "residual damage");
                Equal(secondHp, f.Enemies[1].Health, "no splash or chain");
                Check(f.Frozen == 0 && f.Shield == 0 && f.Wind == 0 && f.Critical == 0 &&
                      f.Enemies[0].PoisonLeft == 0, "no free effects");
            }
        }

        private static void UpgradeBranches(Balance b)
        {
            var c = b.prototype.combat;
            var t = b.prototype.tutorial;
            foreach (Upgrade u in Enum.GetValues(typeof(Upgrade)))
            {
                var f = new Combat(b, (cue, enemy, value) => { });
                f.StartBoss(u);
                Step(f, c.firstShotSeconds + 0.05);
                Equal(c.heroHealth + (u == Upgrade.Heart ? t.healthBonus : 0), f.MaxHealth, "heart");
                Equal(c.heroDamage + (u == Upgrade.Blade ? t.attackBonus : 0),
                    f.Boss.MaxHealth - f.Boss.Health, "blade");
                Equal(c.itemBaseDamage, f.Power(0, 1), "empty board");
                Equal(c.itemBaseDamage + c.damagePerRow + (u == Upgrade.Lantern ? t.itemBonus : 0),
                    f.Power(1, 1), "lantern");
            }
        }

        private static void BothEndStatesAndRestart(Balance b)
        {
            var run = new GameRun(b, 9);
            Until(run, Phase.Defeat, 300);
            double end = run.Elapsed;
            run.Advance(60);
            Equal(end, run.Elapsed, "finished run frozen");
            run.Restart(15);
            Equal(0, run.Casts, "reset casts");
            Equal(0, run.Timeline.Count, "reset tutorial");
            Equal(Phase.Field, run.State, "reset phase");
            Equal(run.Field.MaxHealth, run.Field.Health, "reset health");
            Until(run, Phase.Choice);
            run.Choose(Upgrade.Blade);
            run.Equip(Relic.Star);
            while (!run.Finished && run.Elapsed < 300)
            {
                run.Advance(.2);
                if (run.CanUseSkill) run.UseSkill();
                if (run.State == Phase.Puzzle) PlayPattern.CompleteBoard(run);
            }
            Equal(Phase.Victory, run.State, "normal victory");
            Equal(0, run.Field.Boss.Health, "boss slain");
            run.Restart(16);
            Check(!run.Finished && run.Chosen == null && run.Field.Boss == null, "restart from victory");
        }
    }
}
