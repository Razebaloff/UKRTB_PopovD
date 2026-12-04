using System.Drawing.Drawing2D;

namespace LP_PopovD_App
{
    public partial class Form1
    {
        private CapsuleInput[] profileFields=null!,accountFields=null!,registrationFields=null!;
        private CapsuleButton registrationContinue=null!,changePasswordButton=null!;
        private bool profileEditing,accountEditing;
        private string[] accountOriginal=Array.Empty<string>();
        private CapsuleButton accountSave=null!,emailVerificationButton=null!,phoneVerificationButton=null!;
        private bool accountEmailVerified,accountPhoneVerified;
        private string[] profileOriginal=Array.Empty<string>();
        private CapsuleButton profileSave=null!,switchSelected=null!,addOtherAccount=null!,terminateSelectedAccount=null!;
        private DeviceAccountSelector accountSelector=null!;
        private AppScreen switchReturnScreen=AppScreen.Entry;
        private string profileMessage="";

        private void InitializeProfileSections()
        {
            profileFields=ProfileSceneDrawing.ProfileLabels.Select((label,i)=>new CapsuleInput(label,
                i==3?"+7 XXX XXX XX XX":label,maxLength:i==3?40:100)).ToArray();
            profileFields[3].EnableRussianPhoneFormat();
            foreach(var field in profileFields)
            {
                field.EnableSectionStyle();field.IsReadOnly=true;
                field.ValueChanged+=(_,_)=>UpdateProfileEditCaption();
            }
            registrationFields=ProfileSceneDrawing.ProfileLabels.Select((label,i)=>new CapsuleInput(label,
                i==3?"+7 XXX XXX XX XX":label,maxLength:i==3?32:100)).ToArray();
            registrationFields[3].EnableRussianPhoneFormat();
            registrationContinue=new CapsuleButton{Text="ПРОДОЛЖИТЬ",Primary=true,AccessibleName="Продолжить регистрацию"};
            accountFields=ProfileSceneDrawing.AccountLabels.Select((label,i)=>new CapsuleInput(label,"Не указан",
                maxLength:i==1?254:i==2?40:64){IsReadOnly=true}).ToArray();
            accountFields[2].EnableRussianPhoneFormat();
            foreach(var input in accountFields){input.EnableSectionStyle();input.ValueChanged+=(_,_)=>UpdateAccountEditCaption();}
            accountSave=new CapsuleButton{Text="РЕДАКТИРОВАТЬ",Primary=true,AccessibleName="Редактировать аккаунт"};
            profileSave=new CapsuleButton{Text="РЕДАКТИРОВАТЬ",Primary=true,AccessibleName="Редактировать профиль"};
            changePasswordButton=new CapsuleButton{Text="СМЕНИТЬ",Primary=true,AccessibleName="Сменить пароль"};
            emailVerificationButton=new CapsuleButton{Text="ПОДТВЕРДИТЬ",AccessibleName="Подтвердить электронную почту"};
            phoneVerificationButton=new CapsuleButton{Text="ПОДТВЕРДИТЬ",AccessibleName="Подтвердить телефон"};
            switchSelected=new CapsuleButton{Text="ПЕРЕКЛЮЧИТЬСЯ",Primary=true,AccessibleName="Переключиться на выбранный аккаунт"};
            addOtherAccount=new CapsuleButton{Text="ВОЙТИ В ДРУГОЙ АККАУНТ",AccessibleName="Войти в другой аккаунт"};
            terminateSelectedAccount=new CapsuleButton{Text="ВЫЙТИ ИЗ АККАУНТА",AccessibleName="Завершить сессию выбранного аккаунта"};
            accountSelector=new DeviceAccountSelector();
            accountSelector.SelectedIndexChanged+=(_,_)=>UpdateAccountActions();
            foreach(Control control in ProfileControls())
            {control.Visible=false;Controls.Add(control);}
        }
        private IEnumerable<Control> ProfileControls()=>profileFields.Cast<Control>().Concat(accountFields).Concat(registrationFields)
            .Concat(new Control[]{profileSave,registrationContinue,changePasswordButton,accountSave,emailVerificationButton,phoneVerificationButton,accountSelector,switchSelected,addOtherAccount,terminateSelectedAccount});
        private Control[] SectionTabOrder()=>screen switch
        {
            AppScreen.Profile=>profileFields.Cast<Control>().Append(profileSave).Append(backButton).ToArray(),
            AppScreen.RegistrationProfile=>registrationFields.Cast<Control>().Append(registrationContinue).Append(backButton).ToArray(),
            AppScreen.Account=>accountFields.Cast<Control>().Append(emailVerificationButton).Append(phoneVerificationButton).Append(changePasswordButton).Append(accountSave).Append(terminateSelectedAccount).Append(backButton).ToArray(),
            _=>new Control[]{accountSelector,switchSelected,addOtherAccount,backButton}
        };
        private void LayoutProfileSections(float scale)
        {
            if(profileFields==null)return;
            foreach(var fields in new[]{profileFields,accountFields,registrationFields})
                for(int i=0;i<fields.Length;i++)
                {
                    var b=ProfileSceneDrawing.FieldBounds(i,ReferenceEquals(fields,accountFields));
                    fields[i].SceneBounds=b;fields[i].SetScale(ReferenceEquals(fields,accountFields)&&i==3?scale*.66f:scale);fields[i].Bounds=ToPixels(b);
                }
            foreach(var pair in new[]{(profileSave,ProfileSceneDrawing.SaveBounds),(registrationContinue,ProfileSceneDrawing.SaveBounds),(changePasswordButton,ProfileSceneDrawing.PasswordChangeBounds),(emailVerificationButton,ProfileSceneDrawing.EmailVerificationBounds),(phoneVerificationButton,ProfileSceneDrawing.PhoneVerificationBounds),(accountSave,ProfileSceneDrawing.AccountSaveBounds),(switchSelected,ProfileSceneDrawing.SwitchBounds),(addOtherAccount,ProfileSceneDrawing.AddBounds),(terminateSelectedAccount,ProfileSceneDrawing.TerminateBounds)})
            {pair.Item1.SetScale(scale);pair.Item1.Bounds=ToPixels(pair.Item2);}
            accountSelector.SetScale(scale);
            var selector=ToPixels(ProfileSceneDrawing.SelectorBounds);
            accountSelector.Bounds=selector;
        }
        private void ShowProfileSections()
        {
            foreach(var field in profileFields)field.Visible=screen==AppScreen.Profile;
            foreach(var field in accountFields)field.Visible=screen==AppScreen.Account;
            profileSave.Visible=screen==AppScreen.Profile;
            changePasswordButton.Visible=accountSave.Visible=terminateSelectedAccount.Visible=emailVerificationButton.Visible=phoneVerificationButton.Visible=screen==AppScreen.Account;
            foreach(var field in registrationFields)field.Visible=screen==AppScreen.RegistrationProfile;
            registrationContinue.Visible=screen==AppScreen.RegistrationProfile;
            accountSelector.Visible=switchSelected.Visible=addOtherAccount.Visible=screen==AppScreen.SwitchAccount;
            switchSelected.Text=switchReturnScreen==AppScreen.Login?"ВХОД":"ПЕРЕКЛЮЧИТЬСЯ";
            UpdateAccountActions();
        }
        private void ClearProfileSections()
        {
            accountEmailVerified=accountPhoneVerified=false;
            SetProfileEditing(false);SetAccountEditing(false);
            profileOriginal=Array.Empty<string>();accountOriginal=Array.Empty<string>();
            foreach(var field in profileFields.Concat(accountFields).Concat(registrationFields))field.Value="";
            accountSelector.LoadAccounts(Array.Empty<SavedDeviceAccount>(),null);
            profileMessage="";
        }
        private void RestoreRegistrationDraft(RegistrationProfile draft)
        {
            registrationFields[0].Value=draft.Last;registrationFields[1].Value=draft.First;
            registrationFields[2].Value=draft.Middle;registrationFields[3].Value=PhoneNumberRules.FormatRussianPartial(draft.Phone);
        }
        private async void ContinueRegistrationProfile()
        {
            if(Busy||screen!=AppScreen.RegistrationProfile)return;
            try
            {
                registrationProfile=new RegistrationProfile(registrationFields[0].Value,registrationFields[1].Value,
                    registrationFields[2].Value,PhoneNumberRules.NormalizeRussian(registrationFields[3].Value)).Validated();
                await NavigateAsync(AppScreen.Registration,Center(registrationContinue));
            }
            catch(Exception error){if(!IsDisposed&&!Disposing)SetProfileMessage(HockeyRepository.Error(error));}
        }
        private void SetSectionActor(HockeyActor actor)
        {
            profileFields[0].Value=actor.Last;profileFields[1].Value=actor.First;
            profileFields[2].Value=actor.Middle;profileFields[3].Value=PhoneNumberRules.Display(actor.Phone);
            accountFields[0].Value=actor.Login;accountFields[1].Value=actor.Email;
            accountFields[2].Value=PhoneNumberRules.Display(actor.Phone);
            accountFields[3].Value="Пароль узнать нельзя, можно только сменить";
            accountEmailVerified=actor.EmailVerified;accountPhoneVerified=actor.PhoneVerified;
            profileOriginal=profileFields.Select(field=>field.Value).ToArray();
            accountOriginal=accountFields.Take(3).Select(input=>input.Value).ToArray();
            SetProfileEditing(false);SetAccountEditing(false);
        }
        private void ReloadAccountSelector()
        {
            accountSelector.LoadAccounts(deviceSessions.Accounts,authenticatedAccountId);
            UpdateAccountActions();
        }
        private void UpdateAccountActions()
        {
            switchSelected.Enabled=accountSelector.CanSwitch;
            terminateSelectedAccount.Enabled=authenticatedAccountId.HasValue;
        }
        private void SetProfileMessage(string message)
        {
            profileMessage=message;
            Invalidate(ToPixels(ProfileSceneDrawing.MessageBounds),false);
        }
        private void DrawProfileMessage(Graphics graphics,Rectangle sourceBounds)
        {
            if(!ProfileSceneDrawing.IsSection(screen)||profileMessage.Length==0||
                !sourceBounds.IntersectsWith(ToPixels(ProfileSceneDrawing.MessageBounds)))return;
            var state=graphics.Save();
            try
            {
                var canvas=RinkDrawing.GetCanvasBounds(ClientSize);
                graphics.TranslateTransform(canvas.X,canvas.Y);
                graphics.ScaleTransform(canvas.Width/1600,canvas.Height/800);
                using var font=new Font(RinkTypography.FamilyName,18,FontStyle.Regular,GraphicsUnit.Pixel);
                using var ink=new SolidBrush(Color.FromArgb(239,249,255));
                using var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter};
                graphics.DrawString(UiLanguage.T(profileMessage),font,ink,ProfileSceneDrawing.MessageBounds,format);
            }
            finally{graphics.Restore(state);}
        }
        private bool ProfileChanged=>profileOriginal.Length==profileFields.Length&&
            !profileOriginal.SequenceEqual(profileFields.Select(input=>input.Value),StringComparer.Ordinal);
        private void UpdateProfileEditCaption()
        {
            if(profileSave==null)return;
            bool save=profileEditing&&ProfileChanged;
            profileSave.Text=save?"СОХРАНИТЬ":"РЕДАКТИРОВАТЬ";
            profileSave.AccessibleName=save?"Сохранить профиль":"Редактировать профиль";
        }
        private void SetProfileEditing(bool editing)
        {
            profileEditing=editing;
            foreach(var field in profileFields)field.IsReadOnly=!editing;
            UpdateProfileEditCaption();
        }

