using System;
using System.Collections.Generic;

namespace Starlit.Core
{
    public enum Cue
    {
        Shot, Critical, Hit, Hurt, Blocked, Defeated, Collected,
        BoardOpened, Placed, Cleared, Triple, Cast, Upgrade, Boss, Win, Loss, Tap
    }

    public sealed class Enemy
    {
        public int Id { get; }
        public int Slot { get; }
        public bool IsBoss { get; }
        public bool IsElite { get; }
        public int MaxHealth { get; }
        public int Health { get; internal set; }
        public double Approach { get; internal set; }
        public double AttackIn { get; internal set; }
        public double PoisonLeft { get; internal set; }
        internal double PoisonTick;

        internal Enemy(int id, int slot, bool boss, CombatSettings c, int eliteHealth = 0)
        {
            Id = id;
            Slot = slot;
            IsBoss = boss;
            IsElite = eliteHealth > 0;
            MaxHealth = Health = boss ? c.bossHealth : IsElite ? eliteHealth : c.enemyHealth;
            Approach = boss ? 1 : 0;
            AttackIn = boss ? c.bossAttackSeconds : c.approachSeconds;
        }
    }

    public sealed class Pickup
    {
        public Enemy Source { get; }
        public double Age { get; internal set; }
        internal Pickup(Enemy source) { Source = source; }
    }

    public sealed class Combat
    {
        private readonly Balance balance;
        private readonly CombatSettings c;
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<Pickup> drops = new List<Pickup>();
        private readonly Action<Cue, Enemy, int> emit;
        private int nextEnemy, damage, bonus;
        private double spawnIn, fireIn;

        public IReadOnlyList<Enemy> Enemies => enemies;
        public IReadOnlyList<Pickup> Drops => drops;
        public Enemy Boss { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public int Shield { get; private set; }
        public int Kills { get; private set; }
        public int Shots { get; private set; }
        public int Charge { get; private set; }
        public int Collected { get; private set; }
        public double Frozen { get; private set; }
        public double Wind { get; private set; }
        public double Critical { get; private set; }
        public bool Charged => Charge == c.gaugeCapacity;
        public bool Won => Boss != null && Boss.Health == 0;
        public bool Lost => Health == 0;

        internal Combat(Balance balance, Action<Cue, Enemy, int> emit)
        {
            this.balance = balance;
            this.emit = emit;
            c = balance.prototype.combat;
            MaxHealth = Health = c.heroHealth;
            damage = c.heroDamage;
            spawnIn = c.enemySpawnSeconds;
            fireIn = c.firstShotSeconds;
            Spawn();
        }

        private void Spawn()
        {
            int slots = Boss == null ? c.maxEnemies : c.bossMinions;
            for (int slot = 0; slot < slots; slot++)
            {
                bool free = true;
                foreach (var enemy in enemies)
                    if (enemy.Slot == slot) { free = false; break; }
                if (!free) continue;
                enemies.Add(new Enemy(nextEnemy++, slot, false, c));
                return;
            }
        }

        internal void StartBoss(Upgrade upgrade)
        {
            var tutorial = balance.prototype.tutorial;
            switch (upgrade)
            {
                case Upgrade.Blade: damage += tutorial.attackBonus; break;
                case Upgrade.Heart:
                    MaxHealth += tutorial.healthBonus;
                    Health += tutorial.healthBonus;
                    break;
                case Upgrade.Lantern: bonus = tutorial.itemBonus; break;
                default: throw new ArgumentOutOfRangeException(nameof(upgrade));
            }
            // A new encounter. Leftover tutorial drops cannot open a puzzle over the entrance.
            enemies.Clear();
            drops.Clear();
            Charge = 0;
            spawnIn = c.bossSpawnSeconds;
            fireIn = c.firstShotSeconds;
            Boss = new Enemy(nextEnemy++, -1, true, c);
            enemies.Add(Boss);
            emit(Cue.Boss, Boss, 0);
        }

        private Enemy Target()
        {
            // Kill the oldest minion first. A boss is always targetable if alone.
            foreach (var enemy in enemies)
                if (!enemy.IsBoss) return enemy;
            return Boss;
        }

        private void Hit(Enemy enemy, int power)
        {
            if (enemy == null || enemy.Health <= 0) return;
            enemy.Health = Math.Max(0, enemy.Health - power);
            emit(Cue.Hit, enemy, power);
            if (enemy.Health != 0) return;
            enemies.Remove(enemy);
            Kills++;
            if (!enemy.IsBoss && !Charged) drops.Add(new Pickup(enemy));
            emit(Cue.Defeated, enemy, 0);
        }

        private void Receive(Enemy enemy)
        {
            int hit = enemy.IsBoss ? c.bossDamage : c.enemyDamage;
            int absorbed = Math.Min(hit, Shield);
            Shield -= absorbed;
            if (absorbed > 0) emit(Cue.Blocked, enemy, absorbed);
            int before = Health;
            // The grace floor applies through the two lessons only.
            Health = Math.Max(Boss == null ? 1 : 0, Health - (hit - absorbed));
            if (Health != before) emit(Cue.Hurt, enemy, before - Health);
        }

        internal void Supply()
        {
            // Rescue still uses real pickup travel and normal collection.
            while (drops.Count + Charge < c.gaugeCapacity) drops.Add(new Pickup(Target()));
        }

        internal bool Collect(int index)
        {
            if (index < 0 || index >= drops.Count || Charged) return false;
            var drop = drops[index];
            drops.RemoveAt(index);
            int gain = Wind > 0 ? balance.Item(Relic.Wind).amount : 1;
            gain = Math.Min(gain, c.gaugeCapacity - Charge);
            Charge += gain;
            if (Charged) drops.Clear();
            Collected++;
            emit(Cue.Collected, drop.Source, gain);
            return true;
        }

        internal void StartElite(bool second)
        {
            // Two distinct encounters teach skill activation before the unassisted boss.
            var t = balance.prototype.tutorial;
            enemies.Clear();
            drops.Clear();
            int hp = second ? t.secondEliteHealth : t.firstEliteHealth;
            for (int i = 0; i < t.lessonTargets; i++)
                enemies.Add(new Enemy(nextEnemy++, i, false, c, hp));
            spawnIn = c.enemySpawnSeconds;
        }

        internal void MoveIntoFormation(double seconds)
        {
            if (Boss != null) return;
            foreach (var enemy in enemies)
                enemy.Approach = Math.Min(1, enemy.Approach + seconds / c.fullGaugeSeconds);
        }

        internal void PreparePuzzle() => Charge = 0;

        internal void Tick(double dt)
        {
            if (Lost || Won) return;
            Wind = Math.Max(0, Wind - dt);
            Critical = Math.Max(0, Critical - dt);
            double mobileTime = Math.Max(0, dt - Frozen);
            Frozen = Math.Max(0, Frozen - dt);
            spawnIn -= dt;
            if (spawnIn <= 0)
            {
                Spawn();
                spawnIn += Boss == null ? c.enemySpawnSeconds : c.bossSpawnSeconds;
            }

            fireIn = enemies.Count > 0 ? fireIn - dt : Math.Max(0, fireIn - dt);
            if (fireIn <= 0 && enemies.Count > 0)
            {
                var target = Target();
                bool critical = Critical > 0;
                int amount = damage * (critical ? balance.Item(Relic.Star).amount : 1);
                Shots++;
                emit(critical ? Cue.Critical : Cue.Shot, target, amount);
                Hit(target, amount);
                if (!Charged && Shots % (Boss == null ? c.shotsPerDrop : c.bossShotsPerDrop) == 0)
                    drops.Add(new Pickup(target));
                fireIn = Math.Max(0, fireIn + c.attackSeconds);
                if (Won) return;
            }
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                if (enemy.PoisonLeft > 0)
                {
                    double poisoned = Math.Min(dt, enemy.PoisonLeft);
                    enemy.PoisonLeft -= poisoned;
                    enemy.PoisonTick += poisoned;
                    if (enemy.PoisonTick >= 1 - 1e-9)
                    {
                        enemy.PoisonTick -= 1;
                        Hit(enemy, balance.Item(Relic.Thorn).amount);
                        if (Won) return;
                        if (enemy.Health == 0) continue;
                    }
                }
                enemy.Approach = Math.Min(1, enemy.Approach + mobileTime / c.approachSeconds);
                enemy.AttackIn -= mobileTime;
                if (enemy.AttackIn <= 0)
                {
                    Receive(enemy);
                    enemy.AttackIn += enemy.IsBoss ? c.bossAttackSeconds : c.enemyAttackSeconds;
                    if (Lost) return;
                }
            }
            for (int i = drops.Count - 1; i >= 0 && !Charged; i--)
            {
                drops[i].Age += dt;
                if (drops[i].Age >= c.pickupSeconds) Collect(i);
            }
        }

