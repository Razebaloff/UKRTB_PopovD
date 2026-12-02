namespace LP_PopovD_App
{
    internal sealed class DeviceAccountSelector : ComboBox
    {
        private long? current;
        private Font? sizedFont;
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
            float px=Math.Max(12,22*scale);
            if(sizedFont==null||Math.Abs(sizedFont.Size-px)>.1f)
            {
                var old=sizedFont;sizedFont=new Font(RinkTypography.FamilyName,px,FontStyle.Bold,GraphicsUnit.Pixel);
                Font=sizedFont;old?.Dispose();
            }
            ItemHeight=Math.Max(22,(int)Math.Round(50*scale));
        }
        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            bool selected=(e.State&DrawItemState.Selected)!=0;
            using var fill=new SolidBrush(selected?Color.FromArgb(24,113,167):BackColor);
            e.Graphics.FillRectangle(fill,e.Bounds);
            string label=e.Index>=0&&e.Index<Items.Count&&Items[e.Index] is SavedDeviceAccount a
                ?a.Login+(a.Id==current?" — текущий":""):"Нет сохранённых аккаунтов";
            var b=Rectangle.Inflate(e.Bounds,-8,0);
            if(b.Width<=0||b.Height<=0)return;
            TextRenderer.DrawText(e.Graphics,label,Font,b,ForeColor,TextFormatFlags.VerticalCenter|TextFormatFlags.Left|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
            e.DrawFocusRectangle();
        }
        protected override void Dispose(bool disposing)
        {
            var old=sizedFont;sizedFont=null;base.Dispose(disposing);if(disposing)old?.Dispose();
        }
    }
}
