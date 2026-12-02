using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    // Browser-style account picker: initials avatar, two-line identity,
    // a checkmark for the active account and rounded selection surface.
    internal sealed class DeviceAccountSelector : ComboBox
    {
        private long? current;
        private Font? sizedFont,subFont;
        internal SavedDeviceAccount? SelectedAccount=>SelectedItem as SavedDeviceAccount;
        internal bool CanSwitch=>SelectedAccount is SavedDeviceAccount account&&account.Id!=current;
        internal DeviceAccountSelector()
        {
            DropDownStyle=ComboBoxStyle.DropDownList;DrawMode=DrawMode.OwnerDrawFixed;
            FlatStyle=FlatStyle.Flat;BackColor=Color.FromArgb(24,46,70);ForeColor=Color.FromArgb(235,241,245);
            IntegralHeight=true;MaxDropDownItems=8;AccessibleName="Аккаунты на этом устройстве";
        }
        internal void LoadAccounts(IReadOnlyList<SavedDeviceAccount> accounts,long? currentId)
        {
            if(IsHandleCreated&&DroppedDown)DroppedDown=false;
            current=currentId;
            BeginUpdate();
            try
            {
                Items.Clear();foreach(var account in accounts)Items.Add(account);
                SelectedIndex=-1;
                for(int i=0;i<Items.Count;i++)
                    if(Items[i] is SavedDeviceAccount a&&a.Id==current){SelectedIndex=i;break;}
                if(SelectedIndex<0&&Items.Count>0)SelectedIndex=0;
            }
            finally{EndUpdate();}
            Invalidate();
        }
        internal void SetScale(float scale)
        {
            float px=Math.Max(12,21*scale);
            if(sizedFont==null||Math.Abs(sizedFont.Size-px)>.1f)
            {
                var old=sizedFont;var oldSub=subFont;
                sizedFont=new Font(RinkTypography.FamilyName,px,FontStyle.Bold,GraphicsUnit.Pixel);
                subFont=new Font(RinkTypography.FamilyName,Math.Max(9,px*.68f),FontStyle.Regular,GraphicsUnit.Pixel);
                Font=sizedFont;old?.Dispose();oldSub?.Dispose();
            }
            ItemHeight=Math.Max(34,(int)Math.Round(54*scale));
        }
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if(Width<3||Height<3)return;
            using var shape=JerseyDrawing.Capsule(new RectangleF(0,0,Width,Height));
            var old=Region;Region=new Region(shape);old?.Dispose();
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            var g=e.Graphics;var state=g.Save();
            try
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                bool selected=(e.State&DrawItemState.Selected)!=0;
                bool edit=(e.State&DrawItemState.ComboBoxEdit)!=0;
                using var background=new SolidBrush(BackColor);g.FillRectangle(background,e.Bounds);
                if(e.Bounds.Width<10||e.Bounds.Height<10)return;
                Rectangle row=Rectangle.Inflate(e.Bounds,-3,-2);
                using(var pill=JerseyDrawing.Capsule(row))
                using(var fill=new SolidBrush(selected&&!edit?Color.FromArgb(35,90,128):Color.FromArgb(30,53,78)))
                    g.FillPath(fill,pill);
                if(e.Index<0||e.Index>=Items.Count||Items[e.Index] is not SavedDeviceAccount a)
                {
                    TextRenderer.DrawText(g,"Нет сохранённых аккаунтов",Font,row,ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
                    return;
                }
                int diameter=Math.Max(14,Math.Min(row.Height-8,42));
                var avatar=new Rectangle(row.X+9,row.Y+(row.Height-diameter)/2,diameter,diameter);
                Color[] palette={Color.FromArgb(42,122,173),Color.FromArgb(95,102,177),Color.FromArgb(30,131,117),Color.FromArgb(154,101,64)};
                using(var brush=new SolidBrush(palette[(int)((ulong)a.Id%4)]))g.FillEllipse(brush,avatar);
                string initial=string.IsNullOrWhiteSpace(a.Login)?"?":a.Login[..1].ToUpperInvariant();
                TextRenderer.DrawText(g,initial,Font,avatar,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
                int left=avatar.Right+10,right=row.Right-30;
                var name=new Rectangle(left,row.Y+2,Math.Max(1,right-left),row.Height/2+2);
                var subtitle=new Rectangle(left,row.Y+row.Height/2,Math.Max(1,right-left),row.Height/2);
                var flags=TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine;
                TextRenderer.DrawText(g,a.Login,Font,name,ForeColor,flags);
                TextRenderer.DrawText(g,a.Id==current?"Текущий аккаунт":"Сохранённый вход",subFont??Font,subtitle,Color.FromArgb(176,214,235),flags);
                if(a.Id==current)
                {
                    using var pen=new Pen(Color.FromArgb(136,236,202),2){StartCap=LineCap.Round,EndCap=LineCap.Round};
                    float x=row.Right-18,y=row.Top+row.Height/2f;
                    g.DrawLines(pen,new[]{new PointF(x-5,y),new PointF(x-1,y+4),new PointF(x+7,y-5)});
                }
            }
            finally{g.Restore(state);}
        }
        protected override void Dispose(bool disposing)
        {
            var old=sizedFont;var sub=subFont;sizedFont=subFont=null;base.Dispose(disposing);
            if(disposing){old?.Dispose();sub?.Dispose();}
        }
    }
}