        public int Power(PuzzleSession puzzle)
            => Power(puzzle.Lines, puzzle.Multiplier, puzzle.Doubles, puzzle.ComboSteps);

        internal int Power(int lines, int multiplier, int doubles = 0, int comboSteps = 0)
            => (c.itemBaseDamage + (lines > 0 ? bonus : 0) + lines * c.damagePerRow +
                doubles * c.doubleBonus + comboSteps * c.comboBonus) * multiplier;

        internal void Cast(Relic relic, int power, bool hasLine)
        {
            var item = balance.Item(relic);
            emit(Cue.Cast, Target(), power);
            if (!hasLine)
            {
                Hit(Target(), power);
                return;
            }
            switch (relic)
            {
                case Relic.Bloom:
                    for (int i = enemies.Count - 1; i >= 0; i--) Hit(enemies[i], power);
                    return;
                case Relic.Arc:
                    // A pair can conduct the final arc back to the first target. A lone enemy cannot.
                    var chain = enemies.ToArray();
                    int count = chain.Length == 2 ? chain.Length + 1 : chain.Length;
                    for (int i = 0; i < item.jumps && i < count; i++)
                    {
                        Hit(chain[i % chain.Length], power);
                        power = Math.Max(1, (int)Math.Round(power * item.falloff));
                    }
                    return;
                case Relic.Dew:
                    Health = Math.Min(MaxHealth, Health + item.amount);
                    break;
                case Relic.Shell:
                    Shield += item.amount;
                    break;
                case Relic.Frost:
                    Frozen = item.seconds;
                    break;
                case Relic.Thorn:
                    Enemy strongest = null;
                    foreach (var enemy in enemies)
                        if (strongest == null || enemy.Health > strongest.Health) strongest = enemy;
                    if (strongest != null)
                    {
                        strongest.PoisonLeft = item.seconds;
                        strongest.PoisonTick = 0;
                    }
                    break;
                case Relic.Wind:
                    Wind = item.seconds;
                    break;
                case Relic.Star:
                    Critical = item.seconds;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(relic));
            }
            // Utility relics also discharge the board's power into one enemy.
            Hit(Target(), power);
        }
    }
}
