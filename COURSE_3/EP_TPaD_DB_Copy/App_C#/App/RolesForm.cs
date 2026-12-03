namespace LP_PopovD_App
{
    // Справочник только для чтения. Служебные права назначает владелец БД.
    internal sealed class RolesForm : Form
    {
        internal RolesForm(string login)
        {
            var db=new HockeyRepository();
            Text="Территория хоккея — учётные записи";Size=new Size(780,480);StartPosition=FormStartPosition.CenterParent;
            BackColor=Color.FromArgb(12,34,57);ForeColor=Color.White;Font=new Font("Segoe UI",10);
            var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false,VirtualMode=true,BackgroundColor=Color.FromArgb(226,242,251)};
            grid.DefaultCellStyle.ForeColor=Color.FromArgb(12,34,57);
            grid.Columns.Add("id","ID");grid.Columns.Add("login","Логин");grid.Columns.Add("role","Роль");
            IReadOnlyList<RoleAccount> rows=Array.Empty<RoleAccount>();
            grid.CellValueNeeded+=(_,e)=>{
                if(e.RowIndex<0||e.RowIndex>=rows.Count)return;
                var a=rows[e.RowIndex];
                e.Value=e.ColumnIndex switch {0=>(object)a.Id,1=>a.Login,2=>a.Role,_=>null};
            };
            var panel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=72,Padding=new Padding(8)};
            var refresh=new CapsuleButton{Text="Обновить",AutoSize=true,MinimumSize=new Size(140,38),Primary=true,ForeColor=Color.White};
            var note=new Label{Text="Назначение ролей — только системным администратором.",AutoSize=true};
            bool loading=false;
            async Task ReloadAsync()
            {
                if(loading)return;
                loading=true;refresh.Enabled=false;
                try
                {
                    var next=await Task.Run(()=>db.Accounts(login));
                    if(IsDisposed||Disposing)return;
                    rows=next;grid.RowCount=rows.Count;grid.Invalidate();
                }
                catch(Exception e)
                {
                    if(!IsDisposed&&!Disposing){rows=Array.Empty<RoleAccount>();grid.RowCount=0;note.Text=HockeyRepository.Error(e);}
                }
                finally{loading=false;if(!IsDisposed&&!Disposing)refresh.Enabled=true;}
            }
            refresh.Click+=async (_,_)=>await ReloadAsync();
            Shown+=async (_,_)=>await ReloadAsync();
            var close=new CapsuleButton{Text="Закрыть",AutoSize=true,MinimumSize=new Size(140,38),ForeColor=Color.Black};close.Click+=(_,_)=>Close();
            panel.Controls.Add(refresh);panel.Controls.Add(close);panel.Controls.Add(note);
            Controls.Add(grid);Controls.Add(panel);
        }
    }
}
