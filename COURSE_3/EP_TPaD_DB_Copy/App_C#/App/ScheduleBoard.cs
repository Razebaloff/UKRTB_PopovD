using System.Drawing.Drawing2D;
using System.Globalization;
using System.Drawing.Imaging;
using System.ComponentModel;

namespace LP_PopovD_App
{
    internal sealed class ScheduleBoard : Control
    {
        private const float LogicalWidth = 1600, LogicalHeight = 900;
        private const float TableLeft = 48, DaysLeft = 188;
        private const float DayHeaderTop = 202, RowTop = 274, RowHeight = 44;
        private const float TableWidth = 1498;
        private static readonly RectangleF PreviousWeek = new(1360, 151, 72, 40);
        private static readonly RectangleF NextWeek = new(1450, 151, 72, 40);
        private static readonly RectangleF TodayButton = new(920, 151, 110, 40);
        private static readonly RectangleF[] ZoneChoices =
            { new(770, 800, 126, 45), new(906, 800, 126, 45), new(1042, 800, 156, 45) };
        private static readonly RectangleF BookButton = new(1220, 795, 326, 55);
        private readonly CultureInfo russian = CultureInfo.GetCultureInfo("ru-RU");
        private readonly HockeyRepository bookings = new();
        internal string? Login { get; set; }
        internal void ResetSession()
        {
            requestVersion++;Login=null;SuggestedTenant="";
            rows=Array.Empty<TrainingBooking>();occupancy.Clear();
            hasLoaded=false;loadedLogin=requestedLogin=null;pendingReload=null;
            message=dataError="";BookingEnabled=false;ContentChanged();
        }
        private static DateTime CentreNow => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Ekaterinburg Standard Time");
        private readonly ToolTip tip = new();
        private IReadOnlyList<TrainingBooking> rows = Array.Empty<TrainingBooking>();
        private DateTime monday = TrainingSchedule.MondayOf(CentreNow.Date);
        private int selectedDay = ((int)CentreNow.Date.DayOfWeek + 6) % 7, selectedSlot, selectedZones = 1;
        private PointF hover = new(-1, -1);
        private string message = "", dataError = "";
        private Bitmap? contentCache, footerCache;
        internal event Action<Graphics>? OverlayPaint;
        private bool contentDirty = true, bookingEnabled,showHistory;
        private DateTime viewNow=CentreNow;
        private int[] visibleDays=Enumerable.Range(0,7).ToArray();
        private int[] visibleSlots=Enumerable.Range(0,TrainingSchedule.Slots.Count).ToArray();
        private float DayWidth=>1358f/Math.Max(1,visibleDays.Length);
        private bool HasSelection=>visibleDays.Contains(selectedDay)&&visibleSlots.Contains(selectedSlot)&&
            (showHistory||TrainingSchedule.IsFuture(SelectedDate,selectedSlot,viewNow));
        private bool CanPrevious=>showHistory||monday>TrainingSchedule.FirstFutureWeek(viewNow);

        internal void OpenSchedule(bool showHistory)
        {
            this.showHistory=showHistory;
            viewNow=CentreNow;lastMinute=viewNow.Ticks/TimeSpan.TicksPerMinute;
            monday=showHistory?TrainingSchedule.MondayOf(viewNow):TrainingSchedule.FirstFutureWeek(viewNow);
            selectedDay=monday==TrainingSchedule.MondayOf(viewNow)?((int)viewNow.DayOfWeek+6)%7:0;
            selectedSlot=0;message="";hover=new(-1,-1);tip.SetToolTip(this,"");
            RebuildView();ContentChanged();
        }

        private void RebuildView()
        {
            if(!showHistory&&monday<TrainingSchedule.FirstFutureWeek(viewNow))monday=TrainingSchedule.FirstFutureWeek(viewNow);
            visibleDays=TrainingSchedule.VisibleDays(monday,viewNow,showHistory);
            visibleSlots=TrainingSchedule.VisibleSlots(monday,viewNow,showHistory);
            if(!visibleDays.Contains(selectedDay))selectedDay=visibleDays.FirstOrDefault();
            if(!visibleSlots.Contains(selectedSlot)||(!showHistory&&!TrainingSchedule.IsFuture(SelectedDate,selectedSlot,viewNow)))
                selectedSlot=visibleSlots.FirstOrDefault(slot=>showHistory||TrainingSchedule.IsFuture(SelectedDate,slot,viewNow));
        }

