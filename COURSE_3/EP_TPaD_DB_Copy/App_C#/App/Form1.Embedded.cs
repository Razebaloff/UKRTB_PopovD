namespace LP_PopovD_App
{
    public partial class Form1
    {
        private UserControl? embeddedSection;
        private NavigationCover? navigationCover;
        private sealed class NavigationCover:Control
        {
            private readonly Bitmap image;
            internal NavigationCover(Bitmap image)
            {
                this.image=image;
                SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Opaque,true);
                SetStyle(ControlStyles.Selectable,false);TabStop=false;
            }
            protected override void OnPaintBackground(PaintEventArgs e){}
            protected override void OnPaint(PaintEventArgs e)=>e.Graphics.DrawImage(image,ClientRectangle);
        }
        private void InstallNavigationCover(Bitmap before)
        {
            RemoveNavigationCover();
            var cover=new NavigationCover(before){Bounds=ClientRectangle,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right};
            navigationCover=cover;Controls.Add(cover);cover.BringToFront();
            // The old scene stays visible while controls are laid out behind it.
            cover.Update();
        }
        private void RemoveNavigationCover()
        {
            var cover=navigationCover;navigationCover=null;
            if(cover==null)return;
            Controls.Remove(cover);cover.Dispose();Invalidate(true);
        }
        private AppScreen ordersReturnScreen=AppScreen.Menu;
        private bool EmbeddedBusy=>embeddedSection is PasswordChangePanel {IsBusy:true} or OrdersPanel {IsBusy:true};
        private static bool IsEmbeddedScreen(AppScreen target)=>target is AppScreen.PasswordChange or AppScreen.VerifyContact or AppScreen.Orders or AppScreen.OrderHistory or AppScreen.Information;
        private void LayoutEmbeddedSection()
        {
            if(embeddedSection!=null)embeddedSection.Bounds=screen is AppScreen.Orders or AppScreen.OrderHistory or AppScreen.Information?ClientRectangle:ToPixels(new RectangleF(260,188,1080,505));
        }
        private void ClearEmbeddedSection()
        {
            var old=embeddedSection;embeddedSection=null;
            if(old==null)return;
            Controls.Remove(old);old.Dispose();
        }
        internal Task OpenOwnOrderAsync(Guid id)
        {
            if(screen!=AppScreen.Schedule||!IsOrdinaryUser)return Task.CompletedTask;
            return NavigateAsync(AppScreen.Orders,Center(scheduleBoard),selectedOrder:id);
        }
        private async Task<UserControl> CreateEmbeddedSectionAsync(AppScreen target,string? verifyChannel,Guid? selectedOrder)
        {
            if(target==AppScreen.Information)
            {
                var info=new InformationPanel(()=>_ = NavigateAsync(AppScreen.Menu,Center(informationButton)),OpenInformationLink);
                return info;
            }
            string login=authenticatedLogin??throw new InvalidOperationException("Войдите в систему.");
            long id=authenticatedAccountId??throw new InvalidOperationException("Войдите в систему.");
            if(target is AppScreen.Orders or AppScreen.OrderHistory)
            {
                bool own=IsOrdinaryUser;
                var snapshot=await Task.Run(()=>new HockeyRepository().OrderSnapshot(login,own));
                if(snapshot.Actor.Id!=id||snapshot.Actor.Role!=authenticatedRole)
                    throw new InvalidOperationException("Данные доступа изменились. Войдите заново.");
                bool history=target==AppScreen.OrderHistory;
                if(history&&!own)throw new InvalidOperationException("История доступна владельцу заказов.");
                var panel=new OrdersPanel(login,own,selectedOrder,snapshot,history);
                panel.SetReturnAction(()=>_ = NavigateAsync(history?AppScreen.Orders:ordersReturnScreen,Center(panel)));
                panel.SetHistoryAction(()=>_ = NavigateAsync(AppScreen.OrderHistory,Center(panel)));
                // OrdersPanel owns its complete filter styling.
                panel.AccessRevoked+=()=>_ = ReturnAfterRevocationAsync();
                return panel;
            }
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
            IceControlTheme.Apply(passwordPanel);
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
