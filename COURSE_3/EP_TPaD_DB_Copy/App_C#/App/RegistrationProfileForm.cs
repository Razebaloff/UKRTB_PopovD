namespace LP_PopovD_App
{
    // Первый шаг регистрации: данные остаются в памяти до подтверждения кода.
    internal sealed class RegistrationProfileForm : Form
    {
        internal RegistrationProfile? Profile { get; private set; }

        internal RegistrationProfileForm()
        {
            Text = "Территория хоккея — регистрация: профиль";
            StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(580, 325);
            Font = new Font("Segoe UI", 11); BackColor = Color.FromArgb(12, 34, 57);
            ForeColor = Color.FromArgb(239, 249, 255);
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(20), ColumnCount = 2, RowCount = 6 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 6; i++) layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 6));
            var heading = new Label { Text = "Сначала заполните личный профиль", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font(Font, FontStyle.Bold) };
            layout.Controls.Add(heading, 0, 0); layout.SetColumnSpan(heading, 2);
            TextBox Field(string title, int row)
            {
                var field = new TextBox { MaxLength = 100, Dock = DockStyle.Fill, AccessibleName = title };
                layout.Controls.Add(new Label { Text = title, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
                layout.Controls.Add(field, 1, row);
                return field;
            }
            var last = Field("Фамилия *", 1);
            var first = Field("Имя *", 2);
            var middle = Field("Отчество", 3);
            var note = new Label { Text = "* Обязательные поля. Отчество — при наличии.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(176, 214, 235) };
            layout.Controls.Add(note, 0, 4); layout.SetColumnSpan(note, 2);
            var next = new Button { Text = "Продолжить", AutoSize = true, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(26, 108, 153), ForeColor = ForeColor };
            var cancel = new Button { Text = "Отмена", AutoSize = true, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(26, 87, 123), ForeColor = ForeColor };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            actions.Controls.Add(next); actions.Controls.Add(cancel);
            layout.Controls.Add(actions, 0, 5); layout.SetColumnSpan(actions, 2);
            next.Click += (_, _) =>
            {
                try { Profile = new RegistrationProfile(last.Text, first.Text, middle.Text).Validated(); DialogResult = DialogResult.OK; }
                catch (InvalidOperationException error) { note.Text = error.Message; if (string.IsNullOrWhiteSpace(last.Text)) last.Focus(); else first.Focus(); }
            };
            Controls.Add(layout); AcceptButton = next; CancelButton = cancel;
            Shown += (_, _) => last.Focus();
        }
    }
}