        private async void SaveProfileSection()
        {
            if(Busy||screen!=AppScreen.Profile)return;
            if(!profileEditing)
            {
                profileOriginal=profileFields.Select(field=>field.Value).ToArray();
                SetProfileEditing(true);profileFields[0].FocusInput();SetProfileMessage("");return;
            }
            if(!ProfileChanged){SetProfileEditing(false);return;}
            var cache=surfaces;long? id=authenticatedAccountId;string? login=authenticatedLogin,role=authenticatedRole;
            if(id==null||login==null||role==null)return;
            string last=profileFields[0].Value,first=profileFields[1].Value,middle=profileFields[2].Value,phone=profileFields[3].Value;
            preparingAction=true;profileSave.Enabled=false;
            foreach(var field in profileFields)field.Enabled=false;
            try
            {
                phone=PhoneNumberRules.Normalize(phone);
                await Task.Run(()=>new HockeyRepository().Profile(login,last,first,middle,role,phone));
                if(IsDisposed||Disposing||cache!=surfaces||id!=authenticatedAccountId||screen!=AppScreen.Profile)return;
                profileFields[0].Value=last.Trim();profileFields[1].Value=first.Trim();profileFields[2].Value=middle.Trim();
                profileFields[3].Value=PhoneNumberRules.Display(phone);
                profileOriginal=profileFields.Select(field=>field.Value).ToArray();
                SetProfileEditing(false);
                SetProfileMessage("Профиль сохранён.");
            }
            catch(Exception e){if(!IsDisposed&&!Disposing&&cache==surfaces)SetProfileMessage(HockeyRepository.Error(e));}
            finally
            {
                if(!IsDisposed&&!Disposing)
                {
                    profileSave.Enabled=true;foreach(var field in profileFields)field.Enabled=true;
                    if(cache==surfaces)preparingAction=false;
                }
            }
        }
        private bool AccountChanged=>accountOriginal.Length==3&&
            !accountOriginal.SequenceEqual(accountFields.Take(3).Select(input=>input.Value),StringComparer.Ordinal);
        private void UpdateAccountEditCaption()
        {
            if(accountSave==null)return;
            bool save=accountEditing&&AccountChanged;
            accountSave.Text=save?"СОХРАНИТЬ":"РЕДАКТИРОВАТЬ";
            accountSave.AccessibleName=save?"Сохранить аккаунт":"Редактировать аккаунт";
        }
        private void SetAccountEditing(bool editing)
        {
            accountEditing=editing;
            for(int i=0;i<accountFields.Length;i++)accountFields[i].IsReadOnly=!editing||i==3;
            UpdateAccountEditCaption();UpdateContactButtons();
        }
        private void UpdateContactButtons()
        {
            if(emailVerificationButton==null||phoneVerificationButton==null)return;
            emailVerificationButton.Text=accountEmailVerified?"ПОДТВЕРЖДЕНА":"ПОДТВЕРДИТЬ";
            phoneVerificationButton.Text=accountPhoneVerified?"ПОДТВЕРЖДЁН":"ПОДТВЕРДИТЬ";
            emailVerificationButton.Enabled=!accountEditing&&!accountEmailVerified&&!string.IsNullOrWhiteSpace(accountFields[1].Value);
            phoneVerificationButton.Enabled=!accountEditing&&!accountPhoneVerified&&!string.IsNullOrWhiteSpace(accountFields[2].Value);
            changePasswordButton.Enabled=!accountEditing;
        }
        private async void SaveAccountSection()
        {
            if(Busy||screen!=AppScreen.Account||authenticatedAccountId is not long id||authenticatedLogin==null)return;
            if(!accountEditing)
            {
                accountOriginal=accountFields.Take(3).Select(input=>input.Value).ToArray();
                SetAccountEditing(true);accountFields[0].FocusInput();SetProfileMessage("");return;
            }
            if(!AccountChanged){SetAccountEditing(false);return;}
            string oldLogin=authenticatedLogin;
            preparingAction=true;
            try
            {
                string login=accountFields[0].Value.Trim(),email=accountFields[1].Value.Trim();
                string phone=PhoneNumberRules.Normalize(accountFields[2].Value);
                var issue=AuthInputRules.Validate(true,login,"validation-only",email);
                if(issue.Field>=0)throw new InvalidOperationException(issue.Message);
                var old=await Task.Run(()=>new HockeyRepository().Actor(oldLogin));
                if(IsDisposed||Disposing||authenticatedAccountId!=id)return;
                if(old.Id!=id)throw new InvalidOperationException("Учётная запись изменилась.");
                using var dialog=new AccountEditConfirmationForm(old,login,email,phone);
                if(await ShowInternalFormAsync(dialog)!=DialogResult.OK)return;
                await deviceSessions.UpdateAccountAsync(id,old,login,email,phone);
                if(IsDisposed||Disposing||authenticatedAccountId!=id)return;
                authenticatedLogin=login;scheduleBoard.ResetSession();
                if(string.Equals(rememberedLogin,oldLogin,StringComparison.OrdinalIgnoreCase))
                {rememberedLogin=login;await preferences.SaveAsync(login,true);}
                var actor=await Task.Run(()=>new HockeyRepository().Actor(login));
                if(IsDisposed||Disposing)return;
                SetSectionActor(actor);
                SetProfileMessage(deviceSessions.Warning??"Данные аккаунта сохранены.");
            }
            catch(Exception error){if(!IsDisposed&&!Disposing)SetProfileMessage(HockeyRepository.Error(error));}
            finally{preparingAction=false;}
        }

