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
        private Button? editButton, cancelButton, receiveButton;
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
            Text=OwnOnly?"Территория хоккея — мои заказы":"Территория хоккея — профиль и заказы";
            StartPosition=FormStartPosition.CenterParent; Size=new Size(1220,720); MinimumSize=new Size(860,520);
            BackColor=Color.FromArgb(12,34,57); ForeColor=Color.White; Font=new Font("Segoe UI",10);
            var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=OwnOnly?114:132,AutoScroll=true,WrapContents=true,Padding=new Padding(10)};
            top.Controls.Add(new Label{AutoSize=true,Text=OwnOnly?"МОИ ЗАКАЗЫ  ·  "+actor.Login+"  ·  Только ваши бронирования":actor.Login+" · "+RoleLabel(actor.Role)+" · "+actor.Email,Padding=new Padding(0,6,8,0)});
            if(!OwnOnly)
            {
                last.Text=actor.Last; first.Text=actor.First; middle.Text=actor.Middle;
                top.Controls.AddRange(new Control[]{last,first,middle,Button("Сохранить профиль",()=>{db.Profile(login,last.Text,first.Text,middle.Text);Reload();})});
            }
            else search.PlaceholderText="Арендатор / дата / ID";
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
            if(actor.Role!="user") actions.Controls.Add(Button("Подтвердить",()=>Change("confirm")));
            cancelButton=Button(OwnOnly?"Отменить заказ":"Отменить",()=>Change("cancel")); actions.Controls.Add(cancelButton);
            receiveButton=Button(OwnOnly?"Подтвердить получение":"Получен",()=>Change("receive")); actions.Controls.Add(receiveButton);
            editButton=Button(OwnOnly?"Изменить арендатора":"Изменить",Edit); actions.Controls.Add(editButton);
            if(actor.Role=="administrator")
            {
                actions.Controls.Add(Button("Удалить отменённый",()=>Change("delete")));
                actions.Controls.Add(Button("Роли",()=>{using var roles=new RolesForm(login);roles.ShowDialog(this);Reload();}));
            }
            actions.Controls.Add(Button("Excel (.xlsx)",Export));
            actions.Controls.Add(Button("Закрыть",Close));actions.Controls.Add(summary);
            if(OwnOnly){grid.Columns[7].Visible=false;actions.Controls.Add(hint);grid.SelectionChanged+=(_,_)=>UpdateActions();}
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
            if(!OwnOnly || editButton==null || cancelButton==null || receiveButton==null)return;
            HockeyOrder? x=grid.CurrentRow is {Index:>=0} row && row.Index<visible.Count?visible[row.Index]:null;
            DateTime now=TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow,"Ekaterinburg Standard Time");
            bool own=x!=null&&x.Owner==actor.Id;
            DateTime start=own?x!.Date.Date.Add(TrainingSchedule.Slots[x.Slot].Start.ToTimeSpan()):DateTime.MinValue;
            DateTime end=own?x!.Date.Date.Add(TrainingSchedule.Slots[x.Slot].End.ToTimeSpan()):DateTime.MinValue;
            editButton.Enabled=own&&x!.Status=="Новый";
            cancelButton.Enabled=own&&(x!.Status is "Новый" or "Подтверждён")&&start>now;
            receiveButton.Enabled=own&&x!.Status=="Подтверждён"&&end<=now;
            hint.Text=x==null?"Выберите заказ в таблице.":x.Status=="Новый"?"Ожидает подтверждения менеджером.":x.Status=="Подтверждён"?"Получение доступно после окончания сеанса.":"Заказ завершён или отменён.";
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
            grid.Rows.Clear();
            foreach(var x in visible)grid.Rows.Add(x.Id,x.Date.ToString("dd.MM.yyyy"),TrainingSchedule.Slots[x.Slot].Label,Zones(x.Zones),x.Tenant,x.Status,x.Price.ToString("N2"),x.Login);
            summary.Text=$"Записей: {visible.Count} · сумма: {visible.Sum(x=>x.Price):N2} ₽";
            UpdateActions();
        }
        internal static string Zones(int z)=>z==3?"Обе зоны":$"Зона {z}";
        private HockeyOrder Selected()=>grid.CurrentRow is {Index:>=0} row&&row.Index<visible.Count?visible[row.Index]:throw new InvalidOperationException("Выберите заказ.");
        private void Change(string action)
        {
            var x=Selected();
            if(OwnOnly&&(x.Owner!=actor.Id || action is not ("cancel" or "receive"))) throw new InvalidOperationException("Операция недоступна.");
            if(MessageBox.Show(this,"Выполнить операцию для выбранного заказа?","Подтверждение",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            db.Change(login,x.Id,action);Reload();
        }
        private void Edit()
        {
            var x=Selected();
            if(OwnOnly&&(x.Owner!=actor.Id||x.Status!="Новый"))throw new InvalidOperationException("Изменять можно только свой новый заказ.");
            using var d=new Form{Text="Изменение заказа",StartPosition=FormStartPosition.CenterParent,Size=new Size(460,250),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=BackColor,ForeColor=ForeColor};
            var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(12)};
            var tenant=new TextBox{Width=390,MaxLength=80,Text=x.Tenant};
            var price=new NumericUpDown{Width=180,DecimalPlaces=2,Maximum=9999999999.99m,Value=x.Price/(x.Zones==3?2:1)};
            panel.Controls.Add(new Label{Text="Арендатор / команда",AutoSize=true});panel.Controls.Add(tenant);
            if(actor.Role=="administrator"){panel.Controls.Add(new Label{Text="Цена за одну зону (₽)",AutoSize=true});panel.Controls.Add(price);}
            var save=new Button{Text="Сохранить",AutoSize=true,DialogResult=DialogResult.OK};panel.Controls.Add(save);d.AcceptButton=save;d.Controls.Add(panel);
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            db.Change(login,x.Id,"edit",tenant.Text,actor.Role=="administrator"?price.Value:null);Reload();
        }
        private void Export()
        {
            Reload();
            using var dialog=new SaveFileDialog{Filter="Excel (*.xlsx)|*.xlsx",FileName=OwnOnly?"MyHockeyOrders.xlsx":"HockeyOrders.xlsx",AddExtension=true,DefaultExt="xlsx"};
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            OrderExcel.Write(dialog.FileName,visible);
            MessageBox.Show(this,"Отчёт сохранён.","Excel",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
    }
}
