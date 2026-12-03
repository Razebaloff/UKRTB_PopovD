namespace LP_PopovD_App
{
    public partial class Form1
    {
        private Form? activeInternalForm;
        private Panel? internalFormHost;
        internal async Task<DialogResult> ShowInternalFormAsync(Form content)
        {
            if (IsDisposed || Disposing || activeInternalForm != null) return DialogResult.Cancel;
            var completion = new TaskCompletionSource<DialogResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var host = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(8, 24, 43), TabStop = false };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 8));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 84));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 8));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 6));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 88));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 6));
            content.TopLevel = false;
            content.FormBorderStyle = FormBorderStyle.None;
            content.Dock = DockStyle.Fill;
            content.FormClosed += (_, _) => completion.TrySetResult(content.DialogResult);
            content.Disposed += (_, _) => completion.TrySetResult(content.DialogResult == DialogResult.OK ? DialogResult.OK : DialogResult.Cancel);
            host.Disposed += (_, _) => completion.TrySetResult(DialogResult.Cancel);
            activeInternalForm = content;
            internalFormHost = host;
            var previousAccept = AcceptButton;
            try
            {
                layout.Controls.Add(content, 1, 1);
                host.Controls.Add(layout);
                Controls.Add(host);
                host.BringToFront();
                AcceptButton = null;
                content.Show();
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
                    if (previousAccept is Control control && !control.IsDisposed) AcceptButton = previousAccept;
                    Invalidate();
                }
                host.Dispose();
            }
        }
    }
}
