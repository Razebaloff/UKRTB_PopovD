using System.Globalization;

namespace LP_PopovD_App
{
    internal sealed class OrdersForm : Form
    {
        private readonly string login;
        private readonly HockeyRepository db=new();
        private HockeyActor actor;
        private readonly string initialRole;
        private bool OwnOnly => initialRole == "user";
        private Button? viewButton, editButton, cancelButton, receiveButton, confirmButton, deleteButton;
        private readonly Label hint = new(){AutoSize=true,ForeColor=Color.FromArgb(176,214,235),Margin=new Padding(4,10,4,4)};
        private IReadOnlyList<HockeyOrder> orders=Array.Empty<HockeyOrder>();
        private List<HockeyOrder> visible=new();
        private readonly DataGridView grid=new(){ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,Dock=DockStyle.Fill,RowHeadersVisible=false};
        private readonly TextBox search=new(){Width=255,PlaceholderText="Арендатор / логин / ID / дата / время"};
        private readonly ComboBox status=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=135};
        private readonly ComboBox zone=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=110};
        private readonly ComboBox slotFilter=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=135};
        private readonly NumericUpDown minPrice=new(){Width=110,DecimalPlaces=2,Maximum=19999999999.98m,ThousandsSeparator=true};
        private readonly NumericUpDown maxPrice=new(){Width=110,DecimalPlaces=2,Maximum=19999999999.98m,ThousandsSeparator=true};
        private readonly CheckBox useMin=new(){Text="Цена от",AutoSize=true};
        private readonly CheckBox useMax=new(){Text="Цена до",AutoSize=true};
        private readonly ComboBox[] sortFields=Enumerable.Range(0,3).Select(_=>new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=118}).ToArray();
        private readonly CheckBox[] descending=Enumerable.Range(0,3).Select(_=>new CheckBox{Text="Убыв.",AutoSize=true}).ToArray();
        private readonly Label filterHint=new(){AutoSize=true,ForeColor=Color.FromArgb(176,214,235)};
        private bool updatingFilters,updatingGrid,operationBusy,forceClose;
        private readonly FlowLayoutPanel top=new(){Dock=DockStyle.Top,Height=220,AutoScroll=true,WrapContents=true,Padding=new Padding(10)};
        private readonly DateTimePicker from=new(){Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=120};
        private readonly DateTimePicker to=new(){Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=120};
        private readonly Label summary=new(){AutoSize=true,ForeColor=Color.White};
        private readonly TextBox last=new(){Width=150,MaxLength=100,PlaceholderText="Фамилия"};
        private readonly TextBox first=new(){Width=150,MaxLength=100,PlaceholderText="Имя"};
        private readonly TextBox middle=new(){Width=150,MaxLength=100,PlaceholderText="Отчество"};
        private readonly FlowLayoutPanel actions=new(){Dock=DockStyle.Bottom,Height=84,AutoScroll=true,WrapContents=true,Padding=new Padding(10)};
        internal OrdersForm(string login, bool userOnly=false, Guid? selectedOrder=null,(HockeyActor Actor,IReadOnlyList<HockeyOrder> Orders)? initialSnapshot=null)
        {
            this.login=login; var initial=initialSnapshot??db.OrderSnapshot(login,userOnly); actor=initial.Actor; initialRole=actor.Role;
            if(userOnly && !OwnOnly) throw new InvalidOperationException("Роль изменилась. Войдите заново.");
            Text=OwnOnly?"Территория хоккея — мои заказы":actor.Role=="manager"?"Территория хоккея — обработка заказов":"Территория хоккея — администрирование заказов";
            StartPosition=FormStartPosition.CenterParent; Size=new Size(1220,720); MinimumSize=new Size(860,520);
            BackColor=Color.FromArgb(12,34,57); ForeColor=Color.White; Font=new Font("Segoe UI",10);
            top.Controls.Add(new Label{AutoSize=true,Text=OwnOnly?"МОИ ЗАКАЗЫ  ·  "+actor.Login+"  ·  Только ваши бронирования":actor.Login+" · "+RoleLabel(actor.Role)+" · "+actor.Email,Padding=new Padding(0,6,8,0)});
            if(OwnOnly) search.PlaceholderText="Арендатор / дата / время / ID";
            top.SetFlowBreak(top.Controls[top.Controls.Count-1],true);
            status.Items.AddRange(new object[]{"Все статусы","Новый","Подтверждён","Отменён","Получен"}); status.SelectedIndex=0;
            zone.Items.AddRange(new object[]{"Все зоны","Зона 1","Зона 2","Обе зоны"}); zone.SelectedIndex=0;
            slotFilter.Items.Add("Всё время");
            foreach(var slot in TrainingSchedule.Slots)slotFilter.Items.Add(slot.Label);
            slotFilter.SelectedIndex=0;
            string[] names=OwnOnly?new[]{"—","Дата","Время","Зона","Статус","Цена","Арендатор","ID"}:new[]{"—","Дата","Время","Зона","Статус","Цена","Арендатор","ID","Логин"};
            for(int i=0;i<3;i++){sortFields[i].Items.AddRange(names);sortFields[i].SelectedIndex=i+1;}
            Label Caption(string value)=>new(){Text=value,AutoSize=true,Padding=new Padding(0,6,0,0)};
            top.Controls.AddRange(new Control[]{search,status,zone,slotFilter,Caption("С"),from,Caption("По"),to});
            top.SetFlowBreak(to,true);
            top.Controls.AddRange(new Control[]{useMin,minPrice,useMax,maxPrice,Button("Сбросить",ResetFilters),AsyncButton("Обновить",ReloadAsync)});
            top.SetFlowBreak(top.Controls[top.Controls.Count-1],true);
            for(int i=0;i<3;i++){top.Controls.Add(Caption($"Сортировка {i+1}"));top.Controls.Add(sortFields[i]);top.Controls.Add(descending[i]);}
            top.SetFlowBreak(descending[2],true);top.Controls.Add(filterHint);
            minPrice.Enabled=maxPrice.Enabled=false;
            search.TextChanged+=(_,_)=>Filter(); status.SelectedIndexChanged+=(_,_)=>Filter();zone.SelectedIndexChanged+=(_,_)=>Filter();
            slotFilter.SelectedIndexChanged+=(_,_)=>Filter();from.ValueChanged+=(_,_)=>Filter();to.ValueChanged+=(_,_)=>Filter();
            useMin.CheckedChanged+=(_,_)=>{minPrice.Enabled=useMin.Checked;Filter();};
            useMax.CheckedChanged+=(_,_)=>{maxPrice.Enabled=useMax.Checked;Filter();};
            minPrice.ValueChanged+=(_,_)=>Filter();maxPrice.ValueChanged+=(_,_)=>Filter();
            foreach(var field in sortFields)field.SelectedIndexChanged+=(_,_)=>Filter();
            foreach(var direction in descending)direction.CheckedChanged+=(_,_)=>Filter();
            grid.BackgroundColor=Color.FromArgb(226,242,251); grid.BorderStyle=BorderStyle.None;
            grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(26,87,123);grid.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
            grid.DefaultCellStyle.ForeColor=Color.FromArgb(12,34,57);
            foreach(var name in new[]{"ID","Дата","Время","Зоны","Арендатор","Статус","Цена, ₽","Логин"})
            {var i=grid.Columns.Add(name,name);grid.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
            grid.Columns[0].FillWeight=150;
            viewButton=AsyncButton("Просмотреть заказ",ViewOrder);actions.Controls.Add(viewButton);
            grid.CellDoubleClick+=async (_,e)=>{if(e.RowIndex>=0)await RunOperation(ViewOrder);};
            if(initialRole=="manager"){confirmButton=AsyncButton("Подтвердить заказ",()=>Change("confirm"));actions.Controls.Add(confirmButton);}
            cancelButton=AsyncButton("Отменить заказ",()=>Change("cancel")); actions.Controls.Add(cancelButton);
            if(OwnOnly){receiveButton=AsyncButton("Подтвердить получение",()=>Change("receive"));actions.Controls.Add(receiveButton);}
            if(OwnOnly||initialRole=="administrator"){editButton=AsyncButton(OwnOnly?"Изменить арендатора":"Изменить данные и цену",Edit);actions.Controls.Add(editButton);}
            if(initialRole=="administrator"){deleteButton=AsyncButton("Удалить отменённый",()=>Change("delete"));actions.Controls.Add(deleteButton);}
            actions.Controls.Add(AsyncButton("Excel (.xlsx)",()=>Export(false)));
            actions.Controls.Add(AsyncButton("PDF (.pdf)",()=>Export(true)));
            actions.Controls.Add(Button("Закрыть",Close));actions.Controls.Add(summary);
            if(OwnOnly)grid.Columns[7].Visible=false;
            actions.Controls.Add(hint);grid.SelectionChanged+=(_,_)=>UpdateActions();
            grid.VirtualMode=true;
            grid.CellValueNeeded+=(_,e)=>{
                if(e.RowIndex<0||e.RowIndex>=visible.Count)return;
                var x=visible[e.RowIndex];
                e.Value=e.ColumnIndex switch {0=>x.Id,1=>x.Date.ToString("dd.MM.yyyy"),2=>TrainingSchedule.Slots[x.Slot].Label,3=>Zones(x.Zones),4=>x.Tenant,5=>x.Status,6=>x.Price.ToString("N2"),7=>x.Login,_=>null};
            };
            Controls.Add(grid);Controls.Add(actions);Controls.Add(top);
            FormClosing+=(_,e)=>{if(operationBusy&&!forceClose)e.Cancel=true;};
            orders=initial.Orders;Filter();
            if(selectedOrder.HasValue)
            {
                int index=visible.FindIndex(x=>x.Id==selectedOrder.Value);
                if(index>=0){grid.CurrentCell=grid.Rows[index].Cells[0];grid.Rows[index].Selected=true;}
            }
        }
        private static string RoleLabel(string role)=>role switch{"administrator"=>"Администратор","manager"=>"Менеджер",_=>"Пользователь"};
        private Button Button(string title,Action act)
        {
            var b=new Button{Text=title,AutoSize=true,Height=34,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(26,87,123),ForeColor=Color.White,Margin=new Padding(4)};
            b.Click+=(_,_)=>{try{act();}catch(Exception e){MessageBox.Show(this,HockeyRepository.Error(e),"Операция",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};
            return b;
        }
        private Button AsyncButton(string title,Func<Task> act)
        {
            var b=new Button{Text=title,AutoSize=true,Height=34,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(26,87,123),ForeColor=Color.White,Margin=new Padding(4)};
            b.Click+=async (_,_)=>await RunOperation(act);
            return b;
        }
        private async Task RunOperation(Func<Task> action)
        {
            if(operationBusy)return;
            operationBusy=true;top.Enabled=grid.Enabled=actions.Enabled=false;UseWaitCursor=true;
            try{await action();}
            catch(Exception e){if(!IsDisposed&&!Disposing)MessageBox.Show(this,HockeyRepository.Error(e),"Операция",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            finally{operationBusy=false;if(!IsDisposed&&!Disposing){top.Enabled=grid.Enabled=actions.Enabled=true;UseWaitCursor=false;UpdateActions();}}
        }
        private void VerifyRole(HockeyActor current)
        {
            if(current.Role==initialRole){actor=current;return;}
            orders=Array.Empty<HockeyOrder>();visible.Clear();grid.RowCount=0;forceClose=true;Close();
            throw new InvalidOperationException("Роль изменилась. Войдите заново.");
        }
        private async Task ReloadAsync()
        {
            var snapshot=await Task.Run(()=>db.OrderSnapshot(login,OwnOnly));
            if(IsDisposed||Disposing)return;
            VerifyRole(snapshot.Actor);orders=snapshot.Orders;Filter();
        }
        private void UpdateActions()
        {
            if(updatingGrid)return;
            HockeyOrder? x=grid.CurrentRow is {Index:>=0} row && row.Index<visible.Count?visible[row.Index]:null;
            DateTime now=TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,"Ekaterinburg Standard Time");
            bool allowed=x!=null&&(!OwnOnly||x.Owner==actor.Id);
            DateTime start=allowed?x!.Date.Date.Add(TrainingSchedule.Slots[x.Slot].Start.ToTimeSpan()):DateTime.MinValue;
            DateTime end=allowed?x!.Date.Date.Add(TrainingSchedule.Slots[x.Slot].End.ToTimeSpan()):DateTime.MinValue;
            bool active=allowed&&(x!.Status is "Новый" or "Подтверждён");
            if(viewButton!=null)viewButton.Enabled=allowed;
            if(editButton!=null)editButton.Enabled=active&&(!OwnOnly||x!.Status=="Новый");
            if(cancelButton!=null)cancelButton.Enabled=active&&start>now;
            if(receiveButton!=null)receiveButton.Enabled=allowed&&x!.Status=="Подтверждён"&&end<=now;
            if(confirmButton!=null)confirmButton.Enabled=allowed&&x!.Status=="Новый"&&start>now;
            if(deleteButton!=null)deleteButton.Enabled=allowed&&x!.Status=="Отменён";
            hint.Text=x==null?"Выберите заказ в таблице.":x.Status=="Новый"?"Ожидает подтверждения менеджером.":x.Status=="Подтверждён"?"Получение доступно владельцу после окончания сеанса.":"Заказ завершён или отменён.";
        }
        private void ResetFilters()
        {
            updatingFilters=true;
            try
            {
                search.Clear();status.SelectedIndex=0;zone.SelectedIndex=0;slotFilter.SelectedIndex=0;
                from.Checked=to.Checked=false;useMin.Checked=useMax.Checked=false;
                minPrice.Value=maxPrice.Value=0;
                for(int i=0;i<3;i++){sortFields[i].SelectedIndex=i+1;descending[i].Checked=false;}
            }
            finally{updatingFilters=false;}
            Filter();
        }
        private void Filter()
        {
            if(updatingFilters)return;
            var filter=new OrderFilter(search.Text,status.SelectedIndex>0?status.SelectedItem?.ToString():null,
                zone.SelectedIndex>0?zone.SelectedIndex:null,slotFilter.SelectedIndex>0?slotFilter.SelectedIndex-1:null,
                from.Checked?from.Value.Date:null,to.Checked?to.Value.Date:null,
                useMin.Checked?minPrice.Value:null,useMax.Checked?maxPrice.Value:null);
            var keys=sortFields.Select((field,i)=>new OrderSort((OrderSortField)Math.Max(0,field.SelectedIndex),descending[i].Checked)).ToArray();
            filterHint.Text=filter.Error??"Поиск по нескольким полям: слова могут находиться в разных столбцах.";
            Guid? selected=grid.CurrentRow is {Index:>=0} previous&&previous.Index<visible.Count?visible[previous.Index].Id:null;
            visible=OrderQuery.Apply(orders,filter,keys,OwnOnly?actor.Id:null);
            updatingGrid=true;
            try{grid.RowCount=visible.Count;grid.Invalidate();}
            finally{updatingGrid=false;}
            if(selected.HasValue)
            {
                int index=visible.FindIndex(x=>x.Id==selected.Value);
                if(index>=0){grid.CurrentCell=grid.Rows[index].Cells[0];grid.Rows[index].Selected=true;}
            }
            summary.Text=visible.Count==0?"По заданным условиям заказов не найдено.":$"Записей: {visible.Count} · сумма: {visible.Sum(x=>x.Price):N2} ₽";
            UpdateActions();
        }
        internal static string Zones(int z)=>z==3?"Обе зоны":$"Зона {z}";
        private HockeyOrder Selected()=>grid.CurrentRow is {Index:>=0} row&&row.Index<visible.Count?visible[row.Index]:throw new InvalidOperationException("Выберите заказ.");
        // Повторно читаем заказ по неизменяемому идентификатору и текущей роли.
        private async Task<HockeyOrder> RefreshSelected()
        {
            Guid id=Selected().Id;
            var snapshot=await Task.Run(()=>db.OrderSnapshot(login,OwnOnly,id));
            VerifyRole(snapshot.Actor);
            return snapshot.Orders.FirstOrDefault()
                ?? throw new InvalidOperationException("Заказ удалён или больше недоступен.");
        }
        private async Task ViewOrder()
        {
            var x=await RefreshSelected();
            using var dialog=new Form{Text="Карточка заказа",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(650,460),
                MinimumSize=new Size(570,440),BackColor=BackColor,ForeColor=ForeColor,Font=Font,ShowInTaskbar=false};
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=2,RowCount=10};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,155));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            for(int i=0;i<9;i++)layout.RowStyles.Add(new RowStyle(SizeType.Percent,100f/9));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute,46));
            void Field(int row,string label,string value)
            {
                layout.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left},0,row);
                layout.Controls.Add(new TextBox{Text=value,ReadOnly=true,Dock=DockStyle.Fill,AccessibleName=label,BackColor=Color.FromArgb(226,242,251),ForeColor=Color.FromArgb(12,34,57)},1,row);
            }
            Field(0,"ID заказа",x.Id.ToString());Field(1,"Дата",x.Date.ToString("dd.MM.yyyy"));
            Field(2,"Время",TrainingSchedule.Slots[x.Slot].Label);Field(3,"Зоны",Zones(x.Zones));
            Field(4,"Арендатор",x.Tenant);Field(5,"Статус",x.Status);
            Field(6,"Стоимость, ₽",x.Price.ToString("N2"));Field(7,"Логин",x.Login);
            Field(8,"Оплата","Не предусмотрена учебной версией");
            var close=Button("Закрыть",dialog.Close);close.DialogResult=DialogResult.Cancel;
            layout.Controls.Add(close,1,9);dialog.CancelButton=close;dialog.Controls.Add(layout);
            dialog.ShowDialog(this);
        }
        private async Task Change(string action)
        {
            var x=await RefreshSelected();
            if((OwnOnly&&(x.Owner!=actor.Id || action is not ("cancel" or "receive"))) || (initialRole=="manager"&&action is not ("confirm" or "cancel")) || (initialRole=="administrator"&&action is not ("cancel" or "delete"))) throw new InvalidOperationException("Операция недоступна.");
            string verb=action switch {"delete"=>"Безвозвратно удалить отменённый заказ","cancel"=>"Отменить заказ","confirm"=>"Подтвердить заказ","receive"=>"Подтвердить получение услуги",_=>throw new InvalidOperationException("Операция недоступна.")};
            if(MessageBox.Show(this,$"{verb}?\n{x.Date:dd.MM.yyyy} · {TrainingSchedule.Slots[x.Slot].Label} · {Zones(x.Zones)}\nID: {x.Id}","Подтверждение",MessageBoxButtons.YesNo,action=="delete"?MessageBoxIcon.Warning:MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            await Task.Run(()=>db.Change(login,x.Id,action));await ReloadAsync();
            string success=action switch {"delete"=>"Заказ удалён.","cancel"=>"Заказ отменён.","confirm"=>"Заказ подтверждён.","receive"=>"Получение услуги подтверждено.",_=>"Операция выполнена."};
            MessageBox.Show(this,success,"Заказ",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        private async Task Edit()
        {
            var x=await RefreshSelected();
            if(initialRole=="manager" || (OwnOnly&&(x.Owner!=actor.Id||x.Status!="Новый")))throw new InvalidOperationException("Изменять можно только свой новый заказ.");
            using var d=new Form{Text="Изменение заказа",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(550,420),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=BackColor,ForeColor=ForeColor};
            var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(12)};
            panel.Controls.Add(new Label{Text="ID заказа (не изменяется)",AutoSize=true});
            panel.Controls.Add(new TextBox{Width=470,Text=x.Id.ToString(),ReadOnly=true});
            panel.Controls.Add(new Label{Text=$"{x.Date:dd.MM.yyyy} · {TrainingSchedule.Slots[x.Slot].Label} · {Zones(x.Zones)} · {x.Status}",AutoSize=true});
            var tenant=new TextBox{Width=470,MaxLength=80,Text=x.Tenant};
            // Текстовое поле сохраняет введённое значение: отрицательная цена не заменяется нулём.
            string initialPrice=(x.Price/(x.Zones==3?2:1)).ToString("0.##",CultureInfo.GetCultureInfo("ru-RU"));
            var price=new TextBox{Width=180,MaxLength=32,Text=initialPrice,AccessibleName="Цена за одну зону"};
            decimal? newPrice=null;
            var errorLabel=new Label{AutoSize=false,Width=470,Height=48,ForeColor=Color.FromArgb(255,182,175)};
            using var errors=new ErrorProvider{ContainerControl=d,BlinkStyle=ErrorBlinkStyle.NeverBlink};
            panel.Controls.Add(new Label{Text="Арендатор / команда",AutoSize=true});panel.Controls.Add(tenant);
            if(actor.Role=="administrator"){panel.Controls.Add(new Label{Text="Цена за одну зону (₽)",AutoSize=true});panel.Controls.Add(price);}
            var save=new Button{Text="Сохранить",AutoSize=true};
            var cancel=new Button{Text="Отмена",AutoSize=true,DialogResult=DialogResult.Cancel};
            panel.Controls.Add(errorLabel);
            tenant.TextChanged+=(_,_)=>{errors.SetError(tenant,"");errorLabel.Text="";};
            price.TextChanged+=(_,_)=>{
                if(initialRole!="administrator")return;
                bool valid=OrderPriceInput.TryParse(price.Text,out _,out string message);
                errors.SetError(price,valid?"":message);
                errorLabel.Text=valid?"":message;
                price.BackColor=valid?SystemColors.Window:Color.FromArgb(255,225,222);
            };
            bool saving=false;
            d.FormClosing+=(_,e)=>{if(saving)e.Cancel=true;};
            save.Click+=async (_,_)=>{
                if(saving)return;
                errors.Clear();errorLabel.Text="";
                if(string.IsNullOrWhiteSpace(tenant.Text)||tenant.Text.Any(char.IsControl))
                {errorLabel.Text="Укажите арендатора (1–80 символов).";errors.SetError(tenant,errorLabel.Text);tenant.Focus();return;}
                newPrice=null;
                if(initialRole=="administrator")
                {
                    if(!OrderPriceInput.TryParse(price.Text,out decimal parsed,out string parseError))
                    {
                        errorLabel.Text=parseError;errors.SetError(price,parseError);
                        MessageBox.Show(d,parseError,"Некорректная стоимость",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                        price.Focus();return;
                    }
                    if(price.Text.Trim()!=initialPrice)newPrice=parsed;
                }
                try
                {
                    string name=tenant.Text.Trim();decimal? amount=newPrice;
                    saving=true;save.Enabled=cancel.Enabled=tenant.Enabled=price.Enabled=false;
                    await Task.Run(()=>db.Change(login,x.Id,"edit",name,amount));
                    saving=false;d.DialogResult=DialogResult.OK;
                }
                catch(Exception saveError){errorLabel.Text=HockeyRepository.Error(saveError);}
                finally{saving=false;if(!d.IsDisposed){save.Enabled=cancel.Enabled=tenant.Enabled=price.Enabled=true;}}
            };
            var buttons=new FlowLayoutPanel{AutoSize=true};buttons.Controls.Add(save);buttons.Controls.Add(cancel);panel.Controls.Add(buttons);d.AcceptButton=save;d.CancelButton=cancel;d.Controls.Add(panel);
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            await ReloadAsync();
            MessageBox.Show(this,"Изменения заказа сохранены.","Заказ",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        private async Task Export(bool pdf)
        {
            await ReloadAsync(); // Повторная проверка роли и актуальных данных перед экспортом.
            if(visible.Count==0){MessageBox.Show(this,"Нет заказов по выбранным фильтрам.","Отчёт",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            string ext=pdf?"pdf":"xlsx";
            using var dialog=new SaveFileDialog{Filter=pdf?"PDF (*.pdf)|*.pdf":"Excel (*.xlsx)|*.xlsx",
                FileName=(OwnOnly?"MyHockeyOrders":"HockeyOrders")+"."+ext,AddExtension=true,DefaultExt=ext,OverwritePrompt=true};
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            // После диалога сохранения ещё раз получаем разрешённую выборку.
            await ReloadAsync();
            if(visible.Count==0)throw new InvalidOperationException("Нет заказов по выбранным фильтрам.");
            var snapshot=visible.ToArray();
            string file=dialog.FileName,title=OwnOnly?"Мои заказы":"Все заказы",user=actor.Login,role=RoleLabel(actor.Role);
            await Task.Run(()=>{if(pdf)OrderPdf.Write(file,snapshot,title,user,role);else OrderExcel.Write(file,snapshot);});
            MessageBox.Show(this,$"Отчёт сохранён. Записей: {snapshot.Length}.",pdf?"PDF":"Excel",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
    }
}
