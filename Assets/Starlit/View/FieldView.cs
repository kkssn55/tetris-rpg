using System;
using Starlit.Core;

namespace Starlit.View
{
    public sealed partial class GameView
    {
        private void DrawWorld()
        {
            int floor = l.Floor;
            // Separate horizons keep the sun and the bridge in view even on short displays.
            c.Sprite("valley", 0, (floor + 5) / 2 - 253);
            c.Sprite("bridge", 0, floor - 71);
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
                    Gauge(x - 15, y - 24, 30, 7, e.Health, e.MaxHealth, e.IsElite ? Gold : Pink);
                    if (e.IsElite)
                    {
                        int top = y - 28;
                        c.Diamond(x, top, 4, Ink);
                        c.Diamond(x, top, 3, Gold);
                        c.Dot(x, top, White);
                        c.Line(x - 6, top - 2, x - 3, top + 1, Gold);
                        c.Line(x + 6, top - 2, x + 3, top + 1, Gold);
                    }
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
                        int dy = Math.Max(51, y - (f.Enemy.IsBoss ? 30 : 37) - (int)(t * 19));
                        string number = f.Value.ToString();
                        c.Center(dx - 1, dy, number, Ink, 2);
                        c.Center(dx + 1, dy, number, Ink, 2);
                        c.Center(dx, dy - 1, number, Ink, 2);
                        c.Center(dx, dy + 1, number, Ink, 2);
                        c.Center(dx, dy, number, Recent(Cue.Critical, .85, f.Enemy) ? Gold : White, 2, true);
                        break;
                    case Cue.Hurt:
                        if (t < .16) c.Line(x - 5, y, 50, l.Floor - 18, Pink);
                        c.Center(47, l.Floor - 54 - (int)(t * 23), "-" + f.Value, Pink, 2, true);
                        break;
                    case Cue.Defeated:
                        if (t < .26 && game.State == Phase.Impact)
                        {
                            int flash = t < .1 ? White : t < .19 ? Gold : Orange;
                            if (f.Enemy.IsBoss) c.Sprite("boss0", x - 39, l.Floor - 77, flash);
                            else if (f.Enemy.Id % 2 == 1) c.Sprite("moth0", x - 18, y - 16, flash);
                            else c.Sprite("thorn0", x - 17, y - 14, flash);
                        }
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
            bool boss = f.Boss != null;
            int w = boss ? 112 : 137;
            Plate(new Box(7, 6, w, 35), Base, 0x716380);
            var fox = atlas["fox0"];
            c.Blit(new Box(fox.X + 12, fox.Y + 1, 29, 28), 10, 8);
            c.Label(42, 17, "솔비", White);
            c.Right(w, 17, f.Health + "/" + f.MaxHealth, White);
            Gauge(41, 25, w - 39, 11, f.Health, f.MaxHealth, 0xef526b);
            if (boss)
            {
                Plate(new Box(123, 6, 103, 35), 0x301e37, 0xcc6479);
                c.Label(129, 17, "가시뿔", 0xffa69f);
                c.Right(219, 17, f.Boss.Health + "/" + f.Boss.MaxHealth, White);
                Gauge(128, 25, 92, 11, f.Boss.Health, f.Boss.MaxHealth, Pink);
            }
            else
            {
                string area = game.Battle == Encounter.Elite ?
                    (game.Equipped == Relic.Arc ? "정예전 2" : "정예전 1") : "노을 숲길";
                c.Center(187, 15, area, Gold, 1, true);
                c.Center(187, 33, Clock(Now), White, 2, true);
            }
            PauseIcon();
            if (!boss) return;
            int sx = 7;
            if (f.Shield > 0) Status(ref sx, Relic.Shell, f.Shield);
            if (f.Frozen > 0) Status(ref sx, Relic.Frost, (int)Math.Ceiling(f.Frozen));
            if (f.Wind > 0) Status(ref sx, Relic.Wind, (int)Math.Ceiling(f.Wind));
            if (f.Critical > 0) Status(ref sx, Relic.Star, (int)Math.Ceiling(f.Critical));
            if (f.Boss.PoisonLeft > 0) Status(ref sx, Relic.Thorn, (int)Math.Ceiling(f.Boss.PoisonLeft));
        }

        private void Status(ref int x, Relic relic, int amount)
        {
            Plate(new Box(x, 43, 47, 25), Ink, Rim);
            c.Sprite(Icons[(int)relic], x + 1, 42);
            c.Center(x + 34, 54, amount.ToString(), RelicColors[(int)relic]);
            x += 49;
        }