        private void MoveWeek(int direction)
        {
            viewNow=CentreNow;
            RebuildView();
            if(direction<0&&!CanPrevious)return;
            monday=monday.AddDays(direction*7);
            selectedDay=0;selectedSlot=0;RebuildView();
        }
        private long lastMinute = CentreNow.Ticks / TimeSpan.TicksPerMinute;
        private long requestVersion;
        private readonly SemaphoreSlim reloadGate=new(1,1);
        private bool bookingBusy;
        private Task? pendingReload;
        private DateTime requestedWeek,loadedWeek;
        private string? requestedLogin,loadedLogin;
        private bool hasLoaded;
        private readonly Dictionary<(DateTime,int,int),TrainingBooking> occupancy=new();
        internal void RefreshTime()
        {
            DateTime now=CentreNow;
            long minute = now.Ticks / TimeSpan.TicksPerMinute;
            if (minute == lastMinute) return;
            lastMinute = minute;viewNow=now;
            RebuildView();
            if (Visible) Reload();
            ContentChanged();
        }
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal bool BookingEnabled
        {
            get => bookingEnabled;
            set
            {
                if (bookingEnabled == value) return;
                bookingEnabled = value;
                selectedZones = value ? 1 : 3;
                message = "";
                AccessibleName = value ? "Расписание двух зон. Стрелки выбирают день и время, пробел переключает зоны, Enter открывает бронь."
                    : "Просмотр расписания двух зон. Стрелки выбирают день и время. Бронирование недоступно.";
                ContentChanged();
            }
        }
        internal string SuggestedTenant = "";
        private DateTime SelectedDate => monday.AddDays(selectedDay);

        internal ScheduleBoard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.Opaque | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
            selectedZones = 3;
            AccessibleName = "Просмотр расписания двух зон. Стрелки выбирают день и время. Бронирование недоступно.";
            AccessibleRole = AccessibleRole.Client;
        }

