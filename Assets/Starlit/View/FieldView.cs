using System;
using Starlit.Core;

namespace Starlit.View
{
    public sealed partial class GameView
    {
        private void DrawWorld()
        {
            int floor = l.Floor;
            c.Fill(0, 0, 270, 4, 0x081022);
            c.Sprite("valley", 0, floor - 370);
            for (int i = 0; i < 32; i++)
            {
                int x = (i * 43 + frame / 6) % 270;
                int y = floor - 5 - (i * 71 + frame / 5) % 183;
                if ((frame / 15 + i) % 4 == 0) c.Star(x, y, 1, 0xffef97);
                else c.Dot(x, y, 0xffc46b);
            }

            int hero = Recent(Cue.Shot, .2) || Recent(Cue.Critical, .2) ? 2 : (frame / 22) & 1;
            bool hurt = Recent(Cue.Hurt, 0.14);
            c.Shade(24, floor, 37, 3, Ink, 168);
            c.Sprite(hero == 0 ? "fox0" : hero == 1 ? "fox1" : "fox2",
                hurt ? 14 : 18, floor - 46, hurt ? 0xff9a86 : -1);
            if (game.Field.Shield > 0 || Recent(Cue.Blocked, .28))
            {
                for (int i = 0; i < 8; i++)
                {
                    double t = Now + i * .785398;
                    c.Diamond(48 + (int)(30 * Math.Cos(t)), floor - 23 + (int)(27 * Math.Sin(t)), 2, Blue);
                }
            }
            foreach (var e in game.Field.Enemies)
            {
                int x = l.EnemyX(e);
                int y = l.EnemyY(e);
                int shade = Recent(Cue.Hit, .09, e) ? White : game.Field.Frozen > 0 ? 0x95e9ff : -1;
                bool next = (frame / (e.IsBoss ? 28 : 13) + e.Id) % 2 == 0;
                c.Shade(x - (e.IsBoss ? 24 : 13), floor, e.IsBoss ? 48 : 26, 3, Ink, 170);
                if (e.IsBoss)
                {
                    c.Sprite(next ? "boss1" : "boss0", x - 39, floor - 77, shade);
                    if (e.AttackIn <= .6 && game.Field.Frozen <= 0)
                    {
                        c.Diamond(x, floor - 19, 5, Orange);
                        c.Star(x, floor - 19, 7, White);
                    }
                }
                else
                {
                    bool flier = e.Id % 2 == 1;
                    if (flier)
                    {
                        y += (int)(Math.Sin(Now * 4 + e.Id) * 3);
                        c.Sprite(next ? "moth0" : "moth1", x - 18, y - 16, shade);
                    }
                    else c.Sprite(next ? "thorn0" : "thorn1", x - 17, y - 14, shade);
                    Gauge(x - 15, y - 24, 30, 7, e.Health, e.MaxHealth, Pink);
                }
                if (e.PoisonLeft > 0)
                    for (int i = 0; i < 5; i++)
                        c.Diamond(x + i * 6 - 12, y - (frame / 3 + 9 * i) % 28, 1, 0xd08cff);
            }
            DrawFeedback();
            for (int i = 0; i < 55; i++) c.Shade(0, i, 270, 1, Ink, 205 - i * 3);
        }

        private void DrawFeedback()
        {
            foreach (var f in effects)
            {
                double t = Now - f.Start;
                if (t > .85) continue;
                int x = l.EnemyX(f.Enemy), y = l.EnemyY(f.Enemy);
                switch (f.Cue)
                {
                    case Cue.Shot:
                    case Cue.Critical:
                        if (t > .22) break;
                        int color = f.Cue == Cue.Critical ? Pink : Teal;
                        int tx = 69 + (int)((x - 69) * t / .22);
                        int ty = l.Floor - 23 + (int)((y - l.Floor + 23) * t / .22);
                        c.Line(69, l.Floor - 23, x, y, color);
                        c.Line(tx, ty, x, y, White);
                        c.Star(tx, ty, 3, color);
                        c.Diamond(tx, ty, 1, White);
                        break;
                    case Cue.Hit:
                        if (t < .3) Burst(x, y, t, Gold);
                        int dx = Math.Min(236, Math.Max(32, x));
                        c.Center(dx, y - (f.Enemy.IsBoss ? 45 : 31) - (int)(t * 19),
                            f.Value.ToString(), Recent(Cue.Critical, .85, f.Enemy) ? Gold : White, 2, true);
                        break;
                    case Cue.Hurt:
                        if (t < .16) c.Line(x - 5, y, 50, l.Floor - 18, Pink);
                        c.Center(47, l.Floor - 54 - (int)(t * 23), "-" + f.Value, Pink, 2, true);
                        break;
                    case Cue.Defeated:
                        Burst(x, y, t, 0xff8ea6);
                        break;
                    case Cue.Collected:
                        c.Center(28, l.Floor - 6 - (int)(t * 24), "+" + f.Value, Gold, 2, true);
                        break;
                }
            }
        }

