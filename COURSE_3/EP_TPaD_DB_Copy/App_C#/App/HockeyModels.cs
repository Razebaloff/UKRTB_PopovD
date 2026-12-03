namespace LP_PopovD_App
{
    internal sealed record HockeyActor(long Id, string Login, string Role, string Last, string First, string Middle, string Email)
    {
        internal string Phone { get; init; } = "";
        internal bool PhoneVerified {get;init;}
        internal bool EmailVerified {get;init;}
    }
    internal sealed record RoleAccount(long Id,string Login,string Role);
    internal sealed record HockeyOrder(Guid Id, DateTime Date, int Slot, int Zones, string Tenant, string Status, decimal Price, string Login, long Owner);
}
