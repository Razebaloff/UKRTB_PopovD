using System.Globalization;

namespace LP_PopovD_App
{
    internal sealed class OrdersPanel : UserControl
    {
        private readonly string login;
        private readonly HockeyRepository db=new();
        private HockeyActor actor;
        private readonly string initialRole;
        private bool OwnOnly => initialRole == "user";
        private Button? viewButton, editButton, cancelButton, confirmButton, deleteButton;
        internal bool IsBusy=>operationBusy;
        internal event Action? AccessRevoked;
        private Control? detailsPanel;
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
        private bool updatingFilters,updatingGrid,operationBusy;
        private readonly FlowLayoutPanel top=new(){Dock=DockStyle.Top,Height=180,AutoScroll=true,WrapContents=true,Padding=new Padding(16,6,16,6)};
        private readonly Panel content=new(){Dock=DockStyle.Fill,Padding=new Padding(16,5,16,5)};
        private readonly Label heading=new(){Dock=DockStyle.Top,Height=48,TextAlign=ContentAlignment.MiddleCenter};
        private Font? interfaceFont,headingFont,gridFont;
        private Button? filtersToggle;
        private bool expandedFilters=true;
        private float lastScale;
        private readonly DateTimePicker from=new(){Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=120};
        private readonly DateTimePicker to=new(){Format=DateTimePickerFormat.Short,ShowCheckBox=true,Checked=false,Width=120};
        private readonly Label summary=new(){AutoSize=true,ForeColor=Color.White};
        private readonly TextBox last=new(){Width=150,MaxLength=100,PlaceholderText="Фамилия"};
        private readonly TextBox first=new(){Width=150,MaxLength=100,PlaceholderText="Имя"};
        private readonly TextBox middle=new(){Width=150,MaxLength=100,PlaceholderText="Отчество"};
        private readonly FlowLayoutPanel actions=new(){Dock=DockStyle.Bottom,Height=92,AutoScroll=true,WrapContents=true,Padding=new Padding(16,7,16,7)};
        private readonly FlowLayoutPanel footerInfo=new(){Dock=DockStyle.Bottom,Height=29,WrapContents=false,Padding=new Padding(16,0,16,0)};
        internal OrdersPanel(string login, bool userOnly=false, Guid? selectedOrder=null,(HockeyActor Actor,IReadOnlyList<HockeyOrder> Orders)? initialSnapshot=null)
        {
            this.login=login; var initial=initialSnapshot??db.OrderSnapshot(login,userOnly); actor=initial.Actor; initialRole=actor.Role;
            if(userOnly && !OwnOnly) throw new InvalidOperationException("Роль изменилась. Войдите заново.");
            Text=OwnOnly?"Территория хоккея — мои заказы":actor.Role=="manager"?"Территория хоккея — обработка заказов":"Территория хоккея — администрирование заказов";
            AutoScaleMode=AutoScaleMode.None;
            BackColor=IceDetailsPage.Background;ForeColor=IceDetailsPage.Ink;
            DoubleBuffered=true;Padding=new Padding(8,3,8,6);
            heading.Text=OwnOnly?"МОИ ЗАКАЗЫ":actor.Role=="manager"?"ОБРАБОТКА ЗАКАЗОВ":"ВСЕ ЗАКАЗЫ";
            heading.ForeColor=IceDetailsPage.Ink;
            top.BackColor=IceDetailsPage.Surface;actions.BackColor=IceDetailsPage.Background;footerInfo.BackColor=IceDetailsPage.Background;
            top.Controls.Add(new Label{AutoSize=true,Text="ФИЛЬТРЫ  ·  "+actor.Login+"  ·  "+RoleLabel(actor.Role),Padding=new Padding(0,6,8,0),ForeColor=IceDetailsPage.Muted});
            if(OwnOnly) search.PlaceholderText="Дата / время / зона / статус / цена";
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
            grid.BackgroundColor=IceDetailsPage.Background;grid.BorderStyle=BorderStyle.None;
            grid.EnableHeadersVisualStyles=false;
            grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
            grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor=Color.FromArgb(48,81,104);
            grid.ColumnHeadersDefaultCellStyle.BackColor=Color.FromArgb(24,78,112);
            grid.ColumnHeadersDefaultCellStyle.ForeColor=IceDetailsPage.Ink;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=Color.FromArgb(24,78,112);
            grid.DefaultCellStyle.BackColor=IceDetailsPage.Surface;
            grid.DefaultCellStyle.ForeColor=IceDetailsPage.Ink;
            grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(34,94,132);
            grid.DefaultCellStyle.SelectionForeColor=Color.White;
            grid.DefaultCellStyle.Padding=new Padding(7,3,7,3);
            grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(18,47,70);
            grid.RowTemplate.Height=42;
            grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight=42;
            grid.CellPainting+=PaintStatusCell;
            foreach(var name in new[]{"ID","Дата","Время","Зоны","Арендатор","Статус","Цена, ₽","Логин"})
            {var i=grid.Columns.Add(name,name);grid.Columns[i].SortMode=DataGridViewColumnSortMode.NotSortable;}
            grid.Columns[0].FillWeight=85;
            grid.Columns[1].FillWeight=95;grid.Columns[2].FillWeight=105;grid.Columns[3].FillWeight=85;
            grid.Columns[4].FillWeight=145;grid.Columns[5].FillWeight=105;grid.Columns[6].FillWeight=95;
            if(OwnOnly)grid.Columns[0].Visible=false;
            viewButton=AsyncButton("Детали заказа",ViewOrder);actions.Controls.Add(viewButton);
            grid.CellDoubleClick+=async (_,e)=>{if(e.RowIndex>=0)await RunOperation(ViewOrder);};
            if(initialRole=="manager"){confirmButton=AsyncButton("Подтвердить заказ",()=>Change("confirm"));actions.Controls.Add(confirmButton);}
            cancelButton=AsyncButton("Отменить заказ",()=>Change("cancel")); actions.Controls.Add(cancelButton);
            if(initialRole=="administrator"){editButton=AsyncButton("Изменить цену",Edit);actions.Controls.Add(editButton);}
            if(initialRole=="administrator"){deleteButton=AsyncButton("Удалить отменённый",()=>Change("delete"));actions.Controls.Add(deleteButton);}
            actions.Controls.Add(AsyncButton("Excel (.xlsx)",()=>Export(false)));
            actions.Controls.Add(AsyncButton("PDF (.pdf)",()=>Export(true)));
            filtersToggle=Button("Свернуть фильтры",ToggleFilters);actions.Controls.Add(filtersToggle);
            footerInfo.Controls.Add(summary);footerInfo.Controls.Add(hint);
            if(OwnOnly)grid.Columns[7].Visible=false;
            grid.SelectionChanged+=(_,_)=>UpdateActions();
            grid.VirtualMode=true;
            grid.CellValueNeeded+=(_,e)=>{
                if(e.RowIndex<0||e.RowIndex>=visible.Count)return;
                var x=visible[e.RowIndex];
                e.Value=e.ColumnIndex switch {0=>x.Id,1=>x.Date.ToString("dd.MM.yyyy"),2=>TrainingSchedule.Slots[x.Slot].Label,3=>Zones(x.Zones),4=>x.Tenant,5=>x.Status,6=>x.Price.ToString("N2"),7=>x.Login,_=>null};
            };
            WrapFilterFields();
            content.Controls.Add(grid);
            Controls.Add(content);Controls.Add(footerInfo);Controls.Add(actions);Controls.Add(top);Controls.Add(heading);
            SizeChanged+=(_,_)=>ApplyLayout();
            ApplyLayout();
            orders=initial.Orders;Filter();
            if(selectedOrder.HasValue)
            {
                int index=visible.FindIndex(x=>x.Id==selectedOrder.Value);
                if(index>=0){grid.CurrentCell=grid.Rows[index].Cells[1];grid.Rows[index].Selected=true;}
            }
        }
        // A single ice-blue frame encloses each native editor; keep the
        // operating-system keyboard, date picker and numeric input behavior.
        private sealed class IceFilterFrame:Panel
        {
            internal Control Editor{get;}
            internal IceFilterFrame(Control editor)
            {
                Editor=editor;Margin=new Padding(3);Padding=new Padding(8,3,8,3);
                BackColor=IceDetailsPage.Surface;DoubleBuffered=true;
                Controls.Add(editor);
                editor.Enter+=(_,_)=>Invalidate();editor.Leave+=(_,_)=>Invalidate();
                editor.SizeChanged+=(_,_)=>CenterEditor();
            }
            internal void SetFrameSize(int width,int height)
            {Size=new Size(width,height);CenterEditor();}
            private void CenterEditor()
            {
                Editor.Bounds=new Rectangle(8,Math.Max(2,(Height-Editor.Height)/2),Math.Max(1,Width-16),Editor.Height);
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                if(Width<4||Height<4)return;
                e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var shape=JerseyDrawing.Capsule(new RectangleF(1,1,Width-2,Height-2));
                using var fill=new SolidBrush(Color.FromArgb(22,52,77));
                using var pen=new Pen(Editor.ContainsFocus?Color.FromArgb(139,216,255):Color.FromArgb(82,132,167),1.4f);
                e.Graphics.FillPath(fill,shape);e.Graphics.DrawPath(pen,shape);
            }
        }
        private void WrapFilterFields()
        {
            top.SuspendLayout();
            try
            {
                foreach(var editor in top.Controls.Cast<Control>().Where(c=>c is TextBox or ComboBox or NumericUpDown or DateTimePicker).ToArray())
                {
                    int position=top.Controls.GetChildIndex(editor);
                    bool flowBreak=top.GetFlowBreak(editor);
                    top.Controls.Remove(editor);
                    var frame=new IceFilterFrame(editor);
                    if(editor is TextBox edit)edit.BorderStyle=BorderStyle.None;
                    if(editor is NumericUpDown numeric)numeric.BorderStyle=BorderStyle.None;
                    if(editor is ComboBox choice)choice.FlatStyle=FlatStyle.Flat;
                    if(editor is DateTimePicker date)
                    {
                        date.CalendarForeColor=IceDetailsPage.Ink;
                        date.CalendarMonthBackground=IceDetailsPage.Surface;
                        date.CalendarTitleBackColor=Color.FromArgb(24,78,112);
                        date.CalendarTitleForeColor=IceDetailsPage.Ink;
                    }
                    top.Controls.Add(frame);top.Controls.SetChildIndex(frame,position);
                    top.SetFlowBreak(frame,flowBreak);
                }
            }
            finally{top.ResumeLayout(true);}
        }
        internal void SetReturnAction(Action action)
        {
            actions.Controls.Add(Button("НАЗАД",action));
            lastScale=0;ApplyLayout();
        }
        private void ToggleFilters()
        {
            expandedFilters=!expandedFilters;
            top.Visible=expandedFilters;
            if(filtersToggle!=null)filtersToggle.Text=expandedFilters?"Свернуть фильтры":"Показать фильтры";
            PerformLayout();
        }
        private void ApplyLayout()
        {
            if(Width<100||Height<100)return;
            float scale=Math.Clamp(Width/1250f,.85f,1.65f);
            SuspendLayout();top.SuspendLayout();actions.SuspendLayout();
            try
            {
                if(Math.Abs(lastScale-scale)>.025f)
                {
                    lastScale=scale;
                    var old=interfaceFont;var oldHeading=headingFont;var oldGrid=gridFont;
                    interfaceFont=new Font(RinkTypography.FamilyName,Math.Max(15,17*scale),GraphicsUnit.Pixel);
                    headingFont=new Font(RinkTypography.FamilyName,Math.Max(24,30*scale),FontStyle.Bold,GraphicsUnit.Pixel);
                    gridFont=new Font(RinkTypography.FamilyName,Math.Max(15,18*scale),GraphicsUnit.Pixel);
                    Font=interfaceFont;heading.Font=headingFont;grid.Font=gridFont;
                    grid.ColumnHeadersDefaultCellStyle.Font=interfaceFont;
                    grid.DefaultCellStyle.Font=gridFont;
                    foreach(var control in top.Controls.Cast<Control>().Concat(actions.Controls.Cast<Control>()))
                    {
                        if(control is CapsuleButton capsule){capsule.SetScale(scale*.9f);capsule.AutoSize=false;capsule.Width=(int)(Math.Max(135,control.Text.Length*8+32)*scale);capsule.Height=(int)(42*scale);}
                        else if(control is IceFilterFrame frame)
                        {
                            var editor=frame.Editor;editor.Font=interfaceFont;
                            int w=editor==search?290:editor==from||editor==to?160:editor==slotFilter?175:editor==minPrice||editor==maxPrice?142:170;
                            frame.SetFrameSize((int)(w*scale),Math.Max(editor.Height+10,(int)(39*scale)));
                        }
                    }
                    int row=(int)(46*scale);
                    grid.RowTemplate.Height=row;grid.ColumnHeadersHeight=row;
                    // Virtual rows use the shared template; do not materialize every order on resize.
                    old?.Dispose();oldHeading?.Dispose();oldGrid?.Dispose();
                }
                heading.Height=(int)(48*scale);
                top.Height=Math.Clamp((int)(203*scale),90,Math.Max(90,Height*42/100));
                actions.Height=Math.Clamp((int)(100*scale),54,Math.Max(54,Height*24/100));
                footerInfo.Height=(int)(31*scale);
            }
            finally{top.ResumeLayout(true);actions.ResumeLayout(true);ResumeLayout(true);}
        }
        private void PaintStatusCell(object? sender,DataGridViewCellPaintingEventArgs e)
        {
            if(e.RowIndex<0||e.ColumnIndex!=5||e.Graphics==null)return;
            e.PaintBackground(e.ClipBounds,true);
            string value=e.FormattedValue?.ToString()??"";
            Color color=value switch{"Подтверждён"=>Color.FromArgb(30,112,105),"Отменён"=>Color.FromArgb(119,56,70),"Новый"=>Color.FromArgb(112,82,42),_=>Color.FromArgb(60,82,101)};
            var r=Rectangle.Inflate(e.CellBounds,-5,-7);
            if(r.Width>4&&r.Height>4)
            {
                var old=e.Graphics.SmoothingMode;e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using var shape=JerseyDrawing.Capsule(r);using var brush=new SolidBrush(color);
                e.Graphics.FillPath(brush,shape);e.Graphics.SmoothingMode=old;
                TextRenderer.DrawText(e.Graphics,value,grid.Font,r,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            }
            e.Handled=true;
        }
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if(disposing){interfaceFont?.Dispose();headingFont?.Dispose();gridFont?.Dispose();}
        }
        private static string RoleLabel(string role)=>role switch{"administrator"=>"Администратор","manager"=>"Менеджер",_=>"Пользователь"};
        private Button Button(string title,Action act)
        {
            var b=new CapsuleButton{Text=title,AutoSize=true,MinimumSize=new Size(110,36),Primary=true,ForeColor=Color.White,Margin=new Padding(4)};
            b.Click+=(_,_)=>{try{act();}catch(Exception e){hint.Text=HockeyRepository.Error(e);}};
            return b;
        }
        private Button AsyncButton(string title,Func<Task> act)
        {
            var b=new CapsuleButton{Text=title,AutoSize=true,MinimumSize=new Size(110,36),Primary=true,ForeColor=Color.White,Margin=new Padding(4)};
            b.Click+=async (_,_)=>await RunOperation(act);
            return b;
        }
        private async Task RunOperation(Func<Task> action)
        {
            if(operationBusy)return;
            operationBusy=true;top.Enabled=grid.Enabled=actions.Enabled=false;UseWaitCursor=true;
            try{await action();}
            catch(Exception e){if(!IsDisposed&&!Disposing)hint.Text=HockeyRepository.Error(e);}
            finally{operationBusy=false;if(!IsDisposed&&!Disposing){top.Enabled=grid.Enabled=actions.Enabled=true;UseWaitCursor=false;UpdateActions();}}
        }
        private void VerifyRole(HockeyActor current)
        {
            if(current.Role==initialRole){actor=current;return;}
            orders=Array.Empty<HockeyOrder>();visible.Clear();grid.RowCount=0;AccessRevoked?.Invoke();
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

            if(confirmButton!=null)confirmButton.Enabled=allowed&&x!.Status=="Новый"&&start>now;
            if(deleteButton!=null)deleteButton.Enabled=allowed&&x!.Status=="Отменён";
            hint.Text=x==null?"Выберите заказ в таблице.":x.Status=="Новый"?"Ожидает подтверждения менеджером.":x.Status=="Подтверждён"?(end<=now?"Сеанс завершён.":"Заказ подтверждён."):"Заказ завершён или отменён.";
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
            filterHint.Text=filter.Error??(OwnOnly?"Поиск по дате, времени, зоне, статусу и цене.":"Поиск по нескольким полям: слова могут находиться в разных столбцах.");
            Guid? selected=grid.CurrentRow is {Index:>=0} previous&&previous.Index<visible.Count?visible[previous.Index].Id:null;
            visible=OrderQuery.Apply(orders,filter,keys,OwnOnly?actor.Id:null);
            updatingGrid=true;
            try{grid.RowCount=visible.Count;grid.Invalidate();}
            finally{updatingGrid=false;}
            if(selected.HasValue)
            {
                int index=visible.FindIndex(x=>x.Id==selected.Value);
                if(index>=0){grid.CurrentCell=grid.Rows[index].Cells[1];grid.Rows[index].Selected=true;}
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
            if(IsDisposed||Disposing)return;
            if(detailsPanel!=null){Controls.Remove(detailsPanel);detailsPanel.Dispose();}
            var dialog=new IceDetailsPage("ДЕТАЛИ ЗАКАЗА");
            dialog.AddSection("БРОНИРОВАНИЕ");
            dialog.AddField("Дата",x.Date.ToString("dd.MM.yyyy"));
            dialog.AddField("Время",TrainingSchedule.Slots[x.Slot].Label+"  ·  60 минут");
            dialog.AddField("Тренировочная зона",Zones(x.Zones));
            dialog.AddField("Статус",x.Status);
            dialog.AddSection("АРЕНДАТОР И СТОИМОСТЬ");
            dialog.AddField("Арендатор",x.Tenant);
            dialog.AddField("Стоимость",x.Price.ToString("N2")+" ₽");
            dialog.AddField("Оплата","Не предусмотрена учебной версией");
            dialog.AddSection("РЕКВИЗИТЫ");
            dialog.AddField("ID заказа",x.Id.ToString());
            dialog.AddField("Логин",x.Login);
            dialog.AddAction("К СПИСКУ ЗАКАЗОВ",false,()=>
            {
                Controls.Remove(dialog);detailsPanel=null;dialog.Dispose();
                heading.Visible=content.Visible=actions.Visible=footerInfo.Visible=true;top.Visible=expandedFilters;grid.Focus();
            });
            dialog.Visible=false;detailsPanel=dialog;Controls.Add(dialog);
            heading.Visible=content.Visible=top.Visible=actions.Visible=footerInfo.Visible=false;
            dialog.Visible=true;dialog.BringToFront();
        }
        private async Task Change(string action)
        {
            var x=await RefreshSelected();
            if((OwnOnly&&(x.Owner!=actor.Id || action!="cancel")) || (initialRole=="manager"&&action is not ("confirm" or "cancel")) || (initialRole=="administrator"&&action is not ("cancel" or "delete"))) throw new InvalidOperationException("Операция недоступна.");
            string verb=action switch {"delete"=>"Безвозвратно удалить отменённый заказ","cancel"=>"Отменить заказ","confirm"=>"Подтвердить заказ",_=>throw new InvalidOperationException("Операция недоступна.")};
            if(FindForm() is not Form1 host || !await host.ConfirmInternalAsync($"{verb}?\n{x.Date:dd.MM.yyyy} · {TrainingSchedule.Slots[x.Slot].Label} · {Zones(x.Zones)}\nID: {x.Id}"))return;
            await Task.Run(()=>db.Change(login,x.Id,action));await ReloadAsync();
            string success=action switch {"delete"=>"Заказ удалён.","cancel"=>"Заказ отменён.","confirm"=>"Заказ подтверждён.",_=>"Операция выполнена."};
            hint.Text=success;
        }
        private async Task Edit()
        {
            var x=await RefreshSelected();
            if(initialRole!="administrator")throw new InvalidOperationException("Изменение цены доступно только администратору.");
            using var d=new Form{Text="Изменение заказа",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(550,420),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=BackColor,ForeColor=ForeColor};
            var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(12)};
            panel.Controls.Add(new Label{Text="ID заказа (не изменяется)",AutoSize=true});
            panel.Controls.Add(new TextBox{Width=470,Text=x.Id.ToString(),ReadOnly=true});
            panel.Controls.Add(new Label{Text=$"{x.Date:dd.MM.yyyy} · {TrainingSchedule.Slots[x.Slot].Label} · {Zones(x.Zones)} · {x.Status}",AutoSize=true});
            var tenant=new TextBox{Width=470,ReadOnly=true,Text=x.Tenant};
            // Текстовое поле сохраняет введённое значение: отрицательная цена не заменяется нулём.
            string initialPrice=(x.Price/(x.Zones==3?2:1)).ToString("0.##",CultureInfo.GetCultureInfo("ru-RU"));
            var price=new TextBox{Width=180,MaxLength=32,Text=initialPrice,AccessibleName="Цена за одну зону"};
            decimal? newPrice=null;
            var errorLabel=new Label{AutoSize=false,Width=470,Height=48,ForeColor=Color.FromArgb(255,182,175)};
            using var errors=new ErrorProvider{ContainerControl=d,BlinkStyle=ErrorBlinkStyle.NeverBlink};
            panel.Controls.Add(new Label{Text="Арендатор (не изменяется)",AutoSize=true});panel.Controls.Add(tenant);
            if(actor.Role=="administrator"){panel.Controls.Add(new Label{Text="Цена за одну зону (₽)",AutoSize=true});panel.Controls.Add(price);}
            var save=new CapsuleButton{Text="Сохранить",AutoSize=true,MinimumSize=new Size(140,38),Primary=true,ForeColor=Color.White};
            var cancel=new CapsuleButton{Text="Отмена",AutoSize=true,MinimumSize=new Size(140,38),DialogResult=DialogResult.Cancel};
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

                newPrice=null;
                if(initialRole=="administrator")
                {
                    if(!OrderPriceInput.TryParse(price.Text,out decimal parsed,out string parseError))
                    {
                        errorLabel.Text=parseError;errors.SetError(price,parseError);
                        // Ошибка уже показана рядом с полем.
                        price.Focus();return;
                    }
                    if(price.Text.Trim()!=initialPrice)newPrice=parsed;
                }
                try
                {
                    decimal? amount=newPrice;
                    saving=true;save.Enabled=cancel.Enabled=tenant.Enabled=price.Enabled=false;
                    await Task.Run(()=>db.Change(login,x.Id,"edit",null,amount));
                    saving=false;d.DialogResult=DialogResult.OK;d.Close();
                }
                catch(Exception saveError){errorLabel.Text=HockeyRepository.Error(saveError);}
                finally{saving=false;if(!d.IsDisposed){save.Enabled=cancel.Enabled=tenant.Enabled=price.Enabled=true;}}
            };
            var buttons=new FlowLayoutPanel{AutoSize=true};buttons.Controls.Add(save);buttons.Controls.Add(cancel);panel.Controls.Add(buttons);d.AcceptButton=save;d.CancelButton=cancel;d.Controls.Add(panel);
            cancel.Click+=(_,_)=>{if(!saving){d.DialogResult=DialogResult.Cancel;d.Close();}};
            if(FindForm() is not Form1 host || await host.ShowInternalFormAsync(d)!=DialogResult.OK)return;
            await ReloadAsync();
            hint.Text="Изменения заказа сохранены.";
        }
        private async Task Export(bool pdf)
        {
            await ReloadAsync(); // Повторная проверка роли и актуальных данных перед экспортом.
            if(visible.Count==0){hint.Text="Нет заказов по выбранным фильтрам.";return;}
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
            hint.Text=$"Отчёт сохранён. Записей: {snapshot.Length}.";
        }
    }
}
