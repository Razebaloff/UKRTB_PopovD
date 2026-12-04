using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    internal enum ProfileMenuAction { Profile, Account, SwitchAccount }

    // The existing ice circle stays in place. Real child buttons are shown only
    // inside it; the outer caption is not changed or repeatedly rasterized.
    internal sealed class ProfileMenuButton : RinkMenuButton
    {
        private sealed class ProfileActionButton : Button
        {
            private bool hover,down;
            internal ProfileActionButton()
            {
                SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|
                    ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            }
            protected override void OnPaintBackground(PaintEventArgs e) { }
            protected override void OnPaint(PaintEventArgs e)=>DrawSurface(e.Graphics);
            internal void DrawSurface(Graphics g)
            {
                if(Width<3||Height<3)return;
                g.SmoothingMode=SmoothingMode.AntiAlias;
                using var shape=JerseyDrawing.Capsule(new RectangleF(1,1,Width-2,Height-2));
                using var fill=new SolidBrush(down?Color.FromArgb(10,67,108):
                    hover||Focused?Color.FromArgb(24,113,167):Color.FromArgb(17,91,142));
                using var edge=new Pen(Color.FromArgb(145,188,214),1);
                g.FillPath(fill,shape);g.DrawPath(edge,shape);
                if(Parent is ProfileMenuButton owner&&owner.Parent is Form1 rink)
                {
                    var absolute=Bounds;absolute.Offset(owner.Location);
                    rink.DrawPuckUnderCaption(g,absolute);
                }
                string text=Text;
                // Two lines keep the entire longest caption readable at the
                // minimum supported resolution instead of truncating it.
                if(Text=="Сменить аккаунт")text="Сменить\nаккаунт";
                using var format=new StringFormat{Alignment=StringAlignment.Center,
                    LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap};
                using var ink=new SolidBrush(Color.White);
                g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.DrawString(UiLanguage.T(text),Font,ink,ClientRectangle,format);
            }
            protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
            protected override void OnMouseLeave(EventArgs e){hover=down=false;Invalidate();base.OnMouseLeave(e);}
            protected override void OnMouseDown(MouseEventArgs e){down=e.Button==MouseButtons.Left;Invalidate();base.OnMouseDown(e);}
            protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
            protected override void OnGotFocus(EventArgs e){Invalidate();base.OnGotFocus(e);}
            protected override void OnLostFocus(EventArgs e){Invalidate();base.OnLostFocus(e);}
        }
        private readonly Button[] actions;
        private Font? actionFont;
        private bool expanded,keyboardMode,leaveQueued;
        internal event Action<ProfileMenuAction>? ActionRequested;
        internal bool Expanded=>expanded;
        protected override bool ShowMainCaption=>!expanded;

        internal ProfileMenuButton()
        {
            AccessibleName="Профиль";
            AccessibleDescription="Наведите курсор или нажмите Enter. Внутри: Профиль, Аккаунт, Сменить аккаунт. Стрелки выбирают пункт.";
            actions=new[]{"Профиль","Аккаунт","Сменить аккаунт"}.Select((caption,index)=>
            {
                var button=new ProfileActionButton
                {
                    Text=caption,AccessibleName=caption,Name="profileAction"+index,
                    AccessibleRole=AccessibleRole.PushButton,TabStop=false,Visible=false,
                    UseMnemonic=false,UseVisualStyleBackColor=false,FlatStyle=FlatStyle.Flat,
                    BackColor=Color.FromArgb(17,91,142),ForeColor=Color.White,
                    Cursor=Cursors.Hand,TextAlign=ContentAlignment.MiddleCenter,
                    Margin=Padding.Empty,Padding=Padding.Empty
                };
                button.FlatAppearance.BorderColor=Color.FromArgb(145,188,214);
                button.FlatAppearance.BorderSize=1;
                button.FlatAppearance.MouseOverBackColor=Color.FromArgb(24,113,167);
                button.FlatAppearance.MouseDownBackColor=Color.FromArgb(10,67,108);
                button.MouseEnter+=(_,_)=>{keyboardMode=false;TrackCracks(true);};
                button.MouseLeave+=(_,_)=>QueueLeaveCheck();
                button.LostFocus+=(_,_)=>QueueLeaveCheck();
                button.Click+=(_,_)=>Activate(index);
                return button;
            }).ToArray();
            Controls.AddRange(actions);
            LayoutActions();
        }

        // All four corners are inside the original circle, not merely clipped
        // by it. The middle item uses the wider central chord.
        internal static Rectangle ActionBounds(Size size,int index)
        {
            if((uint)index>=3)throw new ArgumentOutOfRangeException(nameof(index));
            float d=Math.Min(size.Width,size.Height);
            float width=d*(index==1?.76f:.70f),height=d*.18f;
            float x=(size.Width-width)/2,y=(size.Height-d)/2+d*(.20f+index*.21f);
            return Rectangle.Round(new RectangleF(x,y,width,height));
        }

        private void LayoutActions()
        {
            if(actions==null||Width<10||Height<10)return;
            for(int i=0;i<actions.Length;i++)
            {
                var button=actions[i];
                button.Bounds=ActionBounds(ClientSize,i);
                if(button.Width>2&&button.Height>2)
                {
                    using var shape=JerseyDrawing.Capsule(new RectangleF(0,0,button.Width,button.Height));
                    var old=button.Region;button.Region=new Region(shape);old?.Dispose();
                }
            }
            float pixels=Math.Max(7f,Math.Min(Width,Height)*.071f);
            using(var measure=new Font(RinkTypography.FamilyName,pixels,FontStyle.Bold,GraphicsUnit.Pixel))
            {
                int measured=TextRenderer.MeasureText("аккаунт",measure,Size.Empty,
                    TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width;
                int height=TextRenderer.MeasureText("аккаунт",measure,Size.Empty,
                    TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Height;
                if(measured>0&&height>0)pixels=Math.Max(6f,Math.Min(pixels,
                    Math.Min(pixels*(actions[2].Width-8)/measured,pixels*(actions[2].Height-2)/(2f*height))));
            }
            if(actionFont!=null&&Math.Abs(actionFont.Size-pixels)<.1f)return;
            var oldFont=actionFont;
            actionFont=new Font(RinkTypography.FamilyName,pixels,FontStyle.Bold,GraphicsUnit.Pixel);
            foreach(var button in actions)button.Font=actionFont;
            oldFont?.Dispose();
        }
        protected override void OnResize(EventArgs e){base.OnResize(e);LayoutActions();}

        // Render the circle and children with their precise regions directly;
        // no HWND DrawToBitmap/WM_PRINT rectangle is used for this control.
        internal void DrawSnapshot(Graphics graphics)
        {
            using(var paint=new PaintEventArgs(graphics,ClientRectangle))
                base.OnPaint(paint);
            if(!expanded)return;
            foreach(var button in actions.OfType<ProfileActionButton>())
            {
                var state=graphics.Save();
                try
                {
                    graphics.TranslateTransform(button.Left,button.Top);
                    if(button.Region!=null)graphics.SetClip(button.Region,CombineMode.Intersect);
                    button.DrawSurface(graphics);
                }
                finally{graphics.Restore(state);}
            }
        }

        private bool PointerInside()
        {
            Point point=PointToClient(Cursor.Position);
            return ClientRectangle.Contains(point)&&(Region?.IsVisible(point)??true);
        }

        internal void SetExpanded(bool value)
        {
            if(actions==null||expanded==value)return;
            expanded=value;
            if(!value)
            {
                keyboardMode=false;
                // Keep Tab navigation at the original parent rather than a hidden child.
                if(ContainsFocus&&!Focused&&Visible&&CanFocus)
                {
                    Focus();
                }
            }
            SuspendLayout();
            try{foreach(var button in actions)button.Visible=value;}
            finally{ResumeLayout(false);}
            Invalidate();
        }

        private void QueueLeaveCheck()
        {
            // Moving from the circle to a child generates MouseLeave on the
            // parent. Recheck actual cursor position after that message.
            if(leaveQueued||!IsHandleCreated||IsDisposed||Disposing)return;
            leaveQueued=true;
            try
            {
                BeginInvoke((Action)(()=>
                {
                    leaveQueued=false;
                    if(IsDisposed||Disposing)return;
                    if(!PointerInside())
                    {
                        TrackCracks(false);
                        if(!keyboardMode||!ContainsFocus)SetExpanded(false);
                    }
                    else TrackCracks(true);
                }));
            }
            catch(InvalidOperationException){leaveQueued=false;}
        }
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);keyboardMode=false;SetExpanded(true);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if(!expanded&&PointerInside()){keyboardMode=false;SetExpanded(true);}
        }
        protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);QueueLeaveCheck();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);QueueLeaveCheck();}
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if(!Visible)SetExpanded(false);
        }

        private void Activate(int index)
        {
            if(!expanded||!Enabled||!Visible)return;
            SetExpanded(false);
            ActionRequested?.Invoke((ProfileMenuAction)index);
        }

        internal bool CollapseFromEscape()
        {
            if(!expanded)return false;
            SetExpanded(false);return true;
        }

        // Clicking empty ice is not a fourth action and never opens a hub.
        protected override void OnClick(EventArgs e)
        {
            // Keyboard/accessible activation can open the same inline menu.
            if(!expanded){keyboardMode=!PointerInside();SetExpanded(true);}
        }

        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(ContainsFocus&&(keyData is Keys.Up or Keys.Down or Keys.Left or Keys.Right))
            {
                keyboardMode=true;SetExpanded(true);
                int current=Array.FindIndex(actions,b=>b.Focused);
                bool backwards=keyData is Keys.Up or Keys.Left;
                int next=current<0?(backwards?2:0):(current+(backwards?2:1))%3;
                actions[next].Focus();return true;
            }
            if(Focused&&(keyData is Keys.Enter or Keys.Space))
            {
                keyboardMode=true;SetExpanded(true);actions[0].Focus();return true;
            }
            if(ContainsFocus&&keyData==Keys.Escape&&CollapseFromEscape())return true;
            return base.ProcessCmdKey(ref msg,keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)
            {
                // Child controls are disposed by the base; release their shared font afterwards.
                var font=actionFont;actionFont=null;
                base.Dispose(disposing);font?.Dispose();return;
            }
            base.Dispose(disposing);
        }
    }
}
