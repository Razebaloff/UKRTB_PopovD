namespace LP_PopovD_App
{
    internal static class RentalInventory
    {
        // Комплект на одну зону на весь сеанс. Модели — справочные примеры.
        // https://www.networldsports.com/forza-ice-hockey-marker-cones.html
        internal sealed record Specification(string Kind,int Variant,string Type,string Material,string Size,string Weight,string Use,string Reference);
        internal static Specification Describe((string Name,string Description,int Count) item)
        {
            if(item.Name.StartsWith("Конусы"))
            {
                int variant=item.Name.Contains("высокие")?0:item.Name.Contains("средние")?1:2;
                return new("cone",variant,item.Name,"Плотный пластик",new[]{"38 см","30 см","23 см"}[variant],
                    "Не указана производителем в карточке-примере","Разметка тренировочных упражнений, дриблинг, координация. Широкое устойчивое основание; конусы складываются друг в друга.",
                    "Пример FORZA Ice Hockey Marker Cones (Net World Sports): https://www.networldsports.com/forza-ice-hockey-marker-cones.html");
            }
            if(item.Name.StartsWith("Шайбы"))
            {
                bool junior=item.Description=="Детские";
                int variant=item.Name.Contains("тяжёлые")?1:item.Name.Contains("лёгкие")?2:0;
                string size=junior?"Уменьшенная; пример Rubena Junior — диаметр 60 мм":"Справочный стандарт IIHF: диаметр 76 мм, толщина 25 мм";
                string weight=variant==0?(junior?"Пример уменьшенной Rubena Junior — 90 г":"Стандарт IIHF: 156–170 г"):
                    variant==1?(junior?"Увеличенная относительно детской стандартной; точная масса зависит от модели":"Пример утяжелённой тренировочной шайбы — 280 г"):
                    junior?"Уменьшенная относительно детской стандартной; точная масса зависит от модели":"Пример облегчённой полноразмерной шайбы — 125 г";
                return new("puck",variant+(junior?3:0),item.Description+" — "+item.Name.ToLowerInvariant(),"Резина; состав зависит от модели",size,weight,
                    variant==1?"Дриблинг с дополнительным сопротивлением; применять согласно назначению конкретной модели.":variant==2?"Развитие скорости работы клюшкой и контроля шайбы.":"Владение клюшкой, передачи и броски.",
                    "Характеристики приведены для справки, фактическая модель не указана. IIHF, правило 13; Rubena Junior; каталог HockeyFanshop: https://test.rulebook.iihf.com/documents/rule-book-2026-27/13");
            }
            bool steel=item.Description=="Стальные";
            return new("ball",steel?1:0,item.Description,steel?"Сталь":"Древесина",
                steel?"Зависит от модели; не указан":"Пример Hockey Revolution — диаметр 50,8 мм",
                steel?"Зависит от диаметра и конструкции; не указана":"Пример TronX — 45 г при диаметре 50 мм",
                steel?"Дриблинг с дополнительным сопротивлением. Не использовать для бросков, если это не предусмотрено производителем.":"Дриблинг и развитие быстроты рук.",
                steel?"Фактические размеры и масса стального шарика не предоставлены.":"Справочный пример: https://hockeyrevolution.eu/products/hockey-revolution-swedish-stickhandling-ball-12pcs");
        }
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
