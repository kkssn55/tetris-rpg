using System;

namespace Starlit.Core
{
    public enum Lesson { Open, Triple, Free }
    public enum EndReason { Running, PieceLimit, TimeLimit }

    public sealed class PuzzleSession
    {
        public Board Board { get; }
        public Lesson Lesson { get; }
        public Piece Current { get; private set; }
        public Piece Next => new Piece(plan[Placed + 1]);
        public int Column { get; private set; }
        public double FallY { get; private set; }
        private int Bottom => (int)Math.Floor(FallY + Epsilon);
        public int Landing => Board.LandingY(Current, Column, Bottom);
        public bool Grounded => !Finished && Landing >= 0 && FallY <= Landing + Epsilon;
        public int Placed { get; private set; }
        public int Lines { get; private set; }
        public int ClearedBlocks => Lines * rules.columns;
        public int Doubles { get; private set; }
        public int Combo { get; private set; }
        public int BestCombo { get; private set; }
        public int ComboSteps { get; private set; }
        public int Multiplier { get; private set; } = 1;
        public double Elapsed { get; private set; }
        public double Remaining => Math.Max(0, rules.timeLimitSeconds - Elapsed);
        public EndReason End { get; private set; }
        public bool Finished => End != EndReason.Running;
        public bool Guided => !Finished && Placed == 0 && Lesson != Lesson.Free;
        public double GuideRemaining => Math.Max(0, guideSeconds - Elapsed);
        public Placement Latest { get; private set; }
        public double LastDropAt { get; private set; }
        public bool UsedAssist { get; private set; }
        public event Action<Placement> Dropped;

        private readonly Confirmed rules;
        private const double Epsilon = 1e-9;
        private readonly double guideSeconds, secondsPerRow, lockSeconds;
        private double step, resting;
        private readonly Shape[] plan;

        public PuzzleSession(Balance balance, Lesson lesson, Random random)
        {
            rules = balance.confirmed;
            guideSeconds = balance.prototype.tutorial.guideDropSeconds;
            Lesson = lesson;
            var p = balance.prototype.puzzle;
            secondsPerRow = p.secondsPerRow;
            lockSeconds = p.lockSeconds;
            Shape[] sequence = lesson == Lesson.Open ? p.Opening() :
                               lesson == Lesson.Triple ? p.Lesson() : p.Bag();
            plan = new Shape[rules.pieceLimit + 2];
            for (int i = 0; i < plan.Length; i++)
            {
                if (lesson == Lesson.Free && i % sequence.Length == 0)
                {
                    for (int j = sequence.Length - 1; j > 0; j--)
                    {
                        int k = random.Next(j + 1);
                        Shape tmp = sequence[j];
                        sequence[j] = sequence[k];
                        sequence[k] = tmp;
                    }
                }
                plan[i] = sequence[i % sequence.Length];
            }
            var field = new byte[rules.columns, rules.rows];
            int rows = lesson == Lesson.Open ? 1 :
                       lesson == Lesson.Triple ? rules.tripleRows : p.starterRows;
            var first = new Piece(plan[0]);
            int channel = Guided ? Center(first) : random.Next(rules.columns - 1);
            for (int y = 0; y < rows; y++)
            {
                int gap = channel;
                int width = Guided ? first.Width : 1 + random.Next(2);
                for (int x = 0; x < rules.columns; x++)
                    if (x < gap || x >= gap + width) field[x, y] = (byte)(1 + (x + 2 * y) % 4);
            }
            Board = new Board(rules, field);
            BeginPiece();
        }

        private int Center(Piece piece) => (rules.columns - piece.Width + 1) / 2;

        private void BeginPiece()
        {
            Current = new Piece(plan[Placed]);
            Column = Center(Current);
            FallY = rules.rows - Current.Height;
            resting = 0;
            // A blocked center should not strand a playable piece at the top.
            if (Landing < 0)
            {
                for (int d = 1; d < rules.columns; d++)
                {
                    if (Board.Fits(Current, Column - d, Bottom)) { Column -= d; break; }
                    if (Board.Fits(Current, Column + d, Bottom)) { Column += d; break; }
                }
            }
            step = Guided ? (guideSeconds - lockSeconds) / Math.Max(1, FallY - Landing) : secondsPerRow;
        }

        // A moving piece may straddle two rows. Check both and sweep all crossed
        // columns so dragging through a tower cannot teleport to its far side.
        private bool CanOccupy(Piece piece, int column, double y) =>
            Board.Fits(piece, column, (int)Math.Floor(y + Epsilon)) &&
            Board.Fits(piece, column, (int)Math.Ceiling(y - Epsilon));

        public void Aim(int left)
        {
            if (Guided || Finished) return;
            int target = Math.Max(0, Math.Min(left, rules.columns - Current.Width));
            int direction = Math.Sign(target - Column);
            while (Column != target && CanOccupy(Current, Column + direction, FallY))
                Column += direction;
            if (!Grounded) resting = 0;
        }

        public void Rotate()
        {
            if (Guided || Finished) return;
            Piece next = Current.Turn();
            int column = Math.Min(Column, rules.columns - next.Width);
            double y = Math.Min(FallY, rules.rows - next.Height);
            if (!CanOccupy(next, column, y)) return;
            Current = next;
            Column = column;
            FallY = y;
            if (!Grounded) resting = 0;
        }

        public bool Drop()
        {
            if (Finished || !Board.TryDropFrom(Current, Column, Bottom, out Placement result)) return false;
            Latest = result;
            LastDropAt = Elapsed;
            Placed++;
            Lines += result.Lines;
            if (result.Lines == 2) Doubles++;
            // Consecutive successful placements, not unrelated clears across the session.
            Combo = result.Lines > 0 ? Combo + 1 : 0;
            BestCombo = Math.Max(BestCombo, Combo);
            if (Combo > 1) ComboSteps += Combo - 1;
            if (result.Lines == rules.tripleRows) Multiplier = rules.tripleMultiplier;
            if (Placed == rules.pieceLimit) End = EndReason.PieceLimit;
            else BeginPiece();
            Dropped?.Invoke(result);
            return true;
        }

        public void Advance(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (Finished) return;
            double until = Math.Min(rules.timeLimitSeconds, Elapsed + seconds);
            // Step to contact, lock and the next spawn, including across long frames.
            while (!Finished && Elapsed < until)
            {
                int target = Landing;
                if (target < 0) { Elapsed = until; break; }
                double falling = Math.Max(0, (FallY - target) * step);
                double toLock = falling + Math.Max(0, lockSeconds - resting);
                double dt = until - Elapsed;
                if (toLock > dt + Epsilon || Elapsed + toLock >= rules.timeLimitSeconds - Epsilon)
                {
                    FallY = Math.Max(target, FallY - dt / step);
                    resting += Math.Max(0, dt - falling);
                    Elapsed = until;
                    break;
                }
                Elapsed = Math.Min(until, Elapsed + toLock);
                FallY = target;
                if (Guided) UsedAssist = true;
                if (!Drop()) throw new InvalidOperationException("Invalid landing");
            }
            if (!Finished && Remaining < Epsilon)
            {
                Elapsed = rules.timeLimitSeconds;
                End = EndReason.TimeLimit;
            }
        }
    }
}
