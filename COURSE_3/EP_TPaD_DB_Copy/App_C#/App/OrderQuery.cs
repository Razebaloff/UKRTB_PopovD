using System.Globalization;

namespace LP_PopovD_App
{
    internal enum OrderSortField { None, Date, Time, Zone, Status, Price, Tenant, Id, Login }
    internal readonly record struct OrderSort(OrderSortField Field,bool Descending);
    internal sealed record OrderFilter(string Search="",string? Status=null,int? Zones=null,int? Slot=null,
        DateTime? From=null,DateTime? To=null,decimal? MinPrice=null,decimal? MaxPrice=null)
    {
        internal string? Error=>From.HasValue&&To.HasValue&&From.Value.Date>To.Value.Date?"Начальная дата позже конечной.":
            MinPrice.HasValue&&MaxPrice.HasValue&&MinPrice.Value>MaxPrice.Value?"Минимальная цена больше максимальной.":null;
    }
    internal static class OrderQuery
    {
        internal static List<HockeyOrder> Apply(IEnumerable<HockeyOrder> source,OrderFilter filter,IEnumerable<OrderSort> keys,long? owner=null)
        {
            if(filter.Error!=null)return new();
            var terms=filter.Search.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            var culture=CultureInfo.GetCultureInfo("ru-RU");
            bool Match(HockeyOrder x)
            {
                if(owner.HasValue&&x.Owner!=owner.Value)return false;
                string[] fields={owner.HasValue?"":x.Id.ToString(),owner.HasValue?"":x.Tenant,x.Date.ToString("dd.MM.yyyy",culture),x.Date.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),
                    TrainingSchedule.Slots[x.Slot].Label,x.Zones==3?"Обе зоны":$"Зона {x.Zones}",x.Status,x.Price.ToString("0.00",culture),owner.HasValue?"":x.Login};
                return terms.All(term=>fields.Any(field=>culture.CompareInfo.IndexOf(field,term,CompareOptions.IgnoreCase)>=0))
                    &&(filter.Status==null||x.Status==filter.Status)
                    &&(!filter.Zones.HasValue||x.Zones==filter.Zones.Value)
                    &&(!filter.Slot.HasValue||x.Slot==filter.Slot.Value)
                    &&(!filter.From.HasValue||x.Date.Date>=filter.From.Value.Date)
                    &&(!filter.To.HasValue||x.Date.Date<=filter.To.Value.Date)
                    &&(!filter.MinPrice.HasValue||x.Price>=filter.MinPrice.Value)
                    &&(!filter.MaxPrice.HasValue||x.Price<=filter.MaxPrice.Value);
            }
            var list=source.Where(Match).ToList();
            var selected=keys.Where(k=>k.Field!=OrderSortField.None&&(!owner.HasValue||k.Field!=OrderSortField.Login)).DistinctBy(k=>k.Field).ToArray();
            int Compare(HockeyOrder a,HockeyOrder b,OrderSortField field)=>field switch
            {
                OrderSortField.Date=>a.Date.Date.CompareTo(b.Date.Date),
                OrderSortField.Time=>a.Slot.CompareTo(b.Slot),
                OrderSortField.Zone=>a.Zones.CompareTo(b.Zones),
                OrderSortField.Status=>culture.CompareInfo.Compare(a.Status,b.Status,CompareOptions.IgnoreCase),
                OrderSortField.Price=>a.Price.CompareTo(b.Price),
                OrderSortField.Tenant=>culture.CompareInfo.Compare(a.Tenant,b.Tenant,CompareOptions.IgnoreCase),
                OrderSortField.Login=>culture.CompareInfo.Compare(a.Login,b.Login,CompareOptions.IgnoreCase),
                OrderSortField.Id=>a.Id.CompareTo(b.Id),
                _=>0
            };
            list.Sort((a,b)=>{
                foreach(var key in selected){int result=key.Descending?Compare(b,a,key.Field):Compare(a,b,key.Field);if(result!=0)return result;}
                return a.Id.CompareTo(b.Id);
            });
            return list;
        }
    }
}