        private void Burst(int x, int y, double t, int tint)
        {
            for (int i = 0; i < 12; i++)
            {
                double r = (1 + i % 3) * (5 + Math.Min(.45, t) * 18);
                int dx = (int)(Math.Cos(i * 2.4) * r);
                int dy = (int)(Math.Sin(i * 2.4) * r - t * 20 + t * t * 36);
                c.Star(x + dx, y + dy, t > .35 ? 0 : 1, i % 2 == 0 ? White : tint);
            }
        }

        private void DrawHeroBar()
        {
            var f = game.Field;
            Plate(new Box(7, 6, 150, 35), Base, 0x716380);
            var fox = atlas["fox0"];
            c.Blit(new Box(fox.X + 12, fox.Y + 1, 29, 28), 11, 8);
            c.Label(47, 17, "솔비", White);
            c.Right(149, 17, f.Health + " / " + f.MaxHealth, White);
            Gauge(45, 25, 106, 11, f.Health, f.MaxHealth, 0xef526b);
            c.Center(193, 16, Clock(Now), White, 2, true);
            c.Center(193, 33, "KO  " + f.Kills, Gold, 1, true);
            PauseIcon();
            if (f.Boss != null && f.Boss.Health > 0)
            {
                Plate(new Box(32, 46, 206, 34), Base, 0xaa5870);
                c.Label(40, 57, "가시뿔", 0xffa69f);
                c.Right(228, 57, f.Boss.Health + " / " + f.Boss.MaxHealth, White);
                Gauge(40, 65, 189, 10, f.Boss.Health, f.Boss.MaxHealth, Pink);
            }
            else if (game.State == Phase.Field)
            {
                if (Now < 3.2) Heading(72, "별솔의 등불", 0xffedab);
                else
                {
                    Plate(new Box(81, 49, 108, 24), 0x2a2745, 0x86606d);
                    c.Center(135, 60, "노을 숲길", Gold);
                    c.Diamond(92, 60, 2, Gold);
                    c.Diamond(178, 60, 2, Gold);
                }
            }
            if (game.State != Phase.Field || f.Boss == null) return;
            if (game.Casts == 2 && game.PhaseTime < 2.2)
            {
                Plate(new Box(64, 88, 142, 29), 0x38233b, 0xc4655b);
                c.Center(135, 101, "미니 보스 등장!", Gold);
            }
            int sx = 9;
            if (f.Shield > 0) Status(ref sx, Relic.Shell, f.Shield);
            if (f.Frozen > 0) Status(ref sx, Relic.Frost, (int)Math.Ceiling(f.Frozen));
            if (f.Wind > 0) Status(ref sx, Relic.Wind, (int)Math.Ceiling(f.Wind));
            if (f.Critical > 0) Status(ref sx, Relic.Star, (int)Math.Ceiling(f.Critical));
            if (f.Boss.PoisonLeft > 0) Status(ref sx, Relic.Thorn, (int)Math.Ceiling(f.Boss.PoisonLeft));
        }

        private void Status(ref int x, Relic relic, int amount)
        {
            Plate(new Box(x, 83, 49, 26), Ink, Rim);
            c.Sprite(Icons[(int)relic], x + 1, 83);
            c.Center(x + 35, 95, amount.ToString(), RelicColors[(int)relic]);
            x += 51;
        }

