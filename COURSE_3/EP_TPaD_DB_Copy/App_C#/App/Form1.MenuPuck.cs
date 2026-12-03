using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    // All coordinates are in the rink's 1600x800 logical space.
    internal static class MenuPuckPhysics
    {
        internal const float Radius=11;
        internal const float CornerRadius=128-Radius;
        internal static bool Inside(PointF p)
        {
            float dx=p.X-Math.Clamp(p.X,156,1444),dy=p.Y-Math.Clamp(p.Y,156,644);
            return dx*dx+dy*dy<=CornerRadius*CornerRadius+.05f;
        }
        internal static void Step(ref PointF p,ref PointF v,float dt,PointF? cursor,PointF? previous)
        {
            int steps=Math.Max(1,(int)MathF.Ceiling(dt/.008f));
            float step=dt/steps;
            for(int i=0;i<steps;i++)
            {
                p=new(p.X+v.X*step,p.Y+v.Y*step);
                if(cursor is PointF c)
                {
                    PointF a=previous??c;
                    float t=(i+1f)/steps;
                    var contact=new PointF(a.X+(c.X-a.X)*t,a.Y+(c.Y-a.Y)*t);
                    float dx=p.X-contact.X,dy=p.Y-contact.Y;
                    const float separation=Radius+3;
                    float d2=dx*dx+dy*dy;
                    if(d2<separation*separation)
                    {
                        float d=MathF.Sqrt(d2);
                        if(d<.01f){dx=-v.X;dy=-v.Y;d=MathF.Sqrt(dx*dx+dy*dy);}
                        if(d<.01f){dx=1;dy=0;d=1;}
                        dx/=d;dy/=d;
                        float speed=Math.Clamp(MathF.Sqrt(v.X*v.X+v.Y*v.Y)+55,175,620);
                        float dot=v.X*dx+v.Y*dy;
                        if(dot<0){v=new(v.X-2*dot*dx,v.Y-2*dot*dy);}
                        // Always leave the contact along an outward normal, even
                        // when a moving cursor catches up from behind.
                        float outward=v.X*dx+v.Y*dy;
                        if(outward<speed*.55f)v=new(dx*speed,dy*speed);
                        else
                        {
                            float len=MathF.Sqrt(v.X*v.X+v.Y*v.Y);
                            v=new(v.X/len*speed,v.Y/len*speed);
                        }
                        p=new(contact.X+dx*(separation+.15f),contact.Y+dy*(separation+.15f));
                    }
                }
                // Rounded rectangle is the Minkowski inset of the real boards.
                float cx=Math.Clamp(p.X,156,1444),cy=Math.Clamp(p.Y,156,644);
                float nx=p.X-cx,ny=p.Y-cy,distance=MathF.Sqrt(nx*nx+ny*ny);
                if(distance>CornerRadius)
                {
                    nx/=distance;ny/=distance;
                    p=new(cx+nx*CornerRadius,cy+ny*CornerRadius);
                    float dot=v.X*nx+v.Y*ny;
                    if(dot>0)v=new(v.X-2*dot*nx,v.Y-2*dot*ny);
                }
            }
        }
    }

    public partial class Form1
    {
        private PointF menuPuck=new(800,400),puckVelocity=new(175,97);
        private PointF? previousPuckCursor;
        private float puckTime=-1;
        private int lastMenuGlowFrame=-1;
        private bool menuPuckVisible;
        private Rectangle PuckPixels(PointF point)
        {
            RectangleF canvas=RinkDrawing.GetCanvasBounds(ClientSize);
            float scale=canvas.Width/RinkDrawing.Width,r=MenuPuckPhysics.Radius*scale;
            return Rectangle.Ceiling(new RectangleF(canvas.X+point.X*scale-r-3,canvas.Y+point.Y*scale-r-3,2*r+6,2*r+6));
        }
        private void DrawMenuPuck(Graphics g)
        {
            if(!menuPuckVisible)return;
            RectangleF canvas=RinkDrawing.GetCanvasBounds(ClientSize);
            float scale=canvas.Width/RinkDrawing.Width,r=MenuPuckPhysics.Radius*scale;
            float x=canvas.X+menuPuck.X*scale,y=canvas.Y+menuPuck.Y*scale;
            var state=g.Save();
            try
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using var rubber=new SolidBrush(Color.FromArgb(20,25,30));
                using var edge=new Pen(Color.FromArgb(145,162,176),Math.Max(1,scale));
                g.FillEllipse(rubber,x-r,y-r,2*r,2*r);
                g.DrawEllipse(edge,x-r+.6f,y-r+.6f,2*r-1.2f,2*r-1.2f);
            }
            finally{g.Restore(state);}
        }
        internal void DrawPuckUnderCaption(Graphics graphics,Rectangle bounds)
        {
            if(screen!=AppScreen.Menu||!menuPuckVisible||!bounds.IntersectsWith(PuckPixels(menuPuck)))return;
            var state=graphics.Save();
            try{graphics.TranslateTransform(-bounds.X,-bounds.Y);DrawMenuPuck(graphics);}
            finally{graphics.Restore(state);}
        }
        private PointF PuckLogical(Point point)
        {
            RectangleF canvas=RinkDrawing.GetCanvasBounds(ClientSize);
            float scale=canvas.Width/RinkDrawing.Width;
            return new((point.X-canvas.X)/scale,(point.Y-canvas.Y)/scale);
        }
        private void ShowMenuPuck(bool show)
        {
            menuPuckVisible=show;
            if(!show){previousPuckCursor=null;puckTime=-1;}
        }
        private void AdvanceMenuPuck(float seconds)
        {
            float dt=puckTime<0?0:Math.Clamp(seconds-puckTime,0,.05f);
            puckTime=seconds;
            if(dt<=0||!menuPuckVisible)return;
            Rectangle previousBounds=PuckPixels(menuPuck);
            PointF? pointer=null;
            var mouse=PointToClient(Cursor.Position);
            if(Form.ActiveForm==this&&ClientRectangle.Contains(mouse))
            {
                var logical=PuckLogical(mouse);
                if(logical.X>=28&&logical.X<=1572&&logical.Y>=28&&logical.Y<=772)pointer=logical;
            }
            MenuPuckPhysics.Step(ref menuPuck,ref puckVelocity,dt,pointer,previousPuckCursor);
            previousPuckCursor=pointer;
            // Composite the entire sprite in the parent's double-buffered paint.
            // Repaint old and new extents together, with no moving child HWND.
            Rectangle dirty=Rectangle.Union(previousBounds,PuckPixels(menuPuck));
            Invalidate(dirty,false);
            foreach(Control button in new Control[]{rentButton,profileButton,informationButton,scheduleButton,myOrdersButton,backButton})
            {
                if(!button.Visible||!button.Bounds.IntersectsWith(dirty))continue;
                Rectangle local=Rectangle.Intersect(dirty,button.Bounds);
                local.Offset(-button.Left,-button.Top);
                button.Invalidate(local,true);
            }
        }
    }
}
