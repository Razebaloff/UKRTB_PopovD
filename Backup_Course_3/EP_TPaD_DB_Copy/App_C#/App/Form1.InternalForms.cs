namespace LP_PopovD_App
{
    public partial class Form1
    {
        private Form? activeInternalForm;
        private Panel? internalFormHost;
        internal async Task<bool> ConfirmInternalAsync(string message, string heading = "ПОДТВЕРЖДЕНИЕ")
        {
            using var page=new Form{BackColor=IceDetailsPage.Background,ForeColor=IceDetailsPage.Ink,AutoScaleMode=AutoScaleMode.None};
            using var headerFont=new Font("Segoe UI",24,FontStyle.Bold,GraphicsUnit.Pixel);
            using var bodyFont=new Font("Segoe UI",21,GraphicsUnit.Pixel);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),ColumnCount=1,RowCount=4};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,12));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,56));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,88));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,76));
            var title=new Label{Text=heading,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Font=headerFont};
            var body=new Label{Text=UiLanguage.T(message),AutoSize=true,TextAlign=ContentAlignment.MiddleCenter,Font=bodyFont,MaximumSize=new Size(650,0),Margin=new Padding(16)};
            var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
            scroll.Controls.Add(body);
            void CenterBody()
            {
                int width=Math.Max(1,scroll.ClientSize.Width-SystemInformation.VerticalScrollBarWidth-24);
                body.MaximumSize=new Size(Math.Min(800,width),0);
                body.Location=new Point(Math.Max(0,(scroll.ClientSize.Width-body.Width)/2),
                    Math.Max(12,(scroll.ClientSize.Height-body.Height)/2));
            }
            scroll.SizeChanged+=(_,_)=>CenterBody();
            body.SizeChanged+=(_,_)=>CenterBody();
            CenterBody();
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.LeftToRight,WrapContents=false,Padding=new Padding(0,8,0,0)};
            var no=new CapsuleButton{Text="ОТМЕНА",Size=new Size(200,52),Margin=new Padding(8)};
            var yes=new CapsuleButton{Text="ПОДТВЕРДИТЬ",Primary=true,Size=new Size(220,52),Margin=new Padding(8)};
            no.SetScale(1.05f);yes.SetScale(1.05f);
            buttons.SizeChanged+=(_,_)=>{int total=Math.Min(452,buttons.ClientSize.Width);buttons.Padding=new Padding(Math.Max(0,(buttons.Width-total)/2),8,0,0);no.Width=Math.Max(90,(total-32)/2);yes.Width=no.Width;};
            no.Click+=(_,_)=>{page.DialogResult=DialogResult.Cancel;page.Close();};
            yes.Click+=(_,_)=>{page.DialogResult=DialogResult.OK;page.Close();};
            buttons.Controls.Add(no);buttons.Controls.Add(yes);
            layout.Controls.Add(title,0,1);layout.Controls.Add(scroll,0,2);layout.Controls.Add(buttons,0,3);
            page.Controls.Add(layout);page.CancelButton=no;page.AcceptButton=no;
            return await ShowInternalFormAsync(page,fullScreen:true)==DialogResult.OK;
        }
        internal async Task<DialogResult> ShowInternalFormAsync(Form content,bool fullScreen=false)
        {
            if (IsDisposed || Disposing || activeInternalForm != null) return DialogResult.Cancel;
            var completion = new TaskCompletionSource<DialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 24, 43), TabStop = false };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3 };
            fullScreen=fullScreen||content is TrainingBookingDialog;
            float horizontal=fullScreen?0:8,vertical=fullScreen?0:6;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,horizontal));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100-2*horizontal));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,horizontal));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,vertical));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,100-2*vertical));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,vertical));
            content.TopLevel = false;
            content.FormBorderStyle = FormBorderStyle.None;
            content.Dock = DockStyle.Fill;
            content.FormClosed += (_, _) => completion.TrySetResult(content.DialogResult);
            content.Disposed += (_, _) => completion.TrySetResult(content.DialogResult == DialogResult.OK ? DialogResult.OK : DialogResult.Cancel);
            host.Disposed += (_, _) => completion.TrySetResult(DialogResult.Cancel);
            activeInternalForm = content;
            internalFormHost = host;
            var previousAccept = AcceptButton;
            var previousFocus = ActiveControl;
            var previousEnabled = Controls.Cast<Control>().Select(control => (Control: control, Enabled: control.Enabled)).ToArray();
            try
            {
                layout.Controls.Add(content, 1, 1);
                host.Controls.Add(layout);
                // Prepare the entire embedded page before replacing the visible screen.
                host.Visible=false;Controls.Add(host);
                IceControlTheme.Apply(content);
                UiLocalization.Apply(content);
                content.Show();host.PerformLayout();content.PerformLayout();
                foreach (var item in previousEnabled) { item.Control.Enabled = false; item.Control.Visible = false; }
                host.BringToFront();host.Visible=true;
                AcceptButton = null;
                content.SelectNextControl(null, true, true, true, true);
                return await completion.Task;
            }
            finally
            {
                activeInternalForm = null;
                internalFormHost = null;
                if (!IsDisposed && !Disposing)
                {
                    Controls.Remove(host);
                    foreach (var item in previousEnabled) if(!item.Control.IsDisposed) item.Control.Enabled = item.Enabled;
                    ShowScreenControls();
                    if (previousFocus is {IsDisposed:false, Visible:true, Enabled:true}) previousFocus.Focus();
                    if (previousAccept is Control control && !control.IsDisposed && control.Visible && control.Enabled) AcceptButton = previousAccept;
                    Invalidate();
                }
                host.Dispose();
            }
        }
    }
}
