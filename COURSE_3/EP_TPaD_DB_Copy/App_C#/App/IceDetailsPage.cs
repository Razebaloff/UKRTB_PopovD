using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    // Shared in-app details page: large read-only cards, wrapping text,
    // a scrollable body and persistent navigation/confirmation actions.
    internal sealed class IceDetailsPage:UserControl
    {
        internal static readonly Color Background=Color.FromArgb(12,34,57);
        internal static readonly Color Surface=Color.FromArgb(21,51,75);
        internal static readonly Color Ink=Color.FromArgb(239,249,255);
        internal static readonly Color Muted=Color.FromArgb(176,214,235);
        private readonly Panel scroll=new(){Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(24,6,24,12)};
        private readonly TableLayoutPanel cards=new(){Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,RowCount=0,Padding=new Padding(0,0,0,8)};
        private readonly TableLayoutPanel actions=new(){Dock=DockStyle.Bottom,Height=70,RowCount=1,ColumnCount=0,Padding=new Padding(24,7,24,7)};
        private readonly Label heading=new(){Dock=DockStyle.Top,Height=62,TextAlign=ContentAlignment.MiddleCenter};
        private readonly Font headingFont=new(RinkTypography.FamilyName,32,FontStyle.Bold,GraphicsUnit.Pixel);
        private readonly Font sectionFont=new(RinkTypography.FamilyName,22,FontStyle.Bold,GraphicsUnit.Pixel);
        private readonly Font labelFont=new(RinkTypography.FamilyName,18,FontStyle.Bold,GraphicsUnit.Pixel);
        private readonly Font valueFont=new(RinkTypography.FamilyName,23,GraphicsUnit.Pixel);
        private readonly List<Label> values=new();
        private readonly int contentLimit;
        private bool sizing;
        internal bool HasScrollableContent=>scroll.AutoScroll&&cards.AutoSize;
        internal IceDetailsPage(string title,int contentLimit=1000)
        {
            this.contentLimit=Math.Max(480,contentLimit);
            Dock=DockStyle.Fill;AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
            BackColor=scroll.BackColor=actions.BackColor=Background;ForeColor=Ink;
            heading.Text=title;heading.Font=headingFont;heading.ForeColor=Ink;
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            scroll.Controls.Add(cards);Controls.Add(scroll);Controls.Add(actions);Controls.Add(heading);
            scroll.SizeChanged+=(_,_)=>ResizeCards();
            SizeChanged+=(_,_)=>ResizeCards();
            // The body is intentionally scrollable on small displays; do not
            // shrink the text to make every row fit at once.
        }
        private void ResizeCards()
        {
            if(sizing)return;
            sizing=true;
            int side=Math.Max(16,(scroll.ClientSize.Width-contentLimit-SystemInformation.VerticalScrollBarWidth)/2);
            int actionSide=Math.Max(16,(Width-contentLimit)/2);
            scroll.Padding=new Padding(side,6,side,12);
            actions.Padding=new Padding(actionSide,7,actionSide,7);
            int width=Math.Max(120,scroll.ClientSize.Width-scroll.Padding.Horizontal-SystemInformation.VerticalScrollBarWidth);
            cards.SuspendLayout();
            try
            {
                // Top-docked table must use available viewport width; values
                // wrap instead of stretching the page or being clipped.
                cards.MaximumSize=new Size(width,0);
                foreach(var label in values)label.MaximumSize=new Size(Math.Max(100,width-52),0);
            }
            finally{cards.ResumeLayout(true);sizing=false;}
        }
        private void Append(Control row)
        {
            int index=cards.RowCount++;
            cards.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cards.Controls.Add(row,0,index);ResizeCards();
        }
        internal void AddSection(string text)
        {
            Append(new Label{Text=text,AutoSize=true,Font=sectionFont,ForeColor=Muted,Margin=new Padding(5,18,5,6),Dock=DockStyle.Top});
        }
        internal void AddField(string title,string value)=>AddFieldCore(title,value,null);
        internal void AddRule(string title,string value,int kind)=>AddFieldCore(title,value,kind);
        private void AddFieldCore(string title,string value,int? kind)
        {
            var card=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,Dock=DockStyle.Top,
                ColumnCount=1,RowCount=2,BackColor=Surface,Padding=new Padding(18,12,18,14),Margin=new Padding(0,3,0,7)};
            card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            card.RowStyles.Add(new RowStyle(SizeType.AutoSize));card.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var label=new Label{Text=title,AutoSize=true,Font=labelFont,ForeColor=Muted,Dock=DockStyle.Top,UseMnemonic=false,Margin=new Padding(0,0,0,4)};
            var body=new Label{Text=value,AutoSize=true,Font=valueFont,ForeColor=Ink,Dock=DockStyle.Top,UseMnemonic=false,Margin=Padding.Empty};
            values.Add(label);values.Add(body);
            card.Controls.Add(label,0,0);card.Controls.Add(body,0,1);
            if(kind.HasValue)
            {
                // Reserve the preview's height once; hover never changes the
                // position of the next rule or the scroll offset.
                var preview=new RentalRulePreview(kind.Value){Dock=DockStyle.Top,Margin=new Padding(0,12,0,0)};
                card.RowCount=3;card.RowStyles.Add(new RowStyle(SizeType.AutoSize));card.Controls.Add(preview,0,2);
                void Enter(object? sender,EventArgs e){if(!card.IsDisposed)preview.Start();}
                void Leave(object? sender,EventArgs e)
                {
                    if(card.IsDisposed||!card.IsHandleCreated)return;
                    card.BeginInvoke(new Action(()=>
                    {
                        if(card.IsDisposed||!card.Visible)return;
                        if(!card.RectangleToScreen(card.ClientRectangle).Contains(Cursor.Position))preview.Stop();
                    }));
                }
                foreach(Control c in new Control[]{card,label,body,preview}){c.MouseEnter+=Enter;c.MouseLeave+=Leave;}
                card.VisibleChanged+=(_,_)=>{if(!card.Visible)preview.Stop();};

            }
            card.SizeChanged+=(_,_)=>
            {
                if(card.Width<10||card.Height<10)return;
                float d=22;using var path=new GraphicsPath();
                path.AddArc(0,0,d,d,180,90);path.AddArc(card.Width-d,0,d,d,270,90);
                path.AddArc(card.Width-d,card.Height-d,d,d,0,90);path.AddArc(0,card.Height-d,d,d,90,90);path.CloseFigure();
                var old=card.Region;card.Region=new Region(path);old?.Dispose();
            };
            Append(card);
        }
        internal CapsuleButton AddInlineAction(string caption,Action action)
        {
            var button=new CapsuleButton{Text=caption,AccessibleName=caption,Primary=true,Dock=DockStyle.Top,Height=54,Margin=new Padding(8,3,8,12)};
            button.SetScale(1);button.Click+=(_,_)=>action();Append(button);return button;
        }
        internal void AddIllustration(Control illustration)
        {illustration.Dock=DockStyle.Top;illustration.Margin=new Padding(8,6,8,12);Append(illustration);}
        internal CapsuleButton AddAction(string caption,bool primary,Action action)
        {
            var button=new CapsuleButton{Text=caption,Primary=primary,Dock=DockStyle.Fill,Margin=new Padding(8)};
            button.SetScale(1);button.Click+=(_,_)=>action();
            int col=actions.ColumnCount++;actions.ColumnStyles.Clear();
            for(int i=0;i<actions.ColumnCount;i++)actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/actions.ColumnCount));
            actions.Controls.Add(button,col,0);return button;
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if(disposing){headingFont.Dispose();sectionFont.Dispose();labelFont.Dispose();valueFont.Dispose();}
        }
    }
}
