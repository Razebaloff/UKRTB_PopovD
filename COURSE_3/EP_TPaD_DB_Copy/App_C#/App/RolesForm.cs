namespace LP_PopovD_App
{
    internal sealed class RolesForm : Form
    {
        private readonly string login;
        private readonly HockeyRepository db=new();
        private readonly DataGridView grid=new(){Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
        private readonly ComboBox roles=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=160};
        internal RolesForm(string login)
        {
            this.login=login;
            Text="Управление ролями";Size=new Size(720,450);StartPosition=FormStartPosition.CenterParent;
            BackColor=Color.FromArgb(12,34,57);ForeColor=Color.White;
            grid.Columns.Add("id","ID");grid.Columns.Add("login","Логин");grid.Columns.Add("role","Роль");
            foreach(DataGridViewColumn column in grid.Columns)column.SortMode=DataGridViewColumnSortMode.NotSortable;
            roles.Items.AddRange(new object[]{"user","manager","administrator"});roles.SelectedIndex=0;
            var button=new Button{Text="Назначить роль",AutoSize=true,ForeColor=Color.Black};
            var panel=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=58,Padding=new Padding(8)};
            panel.Controls.Add(roles);panel.Controls.Add(button);Controls.Add(grid);Controls.Add(panel);
            button.Click+=(_,_)=>{try{
                if(grid.CurrentRow==null)throw new InvalidOperationException("Выберите учётную запись.");
                if(MessageBox.Show(this,"Изменить права выбранной учётной записи?","Подтверждение",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                db.SetRole(login,(long)grid.CurrentRow.Cells[0].Value!,roles.SelectedItem!.ToString()!);Reload();
            }catch(Exception e){MessageBox.Show(this,HockeyRepository.Error(e),"Роли",MessageBoxButtons.OK,MessageBoxIcon.Warning);}};
            Reload();
        }
        private void Reload(){grid.Rows.Clear();foreach(var a in db.Accounts(login))grid.Rows.Add(a.Id,a.Login,a.Role);}
    }
}
