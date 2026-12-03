namespace LP_PopovD_App
{
    // Нативный ввод остаётся доступен с клавиатуры, в том числе выделение,
    // маскировка пароля, IME и стандартные раскрывающиеся списки.
    internal static class IceControlTheme
    {
        private static readonly Color Field = Color.FromArgb(22, 52, 77);
        private static readonly Color Focus = Color.FromArgb(30, 79, 110);
        private static readonly Color ReadOnly = Color.FromArgb(17, 40, 61);
        private static readonly Color Ink = Color.FromArgb(239, 249, 255);
        internal static void Apply(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is TextBox edit)
                {
                    edit.BorderStyle = BorderStyle.FixedSingle;
                    edit.ForeColor = Ink;
                    void RefreshField() => edit.BackColor = edit.ReadOnly ? ReadOnly : edit.Focused ? Focus : Field;
                    RefreshField();
                    edit.Enter += (_, _) => RefreshField();
                    edit.Leave += (_, _) => RefreshField();
                    edit.ReadOnlyChanged += (_, _) => RefreshField();
                }
                else if (child is ComboBox choice)
                {
                    choice.FlatStyle = FlatStyle.Flat;
                    choice.BackColor = Field;
                    choice.ForeColor = Ink;
                }
                else if (child is NumericUpDown number)
                {
                    number.BorderStyle = BorderStyle.FixedSingle;
                    number.BackColor = Field;
                    number.ForeColor = Ink;
                }
                else if (child is CheckBox check)
                {
                    check.ForeColor = Ink;
                }
                // Не затрагиваем вложенные реализации нативных полей ввода.
                if (child is not (TextBox or ComboBox or NumericUpDown or DateTimePicker))
                    Apply(child);
            }
        }
    }
}
