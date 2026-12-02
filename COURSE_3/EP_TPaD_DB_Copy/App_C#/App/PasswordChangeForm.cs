using System.Security.Cryptography;
using System.Text;
using System.Globalization;

namespace LP_PopovD_App
{
    internal sealed class PasswordChangeForm:Form
    {
        private readonly DeviceAccountSessions sessions;
        private readonly long accountId;
        private readonly PasswordRecoveryContacts contacts;
        private readonly ComboBox channel=new(){DropDownStyle=ComboBoxStyle.DropDownList};
        private readonly TextBox code=new(){MaxLength=6,Enabled=false};
        private readonly TextBox password=new(){UseSystemPasswordChar=true,MaxLength=128,Enabled=false};
        private readonly TextBox repeat=new(){UseSystemPasswordChar=true,MaxLength=128,Enabled=false};
        private readonly Label status=new(){AutoSize=false,Dock=DockStyle.Fill};
        private readonly Button send=new(){Text="ПОЛУЧИТЬ КОД"}, confirm=new(){Text="СМЕНИТЬ ПАРОЛЬ",Enabled=false};
        private byte[]? secret,digest;
        private string? sentChannel,sentContact;
        private DateTimeOffset expires;
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<long,DateTimeOffset> LastSend=new();
        private int failures;
        private bool busy;
        internal bool LogoutAll{get;private set;}
        internal PasswordChangeForm(DeviceAccountSessions sessions,long id,PasswordRecoveryContacts contacts)
        {
            this.sessions=sessions;accountId=id;this.contacts=contacts;
            Text="Территория хоккея — смена пароля";
            StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.Dpi;
            ClientSize=new Size(680,460);BackColor=Color.FromArgb(12,34,57);ForeColor=Color.FromArgb(239,249,255);
            Font=new Font("Segoe UI",11);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),ColumnCount=2,RowCount=8};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,190));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int height in new[]{38,50,45,45,45,45,70,45})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
            var header=new Label{Text="Подтвердите личность и задайте новый пароль",Dock=DockStyle.Fill,Font=new Font(Font,FontStyle.Bold)};
            layout.Controls.Add(header,0,0);layout.SetColumnSpan(header,2);
            void Field(string label,Control field,int row)
            {
                layout.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left},0,row);
                field.Dock=DockStyle.Fill;field.BackColor=Color.FromArgb(24,46,70);field.ForeColor=ForeColor;layout.Controls.Add(field,1,row);
            }
            if(!string.IsNullOrWhiteSpace(contacts.Email))channel.Items.Add("Электронная почта");
            if(!string.IsNullOrWhiteSpace(contacts.VerifiedPhone))channel.Items.Add("SMS на подтверждённый номер");
            if(channel.Items.Count>0)channel.SelectedIndex=0;
            Field("Способ подтверждения",channel,1);
            layout.Controls.Add(send,1,2);
            Field("Код подтверждения",code,3);Field("Новый пароль",password,4);Field("Повторите пароль",repeat,5);
            status.ForeColor=Color.FromArgb(176,214,235);status.Text=string.IsNullOrEmpty(contacts.VerifiedPhone)
                ?"SMS недоступно: номер не подтверждён. Используйте электронную почту.":"Код действует 10 минут.";
            layout.Controls.Add(status,0,6);layout.SetColumnSpan(status,2);
            var cancel=new Button{Text="НАЗАД",DialogResult=DialogResult.Cancel};
            foreach(var button in new[]{send,confirm,cancel})
            {
                button.Dock=DockStyle.Fill;button.FlatStyle=FlatStyle.Flat;button.BackColor=Color.FromArgb(26,94,137);button.ForeColor=ForeColor;
            }
            layout.Controls.Add(cancel,0,7);layout.Controls.Add(confirm,1,7);Controls.Add(layout);
            CancelButton=cancel;send.Enabled=channel.Items.Count>0;
            channel.SelectedIndexChanged+=(_,_)=>{ClearChallenge();UpdateControls();};
            send.Click+=async (_,_)=>await SendAsync();
            confirm.Click+=async (_,_)=>await ConfirmAsync();
        }
        private void UpdateControls()
        {
            channel.Enabled=!busy;send.Enabled=!busy&&channel.SelectedIndex>=0;
            code.Enabled=password.Enabled=repeat.Enabled=confirm.Enabled=!busy&&digest!=null;
        }
        private void ClearChallenge()
        {
            if(secret!=null)CryptographicOperations.ZeroMemory(secret);
            if(digest!=null)CryptographicOperations.ZeroMemory(digest);
            secret=digest=null;sentChannel=sentContact=null;failures=0;code.Clear();
        }
        private async Task SendAsync()
        {
            if(busy||channel.SelectedIndex<0)return;
            if(LastSend.TryGetValue(accountId,out var last)&&DateTimeOffset.UtcNow-last<TimeSpan.FromSeconds(60))
            {status.Text="Повторный код можно запросить через 60 секунд.";return;}
            ClearChallenge();busy=true;UpdateControls();
            try
            {
                bool sms=channel.SelectedItem?.ToString()?.StartsWith("SMS",StringComparison.Ordinal)==true;
                string destination=sms?contacts.VerifiedPhone:contacts.Email;
                string otp=RandomNumberGenerator.GetInt32(0,1000000).ToString("D6",CultureInfo.InvariantCulture);
                LastSend[accountId]=DateTimeOffset.UtcNow;
                if(sms)await HockeyVerificationSms.SendAsync(destination,otp,EmailCodePurpose.PasswordChange);
                else await HockeyVerificationMail.SendAsync(destination,otp,EmailCodePurpose.PasswordChange);
                secret=RandomNumberGenerator.GetBytes(32);
                digest=HMACSHA256.HashData(secret,Encoding.ASCII.GetBytes(otp));
                sentChannel=sms?"sms":"email";sentContact=destination;expires=DateTimeOffset.UtcNow.AddMinutes(10);
                status.Text="Код отправлен. Введите его и новый пароль.";code.Focus();
            }
            catch(Exception error){ClearChallenge();status.Text=HockeyRepository.Error(error);}
            finally{busy=false;UpdateControls();}
        }
        private async Task ConfirmAsync()
        {
            if(busy||secret==null||digest==null||sentChannel==null||sentContact==null)return;
            if(DateTimeOffset.UtcNow>=expires){ClearChallenge();UpdateControls();status.Text="Код истёк. Запросите новый.";return;}
            byte[] actual=HMACSHA256.HashData(secret,Encoding.ASCII.GetBytes(code.Text.Trim()));
            bool correct=CryptographicOperations.FixedTimeEquals(actual,digest);
            CryptographicOperations.ZeroMemory(actual);
            if(!correct)
            {
                if(++failures>=5){ClearChallenge();UpdateControls();status.Text="Превышено число попыток. Запросите новый код.";}
                else status.Text="Неверный код подтверждения.";
                return;
            }
            if(password.Text.Length is <8 or >128||string.IsNullOrWhiteSpace(password.Text)||password.Text!=repeat.Text)
            {status.Text="Введите совпадающие пароли длиной от 8 до 128 символов.";return;}
            var choice=MessageBox.Show(this,"Рекомендуем выйти из аккаунта на всех устройствах, включая это.\n\nДа — выйти со всех устройств.\nНет — сохранить только текущий вход.\nОтмена — не менять пароль.","Безопасность аккаунта",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
            if(choice==DialogResult.Cancel)return;
            if(DateTimeOffset.UtcNow>=expires)
            {ClearChallenge();UpdateControls();status.Text="Код истёк. Запросите новый.";return;}
            bool all=choice==DialogResult.Yes;
            string selectedChannel=sentChannel,selectedContact=sentContact,newPassword=password.Text;
            busy=true;UpdateControls();
            try
            {
                await sessions.ChangePasswordAsync(accountId,selectedChannel,selectedContact,newPassword,all);
                LogoutAll=all;ClearChallenge();password.Clear();repeat.Clear();busy=false;
                DialogResult=DialogResult.OK;Close();
            }
            catch(Exception error){ClearChallenge();password.Clear();repeat.Clear();status.Text=HockeyRepository.Error(error);}
            finally{busy=false;if(!IsDisposed)UpdateControls();}
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {if(busy){e.Cancel=true;return;}ClearChallenge();password.Clear();repeat.Clear();base.OnFormClosing(e);}
    }
}