        internal void Reload()=>_=ReloadAsync();
        internal Task ReloadAsync()
        {
            DateTime week=monday;string? session=Login;
            if(pendingReload is {IsCompleted:false} && requestedWeek==week&&requestedLogin==session)return pendingReload;
            requestedWeek=week;requestedLogin=session;
            long version=++requestVersion;
            if(!hasLoaded||loadedWeek!=week||loadedLogin!=session)
            {
                rows=Array.Empty<TrainingBooking>();occupancy.Clear();
                dataError="Загрузка расписания…";ContentChanged();
            }
            return pendingReload=LoadAsync(week,session,version);
        }
        private async Task LoadAsync(DateTime week,string? session,long version)
        {
            await reloadGate.WaitAsync();
            try
            {
                if(IsDisposed||Disposing||version!=requestVersion||week!=monday||session!=Login)return;
                var next=await Task.Run(()=>bookings.Schedule(week,session));
                if(IsDisposed||Disposing||version!=requestVersion||week!=monday||session!=Login)return;
                bool changed=dataError.Length>0||!rows.SequenceEqual(next);
                rows=next;dataError="";loadedWeek=week;loadedLogin=session;hasLoaded=true;
                if(changed)
                {
                    occupancy.Clear();
                    foreach(var row in rows)for(int z=1;z<=2;z++)if((row.Zones&z)!=0)
                        occupancy.TryAdd((row.Date,row.Slot,z),row);
                    ContentChanged();
                }
            }
            catch(Exception error)
            {
                if(IsDisposed||Disposing||version!=requestVersion||week!=monday||session!=Login)return;
                rows=Array.Empty<TrainingBooking>();occupancy.Clear();hasLoaded=false;
                dataError=HockeyRepository.Error(error);ContentChanged();
            }
            finally{reloadGate.Release();}
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) Reload();
        }

        internal static void DrawBackdrop(Graphics g, Size size)
        {
            if (size.Width < 1 || size.Height < 1) return;
            GraphicsState saved = g.Save();
            using LinearGradientBrush background = new(new Rectangle(Point.Empty, size),
                Color.FromArgb(9, 30, 54), Color.FromArgb(4, 14, 30), 85f);
            g.FillRectangle(background, new Rectangle(Point.Empty, size));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using SolidBrush upper = new(Color.FromArgb(18, 97, 166, 214));
            using SolidBrush lower = new(Color.FromArgb(9, 83, 160, 205));
            g.FillEllipse(upper, -size.Width * .2f, -size.Height * .62f, size.Width * 1.25f, size.Height * .93f);
            g.FillEllipse(lower, size.Width * .45f, size.Height * .61f, size.Width * .88f, size.Height * .66f);
            g.Restore(saved);
        }

        private static GraphicsPath Rounded(RectangleF r, float radius = 8)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            GraphicsPath path = new();
            path.AddArc(r.Left, r.Top, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void Label(Graphics g, string text, Font font, Brush ink, RectangleF r,
            StringAlignment alignment = StringAlignment.Center)
        {
            using StringFormat format = new() { Alignment = alignment, LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            g.DrawString(text, font, ink, r, format);
        }

        private TrainingBooking? At(DateTime date, int slot, int zone) =>
            dataError.Length > 0 ? null : occupancy.GetValueOrDefault((date.Date,slot,zone));
        private bool Started(DateTime date, int slot) =>
            !TrainingSchedule.IsFuture(date,slot,CentreNow);
        private bool Available(int zones) => bookingEnabled && HasSelection && dataError.Length == 0 && !Started(SelectedDate, selectedSlot) &&
            ((zones&1)==0||At(SelectedDate,selectedSlot,1)==null)&&((zones&2)==0||At(SelectedDate,selectedSlot,2)==null);
        private TrainingBooking? SelectedBooking
        {
            get
            {
                if(!HasSelection||Started(SelectedDate,selectedSlot))return null;
                if (selectedZones != 3) return At(SelectedDate, selectedSlot, selectedZones);
                TrainingBooking? first = At(SelectedDate, selectedSlot, 1);
                return first != null && At(SelectedDate, selectedSlot, 2)?.Id == first.Id ? first : null;
            }
        }

        private TrainingBooking? SelectedOwnBooking => SelectedBooking is { IsOwn: true } own ? own : null;

        private string OccupancySummary()
        {
            if (dataError.Length > 0) return "Данные о бронировании недоступны.";
            if(!HasSelection)return "Нет доступных будущих сеансов.";
            if(Started(SelectedDate,selectedSlot))
                return TrainingSchedule.Status(SelectedDate,selectedSlot,viewNow,false)=="ПРОШЛО"?"Сеанс завершён.":"Сеанс уже начался.";
            TrainingBooking? first = At(SelectedDate, selectedSlot, 1), second = At(SelectedDate, selectedSlot, 2);
            if (!bookingEnabled)
                return "Зона 1: " + (first == null ? "свободна" : "бронь") +
                    "   ·   Зона 2: " + (second == null ? "свободна" : "бронь");
            if (first != null && first.Id == second?.Id) return "Обе зоны: " + first.Tenant;
            return "Зона 1: " + (first?.Tenant ?? "свободна") + "   ·   Зона 2: " + (second?.Tenant ?? "свободна");
        }

        private void SelectionChanged()
        {
            // При выборе ячейки меняются только рамки и нижняя панель.
            // Кэш полной таблицы высокого разрешения не перестраивается.
            footerCache?.Dispose();
            footerCache = null;
            Invalidate();
        }

        private void ContentChanged() { contentDirty = true; SelectionChanged(); }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            contentCache?.Dispose(); contentCache = null;
            footerCache?.Dispose(); footerCache = null;
            contentDirty = true;
        }

        // Фон уже входит в непрозрачный кэш: не рисуем его второй раз.
        protected override void OnPaintBackground(PaintEventArgs e) { }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 40 || Height < 30) return;
            if (contentCache == null || contentDirty)
            {
                float samples = Math.Max(1, Math.Min(2, Math.Min(5120f / Width, 2880f / Height)));
                Size highSize = new((int)Math.Ceiling(Width * samples), (int)Math.Ceiling(Height * samples));
                using Bitmap high = new(highSize.Width, highSize.Height, PixelFormat.Format32bppPArgb);
                high.SetResolution(96, 96);
                using (Graphics detail = Graphics.FromImage(high)) DrawContents(detail, highSize);
                Bitmap ready = new(Width, Height, PixelFormat.Format32bppPArgb);
                ready.SetResolution(96, 96);
                using (Graphics output = Graphics.FromImage(ready))
                {
                    output.CompositingMode = CompositingMode.SourceCopy;
                    output.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    output.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    output.DrawImage(high, ClientRectangle, 0, 0, high.Width, high.Height, GraphicsUnit.Pixel);
                }
                contentCache?.Dispose(); contentCache = ready;
                contentDirty = false;
            }
            Rectangle clip = Rectangle.Intersect(ClientRectangle, e.ClipRectangle);
            if (clip.Width > 0 && clip.Height > 0)
            {
                e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.None;
                e.Graphics.DrawImage(contentCache, clip, clip, GraphicsUnit.Pixel);
            }
            DrawSelection(e.Graphics, clip);
            DrawHover(e.Graphics);
            OverlayPaint?.Invoke(e.Graphics);
        }

        private void DrawContents(Graphics g, Size renderSize)
        {
            DrawBackdrop(g, renderSize);
            GraphicsState saved = g.Save();
            try
            {
                g.ScaleTransform(renderSize.Width / LogicalWidth, renderSize.Height / LogicalHeight);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                using Font title = new(RinkTypography.FamilyName, 38, FontStyle.Bold, GraphicsUnit.Pixel);
                using Font medium = new(RinkTypography.FamilyName, 20, FontStyle.Bold, GraphicsUnit.Pixel);
                using Font normal = new(RinkTypography.FamilyName, 16, FontStyle.Regular, GraphicsUnit.Pixel);
                using Font small = new(RinkTypography.FamilyName, 13, FontStyle.Bold, GraphicsUnit.Pixel);
                using SolidBrush white = new(Color.FromArgb(244, 251, 255));
                using SolidBrush pale = new(Color.FromArgb(176, 214, 235));
                using SolidBrush muted = new(Color.FromArgb(119, 161, 186));
                using SolidBrush freeInk = new(Color.FromArgb(133, 237, 211));
                using SolidBrush busyInk = new(Color.FromArgb(255, 180, 174));
                using SolidBrush rowFill = new(Color.FromArgb(29, 70, 112, 147));
                using Pen grid = new(Color.FromArgb(42, 143, 190, 218), 1);

                Label(g, bookingEnabled ? "РАСПИСАНИЕ И АРЕНДА" : "РАСПИСАНИЕ ЗАНЯТИЙ", title, white, new(252, 38, 970, 61), StringAlignment.Near);
                Label(g, "ДВЕ ТРЕНИРОВОЧНЫЕ ЗОНЫ НА ВЫБОР  ·  СЕАНСЫ ПО 60 МИНУТ", normal, pale,
                    new(254, 105, 900, 30), StringAlignment.Near);
                Label(g, "● СВОБОДНО", small, freeInk, new(52, 151, 160, 40), StringAlignment.Near);
                Label(g, "● БРОНЬ", small, busyInk, new(227, 151, 140, 40), StringAlignment.Near);
                Label(g, "Выберите ячейку зоны", normal, pale, new(397, 151, 460, 40), StringAlignment.Near);
                ActionButton(g, TodayButton, "СЕГОДНЯ", normal, pale, false);
                Label(g, $"{monday.AddDays(visibleDays.FirstOrDefault()):dd.MM} — {monday.AddDays(6):dd.MM.yyyy}", medium, white, new(1044, 151, 302, 40));
                ActionButton(g, PreviousWeek, "‹", medium, CanPrevious?white:muted, false);
                ActionButton(g, NextWeek, "›", medium, white, false);

                using SolidBrush header = new(Color.FromArgb(100, 34, 91, 129));
                g.FillRectangle(header, TableLeft, DayHeaderTop, TableWidth, RowTop - DayHeaderTop);
                Label(g, "ВРЕМЯ", medium, white, new(TableLeft, DayHeaderTop, DaysLeft - TableLeft, 72));
                for (int column=0;column<visibleDays.Length;column++)
                {
                    float x = DaysLeft + column * DayWidth;
                    DateTime date = monday.AddDays(visibleDays[column]);
                    Label(g, date.ToString("ddd", russian).ToUpper(russian) + $"  {date:dd.MM}", medium,
                        date == CentreNow.Date ? freeInk : white, new(x, DayHeaderTop, DayWidth, 42));
                    Label(g, "ЗОНА 1", small, pale, new(x, DayHeaderTop + 42, DayWidth / 2, 28));
                    Label(g, "ЗОНА 2", small, pale, new(x + DayWidth / 2, DayHeaderTop + 42, DayWidth / 2, 28));
                }
                for(int row=0;row<visibleSlots.Length;row++)
                {
                    int slot=visibleSlots[row];
                    float y=RowTop+row*RowHeight;
                    if(row%2==0)g.FillRectangle(rowFill,TableLeft,y,TableWidth,RowHeight);
                    Label(g,TrainingSchedule.Slots[slot].Label,normal,white,new(TableLeft,y,DaysLeft-TableLeft,RowHeight));
                    for(int column=0;column<visibleDays.Length;column++)
                    {
                        DateTime date=monday.AddDays(visibleDays[column]);
                        // Keep the grid aligned for later days, but never render a
                        // selectable session in the elapsed part of today's column.
                        if(!showHistory&&!TrainingSchedule.IsFuture(date,slot,viewNow))continue;
                        for(int zone=0;zone<2;zone++)
                        {
                            RectangleF cell=new(DaysLeft+column*DayWidth+zone*DayWidth/2+4,
                                y+5,DayWidth/2-8,RowHeight-10);
                            TrainingBooking? booking=At(date,slot,1<<zone);
                            string status=TrainingSchedule.Status(date,slot,viewNow,booking!=null);
                            if(dataError.Length>0&&status is not ("ПРОШЛО" or "ИДЁТ"))status="ОШИБКА";
                            bool past=status is "ПРОШЛО" or "ИДЁТ";
                            using GraphicsPath pill=Rounded(cell,6);
                            using SolidBrush fill=new(past||dataError.Length>0?Color.FromArgb(28,90,113,135):
                                booking!=null?Color.FromArgb(74,132,57,70):Color.FromArgb(38,41,156,145));
                            g.FillPath(fill,pill);
                            Label(g,status,small,past||dataError.Length>0?muted:booking!=null?busyInk:freeInk,cell);
                        }
                    }
                    g.DrawLine(grid,TableLeft,y+RowHeight,TableLeft+TableWidth,y+RowHeight);
                }
                for(int column=0;column<=visibleDays.Length;column++)
                    g.DrawLine(grid,DaysLeft+column*DayWidth,DayHeaderTop,
                        DaysLeft+column*DayWidth,RowTop+visibleSlots.Length*RowHeight);


            }
            finally { g.Restore(saved); }
        }


        // Выделение зон не требует заново сглаживать всю таблицу.
        private void DrawSelection(Graphics g, Rectangle clip)
        {
            GraphicsState state = g.Save();
            try
            {
                g.ScaleTransform(Width / LogicalWidth, Height / LogicalHeight);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using Pen accent = new(Color.FromArgb(215, 126, 218, 255), Focused ? 2.1f : 1.35f);
                int column=Array.IndexOf(visibleDays,selectedDay),row=Array.IndexOf(visibleSlots,selectedSlot);
                if(HasSelection&&column>=0&&row>=0)
                {
                using GraphicsPath day = Rounded(new RectangleF(
                    DaysLeft + column * DayWidth + 3, DayHeaderTop + 2,
                    DayWidth - 6, RowTop - DayHeaderTop - 4), 7);
                g.DrawPath(accent, day);
                for (int zone = 0; zone < 2; zone++)
                {
                    if ((selectedZones & (1 << zone)) == 0) continue;
                    RectangleF cell = new(DaysLeft + column * DayWidth +
                        zone * DayWidth / 2 + 4, RowTop + row * RowHeight + 5,
                        DayWidth / 2 - 8, RowHeight - 10);
                    using GraphicsPath pill = Rounded(cell, 6);
                    g.DrawPath(accent, pill);
                }
                }
            }
            finally { g.Restore(state); }
            int top = Math.Clamp((int)MathF.Floor(773f * Height / LogicalHeight), 0, Height);
            Rectangle footerArea = new(0, top, Width, Height - top);
            if (footerArea.Width == 0 || footerArea.Height == 0 || !clip.IntersectsWith(footerArea)) return;
            footerCache ??= CreateFooterCache(footerArea);
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.None;
            g.DrawImage(footerCache, footerArea, 0, 0, footerCache.Width,
                footerCache.Height, GraphicsUnit.Pixel);
        }

        private Bitmap CreateFooterCache(Rectangle bounds)
        {
            float samples = Math.Max(1f, Math.Min(2f,
                Math.Min(5120f / Math.Max(1, Width), 2880f / Math.Max(1, Height))));
            int highWidth = Math.Max(1, (int)MathF.Ceiling(bounds.Width * samples));
            int highHeight = Math.Max(1, (int)MathF.Ceiling(bounds.Height * samples));
            using Bitmap high = new(highWidth, highHeight, PixelFormat.Format32bppPArgb);
            high.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(high))
            {
                float sx = highWidth / LogicalWidth;
                float sy = highHeight * Height / (bounds.Height * LogicalHeight);
                using Matrix transform = new(sx, 0, 0, sy, 0, -bounds.Top * highHeight / (float)bounds.Height);
                g.Transform = transform;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                DrawFooterContents(g);
            }
            Bitmap result = new(bounds.Width, bounds.Height, PixelFormat.Format32bppPArgb);
            result.SetResolution(96, 96);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(high, new Rectangle(Point.Empty, result.Size),
                    0, 0, highWidth, highHeight, GraphicsUnit.Pixel);
            }
            return result;
        }

        private void DrawFooterContents(Graphics g)
        {
            using Font medium = new(RinkTypography.FamilyName, 20, FontStyle.Bold, GraphicsUnit.Pixel);
            using Font normal = new(RinkTypography.FamilyName, 16, FontStyle.Regular, GraphicsUnit.Pixel);
            using Font small = new(RinkTypography.FamilyName, 13, FontStyle.Bold, GraphicsUnit.Pixel);
            using SolidBrush white = new(Color.FromArgb(244, 251, 255));
            using SolidBrush pale = new(Color.FromArgb(176, 214, 235));
            using SolidBrush muted = new(Color.FromArgb(119, 161, 186));
            using SolidBrush busyInk = new(Color.FromArgb(255, 180, 174));
                Label(g, SelectedDate.ToString("dddd, dd MMMM", russian).ToUpper(russian) +
                    "  ·  " + TrainingSchedule.Slots[selectedSlot].Label, medium, white,
                    new(52, 778, bookingEnabled ? 700 : 1490, 34), StringAlignment.Near);
                Label(g, OccupancySummary(), normal, pale, new(52, 817, bookingEnabled ? 700 : 1490, 36), StringAlignment.Near);
                if (bookingEnabled)
                {
                    for (int i = 0; i < ZoneChoices.Length; i++)
                        ActionButton(g, ZoneChoices[i], i == 2 ? "ОБЕ ЗОНЫ" : $"ЗОНА {i + 1}", small,
                            selectedZones == i + 1 ? white : pale, selectedZones == i + 1);
                    bool available = Available(selectedZones);
                    ActionButton(g, BookButton, available ? "ЗАБРОНИРОВАТЬ" : SelectedOwnBooking != null ? "МОЯ БРОНЬ" : "НЕДОСТУПНО",
                        medium, available || SelectedOwnBooking != null ? white : muted, false, available);
                }
                Label(g, dataError.Length > 0 ? dataError : message.Length > 0 ? message :
                    bookingEnabled ? "ЗАКАЗЫ СОХРАНЯЮТСЯ В БАЗЕ ДАННЫХ." :
                    "",
                    normal, dataError.Length > 0 ? busyInk : pale, new(52, 861, 1490, 27), StringAlignment.Near);
        }

        private static void ActionButton(Graphics g, RectangleF r, string text, Font font, Brush ink,
            bool highlighted, bool primary = false)
        {
            using GraphicsPath shape = Rounded(r, 10);
            using SolidBrush fill = new(primary ? Color.FromArgb(highlighted ? 235 : 205, 28, 118, 153)
                : Color.FromArgb(highlighted ? 140 : 68, 59, 132, 177));
            using Pen edge = new(Color.FromArgb(highlighted ? 200 : 80, 132, 201, 235), 1.2f);
            g.FillPath(fill, shape);
            g.DrawPath(edge, shape);
            Label(g, text, font, ink, r);
        }

        private PointF Logical(Point point) => new(point.X * LogicalWidth / Math.Max(1, Width), point.Y * LogicalHeight / Math.Max(1, Height));
        private bool CellAt(PointF p, out int day, out int slot, out int zone)
        {
            day = slot = zone = 0;
            if(p.X<DaysLeft||p.X>=DaysLeft+DayWidth*visibleDays.Length||p.Y<RowTop||
                p.Y>=RowTop+RowHeight*visibleSlots.Length)return false;
            int column=(int)((p.X-DaysLeft)/DayWidth),row=(int)((p.Y-RowTop)/RowHeight);
            if(column>=visibleDays.Length||row>=visibleSlots.Length)return false;
            day=visibleDays[column];slot=visibleSlots[row];
            zone=(p.X-DaysLeft-column*DayWidth)<DayWidth/2?1:2;
            return showHistory||TrainingSchedule.IsFuture(monday.AddDays(day),slot,CentreNow);
        }

        private async void ActivateBooking()
        {
            if(!bookingEnabled||bookingBusy||Login==null||!HasSelection||Started(SelectedDate,selectedSlot))return;
            bookingBusy=true;
            string session=Login;DateTime date=SelectedDate;int slot=selectedSlot,zones=selectedZones;
            try
            {
            await ReloadAsync();
            if(IsDisposed||Disposing||!bookingEnabled||Login!=session||date!=SelectedDate||slot!=selectedSlot||zones!=selectedZones||dataError.Length>0)return;
            if (SelectedOwnBooking is { } own)
            {
                try
                {
                    var snapshot=await Task.Run(()=>bookings.OrderSnapshot(session,true));
                    if(IsDisposed||Disposing||Login!=session)return;
                    using var orders=new OrdersForm(session,userOnly:true,selectedOrder:own.Id,initialSnapshot:snapshot);
                    orders.ShowDialog(FindForm());
                }
                catch(Exception error){message=HockeyRepository.Error(error);}
                Reload(); SelectionChanged(); return;
            }
            if (!Available(selectedZones)) {message="Выбранное время или зона недоступны. Выберите свободный будущий сеанс.";SelectionChanged();return;}
            try
            {
                var actor=await Task.Run(()=>bookings.Actor(session));
                if(IsDisposed||Disposing||Login!=session||date!=SelectedDate||slot!=selectedSlot||zones!=selectedZones)return;
                if (actor.Last.Length == 0 || actor.First.Length == 0)
                {
                    if(actor.Role=="user")
                    {
                        using var profile=new UserProfileForm(session,initialActor:actor);
                        if(profile.ShowDialog(FindForm())!=DialogResult.OK)return;
                    }
                    else
                    {
                        using var profile=new OrdersForm(Login);
                        profile.ShowDialog(FindForm());
                    }
                    actor=await Task.Run(()=>bookings.Actor(session));
                    if(actor.Last.Length==0||actor.First.Length==0)return;
                }
                string tenant = actor.Role=="user" && (string.IsNullOrWhiteSpace(SuggestedTenant)||SuggestedTenant==Login) ? (actor.Last+" "+actor.First).Trim() : SuggestedTenant;
                decimal quote=await Task.Run(()=>bookings.Quote(zones));
                if(IsDisposed||Disposing||Login!=session||date!=SelectedDate||slot!=selectedSlot||zones!=selectedZones)return;
                using TrainingBookingDialog dialog = new(date, TrainingSchedule.Slots[slot], zones, tenant, quote);
                if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
                string bookedTenant=dialog.Tenant;
                await Task.Run(()=>bookings.Book(session,date,slot,zones,bookedTenant));
                if(IsDisposed||Disposing||Login!=session)return;
                SuggestedTenant = dialog.Tenant;
                message = "Заказ создан. Ожидайте подтверждения менеджером.";
            }
            catch (Exception error) { message = HockeyRepository.Error(error); }
            await ReloadAsync();
            if(!IsDisposed&&!Disposing)SelectionChanged();
            }
            catch(Exception error){if(!IsDisposed&&!Disposing){message=HockeyRepository.Error(error);SelectionChanged();}}
            finally{bookingBusy=false;}
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            PointF p = Logical(e.Location);
            DateTime oldMonday = monday;
            int oldDay = selectedDay, oldSlot = selectedSlot, oldZones = selectedZones;
            string oldMessage = message;
            message = "";
            if (PreviousWeek.Contains(p)) MoveWeek(-1);
            else if (NextWeek.Contains(p)) MoveWeek(1);
            else if (TodayButton.Contains(p)) OpenSchedule(showHistory);
            else if (CellAt(p, out int day, out int slot, out int zone))
            { selectedDay = day; selectedSlot = slot; selectedZones = bookingEnabled ? zone : 3; }
            else if(p.Y>=DayHeaderTop&&p.Y<RowTop&&p.X>=DaysLeft&&p.X<DaysLeft+DayWidth*visibleDays.Length)
            {
                int column=Math.Clamp((int)((p.X-DaysLeft)/DayWidth),0,visibleDays.Length-1);
                selectedDay=visibleDays[column];
                if(bookingEnabled&&p.Y>DayHeaderTop+42)
                    selectedZones=p.X-DaysLeft-column*DayWidth<DayWidth/2?1:2;
                RebuildView();
            }
            else if (bookingEnabled && BookButton.Contains(p)) ActivateBooking();
            else if (bookingEnabled) for (int i = 0; i < ZoneChoices.Length; i++) if (ZoneChoices[i].Contains(p)) selectedZones = i + 1;
            if (monday != oldMonday) { Reload(); ContentChanged(); }
            else if (selectedDay != oldDay || selectedSlot != oldSlot ||
                selectedZones != oldZones || oldMessage != message) SelectionChanged();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF p = Logical(e.Location);
            bool hand = (CanPrevious&&PreviousWeek.Contains(p)) || NextWeek.Contains(p) || TodayButton.Contains(p) ||
                (bookingEnabled && (ZoneChoices.Any(r => r.Contains(p)) || BookButton.Contains(p)));
            string help = "";
            if (CellAt(p, out int day, out int slot, out int zone))
            {
                hand = true;
                TrainingBooking? booking = At(monday.AddDays(day), slot, zone);
                help = $"{monday.AddDays(day):dd.MM} · {TrainingSchedule.Slots[slot].Label} · Зона {(zone == 1 ? 1 : 2)}\n" +
                    (dataError.Length>0?"Данные о бронировании недоступны":
                        TrainingSchedule.Status(monday.AddDays(day),slot,viewNow,booking!=null)+
                        (bookingEnabled&&booking?.IsOwn==true&&!Started(monday.AddDays(day),slot)?": "+booking.Tenant:""));
            }
            if (tip.GetToolTip(this) != help) tip.SetToolTip(this, help);
            RectangleF oldHot = HotArea(hover), nextHot = HotArea(p);
            hover = p;
            if (oldHot != nextHot) { InvalidateArea(oldHot); InvalidateArea(nextHot); }
            Cursor = hand ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnMouseLeave(EventArgs e)
        { base.OnMouseLeave(e); RectangleF oldHot = HotArea(hover); hover = new(-1, -1); tip.SetToolTip(this, ""); Cursor = Cursors.Default; InvalidateArea(oldHot); }

        protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is
            Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown or Keys.Home or Keys.Enter or Keys.Space or Keys.F5 || base.IsInputKey(keyData);
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            DateTime oldMonday = monday;
            int oldDay = selectedDay, oldSlot = selectedSlot, oldZones = selectedZones;
            string oldMessage = message;
            switch (e.KeyCode)
            {
                case Keys.Left:
                    if(selectedDay>visibleDays.FirstOrDefault())selectedDay--;
                    else if(CanPrevious){MoveWeek(-1);selectedDay=visibleDays.LastOrDefault();}
                    RebuildView();break;
                case Keys.Right:
                    if(selectedDay<visibleDays.LastOrDefault())selectedDay++;
                    else MoveWeek(1);
                    RebuildView();break;
                case Keys.Up:
                    if(selectedSlot>0)selectedSlot--;
                    RebuildView();break;
                case Keys.Down:
                    selectedSlot=Math.Min(TrainingSchedule.Slots.Count-1,selectedSlot+1);
                    RebuildView();break;
                case Keys.PageUp: MoveWeek(-1);break;
                case Keys.PageDown: MoveWeek(1);break;
                case Keys.Home: OpenSchedule(showHistory);break;
                case Keys.Space: if (bookingEnabled) selectedZones = selectedZones % 3 + 1; break;
                case Keys.Enter: ActivateBooking(); break;
                case Keys.F5: Reload(); break;
                default: return;
            }
            e.Handled = e.SuppressKeyPress = true;
            if (monday != oldMonday) { Reload(); ContentChanged(); }
            else if (e.KeyCode == Keys.F5) ContentChanged();
            else if (selectedDay != oldDay || selectedSlot != oldSlot ||
                selectedZones != oldZones || oldMessage != message) SelectionChanged();
        }
        private RectangleF HotArea(PointF point)
        {
            if(CanPrevious&&PreviousWeek.Contains(point))return PreviousWeek;
            foreach (RectangleF area in new[] { NextWeek, TodayButton }) if (area.Contains(point)) return area;
            if (bookingEnabled)
            {
                foreach (RectangleF area in ZoneChoices) if (area.Contains(point)) return area;
                if (BookButton.Contains(point) && (Available(selectedZones) || SelectedOwnBooking != null)) return BookButton;
            }
            return RectangleF.Empty;
        }
        private void InvalidateArea(RectangleF area)
        {
            if (area.IsEmpty) return;
            Invalidate(Rectangle.Inflate(Rectangle.Ceiling(new RectangleF(area.X * Width / LogicalWidth,
                area.Y * Height / LogicalHeight, area.Width * Width / LogicalWidth, area.Height * Height / LogicalHeight)), 3, 3));
        }
        private void DrawHover(Graphics g)
        {
            RectangleF area = HotArea(hover);
            if (area.IsEmpty) return;
            GraphicsState saved = g.Save();
            g.ScaleTransform(Width / LogicalWidth, Height / LogicalHeight);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using GraphicsPath path = Rounded(area, 10);
            using Pen edge = new(Color.FromArgb(190, 197, 235, 250), 1.35f);
            g.DrawPath(edge, path);
            g.Restore(saved);
        }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void Dispose(bool disposing)
        { if (disposing) { tip.Dispose(); contentCache?.Dispose(); footerCache?.Dispose(); } base.Dispose(disposing); }
    }
}
