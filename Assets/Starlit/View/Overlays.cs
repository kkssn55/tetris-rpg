using System;
using Starlit.Core;

namespace Starlit.View
{
    public sealed partial class GameView
    {
        private void DrawImpact()
        {
            var p = game.Puzzle;
            int id = (int)game.Equipped;
            double t = game.PhaseTime;
            int centerY = game.Field.Boss == null ? 94 : 122;
            int tone = RelicColors[id];

            // Short, item-specific discharges leave the field and damage numbers visible.
            if (p.Lines > 0 && t < 1.1)
            {
                if (game.Equipped == Relic.Arc)
                {
                    foreach (var fx in effects)
                    {
                        if (fx.Cue != Cue.Hit || fx.Start < Now - t - .001) continue;
                        int target = l.EnemyX(fx.Enemy);
                        for (int j = 0; j < 9; j++)
                        {
                            int y = l.Floor - 23 - (9 - j) * 12;
                            int x = target + ((j + frame / 4) % 2 == 0 ? 6 : -6);
                            c.Line(x, y, 2 * target - x, y + 12, frame % 3 == 0 ? White : Gold);
                            c.Line(x + 1, y, 2 * target - x + 1, y + 12, Gold);
                        }
                    }
                }
                for (int i = 0; i < 24; i++)
                {
                    double age = (t + i * .23) % .9;
                    int x, y;
                    if (game.Equipped == Relic.Bloom)
                    {
                        x = 80 + (i * 31 + (int)(age * 34)) % 182;
                        y = l.Floor - (int)(age * 90);
                        c.Diamond(x, y, 3, 0xfb6037);
                        c.Line(x - 1, y, x - 5, y - 8, tone);
                    }
                    else
                    {
                        x = 47 + (int)(Math.Cos(i * 2.4) * (18 + age * 32));
                        y = l.Floor - 26 + (int)(Math.Sin(i * 2.4) * (18 + age * 32));
                    }
                    c.Star(x, y, i % 3, i % 2 == 0 ? White : tone);
                }
            }
            var b = new Box(43, centerY - 34, 184, 68);
            Plate(b, Base, p.Multiplier > 1 ? Gold : tone);
            c.Sprite(Icons[id], b.X + 11, b.Y + 9, p.Lines == 0 ? Rim : -1);
            c.Label(b.X + 42, b.Y + 21, p.Lines > 0 ? settings.Item(game.Equipped).name : "잔불", tone);
            c.Right(b.X + b.W - 14, b.Y + 21, "×" + p.Multiplier, Gold, 2);
            c.Center(135, centerY + 14, p.Lines + "줄 삭제  ·  공격력 " + game.LastPower, White);
        }

        private void DrawChoice()
        {
            int y = l.Middle;
            var t = settings.prototype.tutorial;
            c.Shade(0, 0, 270, h, Ink, 206);
            Plate(new Box(14, y - 154, 242, 312), Base, 0xb77b52);
            Heading(y - 122, "강화 선택", Gold);
            c.Center(135, y - 89, "가시뿔과의 결전 준비", White);
            ChoiceCard(0, 7, "날선 별빛", "자동공격 +" + t.attackBonus);
            ChoiceCard(1, 2, "새순의 심장", "최대 생명력과 체력 +" + t.healthBonus);
            ChoiceCard(2, 0, "밝은 등불", "아이템 공격력 +" + t.itemBonus);
            int left = (int)Math.Ceiling(t.choiceSeconds - game.PhaseTime);
            c.Center(135, y + 134, left + "초 뒤 날선 별빛 자동 선택", Muted);
            PauseIcon();
        }

        private void ChoiceCard(int n, int icon, string name, string text)
        {
            var b = l.Option(n);
            Plate(b, Panel, n == 0 ? Gold : Rim, true);
            c.Sprite(Icons[icon], b.X + 9, b.Y + 14);
            c.Label(b.X + 40, b.Y + 15, name, RelicColors[icon]);
            c.Label(b.X + 40, b.Y + 36, text, White);
        }

        private void DrawEnd()
        {
            int y = l.Middle;
            bool won = game.State == Phase.Victory;
            c.Shade(0, 0, 270, h, Ink, 193);
            Plate(new Box(20, y - 134, 230, 268), Base, won ? Gold : 0xb26482);
            Heading(y - 102, won ? "숲을 지켰다!" : "원정 실패", won ? Gold : Pink);
            c.Center(135, y - 66, won ? "가시뿔을 물리쳤어요" : "다른 아이템을 써 보세요", White);
            Divider(39, y - 46, 192);
            ResultLine(y - 27, "전투 시간", Clock(Now));
            ResultLine(y - 5, "처치한 적", game.Field.Kills.ToString());
            ResultLine(y + 17, "삭제한 줄", game.TotalLines.ToString());
            ResultLine(y + 39, "세 줄 동시 삭제", game.Triples.ToString());
            Button(l.Retry, "다시 도전", true);
        }

        private void ResultLine(int y, string name, string value)
        {
            c.Label(42, y, name, Muted);
            c.Right(228, y, value, White, 2);
        }

        private void DrawPause()
        {
            int y = l.Middle;
            c.Shade(0, 0, 270, h, Ink, 207);
            Plate(new Box(24, y - 132, 222, 264), Base, Gold);
            Heading(y - 96, "일시 정지", White);
            Divider(43, y - 65, 184);
            Button(l.Resume, "계속하기", true);
            Button(l.Sound, ui.Muted ? "효과음 켜기" : "효과음 끄기", false);
            Button(l.Retry, "처음부터", false);
        }
    }
}
