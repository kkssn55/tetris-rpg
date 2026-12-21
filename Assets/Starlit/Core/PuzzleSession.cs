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
        public int Landing => Board.LandingY(Current, Column);
        public int Placed { get; private set; }
        public int Lines { get; private set; }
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
        private readonly double guideSeconds;
        private readonly Shape[] plan;

        public PuzzleSession(Balance balance, Lesson lesson, Random random)
        {
            rules = balance.confirmed;
            guideSeconds = balance.prototype.tutorial.guideDropSeconds;
            Lesson = lesson;
            var p = balance.prototype.puzzle;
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
            BeginPiece();

            var field = new byte[rules.columns, rules.rows];
            int rows = lesson == Lesson.Open ? 1 :
                       lesson == Lesson.Triple ? rules.tripleRows : p.starterRows;
            int channel = Guided ? Column : random.Next(rules.columns - 1);
            for (int y = 0; y < rows; y++)
            {
                int gap = channel;
                int width = Guided ? Current.Width : 1 + random.Next(2);
                for (int x = 0; x < rules.columns; x++)
                    if (x < gap || x >= gap + width) field[x, y] = (byte)(1 + (x + 2 * y) % 4);
            }
            Board = new Board(rules, field);
        }

        private void BeginPiece()
        {
            Current = new Piece(plan[Placed]);
            Column = (rules.columns - Current.Width + 1) / 2;
        }

        public void Aim(int left)
        {
            if (!Guided && !Finished)
                Column = Math.Max(0, Math.Min(left, rules.columns - Current.Width));
        }

        public void Rotate()
        {
            if (Guided || Finished) return;
            Current = Current.Turn();
            Aim(Column);
        }

        public bool Drop()
        {
            if (Finished || !Board.TryDrop(Current, Column, out Placement result)) return false;
            Latest = result;
            LastDropAt = Elapsed;
            Placed++;
            Lines += result.Lines;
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
            // Honor the guide even if a single long frame crossed both deadlines.
            double until = Math.Min(rules.timeLimitSeconds, Elapsed + seconds);
            if (Guided && until >= guideSeconds)
            {
                Elapsed = guideSeconds;
                UsedAssist = true;
                Drop();
            }
            if (Finished) return;
            Elapsed = until;
            if (Remaining < 1e-9)
            {
                Elapsed = rules.timeLimitSeconds;
                End = EndReason.TimeLimit;
            }
        }
    }
}
