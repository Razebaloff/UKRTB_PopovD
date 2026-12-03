using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    public partial class Form1
    {
        private const float MenuPuckRadius = 11;
        private PointF menuPuck = new(800, 400), puckVelocity = new(175, 0);
        private float puckTime = -1;
        private bool draggingPuck;
        private int lastMenuGlowFrame = -1;
        private Rectangle PuckPixels(PointF point)
        {
            RectangleF canvas = RinkDrawing.GetCanvasBounds(ClientSize);
            float scale = canvas.Width / RinkDrawing.Width;
            return Rectangle.Inflate(Rectangle.Ceiling(new RectangleF(canvas.X + (point.X - MenuPuckRadius) * scale,
                canvas.Y + (point.Y - MenuPuckRadius) * scale, MenuPuckRadius * 2 * scale, MenuPuckRadius * 2 * scale)), 4, 4);
        }
        private PointF PuckLogical(Point point)
        {
            RectangleF canvas = RinkDrawing.GetCanvasBounds(ClientSize);
            float scale = canvas.Width / RinkDrawing.Width;
            return new((point.X - canvas.X) / scale, (point.Y - canvas.Y) / scale);
        }
        private void AdvanceMenuPuck(float seconds)
        {
            float dt = puckTime < 0 ? 0 : Math.Clamp(seconds - puckTime, 0, .05f);
            puckTime = seconds;
            if (draggingPuck || dt <= 0) return;
            Rectangle old = PuckPixels(menuPuck);
            float x = menuPuck.X + puckVelocity.X * dt;
            float y = menuPuck.Y + puckVelocity.Y * dt;
            // Свободная центральная дорожка между рядами кнопок; ворота на x=150/1450.
            const float left = 150 + MenuPuckRadius, right = 1450 - MenuPuckRadius;
            const float top = 357, bottom = 443;
            if (x < left || x > right) { x = Math.Clamp(x, left, right); puckVelocity.X = -puckVelocity.X; }
            if (y < top || y > bottom) { y = Math.Clamp(y, top, bottom); puckVelocity.Y = -puckVelocity.Y; }
            menuPuck = new(x, y);
            Invalidate(old, false);
            Invalidate(PuckPixels(menuPuck), false);
        }
        private void DrawMenuPuck(Graphics graphics)
        {
            if (activeInternalForm != null) return;
            RectangleF canvas = RinkDrawing.GetCanvasBounds(ClientSize);
            float scale = canvas.Width / RinkDrawing.Width;
            float x = canvas.X + menuPuck.X * scale, y = canvas.Y + menuPuck.Y * scale, r = MenuPuckRadius * scale;
            var saved = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var shadow = new SolidBrush(Color.FromArgb(75, 12, 22, 32));
            using var rubber = new SolidBrush(Color.FromArgb(20, 25, 30));
            using var edge = new Pen(Color.FromArgb(100, 145, 162, 176), Math.Max(1, scale));
            graphics.FillEllipse(shadow, x-r+scale, y-r+2*scale, r*2, r*2);
            graphics.FillEllipse(rubber, x-r, y-r, r*2, r*2);
            graphics.DrawEllipse(edge, x-r, y-r, r*2, r*2);
            graphics.Restore(saved);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (screen != AppScreen.Menu || Busy || e.Button != MouseButtons.Left || !PuckPixels(menuPuck).Contains(e.Location)) return;
            draggingPuck = true;
            Capture = true;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!draggingPuck || screen != AppScreen.Menu) return;
            var old = PuckPixels(menuPuck);
            var p = PuckLogical(e.Location);
            p.X = Math.Clamp(p.X, 150 + MenuPuckRadius, 1450 - MenuPuckRadius);
            p.Y = Math.Clamp(p.Y, 357, 443);
            float dx = p.X - menuPuck.X, dy = p.Y - menuPuck.Y;
            if (Math.Abs(dx) > .1f || Math.Abs(dy) > .1f)
            {
                float length = MathF.Sqrt(dx * dx + dy * dy);
                float vx = dx / length * 175, vy = dy / length * 175;
                // Не оставляем шайбу навсегда в вертикальном движении.
                if (Math.Abs(vx) < 70) vx = (vx < 0 || (vx == 0 && puckVelocity.X < 0)) ? -70 : 70;
                puckVelocity = new(vx, Math.Clamp(vy, -95, 95));
            }
            menuPuck = p;
            Invalidate(old, false);
            Invalidate(PuckPixels(menuPuck), false);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (draggingPuck && e.Button == MouseButtons.Left) { draggingPuck = false; Capture = false; }
        }
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) draggingPuck = false;
        }
    }
}
