namespace LP_PopovD_App
{
    internal sealed record HockeyActor(long Id, string Login, string Role, string Last, string First, string Middle, string Email)
    {
        internal string Phone { get; init; } = "";
        internal bool PhoneVerified {get;init;}
        internal bool EmailVerified {get;init;}
    }
    internal sealed record RoleAccount(long Id,string Login,string Role);
    internal sealed record HockeyOrder(Guid Id, DateTime Date, int Slot, int Zones, string Tenant, string Status, decimal Price, string Login, long Owner)
    {
        internal string Phone{get;init;}="";
        internal string Email{get;init;}="";
        internal decimal CancellationFee{get;init;}
    }
    internal static class OrderLifecycle
    {
        internal static bool IsHistory(HockeyOrder order,DateTime now)=>
            order.Status is "Отменён" or "Получен" || TrainingSchedule.EndAt(order.Date,order.Slot)<=now;
    }
    internal static class CancellationPolicy
    {
        internal static decimal Estimate(decimal price,DateTime start,DateTime now)=>
            start>now&&start-now<TimeSpan.FromHours(24)?decimal.Round(price/5m,2,MidpointRounding.AwayFromZero):0m;
    }
}
