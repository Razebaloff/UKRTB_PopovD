namespace LP_PopovD_App
{
    internal sealed class TrainingBookingDialog : Form
    {
        private readonly string tenant;
        private readonly IceDetailsPage page;
        private IceDetailsPage? childPage;
        internal string Tenant => tenant;

        internal TrainingBookingDialog(DateTime date,TrainingSlot slot,int zones,string suggestedTenant,decimal? quote=null)
        {
            if(zones is <1 or >3||!TrainingSchedule.Slots.Contains(slot))
                throw new InvalidOperationException("Выберите допустимые время и зоны.");
            tenant=suggestedTenant.Trim();Text="Детали аренды";AutoScaleMode=AutoScaleMode.None;
            BackColor=IceDetailsPage.Background;ForeColor=IceDetailsPage.Ink;
            page=new IceDetailsPage("ДЕТАЛИ АРЕНДЫ");
            page.AddSection("ВРЕМЯ И ТРЕНИРОВОЧНАЯ ЗОНА");
            page.AddField("Дата",date.ToString("dd.MM.yyyy"));
            page.AddField("Сеанс",slot.Label+"  ·  60 минут");
            if((zones&1)!=0)page.AddField("Зона 1","4 × 6 м  ·  24 м²");
            if((zones&2)!=0)page.AddField("Зона 2","4 × 10 м  ·  40 м²");
            if(zones==3)page.AddField("Общая площадь","64 м²");
            page.AddInlineAction("ПРАВИЛА",OpenRules);
            page.AddField("Арендатор",tenant);
            page.AddField("Стоимость",quote.HasValue?$"{quote.Value:N2} ₽ — учебный тариф, без оплаты":"Учебная версия, без оплаты");
            page.AddSection("СПОРТИВНЫЙ ИНВЕНТАРЬ");
            page.AddField("Комплект на одну тренировочную зону","Весь указанный инвентарь предоставляется на одну тренировочную зону на протяжении всего 60-минутного сеанса.");
            foreach(var item in RentalInventory.Items)
            {
                page.AddField(item.Name+"  ·  "+item.Count+" шт.",item.Description);
                var captured=item;
                page.AddInlineAction("ХАРАКТЕРИСТИКИ — "+item.Name+(item.Name.StartsWith("Шайбы")||item.Name.StartsWith("Шарики")?" · "+item.Description:""),()=>OpenInventory(captured));
            }
            var cancel=page.AddAction("НАЗАД",false,()=>{DialogResult=DialogResult.Cancel;Close();});
            var confirm=page.AddAction("ПОДТВЕРДИТЬ БРОНЬ",true,()=>{DialogResult=DialogResult.OK;Close();});
            confirm.Enabled=tenant.Length>0;
            Controls.Add(page);AcceptButton=confirm;CancelButton=cancel;
        }
        private void ShowChild(IceDetailsPage child)
        {
            CloseChild();
            childPage=child;
            child.AddAction("НАЗАД К ДЕТАЛЯМ АРЕНДЫ",false,CloseChild);
            child.Visible=false;Controls.Add(child);child.PerformLayout();
            child.BringToFront();child.Visible=true;page.Visible=false;
            child.SelectNextControl(null,true,true,true,true);
        }
        private void CloseChild()
        {
            if(childPage==null)return;
            var old=childPage;childPage=null;
            page.Visible=true;page.BringToFront();Controls.Remove(old);old.Dispose();
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(childPage!=null&&keyData==Keys.Escape){CloseChild();return true;}
            return base.ProcessCmdKey(ref msg,keyData);
        }
        private void OpenRules()
        {
            var rules=new IceDetailsPage("ПРАВИЛА АРЕНДЫ");
            rules.AddSection("1. ИСПОЛЬЗОВАНИЕ ИНВЕНТАРЯ");
            rules.AddField("Свободное использование","В течение всего сеанса аренды разрешается свободно использовать весь предоставленный спортивный инвентарь в рамках тренировочного процесса.");
            rules.AddField("Бережное обращение","Запрещается намеренно повреждать спортивный инвентарь. Естественный износ и случайные воздействия при обычной тренировке, например удары клюшкой по шайбе или случайные удары по конусу, допускаются.");
            rules.AddSection("2. ДОСТУПНЫЕ ПОМЕЩЕНИЯ");
            rules.AddField("Тренировочная зона","Во время сеанса разрешается пользоваться только своей арендованной тренировочной зоной.");
            rules.AddField("Общие помещения","Также разрешается пользоваться раздевалкой, туалетом, буфетом и залом ожидания.");
            ShowChild(rules);
        }
        private void OpenInventory((string Name,string Description,int Count) item)
        {
            var spec=RentalInventory.Describe(item);
            var card=new IceDetailsPage(item.Name.ToUpperInvariant());
            card.AddIllustration(new InventoryIllustration(spec.Kind,spec.Variant));
            card.AddField("Изображение","Схематическое изображение вида инвентаря.");
            card.AddField("Количество на одну зону",item.Count+" шт.");
            card.AddField("Тип",spec.Type);
            card.AddField("Материал",spec.Material);
            card.AddField("Размеры",spec.Size);
            card.AddField("Масса",spec.Weight);
            card.AddField("Назначение",spec.Use);
            card.AddField("Справочные данные",spec.Reference);
            ShowChild(card);
        }
    }
}