        private void DrawDeck()
        {
            int top = l.Deck;
            c.Fill(0, top, 270, 200, Ink);
            c.Fill(0, top + 2, 270, 198, Base);
            c.Fill(0, top + 1, 270, 1, 0x99604c);
            c.Fill(0, top + 2, 270, 1, 0xf1b963);
            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? 5 : 264;
                c.Diamond(x, top + 2, 5, Ink);
                c.Diamond(x, top + 2, 3, Gold);
                c.Diamond(x, top + 2, 1, 0x9d4c4d);
            }
            int capacity = settings.prototype.combat.gaugeCapacity;
            c.Sprite("pickup", 11, top + 10);
            int charge = game.Field.Charge;
            for (int i = 0; i < capacity; i++)
            {
                int x = 37 + i * 174 / capacity;
                int w = 37 + (i + 1) * 174 / capacity - x - 2;
                Bevel(x, top + 13, w, 14, Ink);
                Bevel(x + 1, top + 14, w - 2, 12, i < charge ? 0xffaf44 : 0x34415f);
                c.Fill(x + 3, top + 15, w - 6, 2, i < charge ? 0xffeb88 : 0x46516f);
                c.Fill(x + 3, top + 23, w - 6, 2, i < charge ? 0xd77437 : 0x263754);
                if (i == charge - 1 && Recent(Cue.Collected, .3))
                    c.Star(x + w / 2, top + 15, 5, White);
            }
            c.Center(236, top + 20, charge + "/" + capacity, Gold, 2);

            string hint;
            if (game.State == Phase.Ready)
            {
                hint = "T 충전 완료! 퍼즐 시작";
                int glint = 38 + (int)(game.PhaseTime / settings.prototype.combat.fullGaugeSeconds * 168);
                c.Star(glint, top + 15, 5, White);
                c.Star(glint + 4, top + 21, 2, White);
            }
            else if (ui.Preview >= 0) hint = "보스전부터 바꿀 수 있어요";
            else if (game.State == Phase.Impact) hint = game.Puzzle.Lines > 0 ? "아이템 발동!" : "다음에는 한 줄을 지워요";
            else if (game.CanEquip && game.Casts == 2 && game.PhaseTime < 2.5)
            {
                var t = settings.prototype.tutorial;
                hint = game.Chosen == Upgrade.Blade ? "강화 완료  자동공격 +" + t.attackBonus :
                       game.Chosen == Upgrade.Heart ? "강화 완료  생명력 +" + t.healthBonus :
                       "강화 완료  아이템 공격력 +" + t.itemBonus;
            }
            else if (game.CanEquip) hint = "다음 퍼즐의 아이템 선택";
            else if (game.Casts == 1) hint = "다음 퍼즐에서 세 줄에 도전!";
            else if (game.Field.Collected > 0) hint = "T가 가득 차면 퍼즐이 열려요";
            else hint = "자동공격으로 T를 모아요";
            c.Center(135, top + 45, hint, game.State == Phase.Ready ? Gold : game.CanEquip ? Teal : White);
            Divider(13, top + 59, 244);
            int selected = ui.Preview >= 0 ? ui.Preview : (int)game.Equipped;
            var item = settings.prototype.items[selected];
            int total = c.Measure(item.name) + 10 + c.Measure(item.description);
            int start = (270 - total) / 2;
            c.Label(start, top + 75, item.name, RelicColors[selected]);
            c.Label(start + c.Measure(item.name) + 10, top + 75, item.description, Muted);
            for (int i = 0; i < settings.confirmed.itemCount; i++)
            {
                var b = l.Item(i);
                bool active = i == (int)game.Equipped;
                bool preview = i == ui.Preview;
                Plate(b, active ? 0x4b3241 : Panel, active ? Gold : preview ? Teal : Rim, true);
                if (active)
                {
                    c.Diamond(b.X + 7, b.Y + 7, 3, Gold);
                    c.Dot(b.X + 7, b.Y + 7, White);
                }
                c.Sprite(Icons[i], b.CenterX - 12, b.Y + 3);
                c.Center(b.CenterX, b.Y + 35, settings.prototype.items[i].name, active ? Gold : White);
            }
        }

        private void DrawPickups()
        {
            if (game.State != Phase.Field) return;
            foreach (var drop in game.Field.Drops)
            {
                l.DropPoint(drop, settings.prototype.combat.pickupSeconds, out int x, out int y);
                c.Sprite("pickup", x - 10, y - 10);
                c.Star(x + 8, y - 6, 1 + frame / 6 % 3, White);
            }
        }
    }
}
