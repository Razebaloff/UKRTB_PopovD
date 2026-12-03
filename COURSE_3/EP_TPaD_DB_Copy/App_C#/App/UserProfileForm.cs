namespace LP_PopovD_App
{
    // Личный профиль: только собственные данные; ID, логин, роль и почта не редактируются.
    internal sealed class UserProfileForm : Form
    {
        private readonly TextBox last = new(){MaxLength=100, Dock=DockStyle.Fill};
        private readonly TextBox first = new(){MaxLength=100, Dock=DockStyle.Fill};
        private readonly TextBox middle = new(){MaxLength=100, Dock=DockStyle.Fill};
        private readonly TextBox phone = new(){MaxLength=40,Dock=DockStyle.Fill};
        internal UserProfileForm(string login, string expectedRole="user", bool required=false, HockeyActor? initialActor=null)
        {
            var db=new HockeyRepository();
            var actor=initialActor ?? db.Actor(login);
            if(actor.Role!=expectedRole)throw new InvalidOperationException("Роль изменилась. Войдите заново.");
            Text="Территория хоккея — личный профиль";
            StartPosition=FormStartPosition.CenterParent; ShowInTaskbar=false;
            FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=MinimizeBox=false;
            AutoScaleMode=AutoScaleMode.Dpi; ClientSize=new Size(580,340);
            Font=new Font("Segoe UI",11); BackColor=Color.FromArgb(12,34,57); ForeColor=Color.FromArgb(239,249,255);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),ColumnCount=2,RowCount=6};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            for(int i=0;i<6;i++)layout.RowStyles.Add(new RowStyle(SizeType.Percent,100f/6));
            void Add(string label,Control value,int row)
            {
                layout.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left},0,row);
                layout.Controls.Add(value,1,row);
            }
            last.Text=actor.Last;first.Text=actor.First;middle.Text=actor.Middle;phone.Text=actor.Phone;phone.AccessibleName="Номер телефона";
            last.AccessibleName="Фамилия";first.AccessibleName="Имя";middle.AccessibleName="Отчество";
            Add("Фамилия",last,0);Add("Имя",first,1);Add("Отчество",middle,2);Add("Номер телефона",phone,3);
            var note=new Label{Text=required?"Для первого входа заполните фамилию и имя.":"Фамилия и имя обязательны.",Dock=DockStyle.Fill,ForeColor=Color.FromArgb(176,214,235),TextAlign=ContentAlignment.MiddleLeft};
            layout.Controls.Add(note,0,4);layout.SetColumnSpan(note,2);
            var save=new CapsuleButton{Primary=true,MinimumSize=new Size(140,38),Text="Сохранить",AutoSize=true,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(26,108,153),ForeColor=ForeColor};
            var cancel=new CapsuleButton{MinimumSize=new Size(140,38),Text=required?"Отменить вход":"Закрыть",AutoSize=true,DialogResult=DialogResult.Cancel,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(26,87,123),ForeColor=ForeColor};
            var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
            actions.Controls.Add(save);actions.Controls.Add(cancel);layout.Controls.Add(actions,0,5);layout.SetColumnSpan(actions,2);
            bool saving=false;
            FormClosing+=(_,e)=>{if(saving && e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
            save.Click+=async (_,_)=>{
                if(saving)return;
                if(string.IsNullOrWhiteSpace(last.Text)||string.IsNullOrWhiteSpace(first.Text)){note.Text="Фамилия и имя обязательны.";return;}
                string l=last.Text.Trim(), f=first.Text.Trim(), m=middle.Text.Trim(),p=phone.Text.Trim();
                saving=true;save.Enabled=cancel.Enabled=last.Enabled=first.Enabled=middle.Enabled=phone.Enabled=false;
                try
                {
                    await Task.Run(()=>db.Profile(login,l,f,m,expectedRole,p));
                    saving=false;
                    if(!IsDisposed&&!Disposing){DialogResult=DialogResult.OK;Close();}
                }
                catch(Exception error){if(!IsDisposed&&!Disposing)note.Text=HockeyRepository.Error(error);}
                finally
                {
                    saving=false;
                    if(!IsDisposed&&!Disposing)save.Enabled=cancel.Enabled=last.Enabled=first.Enabled=middle.Enabled=phone.Enabled=true;
                }
            };
            cancel.Click+=(_,_)=>{if(!saving){DialogResult=DialogResult.Cancel;Close();}};
            Controls.Add(layout);AcceptButton=save;CancelButton=cancel;
        }
    }
}
