namespace LP_PopovD_App
{
    internal sealed class TrainingBookingDialog : Form
    {
        private readonly string tenant;
        private readonly IceDetailsPage page;
        private readonly CapsuleButton rootConfirm,rootCancel;
        private IceDetailsPage? childPage;
        private readonly Stack<IceDetailsPage> parents=new();
        internal string Tenant => tenant;

        internal TrainingBookingDialog(DateTime date,TrainingSlot slot,int zones,string suggestedTenant,decimal? quote=null)
        {
            if(zones is <1 or >3||!TrainingSchedule.Slots.Contains(slot))
                throw new InvalidOperationException("Выберите допустимые время и зоны.");
            tenant=suggestedTenant.Trim();Text="Детали аренды";AutoScaleMode=AutoScaleMode.None;
            BackColor=IceDetailsPage.Background;ForeColor=IceDetailsPage.Ink;
            page=new IceDetailsPage("ДЕТАЛИ АРЕНДЫ",620);
            page.AddSection("ВРЕМЯ И ТРЕНИРОВОЧНАЯ ЗОНА");
            page.AddField("Дата",date.ToString("dd.MM.yyyy"));
            page.AddField("Сеанс",slot.Label+"  ·  60 минут");
            if((zones&1)!=0)page.AddField("Зона 1","4 × 6 м  ·  24 м²");
            if((zones&2)!=0)page.AddField("Зона 2","4 × 10 м  ·  40 м²");
            if(zones==3)page.AddField("Общая площадь","64 м²");
            page.AddIllustration(new ZoneDimensionsView(zones));
            page.AddInlineAction("ПРАВИЛА",OpenRules);
            page.AddField("Отмена бронирования","За 24 часа и более — без удержания. Менее чем за 24 часа до начала — расчётное удержание 20% стоимости заказа (учебная версия). Фактическое удержание допускается только в пределах подтверждённых расходов по закону.");
            page.AddField("Арендатор",tenant,localizeValue:false);
            page.AddField("Стоимость",quote.HasValue?$"{quote.Value:N2} ₽":"Не указана");
            page.AddSection("СПОРТИВНЫЙ ИНВЕНТАРЬ");
            page.AddField("Комплект на одну тренировочную зону","Весь указанный инвентарь предоставляется на одну тренировочную зону на протяжении всего 60-минутного сеанса.");
            foreach(var category in new[]{"Конусы","Шайбы","Шарики","Ворота","Имитаторы вратаря"})
            {
                var captured=category;
                page.AddInlineAction(category.ToUpperInvariant(),()=>OpenCategory(captured));
            }
            var cancel=page.AddAction("НАЗАД",false,()=>{DialogResult=DialogResult.Cancel;Close();});
            var confirm=page.AddAction("ПОДТВЕРДИТЬ БРОНЬ",true,()=>{DialogResult=DialogResult.OK;Close();});
            rootConfirm=confirm;rootCancel=cancel;
            confirm.Enabled=tenant.Length>0;
            Controls.Add(page);AcceptButton=confirm;CancelButton=cancel;
        }
        private void ShowChild(IceDetailsPage child)
        {
            var current=childPage??page;
            parents.Push(current);
            childPage=child;
            child.AddAction("НАЗАД",false,CloseChild);
            child.Visible=false;Controls.Add(child);child.PerformLayout();
            child.BringToFront();current.Visible=false;child.Visible=true;
            AcceptButton=null;CancelButton=null;
            child.SelectNextControl(null,true,true,true,true);
        }
        private void CloseChild()
        {
            if(childPage==null)return;
            var old=childPage;var previous=parents.Pop();
            childPage=ReferenceEquals(previous,page)?null:previous;
            previous.Visible=true;previous.BringToFront();Controls.Remove(old);old.Dispose();
            if(childPage==null)
            {
                AcceptButton=rootConfirm;CancelButton=rootCancel;
            }
            previous.SelectNextControl(null,true,true,true,true);
        }
        private void OpenCategory(string category)
        {
            if(category=="Шайбы")
            {
                var age=new IceDetailsPage("ШАЙБЫ",760);
                foreach(var group in new[]{"Детские","Взрослые"}){var captured=group;age.AddInlineAction(group.ToUpperInvariant(),()=>OpenPuckGroup(captured));}
                ShowChild(age);return;
            }
            OpenCategoryItems(category,null);
        }
        private void OpenPuckGroup(string group)=>OpenCategoryItems("Шайбы",group);
        private void OpenCategoryItems(string category,string? group)
        {
            var list=new IceDetailsPage(group==null?category.ToUpperInvariant():group.ToUpperInvariant(),760);
            foreach(var item in RentalInventory.Items.Where(item=>item.Name.StartsWith(category,StringComparison.Ordinal)&&(group==null||item.Description==group)))
            {
                var captured=item;
                string name=item.Name+(category!="Конусы"?" · "+item.Description:"");
                list.AddInlineAction(name+"  ·  "+item.Count+" шт.  ›",()=>OpenInventory(captured));
            }
            ShowChild(list);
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
            rules.AddRule("Свободное использование","В течение всего сеанса аренды разрешается свободно использовать весь предоставленный спортивный инвентарь в рамках тренировочного процесса.",0);
            rules.AddRule("Бережное обращение","Запрещается намеренно повреждать спортивный инвентарь. Естественный износ и случайные воздействия при обычной тренировке, например удары клюшкой по шайбе или случайные удары по конусу, допускаются.",1);
            rules.AddSection("2. ДОСТУПНЫЕ ПОМЕЩЕНИЯ");
            rules.AddRule("Тренировочная зона","Во время сеанса разрешается пользоваться только своей арендованной тренировочной зоной.",2);
            rules.AddRule("Общие помещения","Также разрешается пользоваться раздевалкой, туалетом, буфетом и залом ожидания.",3);
            rules.AddSection("3. ТРЕНЕРЫ И ДОПОЛНИТЕЛЬНЫЕ УЧАСТНИКИ");
            rules.AddRule("Оплата услуг тренера","Если вы занимаетесь с тренером, стоимость и порядок оплаты его услуг согласовываются непосредственно с тренером. Оплата услуг тренера не входит в стоимость аренды тренировочной зоны.",4);
            rules.AddRule("Доплата за участника","За каждого дополнительного человека в арендованной зоне взимается доплата 250 рублей за сеанс, независимо от того, является ли он тренером или другим участником тренировки.",5);
            rules.AddSection("4. БЕЗОПАСНОСТЬ");
            rules.AddRule("Посторонние лица","В целях предотвращения травм и обеспечения беспрепятственного тренировочного процесса нахождение посторонних лиц в тренировочной зоне строго запрещено. Это относится в том числе к родителям спортсменов и другим сопровождающим. Посторонним разрешается находиться в общедоступных помещениях центра: раздевалке, туалете, буфете и зале ожидания. Доступ в тренерскую, тренировочные зоны и зону физических упражнений запрещён.",6);
            rules.AddSection("5. ОТМЕНА БРОНИРОВАНИЯ");
            rules.AddRule("Отмена заказа","При отмене не менее чем за 24 часа до начала сеанса расчётное удержание составляет 0%. При отмене менее чем за 24 часа — 20% стоимости заказа. В учебной версии это расчёт без списания; при реальном оказании услуг действуют требования закона о фактически понесённых расходах.",7);
            ShowChild(rules);
        }
        private void OpenInventory((string Name,string Description,int Count) item)
        {
            var spec=RentalInventory.Describe(item);
            var card=new IceDetailsPage(item.Name.ToUpperInvariant(),580);
            card.AddIllustration(new InventoryIllustration(spec.Kind,spec.Variant));
            card.AddField("Количество",item.Count+" шт.");
            card.AddField("Тип",spec.Type);
            card.AddField("Материал",spec.Material);
            card.AddField("Размеры",spec.Size);
            card.AddField("Масса",spec.Weight);
            var match=System.Text.RegularExpressions.Regex.Match(spec.Reference,@"https://[^\s]+");
            card.AddField("Справочные данные",match.Success?spec.Reference[..match.Index].TrimEnd(' ',':'):spec.Reference);
            if(match.Success)
            {
                string url=match.Value;
                card.AddInlineAction("ОТКРЫТЬ ИСТОЧНИК  ›",()=>
                {
                    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true})?.Dispose();}
                    catch(System.ComponentModel.Win32Exception){MessageBox.Show(this,url);}
                });
            }
            ShowChild(card);
        }
    }
}
