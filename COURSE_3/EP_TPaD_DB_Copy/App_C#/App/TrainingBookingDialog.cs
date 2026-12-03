namespace LP_PopovD_App
{
    internal sealed class TrainingBookingDialog : Form
    {
        private readonly string tenant;
        internal string Tenant => tenant;

        internal TrainingBookingDialog(DateTime date, TrainingSlot slot, int zones, string suggestedTenant, decimal? quote = null)
        {
            if (zones is < 1 or > 3 || !TrainingSchedule.Slots.Contains(slot))
                throw new InvalidOperationException("Выберите допустимые время и зоны.");
            tenant = suggestedTenant.Trim();
            Text = "Детали аренды";
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = Color.FromArgb(12, 34, 57);
            ForeColor = Color.FromArgb(239, 249, 255);
            Font = new Font(RinkTypography.FamilyName, 11);
            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(24) };
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 105));
            page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            page.Controls.Add(new Label { Text = "ДЕТАЛИ АРЕНДЫ", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(RinkTypography.FamilyName, 18, FontStyle.Bold) }, 0, 0);
            string zoneText = zones switch { 1 => "Зона 1 — 4 × 6 м (24 м²)", 2 => "Зона 2 — 4 × 10 м (40 м²)",
                _ => "Зона 1 — 4 × 6 м (24 м²); зона 2 — 4 × 10 м (40 м²)" };
            page.Controls.Add(new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                Text = $"{date:dd.MM.yyyy}  ·  {slot.Label}  ·  60 минут\n{zoneText}\nАрендатор: {tenant}\n" +
                    (quote.HasValue ? $"Стоимость: {quote.Value:N2} ₽ (учебный тариф, без оплаты)" : "Заказ будет сохранён в базе данных; без оплаты.") }, 0, 1);
            var list = new ListView { Dock = DockStyle.Fill, View = View.Details, HeaderStyle = ColumnHeaderStyle.Nonclickable,
                FullRowSelect = true, MultiSelect = false, ShowItemToolTips = true, BackColor = Color.FromArgb(17, 47, 72), ForeColor = ForeColor,
                BorderStyle = BorderStyle.None, AccessibleName = "Общий инвентарь тренировочного центра" };
            list.Columns.Add("Инвентарь центра");
            list.Columns.Add("Характеристики");
            list.Columns.Add("Кол-во");
            foreach (var row in RentalInventory.Items)
                list.Items.Add(new ListViewItem(new[] { row.Name, row.Description, row.Count.ToString() }) { ToolTipText = row.Description });
            void ResizeColumns()
            {
                int width = Math.Max(0, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
                list.Columns[0].Width = width * 38 / 100;
                list.Columns[1].Width = width * 48 / 100;
                list.Columns[2].Width = width - list.Columns[0].Width - list.Columns[1].Width;
            }
            list.Resize += (_, _) => ResizeColumns();
            var inventory = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            inventory.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            inventory.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            inventory.Controls.Add(new Label { Text = "Общий инвентарь центра (не гарантированный остаток выбранной зоны)", Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(176, 214, 235), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            inventory.Controls.Add(list, 0, 1);
            page.Controls.Add(inventory, 0, 2);
            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var cancel = new CapsuleButton { Text = "НАЗАД", Dock = DockStyle.Fill, Margin = new Padding(8) };
            var confirm = new CapsuleButton { Text = "ПОДТВЕРДИТЬ БРОНЬ", Primary = true, Dock = DockStyle.Fill, Margin = new Padding(8), Enabled = tenant.Length > 0 };
            cancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
            confirm.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
            actions.Controls.Add(cancel, 0, 0);
            actions.Controls.Add(confirm, 1, 0);
            page.Controls.Add(actions, 0, 3);
            Controls.Add(page);
            AcceptButton = confirm;
            CancelButton = cancel;
            ResizeColumns();
        }
    }
}