        private void BeginDeck()
        {
            int top = l.Deck;
            c.Fill(0, top, 270, h - top, Base);
            c.Fill(0, top, 270, 1, Ink);
            c.Fill(0, top + 1, 270, 1, 0x99604c);
            c.Fill(0, top + 2, 270, 1, 0xf1b963);
            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? 5 : 264;
                c.Diamond(x, top + 2, 5, Ink);
                c.Diamond(x, top + 2, 3, Gold);
                c.Diamond(x, top + 2, 1, 0x9d4c4d);
            }
        }

        private void DrawDeck()
        {
            int top = l.Deck;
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

            bool ready = game.CanUseSkill;
            if (ready)
            {
                int glint = 38 + frame % 126 * 171 / 126;
                c.Star(glint, top + 15, 4, White);
                c.Star(glint + 4, top + 21, 2, White);
            }
            int selected = ui.Preview >= 0 ? ui.Preview : (int)game.Equipped;
            var item = settings.prototype.items[selected];
            var bSkill = l.Skill;
            var panel = new Box(10, top + 37, 249, bSkill.Y - top - 43);
            int color = RelicColors[selected];
            Plate(panel, PixelCanvas.Mix(Base, color, 24), PixelCanvas.Mix(Rim, color, 150));
            int midY = panel.CenterY - 1;
            int midX = panel.X + 38;
            c.Diamond(midX, midY, 31, PixelCanvas.Mix(Base, color, 90));
            c.Diamond(midX, midY, 29, Ink);
            for (int i = 0; i < 6; i++)
            {
                double angle = Now * .73 + i * Math.PI / 3;
                c.Star(midX + (int)(27 * Math.Cos(angle)), midY + (int)(26 * Math.Sin(angle)),
                    (i + frame / 12) % 3, i % 2 == 0 ? color : White);
            }
            c.Blit(atlas[Icons[selected]], midX - 24, midY - 24, -1, 2);
            int nameY = midY - (panel.H > 101 ? 3 : 13);
            c.Center(171, nameY, item.name, color, 2, true);
            c.Center(171, nameY + 26, item.description, White);
            if (panel.H > 101)
            {
                string caption = ui.Preview >= 0 ? "미리 보기" : game.Battle == Encounter.Boss ?
                    "미니 보스" : game.Battle == Encounter.Elite ? "정예전" : "별솔의 등불";
                c.Center(171, nameY - 27, caption, Muted);
            }
            string hint;
            if (ready)
            {
                hint = game.Battle == Encounter.Elite ?
                    "스킬 사용  ·  " + (int)Math.Ceiling(game.SkillHelpIn) + "초 뒤 도움" : "스킬 사용";
            }
            else if (game.State == Phase.Ready) hint = "정예 등장!";
            else if (ui.Preview >= 0) hint = "보스전부터 바꿀 수 있어요";
            else if (game.CanEquip && game.Casts == 2 && game.PhaseTime < 2.5)
            {
                var t = settings.prototype.tutorial;
                hint = game.Chosen == Upgrade.Blade ? "미니 보스!  자동공격 +" + t.attackBonus :
                       game.Chosen == Upgrade.Heart ? "미니 보스!  생명력 +" + t.healthBonus :
                       "미니 보스!  스킬 공격력 +" + t.itemBonus;
            }
            else if (game.CanEquip) hint = "스킬 선택  ·  T 충전 중";
            else if (game.Field.Charged) hint = "충전 완료  ·  정예전 대기";
            else if (game.Casts == 1) hint = "다음 정예전은 세 줄에 도전!";
            else hint = Now < 3.2 ? "별솔의 등불  ·  자동 전투" : "정예전에 쓸 T를 모아요";
            if (ready)
            {
                Button(bSkill, hint, true);
                for (int i = -1; i <= 1; i += 2)
                {
                    int x = bSkill.CenterX + i * (106 + frame / 12 % 4);
                    c.Diamond(x, bSkill.CenterY - 2, 4, 0x97432f);
                    c.Diamond(x, bSkill.CenterY - 2, 2, White);
                }
            }
            else
            {
                Divider(14, bSkill.Y + 1, 241);
                c.Center(135, bSkill.CenterY, hint, game.Field.Charged ? Gold : game.CanEquip ? Teal : White);
            }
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
                c.Sprite(Icons[i], b.CenterX - 12, b.CenterY - 21);
                c.Center(b.CenterX, b.CenterY + 12, settings.prototype.items[i].name, active ? Gold : White);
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