        private async Task CheckSessionOnTimerAsync()
        {
            if(Busy||checkingSession||IsDisposed||Disposing)return;
            try{await CheckCurrentSessionAsync();}
            catch(Exception error){System.Diagnostics.Trace.WriteLine("Session check: "+error.GetType().Name);}
        }

        private async Task<bool> CheckCurrentSessionAsync()
        {
            if(authenticatedAccountId is not long id)return true;
            if(!deviceSessions.HasSavedSession(id))
            {
                if(preparingAction&&!IsDisposed&&!Disposing)
                    MessageBox.Show(this,"Действующая сессия устройства отсутствует. Войдите заново после настройки Task19.",
                        "Проверка сессии",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                if(!IsDisposed&&!Disposing)await ReturnAfterRevocationAsync();
                return false;
            }
            if(checkingSession)return false;
            checkingSession=true;
            try
            {
                var actor=await deviceSessions.ResolveAsync(id);
                if(IsDisposed||Disposing||authenticatedAccountId!=id)return false;
                if(actor!=null)return true;
                await ReturnAfterRevocationAsync();
                return false;
            }
            catch(Exception error)
            {
                // A failed network request is not a revoked session. Do not
                // permit a new protected action until the connection recovers.
                System.Diagnostics.Trace.WriteLine("Session validation: "+error.GetType().Name);
                if(preparingAction&&!IsDisposed&&!Disposing)
                    MessageBox.Show(this,HockeyRepository.Error(error),"Проверка сессии",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                return false;
            }
            finally{checkingSession=false;}
        }

        private async Task ReturnAfterRevocationAsync()
        {
            authenticatedAccountId=null;authenticatedLogin=null;authenticatedRole=null;
            foreach(Form child in OwnedForms)child.Close();
            CancelButtonAnimation();DropTransition();CancelLoginAnimation();
            ClearEmbeddedSection();
            scheduleBoard.ResetSession();ClearValues();ClearProfileSections();accounts.Reset();loginFlow.Reset();
            screen=AppScreen.Entry;sceneCache=null;loading=true;
            HideScreenControls();LayoutSceneControls();
            await LoadSceneAsync();
        }

        private async void SwitchSelectedAccount()
        {
            if(Busy||screen!=AppScreen.SwitchAccount||!accountSelector.CanSwitch||
                accountSelector.SelectedAccount is not SavedDeviceAccount selected)return;
            var cache=surfaces;preparingAction=true;
            switchSelected.Enabled=addOtherAccount.Enabled=accountSelector.Enabled=false;
            HockeyActor? actor=null;
            try
            {
                actor=await deviceSessions.ResolveAsync(selected.Id);
                if(IsDisposed||Disposing||cache!=surfaces||screen!=AppScreen.SwitchAccount)return;
                if(actor==null)
                {ReloadAccountSelector();SetProfileMessage("Сессия завершена. Для этого аккаунта требуется новый вход.");return;}
                if((actor.Role is "manager" or "administrator")&&(string.IsNullOrWhiteSpace(actor.Last)||string.IsNullOrWhiteSpace(actor.First)))
                {
                    // Do not bypass the existing mandatory staff-profile policy.
                    SetProfileMessage("Служебный профиль не заполнен. Выполните обычный вход.");actor=null;return;
                }
                if(!await deviceSessions.SetActiveAsync(actor.Id))
                {
                    SetProfileMessage(deviceSessions.Warning??"Не удалось сохранить выбранный аккаунт.");
                    actor=null;return;
                }
                if(IsDisposed||Disposing||cache!=surfaces||screen!=AppScreen.SwitchAccount){actor=null;return;}
            }
            catch(Exception e){actor=null;if(!IsDisposed&&!Disposing&&cache==surfaces)SetProfileMessage(HockeyRepository.Error(e));}
            finally
            {
                if(!IsDisposed&&!Disposing)
                {
                    addOtherAccount.Enabled=accountSelector.Enabled=true;UpdateAccountActions();
                    if(cache==surfaces)preparingAction=false;
                }
            }
            if(actor!=null&&!IsDisposed&&!Disposing&&cache==surfaces&&screen==AppScreen.SwitchAccount)
                await NavigateAsync(AppScreen.Menu,Center(switchSelected),switchActor:actor);
        }
        private async void TerminateSelectedAccount()
        {
            if(Busy||screen!=AppScreen.Account||authenticatedAccountId is not long id)return;
            if(MessageBox.Show(this,"Выйти из текущего аккаунта на этом устройстве? Для нового входа потребуются пароль и код.",
                "Выход из аккаунта",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            preparingAction=true;bool completed=false;
            try
            {
                string? warning=await deviceSessions.SignOutAsync(id);
                completed=true;
                if(warning!=null&&!IsDisposed&&!Disposing)
                    MessageBox.Show(this,warning,"Выход",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
            catch(Exception error){if(!IsDisposed&&!Disposing)SetProfileMessage(HockeyRepository.Error(error));}
            finally{preparingAction=false;}
            if(completed&&!IsDisposed&&!Disposing)await ReturnAfterRevocationAsync();
        }

        private async void AddOtherAccount()
        {
            if(Busy||screen!=AppScreen.SwitchAccount)return;
            await NavigateAsync(AppScreen.Login,Center(addOtherAccount),addAccount:true);
        }
    }
}
