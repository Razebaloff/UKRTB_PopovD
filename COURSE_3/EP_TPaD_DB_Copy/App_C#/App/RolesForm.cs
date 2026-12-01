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
            var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false,BackgroundColor=Color.FromArgb(226,242,251)};
            grid.DefaultCellStyle.ForeColor=Color.FromArgb(12,34,57);
            grid.Columns.Add("id","ID");grid.Columns.Add("login","Логин");grid.Columns.Add("role","Роль");
            void Reload(){var rows=db.Accounts(login);grid.Rows.Clear();foreach(var a in rows)grid.Rows.Add(a.Id,a.Login,a.Role);}
            var panel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=72,Padding=new Padding(8)};
            var refresh=new Button{Text="Обновить",AutoSize=true,ForeColor=Color.Black};
            refresh.Click+=(_,_)=>{try{Reload();}catch(Exception e){grid.Rows.Clear();MessageBox.Show(this,HockeyRepository.Error(e));}};
            var close=new Button{Text="Закрыть",AutoSize=true,ForeColor=Color.Black};close.Click+=(_,_)=>Close();
            panel.Controls.Add(refresh);panel.Controls.Add(close);panel.Controls.Add(new Label{Text="Назначение ролей — только системным администратором.",AutoSize=true});
            Controls.Add(grid);Controls.Add(panel);Reload();
        }
    }
}
