namespace LP_PopovD_App
{
    public partial class Form1
    {
        private UserControl? embeddedSection;
        private bool EmbeddedBusy=>embeddedSection is PasswordChangePanel {IsBusy:true};
        private static bool IsEmbeddedScreen(AppScreen target)=>target is AppScreen.PasswordChange or AppScreen.VerifyContact;
        private void LayoutEmbeddedSection()
        {
            if(embeddedSection!=null)embeddedSection.Bounds=ToPixels(new RectangleF(260,188,1080,505));
        }
        private void ClearEmbeddedSection()
        {
            var old=embeddedSection;embeddedSection=null;
            if(old==null)return;
            Controls.Remove(old);old.Dispose();
        }
        private async Task<UserControl> CreateEmbeddedSectionAsync(AppScreen target,string? verifyChannel)
        {
            string login=authenticatedLogin??throw new InvalidOperationException("Войдите в систему.");
            long id=authenticatedAccountId??throw new InvalidOperationException("Войдите в систему.");
            PasswordRecoveryContacts contacts;
            if(target==AppScreen.VerifyContact)
            {
                if(verifyChannel is not ("email" or "sms"))throw new InvalidOperationException("Выберите контакт.");
                var actor=await Task.Run(()=>new HockeyRepository().Actor(login));
                if(actor.Id!=id||actor.Role!=authenticatedRole)throw new InvalidOperationException("Данные доступа изменились.");
                contacts=new PasswordRecoveryContacts(verifyChannel=="email"?actor.Email:"",
                    verifyChannel=="sms"?PhoneNumberRules.NormalizeRussian(actor.Phone):"");
            }
            else contacts=await deviceSessions.RecoveryContactsAsync(id);
            var passwordPanel=new PasswordChangePanel(deviceSessions,id,contacts,target==AppScreen.VerifyContact?verifyChannel:null);
            passwordPanel.Completed+=async logout=>
            {
                if(IsDisposed||Disposing||authenticatedAccountId!=id)return;
                if(logout)
                {
                    if(deviceSessions.Warning is string warning)MessageBox.Show(this,warning,"Смена пароля",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                    await ReturnAfterRevocationAsync();
                }
                else
                {
                    await NavigateAsync(AppScreen.Account,Center(passwordPanel));
                    if(screen==AppScreen.Account)SetProfileMessage(target==AppScreen.VerifyContact?"Контакт подтверждён.":"Пароль изменён. Другие устройства отключены.");
                }
            };
            return passwordPanel;
        }
    }
}
