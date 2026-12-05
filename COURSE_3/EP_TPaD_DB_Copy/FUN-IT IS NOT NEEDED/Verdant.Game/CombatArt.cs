using System.Drawing.Drawing2D;
using System.Numerics;
using Verdant.Core;

namespace Verdant.Game;

/// <summary>Original, layered 2D character models. Poses are driven by simulation, not UI time.</summary>
internal static class CombatArt
{
    private static Color Shade(Color c, float f) => Color.FromArgb(
        Math.Clamp((int)(c.R * f), 0, 255), Math.Clamp((int)(c.G * f), 0, 255), Math.Clamp((int)(c.B * f), 0, 255));
    private static void Volume(Graphics g, Color color, float x, float y, float w, float h)
    {
        Art.Ellipse(g, Art.Ink, x - .7f, y - .7f, w + 1.4f, h + 1.4f);
        using var brush = new LinearGradientBrush(new RectangleF(x, y, w, h), Shade(color, 1.23f), Shade(color, .59f), 55f);
        g.FillEllipse(brush, x, y, w, h);
    }
    private static void Limb(Graphics g, Color c, float width, PointF a, PointF b, PointF d)
    {
        Art.Line(g, Art.Ink, width + 1.7f, a, b, d);
        Art.Line(g, c, width, a, b, d);
        Art.Line(g, Shade(c, 1.28f), 1f, a, b);
    }
    private static void Shadow(Graphics g, Vector2 p, float s)
    {
        Art.Ellipse(g, Color.FromArgb(32, 0, 0, 0), p.X - 17 * s, p.Y - 4 * s, 34 * s, 13 * s);
        Art.Ellipse(g, Color.FromArgb(68, 0, 0, 0), p.X - 11 * s, p.Y - 2 * s, 22 * s, 8 * s);
    }
    public static void Enemy(Graphics g, Enemy e, float time)
    {
        float s = e.Spec.Boss ? 1.8f : e.Kind is EnemyKind.Brute or EnemyKind.Brood ? 1.23f : 1f;
        Vector2 p = e.Position;
        Color c = e.Kind switch
        {
            EnemyKind.Shield => Color.FromArgb(110, 125, 141),
            EnemyKind.Beetle => Color.FromArgb(65, 92, 99),
            EnemyKind.Brood => Color.FromArgb(143, 77, 111),
            EnemyKind.Hound => Color.FromArgb(124, 81, 57),
            EnemyKind.Shaman => Color.FromArgb(143, 95, 155),
            EnemyKind.Brute => Color.FromArgb(133, 142, 83),
            EnemyKind.Wraith => Color.FromArgb(114, 154, 183),
            EnemyKind.Wisp => Color.FromArgb(130, 212, 224),
            EnemyKind.Colossus => Color.FromArgb(120, 132, 117),
            EnemyKind.Oracle => Color.FromArgb(164, 125, 197),
            EnemyKind.Sovereign => Color.FromArgb(179, 91, 62),
            _ => Color.FromArgb(165, 103, 73)
        };
        if (e.SlowTime > 0) c = Color.FromArgb(135, 186, 211);
        Shadow(g, p, s);
        var state = g.Save();
        g.TranslateTransform(p.X, p.Y);
        g.ScaleTransform(s * e.Facing, s);
        float stride = MathF.Sin(e.WalkPhase) * e.MoveBlend;
        float attack = MathF.Sin(Math.Clamp(e.AttackAnimation / .38f, 0, 1) * MathF.PI);
        if (e.Spec.Flying || e.Kind == EnemyKind.Wraith)
        {
            float lift = -12 + MathF.Sin(time * 4 + e.Id * .7f) * 3;
            g.TranslateTransform(0, lift);
            for (int i = 3; i >= 1; i--)
                Art.Ellipse(g, Art.Alpha(c, .08f * i), -9 - i * 4, -26 - i * 4, 18 + i * 8, 24 + i * 8);
            Art.Polygon(g, Shade(c, .55f), new(-13, -17), new(-7, -33), new(6, -34), new(14, -18), new(5, -4), new(0, -11), new(-9, -1));
            Volume(g, c, -9, -30, 18, 19);
            Art.Polygon(g, Art.Alpha(c, .7f), new(-4, -11), new(-13, 0), new(2, -4), new(10, -13));
            Art.Ellipse(g, Art.Cream, -4, -24, 3, 3);
            Art.Ellipse(g, Art.Cream, 4, -24, 3, 3);
        }
        else if (e.Kind == EnemyKind.Hound)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = i < 2 ? -9 : 9;
                float z = (i % 2 == 0 ? 1 : -1) * stride * 6;
                Limb(g, Shade(c, i % 2 == 0 ? .7f : 1.1f), 3.8f, new(x, -10), new(x - z * .5f, -5), new(x + z, 2));
            }
            Volume(g, c, -17, -25, 30, 17);
            Volume(g, Shade(c, 1.13f), 7 + attack * 3, -27, 15, 14);
            Art.Polygon(g, Art.Ink, new(8, -24), new(10, -35), new(15, -24));
            Art.Polygon(g, Shade(c, 1.3f), new(9, -25), new(11, -32), new(14, -25));
            Art.Line(g, Shade(c, .8f), 4, new(-14, -20), new(-23, -26 + stride * 2), new(-25, -31));
            Art.Line(g, Art.Ink, 2, new(15, -17), new(24, -16 + attack * 2));
            Art.Ellipse(g, Art.Gold, 17, -23, 3, 3);
            for (int i = 0; i < 3; i++)
                Art.Polygon(g, Art.Cream, new(-12 + i * 7, -24), new(-10 + i * 7, -30), new(-5 + i * 7, -24));
        }
        else if (e.Kind is EnemyKind.Beetle or EnemyKind.Brood)
        {
            for (int i = 0; i < 3; i++)
            {
                float y = -24 + i * 8;
                float z = MathF.Sin(e.WalkPhase + i * 2.1f) * 5 * e.MoveBlend;
                Limb(g, Shade(c, .8f), 3, new(-7, y), new(-17, y - 4 + z), new(-21, y + 4 + z));
                Limb(g, Shade(c, 1.1f), 3, new(7, y), new(17, y - 4 - z), new(21, y + 4 - z));
            }
            Volume(g, c, -12, -30, 24, 28);
            for (int i = 0; i < 3; i++)
                Art.Line(g, Shade(c, 1.28f), 1.4f, new(-8, -23 + i * 7), new(0, -20 + i * 7), new(8, -23 + i * 7));
            Art.Line(g, Art.Ink, 1.4f, new(0, -28), new(0, -5));
            Volume(g, Shade(c, .75f), -8, -34, 16, 10);
            Art.Line(g, Shade(c, 1.4f), 2, new(-5, -30), new(-12, -36), new(-9, -41));
            Art.Line(g, Shade(c, 1.4f), 2, new(5, -30), new(12, -36), new(9, -41));
            Art.Ellipse(g, Art.Gold, -5, -30, 3, 3);
            Art.Ellipse(g, Art.Gold, 3, -30, 3, 3);
        }
        else
        {
            int weapon = e.Kind is EnemyKind.Shaman or EnemyKind.Oracle ? 2 : 1;
            Humanoid(g, c, Color.FromArgb(174, 143, 108), stride, attack, weapon, e.Kind == EnemyKind.Shield || e.Spec.Boss, e.Spec.Boss);
        }
        if (e.PoisonTime > 0)
            for (int i = 0; i < 3; i++)
                Art.Ellipse(g, Art.Alpha(Color.YellowGreen, .65f), -16 + i * 12, -15 - MathF.Abs(MathF.Sin(time * 5 + i)) * 15, 3, 3);
        if (e.HitFlash > 0) Art.Ellipse(g, Art.Alpha(Color.White, e.HitFlash * 1.3f), -13, -32, 26, 29);
        g.Restore(state);
        if (e.Health < e.MaxHealth || e.Spec.Boss)
            Art.Health(g, p + new Vector2(0, -49 * s), e.Health, e.MaxHealth, e.Spec.Boss ? 48 : 27, Color.FromArgb(222, 121, 93));
    }
    public static void Ally(Graphics g, Ally a)
    {
        Vector2 p = a.Position;
        Color c = a.Hero ? a.Archetype switch { 0 => Art.Mint, 1 => Art.Gold, _ => Color.FromArgb(175, 162, 238) } :
            a.Home?.Branch == 1 ? Color.FromArgb(157, 157, 220) : Color.FromArgb(111, 175, 198);
        Shadow(g, p, 1);
        var state = g.Save();
        g.TranslateTransform(p.X, p.Y);
        g.ScaleTransform(a.Facing, 1);
        float stride = MathF.Sin(a.WalkPhase) * a.MoveBlend;
        float attack = MathF.Sin(Math.Clamp(a.AttackAnimation / .34f, 0, 1) * MathF.PI);
        Humanoid(g, c, Color.FromArgb(217, 184, 134), stride, attack, a.Hero ? a.Archetype : 1,
            !a.Hero || a.Archetype == 1, a.Hero && a.Level >= 5);
        if (a.HitFlash > 0) Art.Ellipse(g, Art.Alpha(Color.White, a.HitFlash * 1.3f), -11, -33, 22, 29);
        g.Restore(state);
        if (a.Stun > 0) Art.Star(g, p + new Vector2(0, -50), 6, Art.Gold);
        Art.Health(g, p + new Vector2(0, -45), a.Health, a.MaxHealth, a.Hero ? 35 : 24, Art.Mint);
    }
    // weapon: 0 = bow, 1 = sword, 2 = staff.
    private static void Humanoid(Graphics g, Color c, Color skin, float stride, float attack, int weapon, bool shield, bool crest)
    {
        float bob = -MathF.Abs(stride) * 1.8f;
        Color armor = Shade(c, .72f);
        Art.Polygon(g, Art.Ink, new(-9, -29 + bob), new(6, -28 + bob), new(13 - stride * 2, -4), new(-14 - stride * 3, -5));
        Art.Polygon(g, Shade(c, .62f), new(-7, -28 + bob), new(5, -27 + bob), new(10 - stride * 2, -7), new(-11 - stride * 3, -8));
        for (int i = -1; i <= 1; i += 2)
        {
            float foot = i * 5 + i * stride * 5;
            Limb(g, armor, 4.5f, new(i * 5, -13 + bob), new(i * 5 - i * stride * 2, -6), new(foot, 1));
            Art.Ellipse(g, Art.Ink, foot - 3, -2, 8, 4);
        }
        Art.Polygon(g, Art.Ink, new(-10, -26 + bob), new(10, -26 + bob), new(12, -11 + bob), new(8, -7 + bob), new(-8, -7 + bob), new(-12, -11 + bob));
        Art.Polygon(g, c, new(-8, -25 + bob), new(8, -25 + bob), new(10, -12 + bob), new(7, -9 + bob), new(-7, -9 + bob), new(-10, -12 + bob));
        Art.Polygon(g, Shade(c, 1.24f), new(-8, -24 + bob), new(0, -25 + bob), new(0, -13 + bob), new(-7, -15 + bob));
        Art.Line(g, Shade(c, .55f), 2, new(-8, -12 + bob), new(8, -12 + bob));
        Art.Fill(g, Art.Gold, -2, -14 + bob, 4, 4);
        Volume(g, armor, -13, -27 + bob, 9, 8);
        Volume(g, armor, 4, -27 + bob, 9, 8);
        Volume(g, skin, -7, -37 + bob, 14, 14);
        Art.Polygon(g, Art.Ink, new(-9, -30 + bob), new(-8, -37 + bob), new(-4, -41 + bob), new(5, -40 + bob), new(9, -33 + bob), new(8, -30 + bob));
        Art.Polygon(g, c, new(-7, -31 + bob), new(-6, -36 + bob), new(-3, -39 + bob), new(4, -38 + bob), new(7, -33 + bob), new(6, -31 + bob));
        Art.Line(g, Shade(c, 1.35f), 1, new(-5, -36 + bob), new(-2, -38 + bob), new(3, -37 + bob));
        Art.Ellipse(g, Art.Ink, -2, -30 + bob, 2, 2);
        Art.Ellipse(g, Art.Ink, 4, -30 + bob, 2, 2);
        if (crest) Art.Polygon(g, Art.Gold, new(-6, -37 + bob), new(-7, -45 + bob), new(-1, -41 + bob), new(2, -47 + bob), new(5, -41 + bob), new(9, -45 + bob), new(7, -37 + bob));
        Limb(g, armor, 4, new(-8, -23 + bob), new(-12, -17 + bob), new(-10, -13 + bob));
        if (shield)
        {
            Art.Polygon(g, Art.Ink, new(-20, -25 + bob), new(-7, -26 + bob), new(-5, -12 + bob), new(-12, -4 + bob), new(-20, -10 + bob));
            Art.Polygon(g, armor, new(-18, -23 + bob), new(-8, -24 + bob), new(-7, -12 + bob), new(-12, -7 + bob), new(-18, -12 + bob));
            Art.Line(g, Art.Gold, 1.2f, new(-13, -22 + bob), new(-13, -9 + bob));
            Volume(g, Art.Gold, -15, -18 + bob, 4, 4);
        }
        PointF hand = new(12 + attack * 9, -15 - attack * 7 + bob);
        Limb(g, armor, 4.5f, new(8, -23 + bob), new(11, -20 + bob), hand);
        Volume(g, skin, hand.X - 2, hand.Y - 2, 5, 5);
        if (weapon == 2)
        {
            Art.Line(g, Art.Ink, 3.8f, new(hand.X - 3, hand.Y + 15), new(hand.X + 3, hand.Y - 23));
            Art.Line(g, Color.Sienna, 2, new(hand.X - 3, hand.Y + 15), new(hand.X + 3, hand.Y - 23));
            Art.Ellipse(g, Art.Alpha(c, .3f + attack * .4f), hand.X - 7, hand.Y - 33, 20, 20);
            Volume(g, c, hand.X - 2, hand.Y - 29, 10, 10);
        }
        else if (weapon == 0)
        {
            using var pen = new Pen(Art.Gold, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(pen, hand.X - 4, hand.Y - 13, 13, 26, -90, 180);
            Art.Line(g, Art.Cream, .9f, new(hand.X + 2.5f, hand.Y - 13), new(hand.X - attack * 7, hand.Y), new(hand.X + 2.5f, hand.Y + 13));
        }
        else
        {
            float angle = -1.05f + attack * 1.8f;
            Vector2 origin = new(hand.X, hand.Y);
            Vector2 d = new(MathF.Cos(angle), MathF.Sin(angle)), n = new(-d.Y, d.X);
            Art.Polygon(g, Art.Ink, Art.P(origin - n * 3), Art.P(origin + d * 22), Art.P(origin + n * 3));
            Art.Polygon(g, Color.FromArgb(187, 204, 207), Art.P(origin - n * 1.8f), Art.P(origin + d * 20), Art.P(origin + n * 1.8f));
            Art.Line(g, Art.Cream, 1, Art.P(origin), Art.P(origin + d * 19));
            Art.Line(g, Art.Gold, 2.4f, Art.P(origin - n * 4), Art.P(origin + n * 4));
            if (attack > .7f) Art.Line(g, Art.Alpha(Art.Cream, .35f), 2, Art.P(origin + d * 22), Art.P(origin + d * 19 - n * 8));
        }
    }
    public static void TowerFlash(Graphics g, Tower t)
    {
        Color c = t.Kind == TowerKind.Rune ? Color.Plum : t.Kind == TowerKind.Grove ? Color.Orange : Art.Gold;
        float f = Math.Clamp(t.AttackAnimation / .30f, 0, 1);
        Vector2 p = t.Position - new Vector2(0, 37 + t.Level * 5);
        Art.Ellipse(g, Art.Alpha(c, f * .24f), p.X - 13, p.Y - 13, 26, 26);
        Art.Star(g, p, 5 + 6 * (1 - f), Art.Alpha(c, f));
    }
    public static void Defeat(Graphics g, Effect fx, float progress)
    {
        float fade = 1 - progress;
        var p = fx.To;
        Art.Ellipse(g, Art.Alpha(Art.Ink, fade * .4f), p.X - fx.Radius, p.Y - 3, fx.Radius * 2, 10);
        for (int i = 0; i < 7; i++)
        {
            float angle = i * MathF.Tau / 7;
            float radius = fx.Radius * (.3f + progress * 1.2f);
            float x = p.X + MathF.Cos(angle) * radius;
            float y = p.Y + MathF.Sin(angle) * radius * .4f - MathF.Sin(progress * MathF.PI) * 17;
            Art.Ellipse(g, Art.Alpha(i % 2 == 0 ? Art.Gold : Color.Tan, fade * .65f), x, y, 3 + fade * 3, 3 + fade * 3);
        }
    }
}
