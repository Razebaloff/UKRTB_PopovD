using System.Security.Cryptography;
using System.Globalization;
using System.Text;

namespace LP_PopovD_App
{
    internal sealed class AccountEditConfirmationForm : Form
    {
        private readonly HockeyActor old;
        private readonly Queue<(string Destination,bool Sms)> contacts=new();
        private readonly TextBox password=new(){UseSystemPasswordChar=true,MaxLength=128};
        private readonly TextBox code=new(){MaxLength=6,Enabled=false};
        private readonly Label info=new(){Dock=DockStyle.Fill};
        private readonly CapsuleButton next=new(){Text="ПОДТВЕРДИТЬ",Primary=true};
        private byte[]? secret,digest;
        private DateTimeOffset expires;
        private int attempts;
        private bool busy,passwordChecked;
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string,DateTimeOffset> LastSent=new();
        internal AccountEditConfirmationForm(HockeyActor old,string login,string email,string phone)
        {
            this.old=old;
            if(!string.Equals(email,old.Email,StringComparison.Ordinal))contacts.Enqueue((email,false));
            if(phone.Length>0&&phone!=old.Phone)contacts.Enqueue((PhoneNumberRules.NormalizeRussian(phone),true));
            Text="Территория хоккея — подтверждение изменений";StartPosition=FormStartPosition.CenterParent;
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;ShowInTaskbar=false;
            ClientSize=new Size(650,300);BackColor=Color.FromArgb(12,34,57);ForeColor=Color.FromArgb(239,249,255);
            Font=new Font("Segoe UI",11);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),ColumnCount=2,RowCount=4};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,190));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            foreach(int h in new[]{80,45,45,50})layout.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
            info.Text="Введите действующий пароль. При изменении контактов потребуется код подтверждения.";
            layout.Controls.Add(info,0,0);layout.SetColumnSpan(info,2);
            void Field(string title,TextBox edit,int row)
            {
                layout.Controls.Add(new Label{Text=title,AutoSize=true,Anchor=AnchorStyles.Left},0,row);
                edit.Dock=DockStyle.Fill;edit.BackColor=Color.FromArgb(24,46,70);edit.ForeColor=ForeColor;layout.Controls.Add(edit,1,row);
            }
            Field("Действующий пароль",password,1);Field("Код подтверждения",code,2);
            var cancel=new CapsuleButton{Text="ОТМЕНА",DialogResult=DialogResult.Cancel};
            foreach(var b in new[]{cancel,next}){b.Dock=DockStyle.Fill;b.FlatStyle=FlatStyle.Flat;b.BackColor=Color.FromArgb(26,94,137);b.ForeColor=ForeColor;}
            layout.Controls.Add(cancel,0,3);layout.Controls.Add(next,1,3);Controls.Add(layout);
            cancel.Click+=(_,_)=>{if(!busy){DialogResult=DialogResult.Cancel;Close();}};
            CancelButton=cancel;AcceptButton=next;next.Click+=async (_,_)=>await ProceedAsync();
        }
        private void ClearCode()
        {
            if(secret!=null)CryptographicOperations.ZeroMemory(secret);
            if(digest!=null)CryptographicOperations.ZeroMemory(digest);
            secret=digest=null;attempts=0;code.Clear();code.Enabled=false;
        }
        private async Task ProceedAsync()
        {
            if(busy)return;busy=true;next.Enabled=false;
            try
            {
                if(!passwordChecked)
                {
                    if(await new HockeyUserDatabase().VerifyLoginAsync(old.Login,password.Text)==null)
                        throw new InvalidOperationException("Неверный пароль.");
                    passwordChecked=true;password.Clear();password.Enabled=false;
                }
                else if(digest!=null)
                {
                    if(DateTimeOffset.UtcNow>=expires){ClearCode();throw new InvalidOperationException("Код истёк. Нажмите для повторной отправки.");}
                    byte[] hash=HMACSHA256.HashData(secret!,Encoding.ASCII.GetBytes(code.Text.Trim()));
                    bool match=CryptographicOperations.FixedTimeEquals(hash,digest);
                    CryptographicOperations.ZeroMemory(hash);
                    if(!match){if(++attempts>=5)ClearCode();throw new InvalidOperationException("Неверный код. Повторите подтверждение.");}
                    contacts.Dequeue();ClearCode();
                }
                if(contacts.Count==0){busy=false;DialogResult=DialogResult.OK;Close();return;}
                var target=contacts.Peek();
                string throttle=old.Id.ToString(CultureInfo.InvariantCulture)+":"+target.Sms;
                if(LastSent.TryGetValue(throttle,out var last)&&DateTimeOffset.UtcNow-last<TimeSpan.FromSeconds(60))
                    throw new InvalidOperationException("Повторный код можно запросить через 60 секунд.");
                LastSent[throttle]=DateTimeOffset.UtcNow;
                string otp=RandomNumberGenerator.GetInt32(0,1000000).ToString("D6",CultureInfo.InvariantCulture);
                if(target.Sms)await HockeyVerificationSms.SendAsync(target.Destination,otp,EmailCodePurpose.AccountChange);
                else await HockeyVerificationMail.SendAsync(target.Destination,otp,EmailCodePurpose.AccountChange);
                secret=RandomNumberGenerator.GetBytes(32);digest=HMACSHA256.HashData(secret,Encoding.ASCII.GetBytes(otp));
                expires=DateTimeOffset.UtcNow.AddMinutes(10);code.Enabled=true;code.Focus();
                info.Text=target.Sms?"Введите код из SMS на новый номер.":"Введите код, отправленный на новую электронную почту.";
            }
            catch(Exception error){info.Text=HockeyRepository.Error(error);}
            finally{busy=false;if(!IsDisposed)next.Enabled=true;}
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {if(busy){e.Cancel=true;return;}ClearCode();password.Clear();base.OnFormClosing(e);}
    }
}
