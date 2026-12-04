using System.Drawing.Drawing2D;
using System.ComponentModel;

namespace LP_PopovD_App
{
    // One painted surface replaces the native ComboBox frame and arrow.
    internal sealed class DeviceAccountSelector:Control
    {
        private SavedDeviceAccount[] entries=Array.Empty<SavedDeviceAccount>();
        private int index=-1;
        private long? current;
        private Font? nameFont,roleFont;
        // Keep the drop-down and hosted ListBox alive for the lifetime of the selector.
        // Closed fires inside WinForms' native close sequence, not after it.
        private ToolStripDropDown? popup;
        private ListBox? popupList;
        private ToolStripControlHost? popupHost;
        private bool closingPopup,disposingPopup;
        private bool PopupVisible=>popup is { IsDisposed:false, Visible:true };
        private sealed class SeamlessRenderer:ToolStripProfessionalRenderer
        {
            internal SeamlessRenderer(){RoundedEdges=false;}
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                if(e.ToolStrip.Width<4||e.ToolStrip.Height<4)return;
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                using var path=Rounded(new RectangleF(1,1,e.ToolStrip.Width-2,e.ToolStrip.Height-2),12);
                using var pen=new Pen(Color.FromArgb(95,133,160),1.5f){LineJoin=LineJoin.Round};
                e.Graphics.DrawPath(pen,path);
            }
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {e.Graphics.Clear(e.ToolStrip.BackColor);}
        }
        internal event EventHandler? SelectedIndexChanged;
        internal SavedDeviceAccount? SelectedAccount=>index>=0&&index<entries.Length?entries[index]:null;
        internal int AccountCount=>entries.Length;
        internal bool CanSwitch=>SelectedAccount is SavedDeviceAccount a&&a.Id!=current;
        internal DeviceAccountSelector()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
            TabStop=true;Cursor=Cursors.Hand;AccessibleName="Аккаунты на этом устройстве";
            SetScale(1);
        }
        internal void SetScale(float scale)
        {
            float px=Math.Max(12,21*scale);
            if(nameFont!=null&&Math.Abs(nameFont.Size-px)<.1f)return;
            var old=nameFont;var oldRole=roleFont;
            nameFont=new Font(RinkTypography.FamilyName,px,FontStyle.Bold,GraphicsUnit.Pixel);
            roleFont=new Font(RinkTypography.FamilyName,Math.Max(9,px*.72f),FontStyle.Regular,GraphicsUnit.Pixel);
            old?.Dispose();oldRole?.Dispose();Invalidate();
        }
        internal void LoadAccounts(IReadOnlyList<SavedDeviceAccount> accounts,long? currentId)
        {
            ClosePopup();entries=accounts.ToArray();current=currentId;
            int selected=Array.FindIndex(entries,a=>a.Id==currentId);
            index=selected>=0?selected:entries.Length>0?0:-1;
            SelectedIndexChanged?.Invoke(this,EventArgs.Empty);Invalidate();
        }
        internal void SelectIndex(int next)
        {
            if(next<0||next>=entries.Length||next==index)return;
            index=next;SelectedIndexChanged?.Invoke(this,EventArgs.Empty);Invalidate();
        }
        private static string RoleLabel(string role)=>role switch
        {"user"=>"Пользователь","manager"=>"Менеджер","administrator"=>"Администратор",_=>"Роль не определена"};
        private static GraphicsPath Rounded(RectangleF r,float radius)
        {
            float d=Math.Min(Math.Min(r.Width,r.Height),radius*2);
            var p=new GraphicsPath();
            p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
            p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
            p.CloseFigure();return p;
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if(Parent is Form1 form)form.PaintScene(e.Graphics,Bounds);
            else e.Graphics.Clear(Color.FromArgb(19,45,65));
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if(Width<20||Height<15)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            var r=new RectangleF(1,1,Width-2,Height-2);
            using var shape=Rounded(r,Math.Min(18,Height*.28f));
            using var fill=new SolidBrush(Color.FromArgb(30,53,78));
            using var edge=new Pen(Focused?Color.FromArgb(102,185,235):Color.FromArgb(95,133,160),1.5f){LineJoin=LineJoin.Round};
            g.FillPath(fill,shape);g.DrawPath(edge,shape);
            DrawIdentity(g,Rectangle.Round(r),SelectedAccount,true,false);
            float x=Width-22,y=Height/2f;
            using var arrow=new Pen(Color.FromArgb(206,225,237),2){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
            g.DrawLines(arrow,PopupVisible?new[]{new PointF(x-5,y+3),new PointF(x,y-2),new PointF(x+5,y+3)}:new[]{new PointF(x-5,y-3),new PointF(x,y+2),new PointF(x+5,y-3)});
        }
        private void DrawIdentity(Graphics g,Rectangle row,SavedDeviceAccount? a,bool collapsed,bool highlighted)
        {
            if(row.Width<20||row.Height<15)return;
            if(highlighted)
            {
                using var highlight=Rounded(new RectangleF(row.X+3,row.Y+2,row.Width-6,row.Height-4),10);
                using var h=new SolidBrush(Color.FromArgb(35,90,128));g.FillPath(h,highlight);
            }
            if(a==null){TextRenderer.DrawText(g,UiLanguage.T("Нет сохранённых аккаунтов"),nameFont,row,Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);return;}
            int d=Math.Clamp(row.Height-16,14,44);
            var avatar=new Rectangle(row.X+12,row.Y+(row.Height-d)/2,d,d);
            Color[] palette={Color.FromArgb(42,122,173),Color.FromArgb(95,102,177),Color.FromArgb(30,131,117),Color.FromArgb(154,101,64)};
            using(var brush=new SolidBrush(palette[(int)((ulong)a.Id%4)]))g.FillEllipse(brush,avatar);
            TextRenderer.DrawText(g,string.IsNullOrWhiteSpace(a.Login)?"?":a.Login[..1].ToUpperInvariant(),nameFont,avatar,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
            int left=avatar.Right+12,right=row.Right-(collapsed?44:32);
            var flags=TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g,a.Login,nameFont,new Rectangle(left,row.Y+3,Math.Max(1,right-left),row.Height/2),Color.White,flags);
            TextRenderer.DrawText(g,UiLanguage.T(RoleLabel(a.Role)),roleFont,new Rectangle(left,row.Y+row.Height/2,Math.Max(1,right-left),row.Height/2-3),Color.FromArgb(176,214,235),flags);
            if(a.Id==current&&!collapsed)
            {
                using var pen=new Pen(Color.FromArgb(136,236,202),2){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
                float x=row.Right-18,y=row.Top+row.Height/2f;
                g.DrawLines(pen,new[]{new PointF(x-5,y),new PointF(x-1,y+4),new PointF(x+7,y-5)});
            }
        }
        private void EnsurePopup()
        {
            if(popup is {IsDisposed:false})return;
            var list=new ListBox{BorderStyle=BorderStyle.None,DrawMode=DrawMode.OwnerDrawFixed,
                IntegralHeight=false,BackColor=Color.FromArgb(24,46,70),ForeColor=Color.White};
            list.DrawItem+=(_,e)=>
            {
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                using var brush=new SolidBrush(list.BackColor);e.Graphics.FillRectangle(brush,e.Bounds);
                if(e.Index>=0&&e.Index<list.Items.Count&&list.Items[e.Index] is SavedDeviceAccount account)
                    DrawIdentity(e.Graphics,e.Bounds,account,false,(e.State&DrawItemState.Selected)!=0);
            };
            void Commit()
            {
                if(disposingPopup||list.IsDisposed||list.SelectedItem is not SavedDeviceAccount selected)return;
                // Close does not dispose the hosted HWND while its event is executing.
                ClosePopup();
                SelectIndex(Array.FindIndex(entries,a=>a.Id==selected.Id));
                if(!IsDisposed&&!Disposing&&CanFocus)Focus();
            }
            list.MouseClick+=(_,e)=>
            {
                int hit=list.IndexFromPoint(e.Location);
                if(hit>=0){list.SelectedIndex=hit;Commit();}
            };
            list.KeyDown+=(_,e)=>
            {
                if(e.KeyCode==Keys.Enter){e.Handled=e.SuppressKeyPress=true;Commit();}
                else if(e.KeyCode==Keys.Escape)
                {
                    e.Handled=e.SuppressKeyPress=true;ClosePopup();
                    if(!IsDisposed&&!Disposing&&CanFocus)Focus();
                }
            };
            var host=new ToolStripControlHost(list){AutoSize=false,Margin=Padding.Empty,Padding=Padding.Empty};
            var drop=new ToolStripDropDown{AutoSize=false,Padding=new Padding(6),BackColor=list.BackColor,
                Margin=Padding.Empty,DropShadowEnabled=true,Renderer=new SeamlessRenderer()};
            drop.Items.Add(host);
            // Do not call Dispose (including on the hosted control) in Closed:
            // ToolStripDropDown continues accessing its state after this event.
            drop.Closed+=(_,_)=>{if(!IsDisposed&&!Disposing&&!disposingPopup)Invalidate();};
            popup=drop;popupList=list;popupHost=host;
        }

        private void OpenPopup()
        {
            if(disposingPopup||IsDisposed||Disposing||closingPopup||!Enabled||!Visible||
                !IsHandleCreated||entries.Length==0)return;
            if(PopupVisible){ClosePopup();return;}
            EnsurePopup();
            var drop=popup!;var list=popupList!;var host=popupHost!;
            int h=Math.Max(40,Height-4);
            var working=Screen.FromControl(this).WorkingArea;
            int width=Math.Max(100,Math.Min(Width,working.Width));
            int rows=Math.Max(1,Math.Min(Math.Min(8,entries.Length),(working.Height-12)/h));
            list.BeginUpdate();
            try
            {
                list.Items.Clear();
                foreach(var account in entries)list.Items.Add(account);
                list.ItemHeight=h;list.SelectedIndex=index;
                list.Size=new Size(Math.Max(1,width-12),h*rows);
                host.Size=list.Size;
                drop.Size=new Size(width,list.Height+12);
                using var outline=Rounded(new RectangleF(0,0,drop.Width,drop.Height),12);
                var oldRegion=drop.Region;drop.Region=new Region(outline);oldRegion?.Dispose();
            }
            finally{list.EndUpdate();}
            var point=PointToScreen(new Point(0,Height+3));
            if(point.Y+drop.Height>working.Bottom)point.Y=PointToScreen(Point.Empty).Y-drop.Height-3;
            point.X=Math.Clamp(point.X,working.Left,Math.Max(working.Left,working.Right-drop.Width));
            point.Y=Math.Clamp(point.Y,working.Top,Math.Max(working.Top,working.Bottom-drop.Height));
            drop.Show(point);
            if(PopupVisible&&!list.IsDisposed)list.Focus();
            Invalidate();
        }

        private void ClosePopup()
        {
            if(closingPopup)return;
            var drop=popup;
            if(drop is not {IsDisposed:false,Visible:true})return;
            closingPopup=true;
            try{drop.Close();}
            finally
            {
                closingPopup=false;
                if(!IsDisposed&&!Disposing&&!disposingPopup)Invalidate();
            }
        }
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();OpenPopup();}}
        protected override bool IsInputKey(Keys keyData)=>keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.Space||base.IsInputKey(keyData);
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if(e.KeyCode is Keys.Enter or Keys.Space){OpenPopup();e.Handled=e.SuppressKeyPress=true;}
            else if(e.KeyCode is Keys.Down or Keys.Up){SelectIndex(Math.Clamp(index+(e.KeyCode==Keys.Down?1:-1),0,Math.Max(0,entries.Length-1)));e.Handled=true;}
            else base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(!Visible)ClosePopup();}
        protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);if(!Enabled)ClosePopup();}
        protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);ClosePopup();}
        protected override void OnHandleDestroyed(EventArgs e){ClosePopup();base.OnHandleDestroyed(e);}
        protected override void Dispose(bool disposing)
        {
            if(disposing&&!disposingPopup)
            {
                disposingPopup=true;
                ClosePopup();
                var drop=popup;
                popup=null;popupList=null;popupHost=null;
                // Only the owner releases the popup, after Close has returned.
                drop?.Dispose();
                nameFont?.Dispose();roleFont?.Dispose();nameFont=roleFont=null;
            }
            base.Dispose(disposing);
        }
    }
}
