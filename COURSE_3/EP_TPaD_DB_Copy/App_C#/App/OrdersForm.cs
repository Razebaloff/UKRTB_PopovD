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
        private readonly TextBox search=new(){Width=170,PlaceholderText="Арендатор / логин / ID"};
        private readonly ComboBox status=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=135};
        private readonly ComboBox zone=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=110};
        private readonly ComboBox sort=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=165};
        private readonly DateTimePicker from=new(){Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=120};
        private readonly DateTimePicker to=new(){Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=120};
        private readonly Label summary=new(){AutoSize=true,ForeColor=Color.White};
        private readonly TextBox last=new(){Width=150,MaxLength=100,PlaceholderText="Фамилия"};
        private readonly TextBox first=new(){Width=150,MaxLength=100,PlaceholderText="Имя"};
        private readonly TextBox middle=new(){Width=150,MaxLength=100,PlaceholderText="Отчество"};
        private readonly FlowLayoutPanel actions=new(){Dock=DockStyle.Bottom,Height=84,AutoScroll=true,WrapContents=true,Padding=new Padding(10)};
        internal OrdersForm(string login, bool userOnly=false, Guid? selectedOrder=null)
        {
            this.login=login; actor=db.Actor(login); initialRole=actor.Role;
            if(userOnly && !OwnOnly) throw new InvalidOperationException("Роль изменилась. Войдите заново.");
            Text=OwnOnly?"Территория хоккея — мои заказы":actor.Role=="manager"?"Территория хоккея — обработка заказов":"Территория хоккея — администрирование заказов";
            StartPosition=FormStartPosition.CenterParent; Size=new Size(1220,720); MinimumSize=new Size(860,520);
            BackColor=Color.FromArgb(12,34,57); ForeColor=Color.White; Font=new Font("Segoe UI",10);
            var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=114,AutoScroll=true,WrapContents=true,Padding=new Padding(10)};
            top.Controls.Add(new Label{AutoSize=true,Text=OwnOnly?"МОИ ЗАКАЗЫ  ·  "+actor.Login+"  ·  Только ваши бронирования":actor.Login+" · "+RoleLabel(actor.Role)+" · "+actor.Email,Padding=new Padding(0,6,8,0)});
            if(OwnOnly) search.PlaceholderText="Арендатор / дата / ID";
            top.SetFlowBreak(top.Controls[top.Controls.Count-1],true);
            status.Items.AddRange(new object[]{"Все статусы","Новый","Подтверждён","Отменён","Получен"}); status.SelectedIndex=0;
            zone.Items.AddRange(new object[]{"Все зоны","Зона 1","Зона 2","Обе зоны"}); zone.SelectedIndex=0;
            sort.Items.AddRange(new object[]{"Дата, время, зона","Статус, дата, время","Цена ↓, дата, время","Арендатор, дата, время"});sort.SelectedIndex=0;
            top.Controls.AddRange(new Control[]{search,status,zone,new Label{Text="С",AutoSize=true},from,new Label{Text="По",AutoSize=true},to,sort,Button("Обновить",Reload)});
            search.TextChanged+=(_,_)=>Filter(); status.SelectedIndexChanged+=(_,_)=>Filter();zone.SelectedIndexChanged+=(_,_)=>Filter();
            sort.SelectedIndexChanged+=(_,_)=>Filter();from.ValueChanged+=(_,_)=>Filter();to.ValueChanged+=(_,_)=>Filter();
            grid.BackgroundColor=Color.FromArgb(226,242,251); grid.BorderStyle=BorderStyle.None;
            grid.EnableHeadersVisualStyles=false;grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(26,87,123);grid.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
            grid.DefaultCellStyle.ForeColor=Color.FromArgb(12,34,57);
            foreach(var name in new[]{"ID","Дата","Время","Зоны","Арендатор","Статус","Цена, ₽","Логин"})
            {var i=grid.Columns.Add(name,name);grid.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
            grid.Columns[0].FillWeight=150;
            viewButton=Button("Просмотреть заказ",ViewOrder);actions.Controls.Add(viewButton);
            grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0){try{ViewOrder();}catch(Exception error){MessageBox.Show(this,HockeyRepository.Error(error),"Заказ",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}};
            if(initialRole=="manager"){confirmButton=Button("Подтвердить заказ",()=>Change("confirm"));actions.Controls.Add(confirmButton);}
            cancelButton=Button("Отменить заказ",()=>Change("cancel")); actions.Controls.Add(cancelButton);
            if(OwnOnly){receiveButton=Button("Подтвердить получение",()=>Change("receive"));actions.Controls.Add(receiveButton);}
            if(OwnOnly||initialRole=="administrator"){editButton=Button(OwnOnly?"Изменить арендатора":"Изменить данные и цену",Edit);actions.Controls.Add(editButton);}
            if(initialRole=="administrator"){deleteButton=Button("Удалить отменённый",()=>Change("delete"));actions.Controls.Add(deleteButton);}
            actions.Controls.Add(Button("Excel (.xlsx)",()=>Export(false)));
            actions.Controls.Add(Button("PDF (.pdf)",()=>Export(true)));
            actions.Controls.Add(Button("Закрыть",Close));actions.Controls.Add(summary);
            if(OwnOnly)grid.Columns[7].Visible=false;
            actions.Controls.Add(hint);grid.SelectionChanged+=(_,_)=>UpdateActions();
            Controls.Add(grid);Controls.Add(actions);Controls.Add(top);
            Reload();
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
        private void Reload()
        {
            actor=db.Actor(login);
            if(actor.Role!=initialRole){orders=Array.Empty<HockeyOrder>();visible.Clear();grid.Rows.Clear();Close();throw new InvalidOperationException("Роль изменилась. Войдите заново.");}
            orders=db.Orders(login, ownOnly: OwnOnly);Filter();
        }
        private void UpdateActions()
        {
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
        private void Filter()
        {
            string q=search.Text.Trim();
            var list=orders.Where(x=>q.Length==0||x.Tenant.Contains(q,StringComparison.CurrentCultureIgnoreCase)||(!OwnOnly&&x.Login.Contains(q,StringComparison.CurrentCultureIgnoreCase))||x.Date.ToString("dd.MM.yyyy").Contains(q,StringComparison.OrdinalIgnoreCase)||x.Id.ToString().Contains(q,StringComparison.OrdinalIgnoreCase))
                .Where(x=>status.SelectedIndex<=0||x.Status==(string)status.SelectedItem!)
                .Where(x=>zone.SelectedIndex<=0||x.Zones==zone.SelectedIndex)
                .Where(x=>(!from.Checked||x.Date>=from.Value.Date)&&(!to.Checked||x.Date<=to.Value.Date));
            visible=(sort.SelectedIndex switch {
                1=>list.OrderBy(x=>x.Status).ThenBy(x=>x.Date).ThenBy(x=>x.Slot),
                2=>list.OrderByDescending(x=>x.Price).ThenBy(x=>x.Date).ThenBy(x=>x.Slot),
                3=>list.OrderBy(x=>x.Tenant).ThenBy(x=>x.Date).ThenBy(x=>x.Slot),
                _=>list.OrderBy(x=>x.Date).ThenBy(x=>x.Slot).ThenBy(x=>x.Zones)
            }).ToList();
            Guid? selected=grid.CurrentRow?.Cells[0].Value is Guid id?id:null;
            grid.Rows.Clear();
            foreach(var x in visible)grid.Rows.Add(x.Id,x.Date.ToString("dd.MM.yyyy"),TrainingSchedule.Slots[x.Slot].Label,Zones(x.Zones),x.Tenant,x.Status,x.Price.ToString("N2"),x.Login);
            if(selected.HasValue)
            {
                int index=visible.FindIndex(x=>x.Id==selected.Value);
                if(index>=0){grid.CurrentCell=grid.Rows[index].Cells[0];grid.Rows[index].Selected=true;}
            }
            summary.Text=$"Записей: {visible.Count} · сумма: {visible.Sum(x=>x.Price):N2} ₽";
            UpdateActions();
        }
        internal static string Zones(int z)=>z==3?"Обе зоны":$"Зона {z}";
        private HockeyOrder Selected()=>grid.CurrentRow is {Index:>=0} row&&row.Index<visible.Count?visible[row.Index]:throw new InvalidOperationException("Выберите заказ.");
        // Повторно читаем заказ по неизменяемому идентификатору и текущей роли.
        private HockeyOrder RefreshSelected()
        {
            Guid id=Selected().Id;
            Reload();
            return orders.FirstOrDefault(x=>x.Id==id)
                ?? throw new InvalidOperationException("Заказ удалён или больше недоступен.");
        }
        private void ViewOrder()
        {
            var x=RefreshSelected();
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
        private void Change(string action)
        {
            var x=RefreshSelected();
            if((OwnOnly&&(x.Owner!=actor.Id || action is not ("cancel" or "receive"))) || (initialRole=="manager"&&action is not ("confirm" or "cancel")) || (initialRole=="administrator"&&action is not ("cancel" or "delete"))) throw new InvalidOperationException("Операция недоступна.");
            string verb=action switch {"delete"=>"Безвозвратно удалить отменённый заказ","cancel"=>"Отменить заказ","confirm"=>"Подтвердить заказ","receive"=>"Подтвердить получение услуги",_=>throw new InvalidOperationException("Операция недоступна.")};
            if(MessageBox.Show(this,$"{verb}?\n{x.Date:dd.MM.yyyy} · {TrainingSchedule.Slots[x.Slot].Label} · {Zones(x.Zones)}\nID: {x.Id}","Подтверждение",MessageBoxButtons.YesNo,action=="delete"?MessageBoxIcon.Warning:MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            db.Change(login,x.Id,action);Reload();
        }
        private void Edit()
        {
            var x=RefreshSelected();
            if(initialRole=="manager" || (OwnOnly&&(x.Owner!=actor.Id||x.Status!="Новый")))throw new InvalidOperationException("Изменять можно только свой новый заказ.");
            using var d=new Form{Text="Изменение заказа",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(520,360),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=BackColor,ForeColor=ForeColor};
            var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(12)};
            panel.Controls.Add(new Label{Text="ID заказа (не изменяется)",AutoSize=true});
            panel.Controls.Add(new TextBox{Width=470,Text=x.Id.ToString(),ReadOnly=true});
            panel.Controls.Add(new Label{Text=$"{x.Date:dd.MM.yyyy} · {TrainingSchedule.Slots[x.Slot].Label} · {Zones(x.Zones)} · {x.Status}",AutoSize=true});
            var tenant=new TextBox{Width=470,MaxLength=80,Text=x.Tenant};
            var price=new NumericUpDown{Width=180,DecimalPlaces=2,Maximum=9999999999.99m,Value=x.Price/(x.Zones==3?2:1)};
            panel.Controls.Add(new Label{Text="Арендатор / команда",AutoSize=true});panel.Controls.Add(tenant);
            if(actor.Role=="administrator"){panel.Controls.Add(new Label{Text="Цена за одну зону (₽)",AutoSize=true});panel.Controls.Add(price);}
            var save=new Button{Text="Сохранить",AutoSize=true};
            var cancel=new Button{Text="Отмена",AutoSize=true,DialogResult=DialogResult.Cancel};
            save.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(tenant.Text)){MessageBox.Show(d,"Укажите арендатора.");tenant.Focus();return;}d.DialogResult=DialogResult.OK;};
            var buttons=new FlowLayoutPanel{AutoSize=true};buttons.Controls.Add(save);buttons.Controls.Add(cancel);panel.Controls.Add(buttons);d.AcceptButton=save;d.CancelButton=cancel;d.Controls.Add(panel);
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            db.Change(login,x.Id,"edit",tenant.Text.Trim(),initialRole=="administrator"?price.Value:null);Reload();
        }
        private void Export(bool pdf)
        {
            Reload(); // Повторная проверка роли и актуальных данных перед экспортом.
            if(visible.Count==0){MessageBox.Show(this,"Нет заказов по выбранным фильтрам.","Отчёт",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            string ext=pdf?"pdf":"xlsx";
            using var dialog=new SaveFileDialog{Filter=pdf?"PDF (*.pdf)|*.pdf":"Excel (*.xlsx)|*.xlsx",
                FileName=(OwnOnly?"MyHockeyOrders":"HockeyOrders")+"."+ext,AddExtension=true,DefaultExt=ext,OverwritePrompt=true};
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            // После диалога сохранения ещё раз получаем разрешённую выборку.
            Reload();
            if(visible.Count==0)throw new InvalidOperationException("Нет заказов по выбранным фильтрам.");
            var snapshot=visible.ToArray();
            if(pdf) OrderPdf.Write(dialog.FileName,snapshot,OwnOnly?"Мои заказы":"Все заказы",actor.Login,RoleLabel(actor.Role));
            else OrderExcel.Write(dialog.FileName,snapshot);
            MessageBox.Show(this,$"Отчёт сохранён. Записей: {snapshot.Length}.",pdf?"PDF":"Excel",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
    }
}
