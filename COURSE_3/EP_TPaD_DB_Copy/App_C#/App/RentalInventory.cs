namespace LP_PopovD_App
{
    internal static class RentalInventory
    {
        // Общий парк, а не остатки по зоне. Модель конусов — проектное допущение.
        // https://www.networldsports.com/forza-ice-hockey-marker-cones.html
        internal static IReadOnlyList<(string Name, string Description, int Count)> Items { get; } =
            Array.AsReadOnly(new (string, string, int)[]
            {
                ("Конусы высокие", "FORZA Ice Hockey Marker Cones — 38 см (15″), толстый пластик, широкое основание", 50),
                ("Конусы средние", "FORZA Ice Hockey Marker Cones — 30 см (12″), толстый пластик, широкое основание", 50),
                ("Конусы низкие", "FORZA Ice Hockey Marker Cones — 23 см (9″), толстый пластик, широкое основание", 50),
                ("Шайбы стандартные", "Взрослые", 100),
                ("Шайбы стандартные", "Детские", 100),
                ("Шайбы тяжёлые", "Взрослые", 50),
                ("Шайбы тяжёлые", "Детские", 50),
                ("Шайбы лёгкие", "Взрослые", 50),
                ("Шайбы лёгкие", "Детские", 50),
                ("Шарики для дриблинга", "Деревянные", 10),
                ("Шарики для дриблинга", "Стальные", 10)
            });
    }
}
