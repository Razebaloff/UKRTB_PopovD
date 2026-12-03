namespace LP_PopovD_App
{
    public partial class Form1
    {
        private Form? activeInternalForm;
        private Panel? internalFormHost;
        internal async Task<bool> ConfirmInternalAsync(string message)
        {
            using var page = new Form { BackColor = Color.FromArgb(12,34,57), ForeColor = Color.White };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(30), ColumnCount = 2, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,20));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,60));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,20));
            var title = new Label { Text="ПОДТВЕРЖДЕНИЕ", Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleCenter,
                Font=new Font(RinkTypography.FamilyName,18,FontStyle.Bold) };
            var body = new Label { Text=message, Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleCenter,
                Font=new Font(RinkTypography.FamilyName,12) };
            layout.Controls.Add(title,0,0);layout.SetColumnSpan(title,2);
            layout.Controls.Add(body,0,1);layout.SetColumnSpan(body,2);
            var no = new CapsuleButton { Text="ОТМЕНА", Dock=DockStyle.Fill, Margin=new Padding(8) };
            var yes = new CapsuleButton { Text="ПОДТВЕРДИТЬ", Primary=true, Dock=DockStyle.Fill, Margin=new Padding(8) };
            no.Click+=(_,_)=>{page.DialogResult=DialogResult.Cancel;page.Close();};
            yes.Click+=(_,_)=>{page.DialogResult=DialogResult.OK;page.Close();};
            layout.Controls.Add(no,0,2);layout.Controls.Add(yes,1,2);
            page.Controls.Add(layout);page.CancelButton=no;page.AcceptButton=no;
            return await ShowInternalFormAsync(page)==DialogResult.OK;
        }
        internal async Task<DialogResult> ShowInternalFormAsync(Form content)
        {
            if (IsDisposed || Disposing || activeInternalForm != null) return DialogResult.Cancel;
            var completion = new TaskCompletionSource<DialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 24, 43), TabStop = false };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3 };
            bool fullScreen=content is TrainingBookingDialog;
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
