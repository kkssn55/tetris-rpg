using System;
using System.Collections.Generic;

namespace Starlit.Core
{
    // Serialized by Unity JsonUtility and by the independent .NET checks.
    [Serializable]
    public sealed class Balance
    {
        public Confirmed confirmed;
        public Prototype prototype;

        public void Validate()
        {
            var r = confirmed ?? throw new ArgumentException("Missing confirmed rules");
            var p = prototype ?? throw new ArgumentException("Missing prototype settings");
            var c = p.combat ?? throw new ArgumentException("Missing combat settings");
            var t = p.tutorial ?? throw new ArgumentException("Missing tutorial settings");
            var b = p.puzzle ?? throw new ArgumentException("Missing puzzle settings");
            Require(r.columns >= 3 && r.rows >= r.tripleRows && r.tripleRows == Piece.Bar.Height &&
                    r.pieceLimit > 0 && r.timeLimitSeconds > 0 && r.tripleMultiplier > 1, "Board");
            Require(c.heroHealth > 0 && c.heroDamage > 0 && c.attackSeconds > 0 &&
                    c.firstShotSeconds > 0 && c.enemyHealth > 0 && c.enemyDamage > 0 &&
                    c.approachSeconds > 0 && c.enemyAttackSeconds > 0 && c.enemySpawnSeconds > 0 &&
                    c.maxEnemies > 0 && c.bossHealth > 0 && c.bossDamage > 0 &&
                    c.bossAttackSeconds > 0 && c.bossSpawnSeconds > 0 && c.bossMinions >= 0 &&
                    c.gaugeCapacity > 0 && c.shotsPerDrop > 0 && c.bossShotsPerDrop > 0 && c.pickupSeconds > 0 &&
                    c.fullGaugeSeconds > 0 && c.castSeconds > 0 && c.itemBaseDamage > 0 && c.damagePerRow > 0 &&
                    c.doubleBonus > 0 && c.comboBonus > 0, "Combat");
            Require(t.guideDropSeconds > 0 && t.guideDropSeconds < r.timeLimitSeconds &&
                    t.supplySeconds > c.firstShotSeconds && t.choiceSeconds > 0 &&
                    t.eliteAfterSeconds > c.firstShotSeconds && t.eliteAfterSeconds <= t.supplySeconds &&
                    t.firstEliteHealth > 0 && t.secondEliteHealth > 0 && t.skillAssistSeconds > 0 &&
                    t.lessonTargets > 0 && t.lessonTargets <= c.maxEnemies &&
                    t.attackBonus > 0 && t.healthBonus > 0 && t.itemBonus > 0, "Tutorial");
            // Two guaranteed supplies, two full puzzles, two result windows, then an auto-pick.
            Require(2 * (t.supplySeconds + c.pickupSeconds + c.fullGaugeSeconds + t.skillAssistSeconds +
                         r.timeLimitSeconds + c.castSeconds) +
                    t.choiceSeconds + 1 <= r.onboardingSeconds, "Onboarding time budget");
            Require(b.secondsPerRow > 0 && b.lockSeconds > 0 &&
                    b.lockSeconds < t.guideDropSeconds, "Gravity");
            Require(b.starterRows >= 0 && b.starterRows <= r.rows - Piece.Bar.Height, "Starter rows");
            Require(b.Opening()[0] == Shape.Pair && b.Lesson()[0] == Shape.Bar && b.Bag().Length > 0, "Piece plans");
            Require(p.items != null && p.items.Length == r.itemCount &&
                    Enum.GetValues(typeof(Relic)).Length == r.itemCount, "Relic count");
            var names = new HashSet<string>();
            for (int i = 0; i < p.items.Length; i++)
            {
                var item = p.items[i];
                Require(item != null && item.id == ((Relic)i).ToString() &&
                        !string.IsNullOrWhiteSpace(item.name) && names.Add(item.name) &&
                        !string.IsNullOrWhiteSpace(item.description), "Relic " + i);
                switch ((Relic)i)
                {
                    case Relic.Arc:
                        Require(item.jumps > 1 && item.falloff > 0 && item.falloff <= 1, "Chain");
                        break;
                    case Relic.Dew:
                    case Relic.Shell:
                        Require(item.amount > 0, "Recovery");
                        break;
                    case Relic.Thorn:
                    case Relic.Star:
                    case Relic.Wind:
                        Require(item.amount > 1 && item.seconds > 0, "Timed effect");
                        break;
                    case Relic.Frost:
                        Require(item.seconds > 0, "Frost");
                        break;
                }
            }
        }

        private static void Require(bool ok, string section)
        {
            if (!ok) throw new ArgumentException("Invalid Balance.json section: " + section);
        }

        public ItemSpec Item(Relic relic) => prototype.items[(int)relic];
    }

    [Serializable]
    public sealed class Confirmed
    {
        public int columns, rows, pieceLimit, timeLimitSeconds;
        public int tripleRows, tripleMultiplier, itemCount, onboardingSeconds;
    }

    [Serializable]
    public sealed class Prototype
    {
        public CombatSettings combat;
        public TutorialSettings tutorial;
        public PuzzleSettings puzzle;
        public ItemSpec[] items;
    }

    [Serializable]
    public sealed class CombatSettings
    {
        public int heroHealth, heroDamage, enemyHealth, enemyDamage, maxEnemies;
        public int bossHealth, bossDamage, bossMinions, gaugeCapacity, shotsPerDrop, bossShotsPerDrop;
        public int itemBaseDamage, damagePerRow, doubleBonus, comboBonus;
        public float attackSeconds, firstShotSeconds, approachSeconds, enemyAttackSeconds;
        public float enemySpawnSeconds, bossAttackSeconds, bossSpawnSeconds, pickupSeconds, fullGaugeSeconds, castSeconds;
    }

    [Serializable]
    public sealed class TutorialSettings
    {
        public float guideDropSeconds, supplySeconds, choiceSeconds, eliteAfterSeconds, skillAssistSeconds;
        public int firstEliteHealth, secondEliteHealth;
        public int attackBonus, healthBonus, itemBonus, lessonTargets;
    }

    [Serializable]
    public sealed class PuzzleSettings
    {
        public string opening, lesson, bag;
        public int starterRows;
        public float secondsPerRow, lockSeconds;
        public Shape[] Opening() => Parse(opening);
        public Shape[] Lesson() => Parse(lesson);
        public Shape[] Bag() => Parse(bag);

        private static Shape[] Parse(string plan)
        {
            if (string.IsNullOrWhiteSpace(plan)) throw new ArgumentException("Empty piece plan");
            return Array.ConvertAll(plan.Split(','), s => (Shape)Enum.Parse(typeof(Shape), s.Trim()));
        }
    }

    public enum Relic { Bloom, Arc, Dew, Shell, Frost, Thorn, Wind, Star }
    public enum Upgrade { Blade, Heart, Lantern }

    [Serializable]
    public sealed class ItemSpec
    {
        public string id, name, description;
        public int jumps, amount;
        public float seconds, falloff;
    }
}
