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

        // The current week can have no upcoming slots late on Sunday.
        internal static DateTime FirstFutureWeek(DateTime now)
        {
            DateTime monday=MondayOf(now);
            return IsFuture(monday.AddDays(6),Slots.Count-1,now)?monday:monday.AddDays(7);
        }
        internal static int[] VisibleDays(DateTime monday,DateTime now,bool showHistory)
            =>Enumerable.Range(0,7).Where(day=>showHistory||IsFuture(monday.AddDays(day),Slots.Count-1,now)).ToArray();
        internal static int[] VisibleSlots(DateTime monday,DateTime now,bool showHistory)
        {
            var days=VisibleDays(monday,now,showHistory);
            return Enumerable.Range(0,Slots.Count)
                .Where(slot=>showHistory||days.Any(day=>IsFuture(monday.AddDays(day),slot,now))).ToArray();
        }
        internal static DateTime MondayOf(DateTime day) =>
            day.Date.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }
}
