namespace LP_PopovD_App
{
    internal sealed class TrainingBookingDialog : Form
    {
        private readonly string tenant;
        internal string Tenant => tenant;

        internal TrainingBookingDialog(DateTime date,TrainingSlot slot,int zones,string suggestedTenant,decimal? quote=null)
        {
            if(zones is <1 or >3||!TrainingSchedule.Slots.Contains(slot))
                throw new InvalidOperationException("Выберите допустимые время и зоны.");
            tenant=suggestedTenant.Trim();Text="Детали аренды";AutoScaleMode=AutoScaleMode.None;
            BackColor=IceDetailsPage.Background;ForeColor=IceDetailsPage.Ink;
            var page=new IceDetailsPage("ДЕТАЛИ АРЕНДЫ");
            page.AddSection("ВРЕМЯ И ТРЕНИРОВОЧНАЯ ЗОНА");
            page.AddField("Дата",date.ToString("dd.MM.yyyy"));
            page.AddField("Сеанс",slot.Label+"  ·  60 минут");
            if((zones&1)!=0)page.AddField("Зона 1","4 × 6 м  ·  24 м²");
            if((zones&2)!=0)page.AddField("Зона 2","4 × 10 м  ·  40 м²");
            if(zones==3)page.AddField("Общая площадь","64 м²");
            page.AddField("Арендатор",tenant);
            page.AddField("Стоимость",quote.HasValue?$"{quote.Value:N2} ₽ — учебный тариф, без оплаты":"Учебная версия, без оплаты");
            page.AddSection("ИНВЕНТАРЬ ТРЕНИРОВОЧНОГО ЦЕНТРА");
            page.AddField("Общий парк оборудования","Количество указано для центра, а не гарантированный остаток выбранной зоны.");
            foreach(var item in RentalInventory.Items)
                page.AddField(item.Name+"  ·  "+item.Count+" шт.",item.Description);
            var cancel=page.AddAction("НАЗАД",false,()=>{DialogResult=DialogResult.Cancel;Close();});
            var confirm=page.AddAction("ПОДТВЕРДИТЬ БРОНЬ",true,()=>{DialogResult=DialogResult.OK;Close();});
            confirm.Enabled=tenant.Length>0;
            Controls.Add(page);AcceptButton=confirm;CancelButton=cancel;
        }
    }
}
