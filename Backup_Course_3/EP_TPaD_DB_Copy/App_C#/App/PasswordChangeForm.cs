using System.Security.Cryptography;
using System.Text;
using System.Globalization;

namespace LP_PopovD_App
{
    internal sealed class PasswordChangePanel:UserControl
    {
        private readonly DeviceAccountSessions sessions;
        private readonly long accountId;
        private readonly PasswordRecoveryContacts contacts;
        private readonly string? verifyChannel;
        private readonly CheckBox logoutAll=new(){Text="Выйти на всех устройствах (рекомендуется)",Checked=true,Dock=DockStyle.Fill};
        internal bool IsBusy=>busy;
        internal event Action<bool>? Completed;
        private readonly ComboBox channel=new(){DropDownStyle=ComboBoxStyle.DropDownList};
        private readonly TextBox code=new(){MaxLength=6,Enabled=false};
        private readonly TextBox password=new(){UseSystemPasswordChar=true,MaxLength=128,Enabled=false};
        private readonly TextBox repeat=new(){UseSystemPasswordChar=true,MaxLength=128,Enabled=false};
        private readonly Label status=new(){AutoSize=false,Dock=DockStyle.Fill};
        private readonly CapsuleButton send=new(){Text="ПОЛУЧИТЬ КОД",Primary=true}, confirm=new(){Text="СМЕНИТЬ ПАРОЛЬ",Primary=true,Enabled=false};
        private byte[]? secret,digest;
        private string? sentChannel,sentContact;
        private DateTimeOffset expires;
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<long,DateTimeOffset> LastSend=new();
        private int failures;
        private bool busy;
        internal PasswordChangePanel(DeviceAccountSessions sessions,long id,PasswordRecoveryContacts contacts,string? verifyChannel=null)
        {
            this.sessions=sessions;accountId=id;this.contacts=contacts;this.verifyChannel=verifyChannel;
            AccessibleName=verifyChannel==null?"Смена пароля":"Подтверждение контакта";
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Color.FromArgb(12,34,57);ForeColor=Color.FromArgb(239,249,255);
            Font=new Font("Segoe UI",11);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),ColumnCount=2,RowCount=8};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));
            foreach(float height in new[]{10f,12f,11f,11f,11f,11f,22f,12f})layout.RowStyles.Add(new RowStyle(SizeType.Percent,height));
            layout.AutoScroll=true;
            var header=new Label{Text=verifyChannel==null?"СМЕНА ПАРОЛЯ — подтвердите личность":"ПОДТВЕРЖДЕНИЕ КОНТАКТА",Dock=DockStyle.Fill,Font=new Font(Font,FontStyle.Bold)};
            layout.Controls.Add(header,0,0);layout.SetColumnSpan(header,2);
            void Field(string label,Control field,int row)
            {
                layout.Controls.Add(new Label{Text=label,AutoSize=true,Anchor=AnchorStyles.Left},0,row);
                field.Dock=DockStyle.Fill;field.BackColor=Color.FromArgb(24,46,70);field.ForeColor=ForeColor;layout.Controls.Add(field,1,row);
            }
            if(verifyChannel!="sms"&&!string.IsNullOrWhiteSpace(contacts.Email))channel.Items.Add("Электронная почта");
            if(verifyChannel!="email"&&!string.IsNullOrWhiteSpace(contacts.VerifiedPhone))channel.Items.Add(verifyChannel==null?"SMS на подтверждённый номер":"SMS на номер аккаунта");
            if(channel.Items.Count>0)channel.SelectedIndex=0;
            Field("Способ подтверждения",channel,1);
            layout.Controls.Add(send,1,2);
            Field("Код подтверждения",code,3);
            if(verifyChannel==null){Field("Новый пароль",password,4);Field("Повторите пароль",repeat,5);}
            else confirm.Text="ПОДТВЕРДИТЬ КОНТАКТ";
            status.ForeColor=Color.FromArgb(176,214,235);status.Text=channel.Items.Count==0
                ?"Нет подтверждённых контактов. Вернитесь в аккаунт и подтвердите почту или телефон.":"Код действует 10 минут.";
            layout.Controls.Add(status,0,6);layout.SetColumnSpan(status,2);
            foreach(var button in new[]{send,confirm})
            {
                button.Dock=DockStyle.Fill;button.FlatStyle=FlatStyle.Flat;button.BackColor=Color.FromArgb(26,94,137);button.ForeColor=ForeColor;
            }
            if(verifyChannel==null)layout.Controls.Add(logoutAll,0,7);
            layout.Controls.Add(confirm,1,7);Controls.Add(layout);UiLocalization.Apply(this);
            send.Enabled=channel.Items.Count>0;
            channel.SelectedIndexChanged+=(_,_)=>{ClearChallenge();UpdateControls();};
            send.Click+=async (_,_)=>await SendAsync();
            confirm.Click+=async (_,_)=>await ConfirmAsync();
        }
        private void UpdateControls()
        {
            channel.Enabled=!busy;send.Enabled=!busy&&channel.SelectedIndex>=0;
            code.Enabled=confirm.Enabled=!busy&&digest!=null;
            password.Enabled=repeat.Enabled=verifyChannel==null&&!busy&&digest!=null;
            logoutAll.Enabled=!busy;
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
                var purpose=verifyChannel==null?EmailCodePurpose.PasswordChange:EmailCodePurpose.ContactVerification;
                if(sms)await HockeyVerificationSms.SendAsync(destination,otp,purpose);
                else await HockeyVerificationMail.SendAsync(destination,otp,purpose);
                if(IsDisposed||Disposing)return;
                secret=RandomNumberGenerator.GetBytes(32);
                digest=HMACSHA256.HashData(secret,Encoding.ASCII.GetBytes(otp));
                sentChannel=sms?"sms":"email";sentContact=destination;expires=DateTimeOffset.UtcNow.AddMinutes(10);
                status.Text=verifyChannel==null?"Код отправлен. Введите его и новый пароль.":"Код отправлен. Введите его для подтверждения контакта.";
            }
            catch(Exception error){if(!IsDisposed&&!Disposing){ClearChallenge();status.Text=HockeyRepository.Error(error);}}
            finally{busy=false;if(!IsDisposed&&!Disposing){UpdateControls();if(code.Enabled)code.Focus();}}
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
            if(verifyChannel==null&&(password.Text.Length is <8 or >128||string.IsNullOrWhiteSpace(password.Text)||password.Text!=repeat.Text))
            {status.Text="Введите совпадающие пароли длиной от 8 до 128 символов.";return;}
            bool all=verifyChannel==null&&logoutAll.Checked;
            string selectedChannel=sentChannel,selectedContact=sentContact,newPassword=password.Text;
            busy=true;UpdateControls();bool completed=false;
            try
            {
                if(verifyChannel==null)await sessions.ChangePasswordAsync(accountId,selectedChannel,selectedContact,newPassword,all);
                else await sessions.MarkContactVerifiedAsync(accountId,selectedChannel,selectedContact);
                if(IsDisposed||Disposing)return;
                ClearChallenge();password.Clear();repeat.Clear();completed=true;
            }
            catch(Exception error){if(!IsDisposed&&!Disposing){ClearChallenge();password.Clear();repeat.Clear();status.Text=HockeyRepository.Error(error);}}
            finally{busy=false;if(!IsDisposed&&!Disposing)UpdateControls();}
            if(completed&&!IsDisposed&&!Disposing)Completed?.Invoke(all);
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing&&!IsDisposed){ClearChallenge();password.Clear();repeat.Clear();if(verifyChannel!=null){password.Dispose();repeat.Dispose();logoutAll.Dispose();}}
            base.Dispose(disposing);
        }
    }
}
