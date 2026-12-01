namespace LP_PopovD_App
{
    internal static class ProfileStyle
    {
        internal static readonly Color Navy=Color.FromArgb(12,34,57), Ice=Color.FromArgb(239,249,255),
            Muted=Color.FromArgb(176,214,235), Blue=Color.FromArgb(26,108,153), Panel=Color.FromArgb(19,52,80);
        internal static string Role(string role)=>role switch{"administrator"=>"Администратор","manager"=>"Менеджер",_=>"Пользователь"};
        internal static void Setup(Form form,string title,Size size)
        {
            form.Text="Территория хоккея — "+title;form.StartPosition=FormStartPosition.CenterParent;
            form.FormBorderStyle=FormBorderStyle.FixedDialog;form.MaximizeBox=form.MinimizeBox=false;
            form.ShowInTaskbar=false;form.AutoScaleMode=AutoScaleMode.Dpi;form.ClientSize=size;
            form.Font=new Font("Segoe UI",11);form.BackColor=Navy;form.ForeColor=Ice;
        }
        internal static Button Action(string caption,DialogResult result=DialogResult.None,bool primary=false)
        {
            var button=new Button{Text=caption,DialogResult=result,Dock=DockStyle.Fill,Cursor=Cursors.Hand,
                FlatStyle=FlatStyle.Flat,BackColor=primary?Blue:Panel,ForeColor=Ice,Margin=new Padding(0,4,0,4)};
            button.FlatAppearance.BorderColor=Color.FromArgb(65,118,153);
            button.FlatAppearance.MouseOverBackColor=Color.FromArgb(34,116,161);
            return button;
        }
        internal static Label Label(string value,bool heading=false)=>new(){Text=value,Dock=DockStyle.Fill,
            TextAlign=ContentAlignment.MiddleLeft,ForeColor=heading?Ice:Muted,AutoEllipsis=true,
            Font=heading?new Font("Segoe UI",16,FontStyle.Bold):new Font("Segoe UI",11)};
        internal static TableLayoutPanel Stack(int rows)=>new(){Dock=DockStyle.Fill,Padding=new Padding(26),ColumnCount=1,RowCount=rows};
    }

    internal sealed class ProfileHubForm : Form
    {
        internal ProfileHubForm(HockeyActor actor,string? warning)
        {
            ProfileStyle.Setup(this,"Профиль",new Size(500,415));
            var layout=ProfileStyle.Stack(6);
            foreach(int height in new[]{46,46,61,61,61,57})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
            layout.Controls.Add(ProfileStyle.Label("ЛИЧНЫЙ КАБИНЕТ",true),0,0);
            layout.Controls.Add(ProfileStyle.Label(actor.Login+"  ·  "+ProfileStyle.Role(actor.Role)),0,1);
            layout.Controls.Add(ProfileStyle.Action("ПРОФИЛЬ",DialogResult.OK,true),0,2);
            layout.Controls.Add(ProfileStyle.Action("ДАННЫЕ АККАУНТА",DialogResult.Yes),0,3);
            layout.Controls.Add(ProfileStyle.Action("СМЕНИТЬ АККАУНТ",DialogResult.Retry),0,4);
            var bottom=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,72));bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,28));
            var info=ProfileStyle.Label(warning??"Территория хоккея");info.AutoEllipsis=false;
            info.Font=new Font("Segoe UI",9);bottom.Controls.Add(info,0,0);
            var close=ProfileStyle.Action("НАЗАД",DialogResult.Cancel);bottom.Controls.Add(close,1,0);
            layout.Controls.Add(bottom,0,5);Controls.Add(layout);CancelButton=close;
        }
    }

    internal sealed class AccountDetailsForm : Form
    {
        internal AccountDetailsForm(AccountDetails data)
        {
            ProfileStyle.Setup(this,"Данные аккаунта",new Size(630,370));
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(26),ColumnCount=2,RowCount=7};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,185));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            for(int i=0;i<7;i++)layout.RowStyles.Add(new RowStyle(SizeType.Percent,100f/7));
            var title=ProfileStyle.Label("ДАННЫЕ АККАУНТА",true);layout.Controls.Add(title,0,0);layout.SetColumnSpan(title,2);
            void Add(int row,string key,string value)
            {
                layout.Controls.Add(ProfileStyle.Label(key),0,row);
                layout.Controls.Add(new TextBox{ReadOnly=true,Text=value,Dock=DockStyle.Fill,BackColor=ProfileStyle.Panel,
                    ForeColor=ProfileStyle.Ice,BorderStyle=BorderStyle.FixedSingle,TabStop=true,AccessibleName=key},1,row);
            }
            Add(1,"ID аккаунта",data.Id.ToString());
            Add(2,"Логин",data.Login);
            Add(3,"Электронная почта",data.Email);
            Add(4,"Роль",ProfileStyle.Role(data.Role));
            Add(5,"Дата регистрации",data.RegisteredUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm"));
            var close=ProfileStyle.Action("НАЗАД",DialogResult.Cancel);layout.Controls.Add(close,0,6);layout.SetColumnSpan(close,2);
            Controls.Add(layout);CancelButton=close;
        }
    }

    internal sealed class SwitchAccountForm : Form
    {
        private readonly ListBox list=new(){Dock=DockStyle.Fill,IntegralHeight=false};
        internal SavedDeviceAccount? Selected=>list.SelectedItem as SavedDeviceAccount;
        internal SwitchAccountForm(IReadOnlyList<SavedDeviceAccount> accounts,long? currentId,string? warning)
        {
            ProfileStyle.Setup(this,"Сменить аккаунт",new Size(580,455));
            var layout=ProfileStyle.Stack(6);
            foreach(int height in new[]{46,44})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            foreach(int height in new[]{52,52,48})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
            layout.Controls.Add(ProfileStyle.Label("СМЕНИТЬ АККАУНТ",true),0,0);
            var note=ProfileStyle.Label(accounts.Count==0?(warning??"Нет сохранённых входов. Войдите в аккаунт."):"Аккаунты, в которые выполнен вход на этом устройстве.");
            note.AutoEllipsis=false;note.Font=new Font("Segoe UI",10);layout.Controls.Add(note,0,1);
            list.BackColor=ProfileStyle.Panel;list.ForeColor=ProfileStyle.Ice;list.BorderStyle=BorderStyle.FixedSingle;
            list.AccessibleName="Сохранённые аккаунты";
            list.FormattingEnabled=true;
            list.Format+=(_,e)=>{if(e.ListItem is SavedDeviceAccount a)e.Value=a.Login+(a.Id==currentId?"  —  текущий":"");};
            foreach(var account in accounts)list.Items.Add(account);
            layout.Controls.Add(list,0,2);
            var select=ProfileStyle.Action("ПЕРЕКЛЮЧИТЬСЯ",DialogResult.OK,true);
            void UpdateSelection()=>select.Enabled=Selected!=null&&Selected.Id!=currentId;
            list.SelectedIndexChanged+=(_,_)=>UpdateSelection();
            list.DoubleClick+=(_,_)=>{if(select.Enabled)DialogResult=DialogResult.OK;};
            if(list.Items.Count>0)list.SelectedIndex=0;
            UpdateSelection();layout.Controls.Add(select,0,3);
            layout.Controls.Add(ProfileStyle.Action("ВОЙТИ В ДРУГОЙ АККАУНТ",DialogResult.Retry),0,4);
            var close=ProfileStyle.Action("НАЗАД",DialogResult.Cancel);layout.Controls.Add(close,0,5);
            Controls.Add(layout);AcceptButton=select;CancelButton=close;
        }
    }
}
