using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LP_PopovD_App
{
    internal sealed class CapsuleInput : UserControl
    {
        // Диалоговые клавиши обрабатываем непосредственно внутри Edit,
        // чтобы Tab не зависел от вложенности WinForms UserControl.
        private sealed class TabTextBox : TextBox
        {
            private bool ForwardTab(Keys keyData)
            {
                if ((keyData & Keys.KeyCode) != Keys.Tab ||
                    (keyData & ~(Keys.KeyCode | Keys.Shift)) != Keys.None)
                    return false;
                return FindForm() is Form1 form &&
                    form.MoveFocusByTab((keyData & Keys.Shift) != 0);
            }

            protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
                => ForwardTab(keyData) || base.ProcessCmdKey(ref msg, keyData);

            protected override bool ProcessDialogKey(Keys keyData)
                => ForwardTab(keyData) || base.ProcessDialogKey(keyData);
        }

        private readonly TabTextBox input = new();
        private string sourcePlaceholder="";
        internal void RefreshLanguage()=>input.PlaceholderText=UiLanguage.T(sourcePlaceholder);
        private Font? inputFont;
        private float textPixels;
        private IntPtr fabricBrush;
        protected override bool ShowFocusCues => false;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal RectangleF SceneBounds { get; set; } = new(560, 330, 480, 64);

        internal event EventHandler? ValueChanged;
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal string Value { get => input.Text; set => input.Text = value; }
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal bool IsReadOnly
        {
            get=>input.ReadOnly;
            set
            {
                input.ReadOnly=value;
                input.Cursor=Cursor=value?Cursors.Default:Cursors.IBeam;
                input.BackColor=value?LockedFill:sectionStyle?SectionEditFill:JerseyFieldDrawing.FallbackFill;
                input.ForeColor=value?Color.FromArgb(177,196,211):sectionStyle?Color.FromArgb(239,249,255):JerseyFieldDrawing.Ink;
                ClearFabricBrush();Invalidate(true);
            }
        }
        private static readonly Color LockedFill=Color.FromArgb(37,54,70);
        private static readonly Color SectionEditFill=Color.FromArgb(25,65,91);
        private bool sectionStyle;
        internal void EnableSectionStyle()
        {
            sectionStyle=true;IsReadOnly=input.ReadOnly;
        }
        internal void FocusInput() => input.Focus();

        internal void EnableRussianPhoneFormat()
        {
            bool formatting=false;
            input.ImeMode=ImeMode.Disable;
            input.KeyPress+=(_,e)=>
            {
                if(!char.IsControl(e.KeyChar)&&!char.IsAsciiDigit(e.KeyChar)&&e.KeyChar!='+')e.Handled=true;
            };
            input.KeyDown+=(_,e)=>
            {
                int caret=input.SelectionStart;
                if(input.SelectionLength!=0)return;
                // Deleting across an automatic separator must also delete a digit.
                if(e.KeyCode==Keys.Back&&caret>1&&input.Text[caret-1]==' ')
                {input.Select(caret-2,2);}
                else if(e.KeyCode==Keys.Delete&&caret+1<input.TextLength&&input.Text[caret]==' ')
                {input.Select(caret,2);}
            };
            input.TextChanged+=(_,_) =>
            {
                if(formatting)return;
                string old=input.Text,formatted=PhoneNumberRules.FormatRussianPartial(old);
                if(old==formatted)return;
                int digitCount=old.Take(input.SelectionStart).Count(char.IsAsciiDigit);
                formatting=true;
                try
                {
                    input.Text=formatted;
                    int caret=0,seen=0;
                    while(caret<formatted.Length&&seen<digitCount)
                    {if(char.IsAsciiDigit(formatted[caret]))seen++;caret++;}
                    input.SelectionStart=digitCount==0&&formatted.StartsWith("+",StringComparison.Ordinal)?1:caret;
                    input.SelectionLength=0;
                }
                finally{formatting=false;}
            };
        }

        internal CapsuleInput(string name, string placeholder, bool password = false, int maxLength = 64)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            // Tab проходит сразу к вложенному TextBox, не останавливаясь
            // на рамке UserControl. Излишние элементы слева не появляются.
            TabStop = false;
            Cursor = Cursors.IBeam;
            AccessibleName = name;
            input.BorderStyle = BorderStyle.None;
            input.TextAlign = HorizontalAlignment.Center;
            input.BackColor = JerseyFieldDrawing.FallbackFill;
            input.ForeColor = JerseyFieldDrawing.Ink;
            input.UseSystemPasswordChar = password;
            input.MaxLength = maxLength;
            input.AccessibleName = name;
            input.TabIndex = 0;
            input.TabStop = true;
            input.AcceptsTab = false;
            if (password) input.ImeMode = ImeMode.Disable;
            // Единственный визуальный элемент для ввода — настоящий
            // TextBox. Нативная подсказка заменяет перекрывающий Label,
            // который давал посторонние фрагменты по краям поля.
            sourcePlaceholder=placeholder;RefreshLanguage();
            input.Enter += (_, _) => Invalidate();
            input.Leave += (_, _) => Invalidate();
            input.TextChanged += (_, _) =>
            {
                input.Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            };
            Controls.Add(input);
            SetScale(1);
        }

        internal void SetScale(float scale)
        {
            float pixels = Math.Max(12, 22 * scale);
            if (Math.Abs(textPixels - pixels) < 0.05f) return;
            textPixels = pixels;
            Font? oldInput = inputFont;
            inputFont = new Font(RinkTypography.FamilyName, pixels, FontStyle.Regular, GraphicsUnit.Pixel);
            input.Font = inputFont;
            oldInput?.Dispose();
            LayoutInput();
        }

        private void LayoutInput()
        {
            if (Width < 3 || Height < 3) return;
            ClearFabricBrush();
            int inset = Math.Max(12, sectionStyle?Height/2:Height/3);
            int textHeight = Math.Min(Height - 8, input.PreferredHeight);
            input.Bounds = new Rectangle(inset, (Height - textHeight) / 2,
                Math.Max(1, Width - inset * 2), Math.Max(1, textHeight));
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutInput(); }
        protected override void OnLocationChanged(EventArgs e) { ClearFabricBrush(); base.OnLocationChanged(e); }
        protected override void OnParentChanged(EventArgs e) { ClearFabricBrush(); base.OnParentChanged(e); }
        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            // Tab попадает внутрь CapsuleInput к настоящему TextBox;
            // каретка и ввод не теряются за оболочкой UserControl.
            if (!input.Focused && input.CanFocus) input.Focus();
        }
        protected override bool ProcessDialogKey(Keys keyData)
        {
            // Вложенный TextBox — самостоятельное окно Win32.
            // Явно передаём Tab / Shift+Tab форме, иначе UserControl
            // способен завершить обход раньше остальных полей.
            if ((keyData & Keys.KeyCode) == Keys.Tab &&
                (keyData & ~(Keys.KeyCode | Keys.Shift)) == Keys.None &&
                Parent is Form1 form &&
                form.MoveFocusByTab((keyData & Keys.Shift) != 0))
                return true;
            return base.ProcessDialogKey(keyData);
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); input.Focus(); }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (Parent is Form1 form) form.PaintScene(e.Graphics, Bounds);
            else e.Graphics.Clear(JerseyFieldDrawing.FallbackFill);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            OnPaintBackground(e);
            base.OnPaint(e);
            if((sectionStyle||input.ReadOnly)&&Width>30&&Height>12)
            {
                var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
                using var path=JerseyDrawing.Capsule(new RectangleF(1,1,Width-2,Height-2));
                using var fill=new SolidBrush(input.ReadOnly?LockedFill:SectionEditFill);
                using var edge=new Pen(input.ReadOnly?Color.FromArgb(94,117,136):
                    input.Focused?Color.FromArgb(139,216,255):Color.FromArgb(90,165,207),input.Focused&&!input.ReadOnly?2f:1.2f){LineJoin=LineJoin.Round};
                g.FillPath(fill,path);g.DrawPath(edge,path);
                if(!input.ReadOnly)return;
                float unit=Math.Clamp(Height*.12f,3,7),x=Height*.29f,y=Height*.5f;
                using var lockPen=new Pen(Color.FromArgb(177,196,211),Math.Max(1.2f,unit*.23f)){StartCap=LineCap.Round,EndCap=LineCap.Round};
                g.DrawArc(lockPen,x-unit*.65f,y-unit*1.5f,unit*1.3f,unit*1.7f,180,180);
                g.DrawRectangle(lockPen,x-unit,y-unit*.4f,unit*2,unit*1.5f);
                return;
            }
            if (input.Focused && Width > 12 && Height > 8)
            {
                // Tab-фокус виден по тонкому индикатору СНИЗУ.
                // Левых скобок и дополнительных элементов внутри поля нет.
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using Pen indicator = new(Color.FromArgb(215, 72, 166, 216),
                    Math.Max(1.5f, Height * .032f))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                e.Graphics.DrawLine(indicator, Width * .29f, Height - 3,
                    Width * .71f, Height - 3);
            }
        }

        // Стандартный EDIT сохраняет каретку, выделение, Tab, IME и маскировку пароля.
        // Его фон — точный фрагмент сцены, а обычные символы рисуются поверх ткани.
        protected override void WndProc(ref Message m)
        {
            const int WmCtlColorEdit = 0x0133, WmCtlColorStatic = 0x0138;
            if ((m.Msg == WmCtlColorEdit || m.Msg == WmCtlColorStatic) &&
                input.IsHandleCreated && m.LParam == input.Handle)
            {
                EnsureFabricBrush();
                if (fabricBrush != IntPtr.Zero)
                {
                    SetTextColor(m.WParam, ColorTranslator.ToWin32(input.ForeColor));
                    SetBkMode(m.WParam, 1); // TRANSPARENT: без одноцветных прямоугольников под буквами.
                    SetBrushOrgEx(m.WParam, 0, 0, IntPtr.Zero);
                    m.Result = fabricBrush;
                    return;
                }
            }
            base.WndProc(ref m);
        }

        private void EnsureFabricBrush()
        {
            if (fabricBrush != IntPtr.Zero || Parent is not Form1 form || input.Width < 1 || input.Height < 1) return;
            using Bitmap background = new(input.Width, input.Height, PixelFormat.Format32bppPArgb);
            background.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(background))
            {
                if(input.ReadOnly||sectionStyle)g.Clear(input.ReadOnly?LockedFill:SectionEditFill);
                else form.PaintScene(g, new Rectangle(Left + input.Left, Top + input.Top, input.Width, input.Height));
            }
            IntPtr bitmap = background.GetHbitmap();
            try { fabricBrush = CreatePatternBrush(bitmap); }
            finally { DeleteObject(bitmap); }
        }

        private void ClearFabricBrush()
        {
            if (fabricBrush == IntPtr.Zero) return;
            DeleteObject(fabricBrush); fabricBrush = IntPtr.Zero;
            input.Invalidate();
        }

        internal void RefreshFabric() { ClearFabricBrush(); Invalidate(true); }

        protected override void OnHandleDestroyed(EventArgs e) { ClearFabricBrush(); base.OnHandleDestroyed(e); }

        [DllImport("gdi32.dll")] private static extern IntPtr CreatePatternBrush(IntPtr bitmap);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr value);
        [DllImport("gdi32.dll")] private static extern int SetBkMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] private static extern int SetTextColor(IntPtr dc, int color);
        [DllImport("gdi32.dll")] private static extern bool SetBrushOrgEx(IntPtr dc, int x, int y, IntPtr previous);

        protected override void Dispose(bool disposing)
        {
            if (disposing) { ClearFabricBrush(); inputFont?.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
