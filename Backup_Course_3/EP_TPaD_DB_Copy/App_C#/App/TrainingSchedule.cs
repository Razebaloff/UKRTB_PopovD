namespace LP_PopovD_App
{
    // Чистая модель времени: один сеанс 60 минут, между соседними
    // сеансами 10 минут подготовки. Отдельной строки перерыва нет.
    internal readonly record struct TrainingSlot(TimeOnly Start, TimeOnly End)
    {
        internal string Label => $"{Start:HH:mm}–{End:HH:mm}";
    }

    internal static class TrainingSchedule
    {
        internal static readonly TimeOnly Opening = new(8, 0);
        internal static readonly TimeOnly Closing = new(21, 0);
        internal const int DurationMinutes = 60;
        internal const int PreparationMinutes = 10;

        internal static IReadOnlyList<TrainingSlot> Slots { get; } = BuildSlots();

        private static IReadOnlyList<TrainingSlot> BuildSlots()
        {
            List<TrainingSlot> slots = new();
            TimeOnly start = Opening;
            while (start.AddMinutes(DurationMinutes) <= Closing)
            {
                slots.Add(new TrainingSlot(start, start.AddMinutes(DurationMinutes)));
                start = start.AddMinutes(DurationMinutes + PreparationMinutes);
            }
            return slots.AsReadOnly();
        }

        internal static DateTime StartAt(DateTime date,int slot)=>date.Date.Add(Slots[slot].Start.ToTimeSpan());
        internal static DateTime EndAt(DateTime date,int slot)=>date.Date.Add(Slots[slot].End.ToTimeSpan());
        internal static bool IsFuture(DateTime date,int slot,DateTime now)=>StartAt(date,slot)>now;
        internal static string Status(DateTime date,int slot,DateTime now,bool booked)
            =>EndAt(date,slot)<=now?"ПРОШЛО":StartAt(date,slot)<=now?"ИДЁТ":booked?"БРОНЬ":"СВОБОДНО";

        // Today's entire timetable remains visible, including completed slots.
        // Earlier calendar days are hidden for clients; staff retain history.
        internal static DateTime FirstFutureWeek(DateTime now)=>MondayOf(now);
        internal static int[] VisibleDays(DateTime monday,DateTime now,bool showHistory)
            =>Enumerable.Range(0,7).Where(day=>showHistory||monday.AddDays(day).Date>=now.Date).ToArray();
        internal static int[] VisibleSlots(DateTime monday,DateTime now,bool showHistory)
            =>VisibleDays(monday,now,showHistory).Length==0?Array.Empty<int>():Enumerable.Range(0,Slots.Count).ToArray();
        internal static bool IsVisible(DateTime date,DateTime now,bool showHistory)
            =>showHistory||date.Date>=now.Date;
        internal static DateTime MondayOf(DateTime day) =>
            day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }
}
