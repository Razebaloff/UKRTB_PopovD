using System.Drawing.Drawing2D;
using System.Globalization;
namespace LP_PopovD_App
{
    // The original controls remain the filter model. Only borderless input
    // or a custom closed selector is visible, never a native rectangular frame.
    internal sealed class IceFilterFrame:Panel
    {
        internal Control Editor{get;}
        private static readonly Color Fill=Color.FromArgb(22,52,77);
        private TextBox? text;
        private ContextMenuStrip? menu;
        private bool syncing;
        internal IceFilterFrame(Control editor)
        {
            Editor=editor;Margin=new Padding(3);BackColor=IceDetailsPage.Surface;DoubleBuffered=true;
            SetStyle(ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;
            if(editor is TextBox input){text=input;Controls.Add(input);ConfigureText(input);}
            else
            {
                editor.Visible=false;editor.TabStop=false;Controls.Add(editor);
                if(editor is NumericUpDown number)
                {
                    text=new TextBox{Text=number.Value.ToString("0.##",CultureInfo.CurrentCulture)};
                    Controls.Add(text);ConfigureText(text);
                    text.TextChanged+=(_,_)=>{if(!syncing&&decimal.TryParse(text.Text,NumberStyles.Number,CultureInfo.CurrentCulture,out decimal value)&&value>=number.Minimum&&value<=number.Maximum){syncing=true;try{number.Value=value;}finally{syncing=false;}}};
                    number.ValueChanged+=(_,_)=>{if(!syncing){syncing=true;try{text.Text=number.Value.ToString("0.##",CultureInfo.CurrentCulture);}finally{syncing=false;}}};
                    text.Leave+=(_,_)=>text.Text=number.Value.ToString("0.##",CultureInfo.CurrentCulture);
                    number.EnabledChanged+=(_,_)=>{text.Enabled=number.Enabled;Invalidate();};
                    text.Enabled=number.Enabled;
                }
                else if(editor is ComboBox choice)choice.SelectedIndexChanged+=(_,_)=>Invalidate();
                else if(editor is DateTimePicker date)date.ValueChanged+=(_,_)=>Invalidate();
            }
            AccessibleName=editor.AccessibleName??(editor is TextBox box?box.PlaceholderText:editor is NumericUpDown?"Цена":"Фильтр");
        }
        private void ConfigureText(TextBox input)
        {
            input.BorderStyle=BorderStyle.None;input.BackColor=Fill;input.ForeColor=IceDetailsPage.Ink;
            input.Enter+=(_,_)=>Invalidate();input.Leave+=(_,_)=>Invalidate();
            TabStop=false;
        }
        internal void SetFrameSize(int width,int height)
        {
            Size=new Size(width,height);
            if(text!=null)
            {
                text.Font=Font;
                int inset=Math.Max(12,height/2);
                text.Bounds=new Rectangle(inset,Math.Max(1,(height-text.PreferredHeight)/2),Math.Max(1,width-2*inset),text.PreferredHeight);
            }
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(Width<4||Height<4)return;
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            using var shape=JerseyDrawing.Capsule(new RectangleF(1,1,Width-2,Height-2));
            using var fill=new SolidBrush(Fill);
            using var edge=new Pen(ContainsFocus?Color.FromArgb(139,216,255):Color.FromArgb(82,132,167),1.4f);
            g.FillPath(fill,shape);g.DrawPath(edge,shape);
            if(text!=null)return;
            string caption=Editor is ComboBox choice?choice.SelectedItem?.ToString()??"":Editor is DateTimePicker date?date.Checked?date.Value.ToString("dd.MM.yyyy"):"Без даты":"";
            TextRenderer.DrawText(g,UiLanguage.T(caption),Font,new Rectangle(14,0,Math.Max(1,Width-42),Height),IceDetailsPage.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
            using var pen=new Pen(IceDetailsPage.Muted,1.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
            float x=Width-19,y=Height/2f;g.DrawLines(pen,new[]{new PointF(x-5,y-3),new PointF(x,y+3),new PointF(x+5,y-3)});
        }
        private void Open()
        {
            if(text!=null){text.Focus();return;}
            if(!Enabled||IsDisposed)return;
            if(menu is {Visible:true}){menu.Close();return;}
            menu?.Dispose();menu=new ContextMenuStrip{BackColor=Fill,ForeColor=IceDetailsPage.Ink,ShowImageMargin=false,Font=Font};
            if(Editor is ComboBox choice)
            {
                for(int i=0;i<choice.Items.Count;i++)
                {
                    int selected=i;var item=new ToolStripMenuItem(UiLanguage.T(choice.Items[i]?.ToString()??"")){Checked=i==choice.SelectedIndex,ForeColor=IceDetailsPage.Ink};
                    item.Click+=(_,_)=>{choice.SelectedIndex=selected;Invalidate();};menu.Items.Add(item);
                }
            }
            else if(Editor is DateTimePicker date)
            {
                var clear=new ToolStripMenuItem(UiLanguage.T("Без ограничения даты")){ForeColor=IceDetailsPage.Ink};
                clear.Click+=(_,_)=>{date.Checked=false;Invalidate();};menu.Items.Add(clear);
                var calendar=new MonthCalendar{MaxSelectionCount=1,MinDate=date.MinDate,MaxDate=date.MaxDate};
                calendar.SetDate(date.Value.Date);
                calendar.DateSelected+=(_,e)=>{date.Value=e.Start;date.Checked=true;menu?.Close();Invalidate();};
                menu.Items.Add(new ToolStripControlHost(calendar){AutoSize=false,Size=calendar.Size});
            }
            menu.Show(this,new Point(0,Height));
        }
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){if(text==null)Focus();Open();}}
        protected override bool IsInputKey(Keys keyData)=>keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.Space||base.IsInputKey(keyData);
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if(e.KeyCode is Keys.Enter or Keys.Space){Open();e.Handled=e.SuppressKeyPress=true;}
            else if(Editor is ComboBox c&&e.KeyCode is Keys.Up or Keys.Down){c.SelectedIndex=Math.Clamp(c.SelectedIndex+(e.KeyCode==Keys.Down?1:-1),0,Math.Max(0,c.Items.Count-1));e.Handled=true;}
            else base.OnKeyDown(e);
        }
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void Dispose(bool disposing){if(disposing)menu?.Dispose();base.Dispose(disposing);}
    }
}
