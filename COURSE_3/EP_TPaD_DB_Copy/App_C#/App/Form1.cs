using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LP_PopovD_App
{
    public partial class Form1 : Form
    {
        private bool isFullScreen, shown, loading = true, preparingAction, changingValues;
        private Rectangle windowedBounds;
        private AppScreen screen = AppScreen.Entry;
        private SceneSurfaceCache? surfaces;
        private Bitmap? sceneCache, transitionFrom, transitionTo, stickBackdrop;
        private TransitionFrameRenderer? transitionRenderer;
        private LoginSuccessFrames? transitionPlayback;
        private LoginEffectsCache? loginEffects;
        private bool focusCodeAfterTransition, focusInformationOnReturn, exporting;
        private readonly Stopwatch transitionClock = new(), stickClock = Stopwatch.StartNew(),
            successClock = new();
        private readonly System.Windows.Forms.Timer transitionTimer, successTimer;
        private readonly System.Windows.Forms.Timer sessionWatch=new(){Interval=10000};
        private bool checkingSession;
        private AnimationFramePulse? stickPulse;
        private readonly StickAnimationState stickAnimation = new();
        private readonly LoginFlowState loginFlow = new();
        // Только явный локальный режим отладки: настоящий пароль всё равно проверяется в PostgreSQL.
#if DEBUG
        private static readonly bool LocalDemoVerification =
            Environment.GetEnvironmentVariable("HOCKEY_DEMO_VERIFICATION") == "1";
#else
        private const bool LocalDemoVerification = false;
#endif
        private readonly HockeyAccountService accounts = new(demoCodeMode: LocalDemoVerification);
        private readonly RememberedLoginStore preferences = new();
        private readonly DeviceAccountSessions deviceSessions=new();
        private LoginSuccessFrames? loginSuccess;
        private bool successPreparing;
        private CancellationTokenSource? successPreparation;
        private VerificationRevealDrawing? verificationReveal;
        private TitleGlowDrawing? titleGlow;
        private bool titleGlowMenu;
        private Button? feedbackSource;
        private readonly CapsuleInput loginInput, passwordInput, emailInput, codeInput;
        private readonly RememberCheckBox rememberCheck;
        private readonly CapsuleButton submitButton, backButton;
        private readonly InformationPanel informationPanel;
        private readonly CapsuleButton mapButton, siteButton;
        private readonly ScheduleBoard scheduleBoard;
        private AppScreen scheduleReturnScreen = AppScreen.Entry;
        private string authStatus = "", rememberedLogin = "", successLogin = "";
        private bool successRemember, successFromRegistration;
        private RegistrationProfile? registrationProfile;
        private string? authenticatedLogin;
        private string? authenticatedRole;
        private readonly CapsuleButton myOrdersButton,loginSavedAccountsButton;
        private long? authenticatedAccountId;
        private HockeyActor? successActor;
        private bool IsOrdinaryUser => authenticatedRole == "user";
        private bool IsAdministrator => authenticatedRole == "administrator";
        // Имя вошедшего пользователя хранится в памяти текущей сессии.
        // Регистрация устанавливает его после записи аккаунта в PostgreSQL.
        internal string? AuthenticatedLogin => authenticatedLogin;

        private AppScreen BackTarget => screen switch
        {
            AppScreen.Menu => AppScreen.Entry,
            AppScreen.Registration => AppScreen.RegistrationProfile,
            AppScreen.RegistrationProfile => AppScreen.Entry,
            AppScreen.Information or AppScreen.Profile or AppScreen.Account => AppScreen.Menu,
            AppScreen.SwitchAccount => switchReturnScreen,
            AppScreen.PasswordChange or AppScreen.VerifyContact => AppScreen.Account,
            AppScreen.Orders => ordersReturnScreen,
            AppScreen.OrderHistory => AppScreen.Orders,
            AppScreen.Schedule => scheduleReturnScreen,
            _ => AppScreen.Entry
        };

        private bool Busy => activeInternalForm != null || EmbeddedBusy || loading || preparingAction || successPreparing || stickAnimation.Active || transitionFrom != null || loginSuccess != null || verificationReveal != null;
        private SceneSurfaceKey CurrentKey => new(screen,
            screen == AppScreen.Login ? loginFlow.CodeRequested :
            screen == AppScreen.Registration && accounts.RegistrationCodeRequested);

        public Form1()
        {
            InitializeComponent();
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.AllPaintingInWmPaint, true);
            transitionTimer = new System.Windows.Forms.Timer(components!) { Interval = 15 };
            transitionTimer.Tick += (_, _) =>
            {
                if(transitionPlayback?.Finished==true)FinishTransition();
            };
            successTimer = new System.Windows.Forms.Timer(components!) { Interval = 15 };
            successTimer.Tick += (_, _) =>
            {
                // Таймер только завершает анимацию, а не инициирует рендер.
                if (loginSuccess?.Finished == true) CompleteLoginAnimation();
            };
            loginInput = new CapsuleInput("Логин", "ВВЕДИТЕ ЛОГИН") { TabIndex = 0 };
            passwordInput = new CapsuleInput("Пароль", "ВВЕДИТЕ ПАРОЛЬ", password: true, maxLength: 128) { TabIndex = 1 };
            emailInput = new CapsuleInput("Электронная почта", "ВВЕДИТЕ ЭЛЕКТРОННУЮ ПОЧТУ", maxLength: 254) { TabIndex = 2 };
            codeInput = new CapsuleInput("Код подтверждения", "ВВЕДИТЕ КОД", maxLength: 6) { TabIndex = 2 };
            rememberCheck = new RememberCheckBox { TabIndex = 3 };
            submitButton = new CapsuleButton { Primary = true, TabIndex = 4 };
            backButton = new CapsuleButton(crackOnHover: true)
            { Text = "НАЗАД", TabIndex = 5, AccessibleName = "Назад" };
            myOrdersButton = new CapsuleButton { Text = "МОИ ЗАКАЗЫ", AccessibleName = "Мои заказы", Primary = true };
            loginSavedAccountsButton=new CapsuleButton{Text="СОХРАНЁННЫЕ АККАУНТЫ",AccessibleName="Сохранённые аккаунты"};
            informationPanel = new InformationPanel();
            mapButton = new CapsuleButton { Text = "ОТКРЫТЬ В ЯНДЕКС КАРТАХ", AccessibleName = "Открыть центр в Яндекс Картах", Primary = true };
            siteButton = new CapsuleButton { Text = "САЙТ ЦЕНТРА", AccessibleName = "Открыть сайт центра" };
            scheduleBoard = new ScheduleBoard { TabIndex = 0 };
            scheduleBoard.OverlayPaint += PaintScheduleCracks;
            Controls.Add(scheduleBoard);
            foreach (Control control in new Control[] { loginInput, passwordInput, emailInput, codeInput, rememberCheck, submitButton, backButton,
                informationPanel, mapButton, siteButton, myOrdersButton,loginSavedAccountsButton })
            {
                control.Visible = false;
                Controls.Add(control);
            }
            InitializeProfileSections();
            InitializeMenuCanvas();

            sessionWatch.Tick+=async (_,_)=>await CheckSessionOnTimerAsync();
            foreach (Control control in Controls)
                if (control is Button button && control!=profileButton) button.Click += HandleAnimatedButtonClick;
            profileButton.ActionRequested+=action=>
            {
                if(Busy||screen!=AppScreen.Menu)return;
                switch(action)
                {
                    case ProfileMenuAction.Profile: _=RunAnimatedButtonActionAsync(profileButton,AppScreen.Profile);break;
                    case ProfileMenuAction.Account: _=RunAnimatedButtonActionAsync(profileButton,AppScreen.Account);break;
                    case ProfileMenuAction.SwitchAccount: _=RunAnimatedButtonActionAsync(profileButton,AppScreen.SwitchAccount);break;
                }
            };
            loginInput.ValueChanged += CredentialsChanged;
            passwordInput.ValueChanged += CredentialsChanged;
            emailInput.ValueChanged += CredentialsChanged;
            codeInput.ValueChanged += ClearStatus;
            rememberedLogin = preferences.Load();
            rememberCheck.CheckedChanged += async (_, _) =>
            {
                if (changingValues || rememberCheck.Checked) return;
                rememberedLogin = "";
                await preferences.SaveAsync("", false);
            };
            HideScreenControls();
            LayoutSceneControls();
            FrostHoverAnimation.Frame += AmbientEffectsFrame;
        }

        private static PointF Center(Control control)
            => new(control.Left + control.Width / 2f, control.Top + control.Height / 2f);

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // While restoring the session, resize events must not load Entry
            // and expose its controls before the authenticated screen is known.
            SetFullScreen(true);
            try
            {
                var actor=await deviceSessions.RestoreActiveAsync();
                if(IsDisposed||Disposing)return;
                if(actor!=null)
                {
                    ApplyActor(actor);
                    screen=AppScreen.Menu;
                }
                shown=true;
                sessionWatch.Start();
                LayoutSceneControls();
                await LoadSceneAsync();
                if(!IsDisposed&&!Disposing&&deviceSessions.Warning is string warning)
                {
                    preparingAction=true;
                    try{MessageBox.Show(this,warning,"Сохранённый вход",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                    finally{preparingAction=false;}
                }
            }
            catch(Exception error)
            {
                if(IsDisposed||Disposing)return;
                shown=true;
                sessionWatch.Start();
                MessageBox.Show(this,HockeyRepository.Error(error),"Запуск приложения",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                await LoadSceneAsync();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsDisposed || Disposing || loginInput == null || ClientSize.Width < 1 || ClientSize.Height < 1) return;
            if (surfaces?.Size == ClientSize)
            {
                LayoutSceneControls();
                Invalidate(true);
                return;
            }
            // Если регистрация уже сохранена в БД, изменение размера
            // окна не должно возвращать пользователя на форму с
            // использованным кодом. Сразу продолжаем в меню.
            bool authenticatedDuringAnimation=successActor!=null;
            if(authenticatedDuringAnimation)
            {
                ApplyActor(successActor!);successActor=null;
                screen=AppScreen.Menu;
            }
            CancelButtonAnimation();
            DropTransition();
            CancelLoginAnimation();
            loginEffects?.Dispose();loginEffects=null;
            preparingAction = false;
            sceneCache = null;
            surfaces?.Dispose();
            surfaces = new SceneSurfaceCache(ClientSize);
            loading = true;
            HideScreenControls();
            LayoutSceneControls();
            if (shown && IsHandleCreated) _ = LoadSceneAsync();
            Invalidate();
        }

        private async Task LoadSceneAsync()
        {
            if (!shown || IsDisposed || Disposing || ClientSize.Width < 1 || ClientSize.Height < 1) return;
            surfaces ??= new SceneSurfaceCache(ClientSize);
            SceneSurfaceCache cache = surfaces;
            try
            {
                Bitmap? image = await cache.GetAsync(CurrentKey);
                if (image == null || IsDisposed || Disposing || cache != surfaces) return;
                sceneCache = image;
                loading = false;
                RefreshInputFabric();
                ShowScreenControls();
                if (screen == AppScreen.Entry) entryButton.Focus();
                else if(screen==AppScreen.Menu)rentButton.Focus();
                else if (focusCodeAfterTransition && codeInput.Visible)
                {
                    codeInput.FocusInput();
                    focusCodeAfterTransition = false;
                }
                Invalidate(true);
                _ = WarmScenesAsync(cache);
                EnsureLoginEffects();
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { ShowRenderError(error, cache); }
        }

        private async Task WarmScenesAsync(SceneSurfaceCache cache)
        {
            SceneSurfaceKey[] keys = { new(AppScreen.Login), new(AppScreen.Login, true),
                new(AppScreen.Login, true, true), new(AppScreen.Registration),
                new(AppScreen.Registration, true), new(AppScreen.Registration, true, true), new(AppScreen.RegistrationProfile),
                new(AppScreen.Menu), new(AppScreen.Entry), new(AppScreen.Profile), new(AppScreen.Account), new(AppScreen.SwitchAccount) };
            try
            {
                foreach (SceneSurfaceKey key in keys)
                {
                    if (cache != surfaces || IsDisposed || Disposing) return;
                    await cache.GetAsync(key);
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            catch (Exception error) { Debug.WriteLine("Scene preparation failed: " + error.GetType().Name); }
        }

        private void ShowRenderError(Exception error, SceneSurfaceCache cache)
        {
            if (IsDisposed || Disposing || cache != surfaces) return;
            loading = false;
            preparingAction = false;
            authStatus = "Не удалось подготовить изображение.";
            Invalidate();
            Debug.WriteLine("Scene rendering failed: " + error.GetType().Name);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Готовый кадр полностью закрывает фон, повторная заливка не нужна.
            if(loginSuccess==null&&transitionPlayback==null&&!stickAnimation.Active)base.OnPaintBackground(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if(transitionPlayback!=null)
            {
                StartFramePlayback(transitionPlayback,transitionClock);
                transitionPlayback.Draw(e.Graphics);
                return;
            }
            if(loginSuccess!=null)
            {
                StartFramePlayback(loginSuccess,successClock);
                loginSuccess.Draw(e.Graphics);
                return;
            }
            if (stickAnimation.Active && stickBackdrop != null)
            {
                e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;
                e.Graphics.PixelOffsetMode=PixelOffsetMode.None;
                e.Graphics.DrawImage(stickBackdrop, ClientRectangle, 0, 0,
                    stickBackdrop.Width, stickBackdrop.Height, GraphicsUnit.Pixel);
                e.Graphics.PixelOffsetMode=PixelOffsetMode.Default;
                StickFeedbackDrawing.Draw(e.Graphics, ClientSize, stickAnimation.Progress(stickClock.ElapsedMilliseconds),
                    fadeAtEnd: screen is AppScreen.Menu or AppScreen.Schedule, schedule: screen == AppScreen.Schedule);
                return;
            }
            PaintScene(e.Graphics, ClientRectangle);
            if (screen == AppScreen.Menu && !loading)
            {
                rentButton.PaintCrackedIce(e.Graphics);
                profileButton.PaintCrackedIce(e.Graphics);
                informationButton.PaintCrackedIce(e.Graphics);
                scheduleButton.PaintCrackedIce(e.Graphics);
                DrawMenuPuck(e.Graphics);
            }
            // Трещины являются частью льда под шайбами, а не содержимым
            // круглых HWND: родительская сцена рисует их за границами кнопки.
            if (screen == AppScreen.Entry && !loading)
            {
                entryButton.PaintCrackedIce(e.Graphics);
                registrationButton.PaintCrackedIce(e.Graphics);
                entryScheduleButton.PaintCrackedIce(e.Graphics);
            }
            if (screen is not (AppScreen.Entry or AppScreen.Schedule) && !loading)
                backButton.PaintCrackedIce(e.Graphics);
        }

        private void StartFramePlayback(LoginSuccessFrames frames,Stopwatch clock)
        {
            if(clock.IsRunning)return;
            clock.Restart();
            int pending=0;
            frames.Start(()=>
            {
                if(Interlocked.Exchange(ref pending,1)!=0)return;
                try
                {
                    BeginInvoke((Action)(()=>
                    {
                        Interlocked.Exchange(ref pending,0);
                        if(IsDisposed||Disposing)return;
                        if(!ReferenceEquals(loginSuccess,frames)&&!ReferenceEquals(transitionPlayback,frames))return;
                        Invalidate();Update();
                        if(frames.Finished)
                        {
                            if(ReferenceEquals(transitionPlayback,frames))FinishTransition();
                            else if(ReferenceEquals(loginSuccess,frames))CompleteLoginAnimation();
                        }
                    }));
                }
                catch(InvalidOperationException){Interlocked.Exchange(ref pending,0);}
            });
        }

        private void StopStickPulse()
        {
            stickPulse?.Dispose();stickPulse=null;
        }

        private void StartStickPulse()
        {
            StopStickPulse();
            int pending=0;
            var pulse=new AnimationFramePulse();
            stickPulse=pulse;
            pulse.Start(()=>
            {
                if(Interlocked.Exchange(ref pending,1)!=0)return;
                try
                {
                    BeginInvoke((Action)(()=>
                    {
                        Interlocked.Exchange(ref pending,0);
                        if(IsDisposed||Disposing||!ReferenceEquals(stickPulse,pulse))return;
                        if(stickAnimation.TryFinish(stickClock.ElapsedMilliseconds,out Action? action))
                        {
                            StopStickPulse();
                            stickBackdrop?.Dispose();stickBackdrop=null;
                            ShowScreenControls();
                            if(feedbackSource?.CanFocus==true)feedbackSource.Focus();
                            feedbackSource=null;
                            loginEffects?.Resume();
                            Invalidate(true);Update();
                            action?.Invoke();
                        }
                        else
                        {
                            Invalidate(StickFeedbackDrawing.PixelBounds(ClientSize,screen==AppScreen.Schedule));
                            Update();
                        }
                    }));
                }
                catch(InvalidOperationException){Interlocked.Exchange(ref pending,0);}
            });
        }

        private void EnsureLoginEffects()
        {
            if(screen is not (AppScreen.Login or AppScreen.Registration))
            {loginEffects?.Dispose();loginEffects=null;return;}
            if(ClientSize.Width<1||ClientSize.Height<1)return;
            bool registration=screen==AppScreen.Registration;
            if(loginEffects?.Size==ClientSize&&loginEffects.Registration==registration){loginEffects.Resume();return;}
            loginEffects?.Dispose();
            loginEffects=new LoginEffectsCache(ClientSize,registration);
        }

        private async void HandleAnimatedButtonClick(object? sender, EventArgs e)
        {
            if(sender is Button button)await RunAnimatedButtonActionAsync(button);
        }

        private async Task RunAnimatedButtonActionAsync(Button button,AppScreen? forcedTarget=null)
        {
            if(Busy||surfaces==null||!button.Enabled||checkingSession)return;
            preparingAction = true;
            SceneSurfaceCache cache = surfaces;
            try
            {
                if(!await CheckCurrentSessionAsync())return;
                AppScreen? target = forcedTarget ?? (button == entryButton ? AppScreen.Login :
                    button == loginSavedAccountsButton ? AppScreen.SwitchAccount :
                    button == registrationButton ? AppScreen.RegistrationProfile :
                    button == entryScheduleButton || button == scheduleButton || (button == rentButton && IsOrdinaryUser) ? AppScreen.Schedule :
                    button == informationButton ? AppScreen.Information :
                    button == changePasswordButton ? AppScreen.PasswordChange :
                    button == rentButton || (button == myOrdersButton && !IsAdministrator) ? AppScreen.Orders :
                    button == backButton ? BackTarget : null);
                if (target.HasValue) await cache.GetAsync(new(target.Value));
                if (button == submitButton && screen == AppScreen.Login)
                {
                    await cache.GetAsync(new(AppScreen.Login, true));
                    await cache.GetAsync(new(AppScreen.Login, true, true));
                    if (loginFlow.CodeRequested)
                    {
                        await cache.GetAsync(new(AppScreen.Menu));
                    }
                }
                if (button == submitButton && screen == AppScreen.Registration)
                {
                    if (!accounts.RegistrationCodeRequested)
                    {
                        await cache.GetAsync(new(AppScreen.Registration, true));
                        await cache.GetAsync(new(AppScreen.Registration, true, true));
                    }
                    else
                    {
                        await cache.GetAsync(new(AppScreen.Registration, true, true));
                        await cache.GetAsync(new(AppScreen.Menu));
                    }
                }
                if (cache != surfaces || IsDisposed || Disposing) return;
                // Main-menu actions start the actual navigation directly.
                // Keep the old scene visible while destination data is fetched.
                if(screen==AppScreen.Menu)
                {
                    preparingAction=false;
                    if(target.HasValue)await NavigateAsync(target.Value,Center(button));
                    else if(button==myOrdersButton&&IsAdministrator)OpenAccounts();
                    return;
                }
                StickFeedbackDrawing.Prepare(ClientSize);
                stickBackdrop?.Dispose();
                // Сразу снимаем фон без неподвижных клюшек. Прямоугольное
                // стирание поверх готового снимка создавало видимый квадрат.
                if(button==profileButton&&forcedTarget.HasValue)profileButton.SetExpanded(true);
                stickBackdrop = CaptureScreen(withoutSticks: true);
                Action action = () => { };
                if (target.HasValue) action = () => _ = NavigateAsync(target.Value, Center(button));
                else if (button == submitButton) action = () => _ = SubmitAuthAsync();
                else if (button == profileSave) action = SaveProfileSection;
                else if (button == accountSave) action = SaveAccountSection;
                else if (button == emailVerificationButton) action = () => _=NavigateAsync(AppScreen.VerifyContact,Center(button),verifyChannel:"email");
                else if (button == phoneVerificationButton) action = () => _=NavigateAsync(AppScreen.VerifyContact,Center(button),verifyChannel:"sms");
                else if (button == registrationContinue) action = ContinueRegistrationProfile;
                else if (button == switchSelected) action = SwitchSelectedAccount;
                else if (button == addOtherAccount) action = AddOtherAccount;
                else if (button == terminateSelectedAccount) action = TerminateSelectedAccount;
                else if (button == myOrdersButton && IsAdministrator) action = OpenAccounts;
                else if (button == mapButton) action = () => OpenInformationLink(InformationPanel.MapUrl);
                else if (button == siteButton) action = () => OpenInformationLink(InformationPanel.SiteUrl);
                feedbackSource = button;
                loginEffects?.Pause();
                HideScreenControls();
                stickAnimation.TryBegin(action);
                StartStickPulse();
                Invalidate(true);
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { ShowRenderError(error, cache); ShowScreenControls(); }
            finally { if (cache == surfaces) preparingAction = false; }
        }

        private void ApplyActor(HockeyActor actor)
        {
            authenticatedAccountId=actor.Id;authenticatedLogin=actor.Login;authenticatedRole=actor.Role;
            accounts.Reset();loginFlow.Reset();ClearValues();
            scheduleBoard.ResetSession();
            ClearProfileSections();
        }

        private async void OpenAccounts()
        {
            try
            {
                if (!IsAdministrator || string.IsNullOrWhiteSpace(authenticatedLogin)) throw new InvalidOperationException("Нет доступа.");
                using var dialog = new RolesForm(authenticatedLogin);
                await ShowInternalFormAsync(dialog);
            }
            catch (Exception error) { MessageBox.Show(this, HockeyRepository.Error(error), "Учётные записи", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
            finally { ShowScreenControls(); Invalidate(true); }
        }

        private void OpenInformationLink(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                MessageBox.Show(this, $"Откройте ссылку в браузере вручную:\n{url}",
                    "Не удалось открыть ссылку", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void CancelButtonAnimation()
        {
            StopStickPulse();
            stickAnimation.Cancel();
            loginEffects?.Resume();
            stickBackdrop?.Dispose(); stickBackdrop = null;
            feedbackSource = null;
            if (loginInput != null) ShowScreenControls();
        }

        internal void PaintScene(Graphics graphics) => PaintScene(graphics, ClientRectangle);

        internal void InvalidateCracks(Rectangle area)
        {
            if (screen == AppScreen.Schedule) scheduleBoard.Invalidate(area);
            else Invalidate(area, invalidateChildren: false);
        }

        internal void PaintScheduleCracks(Graphics graphics)
        {
            if (screen == AppScreen.Schedule && !loading) backButton.PaintCrackedIce(graphics);
        }

        private void AmbientEffectsFrame(float seconds)
        {
            if (IsDisposed || Disposing || !shown || !Visible || WindowState == FormWindowState.Minimized || Busy) return;
            if (screen == AppScreen.Schedule) { scheduleBoard.RefreshTime(); return; }
            if (screen == AppScreen.Menu) AdvanceMenuPuck(seconds);
            if(screen==AppScreen.Orders||screen==AppScreen.OrderHistory)return;
            int glowFrame = (int)(seconds * 30);
            if (titleGlow != null && glowFrame != lastMenuGlowFrame) { lastMenuGlowFrame = glowFrame; Invalidate(titleGlow.Bounds, invalidateChildren: false); }
        }

        internal void PaintScene(Graphics graphics, Rectangle sourceBounds, bool withoutSticks = false)
        {
            GraphicsState saved = graphics.Save();
            if (sceneCache == null)
            {
                graphics.Clear(Color.FromArgb(111, 151, 178));
                if (sourceBounds == ClientRectangle)
                {
                    using Font font = new(RinkTypography.FamilyName, 22, FontStyle.Bold, GraphicsUnit.Pixel);
                    using SolidBrush ink = new(Color.White);
                    using StringFormat format = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    graphics.DrawString(authStatus.Length == 0 ? "ЗАГРУЗКА…" : authStatus, font, ink, ClientRectangle, format);
                }
                graphics.Restore(saved);
                return;
            }
            graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = PixelOffsetMode.None;
            graphics.DrawImage(sceneCache, new Rectangle(Point.Empty, sourceBounds.Size), sourceBounds, GraphicsUnit.Pixel);
            graphics.TranslateTransform(-sourceBounds.X, -sourceBounds.Y);
            // Для небольших кнопок вдали от заголовка не перерисовываем
            // клюшки: фоновая сцена берётся из готового bitmap-кэша.
            if (screen is not (AppScreen.Menu or AppScreen.Schedule) && !withoutSticks &&
                sourceBounds.IntersectsWith(StickFeedbackDrawing.PixelBounds(ClientSize)))
                StickFeedbackDrawing.Draw(graphics, ClientSize);
            if (screen != AppScreen.Schedule) DrawTitleGlow(graphics, sourceBounds);
            if (authStatus.Length > 0 && screen is AppScreen.Login or AppScreen.Registration)
            {
                RectangleF canvas = RinkDrawing.GetCanvasBounds(ClientSize);
                graphics.TranslateTransform(canvas.X, canvas.Y);
                graphics.ScaleTransform(canvas.Width / 1600, canvas.Height / 800);
                using Font font = new(RinkTypography.FamilyName, 17, FontStyle.Regular, GraphicsUnit.Pixel);
                using SolidBrush ink = new(Color.FromArgb(255, 223, 178));
                using StringFormat format = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                graphics.DrawString(authStatus, font, ink,
                    screen == AppScreen.Login ? JerseyDrawing.LoginStatusBounds : JerseyDrawing.StatusBounds, format);
            }
            DrawProfileMessage(graphics,sourceBounds);
            graphics.Restore(saved);
        }

        private void DrawTitleGlow(Graphics graphics, Rectangle sourceBounds)
        {
            bool menu = screen == AppScreen.Menu;
            if (titleGlow == null || titleGlow.Size != ClientSize || titleGlowMenu != menu)
            {
                titleGlow?.Dispose();
                titleGlow = new TitleGlowDrawing(ClientSize, menu);
                titleGlowMenu = menu;
            }
            if (sourceBounds.IntersectsWith(titleGlow.Bounds))
                titleGlow.Draw(graphics, FrostHoverAnimation.Seconds);
        }

        private void RefreshInputFabric()
        {
            foreach (Control control in Controls)
                if (control is CapsuleInput field) field.RefreshFabric();
        }

        private void DisposeArtwork()
        {
            sessionWatch.Stop();sessionWatch.Dispose();
            FrostHoverAnimation.Frame -= AmbientEffectsFrame;
            scheduleBoard.OverlayPaint -= PaintScheduleCracks;
            titleGlow?.Dispose(); titleGlow = null;
            surfaces?.Dispose(); surfaces = null; sceneCache = null;
            DropTransition();
            loginEffects?.Dispose();loginEffects=null;
            stickBackdrop?.Dispose(); stickBackdrop = null;
            successPreparation?.Cancel();
            loginSuccess?.Dispose(); loginSuccess = null;
            verificationReveal?.Dispose(); verificationReveal = null;
            StopStickPulse();stickAnimation.Cancel(); stickClock.Stop();
            StickFeedbackDrawing.Dispose();
        }

        private Rectangle ToPixels(RectangleF bounds)
        {
            RectangleF canvas = RinkDrawing.GetCanvasBounds(ClientSize);
            float scale = canvas.Width / RinkDrawing.Width;
            return Rectangle.Round(new RectangleF(canvas.X + bounds.X * scale,
                canvas.Y + bounds.Y * scale, bounds.Width * scale, bounds.Height * scale));
        }

        private void LayoutSceneControls()
        {
            PuckButton[] entry = { entryButton, registrationButton, entryScheduleButton };
            for (int i = 0; i < entry.Length; i++)
            {
                PointF center = EntryDrawing.PuckCenters[i];
                entry[i].Bounds = ToPixels(new RectangleF(center.X - 165, center.Y - 165, 330, 330));
            }
            Button[] menu = { rentButton, profileButton, informationButton, scheduleButton };
            for (int i = 0; i < menu.Length; i++)
            {
                PointF center = RinkDrawing.MenuCenters[i];
                float d = RinkDrawing.ButtonDiameter;
                menu[i].Bounds = ToPixels(new RectangleF(center.X - d / 2, center.Y - d / 2, d, d));
            }
            bool registration = screen == AppScreen.Registration;
            bool codeRequested = registration ? accounts.RegistrationCodeRequested : loginFlow.CodeRequested;
            RectangleF[] fields = JerseyDrawing.InputBounds(registration, codeRequested);
            CapsuleInput[] inputs = registration
                ? new[] { loginInput, passwordInput, emailInput, codeInput }
                : new[] { loginInput, passwordInput, codeInput };
            float scale = RinkDrawing.GetCanvasBounds(ClientSize).Width / RinkDrawing.Width;
            for (int i = 0; i < inputs.Length; i++)
            {
                inputs[i].SetScale(scale);
                if (i >= fields.Length) continue;
                inputs[i].SceneBounds = fields[i];
                inputs[i].Bounds = ToPixels(fields[i]);
            }
            rememberCheck.SetScale(scale);
            rememberCheck.Bounds = ToPixels(JerseyDrawing.RememberBounds);
            if (screen == AppScreen.Information)
            {
                informationPanel.SetSceneBounds(ToPixels(InformationPanel.SceneBounds));
                mapButton.SetScale(scale);
                siteButton.SetScale(scale);
                mapButton.Bounds = ToPixels(InformationPanel.MapBounds);
                siteButton.Bounds = ToPixels(InformationPanel.SiteBounds);
            }
            // Полноэкранное расписание без рамки поля и пустых полей
            // вокруг таблицы: занимает именно клиентскую область формы.
            scheduleBoard.Bounds = ClientRectangle;
            submitButton.Text = registration
                ? (accounts.RegistrationCodeRequested ? "ЗАРЕГИСТРИРОВАТЬСЯ" : "ПРИСЛАТЬ КОД В SMS")
                : loginFlow.CodeRequested ? "ВОЙТИ" : "ПРИСЛАТЬ КОД НА ЭЛ. ПОЧТУ";
            submitButton.AccessibleName = submitButton.Text;
            submitButton.SetScale(scale);
            backButton.SetScale(scale);
            LayoutProfileSections(scale);
            LayoutEmbeddedSection();
            loginSavedAccountsButton.SetScale(scale);
            loginSavedAccountsButton.Bounds=ToPixels(new RectangleF(600,721,400,52));
            myOrdersButton.SetScale(scale);
            myOrdersButton.Bounds = ToPixels(new RectangleF(665, 590, 270, 54));
            rentButton.Text = IsOrdinaryUser ? "ЗАКАЗАТЬ\nАРЕНДУ" : "ВСЕ\nЗАКАЗЫ";
            rentButton.AccessibleName = rentButton.Text.Replace('\n', ' ');
            myOrdersButton.Text = IsAdministrator ? "УЧЁТНЫЕ ЗАПИСИ" : "МОИ ЗАКАЗЫ";
            myOrdersButton.AccessibleName = myOrdersButton.Text;
            backButton.Text = screen == AppScreen.Menu ? "КО ВХОДУ" : "НАЗАД";
            backButton.AccessibleName = backButton.Text;
            submitButton.Bounds = ToPixels(registration ? JerseyDrawing.SubmitBounds : JerseyDrawing.LoginSubmitBounds);
            backButton.CrackLengthFactor=(screen is AppScreen.Profile or AppScreen.RegistrationProfile or AppScreen.Account or AppScreen.PasswordChange or AppScreen.VerifyContact or AppScreen.Orders) ? .45f : 1f;
            backButton.Bounds = screen == AppScreen.Schedule
                ? new Rectangle(
                    Math.Max(12, (int)(ClientSize.Width * .03125f)),
                    Math.Max(12, (int)(ClientSize.Height * .0578f)),
                    Math.Max(96, (int)(ClientSize.Width * .108f)),
                    Math.Max(36, (int)(ClientSize.Height * .0645f)))
                : ToPixels(ProfileSceneDrawing.IsSection(screen)?ProfileSceneDrawing.BackBounds(screen):
                    IsEmbeddedScreen(screen)?new RectangleF(690,720,220,52):
                    screen is AppScreen.Menu or AppScreen.Information ? RinkDrawing.MenuBackBounds : JerseyDrawing.BackBounds);
        }

        private void HideScreenControls()
        {
            foreach (Control control in Controls) if(control != internalFormHost&&control!=navigationCover) control.Visible = false;
            AcceptButton = null;
        }

        private void ShowScreenControls(bool forCapture = false)
        {
            if(internalFormHost != null) { internalFormHost.Visible = true; internalFormHost.BringToFront(); return; }
            if (!forCapture && (loading || stickAnimation.Active || transitionFrom != null || loginSuccess != null || verificationReveal != null))
            { HideScreenControls(); return; }
            bool entry = screen == AppScreen.Entry, menu = screen == AppScreen.Menu;
            bool schedule = screen == AppScreen.Schedule;
            bool auth = screen is AppScreen.Login or AppScreen.Registration;
            entryButton.Visible = registrationButton.Visible = entryScheduleButton.Visible = entry;
            rentButton.Visible = profileButton.Visible = informationButton.Visible = scheduleButton.Visible = menu;
            myOrdersButton.Visible = menu && (IsOrdinaryUser || IsAdministrator);
            Text = menu ? "ТЕРРИТОРИЯ ХОККЕЯ — " + (authenticatedRole switch
            {
                "user" => "личный кабинет пользователя",
                "manager" => "рабочее место менеджера",
                "administrator" => "рабочее место администратора",
                _ => "главное меню"
            }) : "ТЕРРИТОРИЯ ХОККЕЯ";
            informationPanel.Visible = mapButton.Visible = siteButton.Visible = screen == AppScreen.Information;
            scheduleBoard.Visible = schedule;
            if (schedule)
            {
                // Полноэкранная таблица — нижний дочерний HWND.
                // Кнопка «НАЗАД» должна оставаться над ней и
                // получать клики, а не перекрываться сеткой.
                scheduleBoard.SendToBack();
                backButton.BringToFront();
            }
            loginInput.Visible = passwordInput.Visible = submitButton.Visible = auth;
            emailInput.Visible = screen == AppScreen.Registration;
            codeInput.Visible = (screen == AppScreen.Login && loginFlow.CodeRequested) ||
                (screen == AppScreen.Registration && accounts.RegistrationCodeRequested);
            rememberCheck.Visible = screen == AppScreen.Login;
            loginSavedAccountsButton.Visible=screen==AppScreen.Login&&!loginFlow.CodeRequested&&deviceSessions.Accounts.Count>0;
            backButton.Visible = !entry && screen is not (AppScreen.Orders or AppScreen.OrderHistory);
            ShowProfileSections();
            if(embeddedSection!=null)embeddedSection.Visible=IsEmbeddedScreen(screen);
            backButton.BringToFront();
            ShowMenuPuck(menu);
            navigationCover?.BringToFront();
            ConfigureTabNavigation();
            // Enter на кнопке вызывает именно выбранную Tab кнопку.
            // В формах авторизации Enter в TextBox выполняет Submit.
            AcceptButton = auth ? submitButton : screen==AppScreen.RegistrationProfile?registrationContinue:screen==AppScreen.Profile?profileSave:screen==AppScreen.Account?accountSave:screen==AppScreen.SwitchAccount?switchSelected:null;
        }

        private void ConfigureTabNavigation()
        {
            // Невидимые элементы автоматически исключаются из Tab;
            // индекс активных задаётся явно для каждого интерфейса.
            if (screen == AppScreen.Entry)
            {
                entryButton.TabIndex = 0;
                registrationButton.TabIndex = 1;
                entryScheduleButton.TabIndex = 2;
            }
            else if (screen == AppScreen.Menu)
            {
                rentButton.TabIndex = 0;
                profileButton.TabIndex = 1;
                informationButton.TabIndex = 2;
                scheduleButton.TabIndex = 3;
                myOrdersButton.TabIndex = 4;
                backButton.TabIndex = 5;
            }
            else if (screen == AppScreen.Schedule)
            {
                scheduleBoard.TabIndex = 0;
                backButton.TabIndex = 1;
            }
            else if (screen == AppScreen.Information)
            {
                mapButton.TabIndex = 0;
                siteButton.TabIndex = 1;
                backButton.TabIndex = 2;
            }
            else if(IsEmbeddedScreen(screen))
            {
                if(embeddedSection!=null)embeddedSection.TabIndex=0;
                backButton.TabIndex=1;
            }
            else if(ProfileSceneDrawing.IsSection(screen))
            {
                int i=0;foreach(var control in SectionTabOrder())control.TabIndex=i++;
            }
            else
            {
                loginInput.TabIndex = 0;
                passwordInput.TabIndex = 1;
                bool registration = screen == AppScreen.Registration;
                emailInput.TabIndex = 2;
                codeInput.TabIndex = registration ? 3 : 2;
                int next = registration
                    ? (accounts.RegistrationCodeRequested ? 4 : 3)
                    : (loginFlow.CodeRequested ? 3 : 2);
                if (!registration)
                    rememberCheck.TabIndex = next++;
                submitButton.TabIndex = next++;
                if(!registration&&!loginFlow.CodeRequested)loginSavedAccountsButton.TabIndex=next++;
                backButton.TabIndex = next;
            }

            foreach (Control control in Controls)
            {
                // CapsuleInput — это контейнер. Остановка по Tab
                // требуется только на его вложенном TextBox.
                control.TabStop = control.Visible && control is not (CapsuleInput or InformationPanel)&&control!=navigationCover;
            }
        }

        // Единственный порядок клавиатурной навигации на экране.
        // Контейнеры CapsuleInput не имеют TabStop, но фокус
        // непосредственно устанавливается на вложенный TextBox.
        private Control[] CurrentTabOrder() => screen switch
        {
            AppScreen.Entry => new Control[]
                { entryButton, registrationButton, entryScheduleButton },
            AppScreen.Menu => new Control[]
                { rentButton, profileButton, informationButton, scheduleButton, myOrdersButton, backButton },
            AppScreen.Schedule => new Control[]
                { scheduleBoard, backButton },
            AppScreen.Information => new Control[]
                { mapButton, siteButton, backButton },
            AppScreen.Profile or AppScreen.Account or AppScreen.SwitchAccount or AppScreen.RegistrationProfile => SectionTabOrder(),
            AppScreen.Registration when accounts.RegistrationCodeRequested => new Control[]
                { loginInput, passwordInput, emailInput, codeInput, submitButton, backButton },
            AppScreen.Registration => new Control[]
                { loginInput, passwordInput, emailInput, submitButton, backButton },
            AppScreen.Login when loginFlow.CodeRequested => new Control[]
                { loginInput, passwordInput, codeInput, rememberCheck, submitButton, backButton },
            _ => new Control[]
                { loginInput, passwordInput, rememberCheck, submitButton,loginSavedAccountsButton, backButton }
        };

        internal bool MoveFocusByTab(bool backwards)
        {
            if (Busy || IsDisposed || Disposing || IsEmbeddedScreen(screen)) return false;
            Control[] elements = CurrentTabOrder()
                .Where(control => control.Visible && control.Enabled)
                .ToArray();
            if (elements.Length == 0) return false;

            int index = Array.FindIndex(elements, control =>
                control.Focused || control.ContainsFocus);
            // Индекс -1: к первому (Shift+Tab — к последнему).
            int start = index < 0 ? (backwards ? 0 : -1) : index;
            for (int step = 1; step <= elements.Length; step++)
            {
                int next = (start + (backwards ? -step : step) + elements.Length * 2)
                    % elements.Length;
                Control candidate = elements[next];
                if (candidate is CapsuleInput field)
                    field.FocusInput();
                else
                    candidate.Focus();
                if (candidate.ContainsFocus || candidate.Focused) return true;
            }
            return false;
        }

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if ((keyData & Keys.KeyCode) == Keys.Tab &&
                (keyData & ~(Keys.KeyCode | Keys.Shift)) == Keys.None &&
                MoveFocusByTab((keyData & Keys.Shift) != 0))
                return true;
            return base.ProcessDialogKey(keyData);
        }

        private Bitmap CaptureScreen(bool withoutSticks = false)
        {
            // Не вызываем DrawToBitmap для всей полноэкранной формы: это заставляло
            // WinForms синхронно обходить и перерисовывать все дочерние HWND.
            // Готовую сцену копируем один раз, а текст/поля снимаем небольшими плитками.
            Bitmap image = new(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
            image.SetResolution(96, 96);
            using Graphics g = Graphics.FromImage(image);
            PaintScene(g, ClientRectangle, withoutSticks);
            if(screen==AppScreen.Menu)DrawMenuPuck(g);
            // Перечисляем дочерние HWND от заднего к переднему —
            // иначе полноэкранный ScheduleBoard затрёт «НАЗАД»
            // на снимке перехода/экспорта, хотя в реальном UI он выше.
            foreach (Control control in Controls.Cast<Control>().Reverse())
            {
                if (control==menuCanvas||control==navigationCover||!control.Visible || control.Width < 1 || control.Height < 1 ||
                    !ClientRectangle.IntersectsWith(control.Bounds)) continue;
                using Bitmap tile = new(control.Width, control.Height, PixelFormat.Format32bppPArgb);
                tile.SetResolution(96, 96);
                try
                {
                    if(control is ProfileMenuButton profile)
                    {
                        using Graphics detail=Graphics.FromImage(tile);
                        profile.DrawSnapshot(detail);
                    }
                    else control.DrawToBitmap(tile, new Rectangle(Point.Empty, control.Size));
                    // DrawToBitmap does not guarantee HWND Region clipping. Composite
                    // only the actual shape, never its rectangular backing tile.
                    DrawControlSnapshot(g,tile,control.Bounds,control.Region);
                }
                catch (Exception error) when (error is ExternalException or ArgumentException or NotSupportedException)
                {
                    // Несовместимый нативный контрол не должен прерывать переход;
                    // его фоновая ткань уже есть в готовой сцене.
                    Debug.WriteLine("Control snapshot unavailable: " + error.GetType().Name);
                }
            }
            return image;
        }


        internal static void DrawControlSnapshot(Graphics graphics,Bitmap tile,Rectangle bounds,Region? shape)
        {
            GraphicsState state=graphics.Save();
            try
            {
                if(shape!=null)
                {
                    using Region clip=shape.Clone();
                    clip.Translate(bounds.X,bounds.Y);
                    graphics.SetClip(clip,CombineMode.Intersect);
                }
                graphics.DrawImage(tile,bounds,0,0,tile.Width,tile.Height,GraphicsUnit.Pixel);
            }
            finally{graphics.Restore(state);}
        }

        private void BeginTransition(Bitmap before, Bitmap after, PointF origin, bool soft = false,bool quick=false)
        {
            HideScreenControls();
            ActiveControl = null;
            loginEffects?.Pause();
            TransitionFrameRenderer? renderer=null;
            try
            {
                renderer=new TransitionFrameRenderer(ClientSize,before,after,origin,soft||quick,
                    soft&&!quick?ToPixels(new RectangleF(495,495,610,220)):null);
                int duration=quick?180:soft?TransitionDrawing.RevealMilliseconds:TransitionDrawing.DurationMilliseconds;
                var ready=renderer;
                transitionPlayback=new LoginSuccessFrames(ClientSize,duration,
                    (g,ms)=>ready.Draw(g,ms/duration),new AnimationResources(ready,before,after),"transition-playback");
                transitionRenderer=renderer;
                transitionFrom=before;transitionTo=after;
            }
            catch(Exception error)
            {
                renderer?.Dispose();before.Dispose();after.Dispose();
                Trace.WriteLine("Transition preparation: "+error.GetType().Name);
                ShowScreenControls();EnsureLoginEffects();Invalidate(true);
                return;
            }
            transitionClock.Reset();
            transitionTimer.Start();
            Invalidate(true);
        }

        private void ClearValues()
        {
            changingValues = true;
            try { loginInput.Value = passwordInput.Value = emailInput.Value = codeInput.Value = ""; }
            finally { changingValues = false; }
        }

        private async Task NavigateAsync(AppScreen target, PointF origin, Bitmap? suppliedBefore = null,bool addAccount=false,HockeyActor? switchActor=null,string? verifyChannel=null,Guid? selectedOrder=null)
        {
            if (Busy || surfaces == null || screen == target ||
                (target==AppScreen.SwitchAccount&&screen is not (AppScreen.Menu or AppScreen.Login)))
            { suppliedBefore?.Dispose(); return; }
            SceneSurfaceCache cache = surfaces;
            preparingAction = true;
            Bitmap? before = suppliedBefore;
            UserControl? pendingEmbedded=null;
            bool quick=screen==AppScreen.Menu||target is AppScreen.Orders or AppScreen.OrderHistory||screen is AppScreen.Orders or AppScreen.OrderHistory;
            try
            {
                Bitmap? next = await cache.GetAsync(new(target));
                if (next == null || cache != surfaces || IsDisposed || Disposing) return;
                if(target==AppScreen.Registration&&registrationProfile==null)
                    throw new InvalidOperationException("Сначала заполните профиль.");
                if(target!=AppScreen.Registration&&target!=AppScreen.RegistrationProfile)
                    registrationProfile=null;
                HockeyActor? sectionActor=null;
                if(target is AppScreen.Profile or AppScreen.Account)
                {
                    if(authenticatedAccountId==null||authenticatedLogin==null)throw new InvalidOperationException("Войдите в систему.");
                    string login=authenticatedLogin;
                    sectionActor=await Task.Run(()=>new HockeyRepository().Actor(login));
                    if(cache!=surfaces||IsDisposed||Disposing)return;
                    if(sectionActor.Id!=authenticatedAccountId||sectionActor.Role!=authenticatedRole)
                        throw new InvalidOperationException("Данные доступа изменились. Войдите заново.");
                }
                if(target==AppScreen.Menu&&switchActor==null)
                {
                    string? sessionLogin=authenticatedLogin;
                    var actor=await Task.Run(()=>new HockeyRepository().Actor(sessionLogin));
                    if(cache!=surfaces||IsDisposed||Disposing)return;
                    if(authenticatedAccountId.HasValue&&authenticatedAccountId!=actor.Id)
                        throw new InvalidOperationException("Учётная запись изменилась. Войдите заново.");
                    authenticatedAccountId=actor.Id;authenticatedRole=actor.Role;authenticatedLogin=actor.Login;
                }
                if(target==AppScreen.Entry&&screen==AppScreen.Menu)
                {
                    // Return to the entry screen, retaining all validated device sessions.
                    await deviceSessions.DeactivateAsync();
                    if(IsDisposed||Disposing)return;
                    if(cache!=surfaces)
                    {
                        authenticatedLogin=null;authenticatedRole=null;authenticatedAccountId=null;
                        scheduleBoard.ResetSession();ClearValues();ClearProfileSections();accounts.Reset();loginFlow.Reset();
                        screen=AppScreen.Entry;sceneCache=null;loading=true;
                        HideScreenControls();await LoadSceneAsync();return;
                    }
                }
                if(IsEmbeddedScreen(target))
                {
                    pendingEmbedded=await CreateEmbeddedSectionAsync(target,verifyChannel,selectedOrder);
                    if(cache!=surfaces||IsDisposed||Disposing)return;
                }
                if(target==AppScreen.SwitchAccount)
                {
                    await deviceSessions.RefreshAccountRolesAsync();
                    if(cache!=surfaces||IsDisposed||Disposing)return;
                }
                if(screen==AppScreen.Menu&&ProfileSceneDrawing.IsSection(target))
                    profileButton.SetExpanded(true);
                before ??= CaptureScreen();
                InstallNavigationCover(before);
                HideScreenControls();
                if(target==AppScreen.Orders&&screen!=AppScreen.OrderHistory)ordersReturnScreen=screen==AppScreen.Schedule?AppScreen.Schedule:AppScreen.Menu;
                ClearEmbeddedSection();
                if(pendingEmbedded!=null)
                {
                    embeddedSection=pendingEmbedded;pendingEmbedded=null;
                    embeddedSection.Visible=false;Controls.Add(embeddedSection);
                }
                if(switchActor!=null)ApplyActor(switchActor);
                ClearProfileSections();
                if(target==AppScreen.RegistrationProfile&&registrationProfile is { } draft)
                    RestoreRegistrationDraft(draft);
                if(sectionActor!=null)SetSectionActor(sectionActor);
                if(target==AppScreen.SwitchAccount)
                {
                    switchReturnScreen=screen==AppScreen.Menu?AppScreen.Menu:screen==AppScreen.Login?AppScreen.Login:AppScreen.Entry;
                    ReloadAccountSelector();
                    profileMessage=deviceSessions.Warning??(deviceSessions.Accounts.Count==0?"Нет сохранённых входов. Войдите в другой аккаунт.":"");
                }
                ClearValues();
                loginFlow.Reset();
                accounts.Reset();
                authStatus = "";
                if (target == AppScreen.Schedule && screen != AppScreen.Schedule)
                {
                    scheduleReturnScreen = screen==AppScreen.Orders?AppScreen.Menu:screen;
                    scheduleBoard.Login = screen is AppScreen.Menu or AppScreen.Orders ? authenticatedLogin : null;
                    scheduleBoard.BookingEnabled = scheduleBoard.Login != null && IsOrdinaryUser;
                    scheduleBoard.OpenSchedule(showHistory:screen==AppScreen.Menu&&authenticatedRole is ("manager" or "administrator"));
                    await scheduleBoard.ReloadAsync();
                    if(cache!=surfaces||IsDisposed||Disposing)return;
                    scheduleBoard.SuggestedTenant = scheduleBoard.Login ?? "";
                }
                focusInformationOnReturn = target == AppScreen.Menu && screen == AppScreen.Information;
                screen = target;
                if (target == AppScreen.Entry || (target==AppScreen.Login&&addAccount))
                {
                    authenticatedLogin=null;authenticatedRole=null;authenticatedAccountId=null;
                    scheduleBoard.ResetSession();
                }
                focusCodeAfterTransition = false;
                if (target == AppScreen.Login)
                {
                    changingValues = true;
                    try { loginInput.Value = addAccount?"":rememberedLogin; rememberCheck.Checked = !addAccount&&rememberedLogin.Length > 0; }
                    finally { changingValues = false; }
                }
                sceneCache = next;
                LayoutSceneControls();
                RefreshInputFabric();
                ShowScreenControls(forCapture: true);
                Bitmap after = CaptureScreen();
                BeginTransition(before, after, origin,quick:quick);
                before = null;
            }
            catch (OperationCanceledException) { }
            catch (Exception error)
            {
                if(cache==surfaces&&!IsDisposed&&!Disposing)
                {
                    if(ProfileSceneDrawing.IsSection(screen))SetProfileMessage(HockeyRepository.Error(error));
                    else MessageBox.Show(this,HockeyRepository.Error(error),"Переход",MessageBoxButtons.OK,MessageBoxIcon.Warning);
                    ShowScreenControls();Invalidate(true);
                }
            }
            finally
            {
                RemoveNavigationCover();
                pendingEmbedded?.Dispose();before?.Dispose();
                if (cache == surfaces) preparingAction = false;
            }
        }

        private void DropTransition()
        {
            if (transitionTimer == null) return;
            transitionTimer.Stop(); transitionClock.Reset();
            if(transitionPlayback!=null)
            {
                transitionPlayback.Dispose();transitionPlayback=null;
            }
            else
            {
                verificationReveal?.Dispose();
                transitionRenderer?.Dispose();
                transitionFrom?.Dispose();transitionTo?.Dispose();
            }
            verificationReveal=null;transitionRenderer=null;transitionFrom=transitionTo=null;
        }

        private void FinishTransition()
        {
            DropTransition();
            ShowScreenControls();
            EnsureLoginEffects();
            if (screen == AppScreen.Entry) entryButton.Focus();
            else if (screen == AppScreen.Menu) (focusInformationOnReturn ? informationButton : rentButton).Focus();
            else if (screen == AppScreen.Information) mapButton.Focus();
            else if(screen==AppScreen.RegistrationProfile)registrationFields[0].FocusInput();
            else if(screen==AppScreen.Profile)profileFields[0].FocusInput();
            else if(screen==AppScreen.Account)accountFields[0].FocusInput();
            else if(screen==AppScreen.SwitchAccount)accountSelector.Focus();
            else if(IsEmbeddedScreen(screen))embeddedSection?.SelectNextControl(null,true,true,true,true);
            else if (screen == AppScreen.Schedule) scheduleBoard.Focus();
            else if (focusCodeAfterTransition) { codeInput.FocusInput(); focusCodeAfterTransition = false; }
            else if (screen is AppScreen.Login or AppScreen.Registration) loginInput.FocusInput();
            else backButton.Focus();
            Invalidate(true);
        }

        private void ClearStatus(object? sender, EventArgs e)
        {
            if (authStatus.Length == 0) return;
            authStatus = "";
            Invalidate(ToPixels(screen == AppScreen.Login ? JerseyDrawing.LoginStatusBounds : JerseyDrawing.StatusBounds));
        }

        private async void CredentialsChanged(object? sender, EventArgs e)
        {
            if (changingValues) return;
            ClearStatus(sender, e);
            if (surfaces == null || Busy || screen is not (AppScreen.Login or AppScreen.Registration)) return;
            bool registration = screen == AppScreen.Registration;
            if (registration ? !accounts.RegistrationCodeRequested : !loginFlow.CodeRequested) return;

            // Изменение логина/пароля/почты инвалидирует ранее
            // высланный код. Код нельзя использовать для других данных.
            accounts.Reset();
            loginFlow.Reset();
            changingValues = true;
            try { codeInput.Value = ""; } finally { changingValues = false; }

            SceneSurfaceCache cache = surfaces;
            try
            {
                Bitmap? image = await cache.GetAsync(new(screen));
                if (image == null || cache != surfaces || IsDisposed || Disposing) return;
                sceneCache = image;
                LayoutSceneControls();
                RefreshInputFabric();
                ShowScreenControls();
                authStatus = "Данные изменены. Запросите код повторно.";
                Invalidate(true);
            }
            catch (OperationCanceledException) { }
            catch (Exception error)
            {
                Debug.WriteLine("Updating verification form: " + error.GetType().Name);
                authStatus = "Не удалось обновить форму.";
                Invalidate(true);
            }
        }

        private async Task SaveVerifiedDeviceLoginAsync(HockeyActor actor)
        {
            // Complete the encrypted disk write before starting the success
            // animation, independently of the "remember login" checkbox.
            await deviceSessions.RememberVerifiedAsync(actor);
            if(!IsDisposed&&!Disposing&&deviceSessions.Warning is string warning)
                MessageBox.Show(this,warning,"Сохранение входа",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }

        private async Task SubmitAuthAsync()
        {
            if (Busy || surfaces == null || screen is not (AppScreen.Login or AppScreen.Registration)) return;
            bool registration = screen == AppScreen.Registration;
            var issue = AuthInputRules.Validate(registration,
                loginInput.Value, passwordInput.Value, emailInput.Value);
            if (issue.Field >= 0)
            {
                authStatus = issue.Message;
                new[] { loginInput, passwordInput, emailInput }[issue.Field].FocusInput();
                Invalidate(true);
                return;
            }

            SceneSurfaceCache cache = surfaces;
            bool registrationStored = false;
            successActor=null;
            preparingAction = true;
            try
            {
                if (registration)
                {
                    if (!accounts.RegistrationCodeRequested)
                    {
                        // Registration verifies the phone by SMS; login continues to use email.
                        Bitmap? next = await cache.GetAsync(new(AppScreen.Registration, true));
                        Bitmap? cleanSurface = await cache.GetAsync(new(AppScreen.Registration, true, true));
                        if (next == null || cleanSurface == null || cache != surfaces || IsDisposed || Disposing) return;
                        authStatus = "Отправляем SMS-код…";
                        Invalidate(true);
                        await accounts.RequestRegistrationAsync(
                            loginInput.Value.Trim(), passwordInput.Value, emailInput.Value.Trim(),
                            registrationProfile ?? throw new InvalidOperationException("Сначала заполните профиль. Вернитесь к началу регистрации."));
                        authStatus = LocalDemoVerification ? "ДЕМО: введите любой непустой код." : "SMS-код отправлен на телефон.";
                        BeginVerificationReveal(next, cleanSurface, registration: true);
                    }
                    else if (string.IsNullOrWhiteSpace(codeInput.Value))
                    {
                        authStatus = LocalDemoVerification ? "ДЕМО: введите любой непустой код." : "Введите код из SMS.";
                        codeInput.FocusInput();
                        Invalidate(true);
                    }
                    else
                    {
                        // Точно такая же завершающая анимация, что и
                        // при входе: рассеивание четырёх полей, снег,
                        // фамилия на майке и переход сразу в Menu.
                        // Изображения готовим ДО записи в PostgreSQL, чтобы
                        // после успешного INSERT не зависеть от рендера.
                        Bitmap? cleanSurface = await cache.GetAsync(
                            new(AppScreen.Registration, true, true));
                        await cache.GetAsync(new(AppScreen.Menu));
                        if (cleanSurface == null || cache != surfaces || IsDisposed || Disposing) return;
                        string verifiedLogin=await accounts.CompleteRegistrationAsync(codeInput.Value.Trim());
                        registrationStored = true;
                        registrationProfile = null;
                        var actor=await Task.Run(()=>new HockeyRepository().Actor(verifiedLogin));
                        if(cache!=surfaces||IsDisposed||Disposing)return;
                        successActor=actor;
                        await SaveVerifiedDeviceLoginAsync(actor);
                        if(cache!=surfaces||IsDisposed||Disposing)return;
                        await StartSuccessAnimation(cleanSurface, registration: true);
                    }
                }
                else if (!loginFlow.CodeRequested)
                {
                    Bitmap? next = await cache.GetAsync(new(AppScreen.Login, true));
                    Bitmap? cleanSurface = await cache.GetAsync(new(AppScreen.Login, true, true));
                    if (next == null || cleanSurface == null || cache != surfaces || IsDisposed || Disposing) return;
                    authStatus = "Проверяем логин и пароль…";
                    Invalidate(true);
                    await accounts.RequestLoginAsync(loginInput.Value.Trim(), passwordInput.Value);
                    loginFlow.RequestCode();
                    authStatus = LocalDemoVerification ? "ДЕМО: введите любой непустой код." : "Код отправлен на электронную почту.";
                    BeginVerificationReveal(next, cleanSurface, registration: false);
                }
                else if (string.IsNullOrWhiteSpace(codeInput.Value))
                {
                    authStatus = LocalDemoVerification ? "ДЕМО: введите любой непустой код." : "Введите код подтверждения из письма.";
                    codeInput.FocusInput();
                    Invalidate(true);
                }
                else
                {
                    Bitmap? cleanSurface = await cache.GetAsync(new(AppScreen.Login, true, true));
                    await cache.GetAsync(new(AppScreen.Menu));
                    if (cleanSurface == null || cache != surfaces || IsDisposed || Disposing) return;
                    string verifiedCode=codeInput.Value.Trim();
                    string verifiedLogin=accounts.CompleteLogin(verifiedCode);
                    string? verifiedEmail=accounts.LastVerifiedEmail;
                    // Только после проверки пароля и кода разрешаем заполнять служебный профиль.
                    try
                    {
                        var actor=await Task.Run(()=>new HockeyRepository().Actor(verifiedLogin));
                        if(cache!=surfaces||IsDisposed||Disposing)return;
                        if ((actor.Role is "manager" or "administrator") &&
                            (string.IsNullOrWhiteSpace(actor.Last) || string.IsNullOrWhiteSpace(actor.First)))
                        {
                            using var profile = new UserProfileForm(actor.Login, actor.Role, required: true, initialActor: actor);
                            if (await ShowInternalFormAsync(profile) != DialogResult.OK)
                                throw new InvalidOperationException("Для входа заполните служебный профиль. Запросите код заново.");
                            actor = await Task.Run(()=>new HockeyRepository().Actor(verifiedLogin));
                        }
                        if(cache!=surfaces||IsDisposed||Disposing)return;
                        if(!loginFlow.TryConfirm(verifiedCode))return;
                        successActor=actor;
                    }
                    catch (Exception error)
                    {
                        throw new InvalidOperationException(HockeyRepository.Error(error), error);
                    }
                    await SaveVerifiedDeviceLoginAsync(successActor!);
                    if(verifiedEmail!=null&&deviceSessions.HasSavedSession(successActor!.Id))
                    {
                        try{await deviceSessions.MarkContactVerifiedAsync(successActor.Id,"email",verifiedEmail);}
                        catch(Exception error){if(!IsDisposed&&!Disposing)MessageBox.Show(this,HockeyRepository.Error(error),"Подтверждение почты",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
                    }
                    if(cache!=surfaces||IsDisposed||Disposing)return;
                    await StartSuccessAnimation(cleanSurface, registration: false);
                }
            }
            catch (OperationCanceledException) { }
            catch (InvalidOperationException error)
            {
                authStatus = HockeyRepository.Error(error);
                bool expiredOrLocked = registration
                    ? !accounts.RegistrationCodeRequested
                    : loginFlow.CodeRequested && !accounts.LoginCodeRequested;
                if (expiredOrLocked)
                {
                    // Истёкший или заблокированный код не должен оставлять
                    // форму в состоянии, где новый запрос невозможен.
                    if (!registration) loginFlow.Reset();
                    try
                    {
                        Bitmap? initial = await cache.GetAsync(new(screen));
                        if (initial != null && cache == surfaces && !IsDisposed && !Disposing)
                        {
                            sceneCache = initial;
                            changingValues = true;
                            try { codeInput.Value = ""; }
                            finally { changingValues = false; }
                            LayoutSceneControls();
                            RefreshInputFabric();
                        }
                    }
                    catch (Exception restoreError)
                    {
                        Debug.WriteLine("Verification layout reset failed: " +
                            restoreError.GetType().Name);
                    }
                }
                ShowScreenControls();
                Invalidate(true);
            }
            catch (Exception error)
            {
                Debug.WriteLine("Account operation failed: " + error.GetType().Name);
                authStatus = registrationStored
                    ? "Учётная запись создана. Открываем меню без анимации."
                    : HockeyRepository.Error(error);
                ShowScreenControls();
                Invalidate(true);
            }
            finally
            {
                if (cache == surfaces) preparingAction = false;
            }

            // Если рендер анимации недоступен, регистрация уже
            // завершилась в PostgreSQL: не требуем зарегистрироваться снова.
            if (registrationStored && loginSuccess == null &&
                cache == surfaces && !IsDisposed && !Disposing)
            {
                if(successActor!=null)
                {
                    ApplyActor(successActor);successActor=null;
                    await NavigateAsync(AppScreen.Menu,Center(submitButton));
                }
            }
        }

        private async Task StartSuccessAnimation(Bitmap cleanSurface, bool registration)
        {
            successLogin=successActor?.Login??throw new InvalidOperationException("Подтверждённая учётная запись отсутствует.");
            successRemember=!registration&&rememberCheck.Checked;
            var cache=surfaces;
            Bitmap? before=null,clean=null;
            var cancellation=new CancellationTokenSource();
            successPreparation=cancellation;
            successPreparing=true;successFromRegistration=registration;
            try
            {
                before=CaptureScreen();
                clean=cleanSurface.Clone(new Rectangle(Point.Empty,cleanSurface.Size),PixelFormat.Format32bppPArgb);
                using(Graphics graphics=Graphics.FromImage(clean))
                {
                    StickFeedbackDrawing.Draw(graphics,ClientSize);
                    DrawTitleGlow(graphics,ClientRectangle);
                }
                Size size=ClientSize;
                string name=successLogin;
                // Keep the existing screen visible until the first frame is ready.
                // No full animation preparation and no temporary loading inscription.
                var shared=loginEffects;
                // Do not compete for CPU/GDI resources with the visible animation.
                shared?.Pause();
                // Владение снимками передаётся только рабочей задаче.
                Bitmap initial=before,background=clean;
                before=clean=null;
                var ready=await Task.Run(()=>
                {
                    LoginSuccessDrawing? drawing=null;
                    try
                    {
                        cancellation.Token.ThrowIfCancellationRequested();
                        drawing=new LoginSuccessDrawing(size,initial,background,name,registration);
                        drawing.SharedEffects=shared;
                        var result=new LoginSuccessFrames(drawing,size);
                        drawing=null; // ownership transferred to the streaming player
                        return result;
                    }
                    catch
                    {
                        if(drawing!=null)drawing.Dispose();
                        else{initial.Dispose();background.Dispose();}
                        throw;
                    }
                });
                if(cache!=surfaces||IsDisposed||Disposing||cancellation.IsCancellationRequested)
                {ready.Dispose();return;}
                successPreparing=false;
                loginSuccess=ready;
                successFromRegistration=registration;
                HideScreenControls();
                ActiveControl=null;
                successClock.Reset();
                successTimer.Start();
                Invalidate(true);
            }
            catch(Exception error)
            {
                if(cache!=surfaces||IsDisposed||Disposing||cancellation.IsCancellationRequested)return;
                // Пароль/код уже подтверждены. Сбой рендера не отменяет вход.
                Trace.WriteLine("Login preparation: "+error.GetType().Name);
                try
                {
                    string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LP_PopovD_App","diagnostics");
                    string json=System.Text.Json.JsonSerializer.Serialize(new{version="live-layers-v3",completed=false,phase="preparation",error=error.GetType().Name});
                    _=Task.Run(()=>{try{Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"login-playback.json"),json);}catch(IOException){}catch(UnauthorizedAccessException){}});
                }
                catch(Exception diagnosticError){Trace.WriteLine(diagnosticError.GetType().Name);}
                successPreparing=false;
                if(successActor==null)throw new InvalidOperationException("Подтверждённая учётная запись отсутствует.");
                ApplyActor(successActor);successActor=null;
                if(!registration)
                {
                    rememberedLogin=successRemember?successLogin:"";
                    _=preferences.SaveAsync(successLogin,successRemember);
                }
                successFromRegistration=false;
                preparingAction=false;
                await NavigateAsync(AppScreen.Menu,Center(submitButton));
            }
            finally
            {
                before?.Dispose();clean?.Dispose();
                if(ReferenceEquals(successPreparation,cancellation))successPreparation=null;
                cancellation.Dispose();
            }
        }

        private void CompleteLoginAnimation()
        {
            if (loginSuccess == null) return;
            if(!loginSuccess.Finished){loginSuccess.Request(LoginSuccessDrawing.DurationMilliseconds);return;}
            successTimer.Stop(); successClock.Reset();
            Bitmap? final = null;
            try { final = loginSuccess.Snapshot(); }
            catch (Exception error)
            {
                // Не блокируем аутентифицированного пользователя из-за
                // сбоя только графического рендера последнего кадра.
                Debug.WriteLine("Success animation rendering failed: " + error.GetType().Name);
            }
            finally { loginSuccess.Dispose(); loginSuccess = null; }

            // После сохранения регистрации аккаунт уже создан: считать
            // пользователя вошедшим, не спрашивая пароль второй раз.
            if(successActor==null){final?.Dispose();return;}
            ApplyActor(successActor);successActor=null;
            if (!successFromRegistration)
            {
                rememberedLogin = successRemember ? successLogin : "";
                _ = preferences.SaveAsync(successLogin, successRemember);
            }
            successFromRegistration = false;
            PointF origin = Center(submitButton);
            _ = NavigateAsync(AppScreen.Menu, origin, suppliedBefore: final);
        }

        private void CancelLoginAnimation()
        {
            if (successTimer == null) return;
            successTimer.Stop(); successClock.Reset();
            successPreparation?.Cancel();
            loginSuccess?.Dispose(); loginSuccess = null;
            loginEffects?.Resume();
            successPreparing=false;
            successFromRegistration = false;
            loginFlow.CancelAnimation();
        }

        private void SetFullScreen(bool enabled)
        {
            SuspendLayout();
            if (enabled)
            {
                windowedBounds = Bounds;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                Bounds = Screen.FromControl(this).Bounds;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = FormWindowState.Normal;
                Bounds = windowedBounds;
            }
            isFullScreen = enabled;
            ResumeLayout(true);
            LayoutSceneControls();
            Invalidate(true);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (activeInternalForm != null) { activeInternalForm.Close(); e.Handled = e.SuppressKeyPress = true; return; }
                if (preparingAction) { e.Handled = e.SuppressKeyPress = true; return; }
                if (screen==AppScreen.Menu&&profileButton.CollapseFromEscape())
                {e.Handled=e.SuppressKeyPress=true;return;}
                if (stickAnimation.Active) { CancelButtonAnimation(); ShowScreenControls(); Invalidate(true); }
                else if (loginSuccess != null)
                {
                    // Регистрация уже записана в PostgreSQL: Esc ускоряет
                    // завершение анимации, но не отменяет автоматический вход.
                    CompleteLoginAnimation();
                }
                else if (transitionFrom != null || verificationReveal != null) FinishTransition();
                else if (screen != AppScreen.Entry)
                    _ = NavigateAsync(BackTarget, Center(backButton));
                else Close();
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F11)
            {
                SetFullScreen(!isFullScreen);
                e.Handled = e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F12)
            {
                ExportCurrentScreen();
                e.Handled = e.SuppressKeyPress = true;
            }
            base.OnKeyDown(e);
        }

        private async void ExportCurrentScreen()
        {
            if (exporting || Busy) return;
            AppScreen exportScreen = screen;
            if(ProfileSceneDrawing.IsSection(exportScreen)||IsEmbeddedScreen(exportScreen))
            {
                // Do not export personal data with the artwork shortcut.
                return;
            }
            if (exportScreen is AppScreen.Schedule or AppScreen.Information)
            {
                string fileName = exportScreen == AppScreen.Schedule ? "Расписание_занятий" : "Информация_о_центре";
                using SaveFileDialog screenshot = new()
                {
                    Title = "Сохранить экран в PNG (размер текущего окна)",
                    Filter = "PNG без потерь (*.png)|*.png",
                    FileName = fileName + ".png",
                    DefaultExt = "png",
                    AddExtension = true,
                    OverwritePrompt = true
                };
                if (screenshot.ShowDialog(this) != DialogResult.OK) return;
                exporting = true;
                try
                {
                    using Bitmap snapshot = CaptureScreen();
                    snapshot.Save(screenshot.FileName, ImageFormat.Png);
                }
                catch (Exception error)
                {
                    MessageBox.Show(this, error.Message, "Не удалось сохранить экран",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally { exporting = false; }
                return;
            }
            using SaveFileDialog dialog = new()
            {
                Title = "Сохранить экран в 32K — 30720 × 17280",
                Filter = "PNG без потерь (*.png)|*.png",
                FileName = $"{exportScreen}_32K.png",
                DefaultExt = "png",
                AddExtension = true,
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            exporting = true;
            string oldTitle = Text;
            Text = "ТЕРРИТОРИЯ ХОККЕЯ — сохранение 32K…";
            try
            {
                // Отдельный процесс сохраняет отзывчивость окна и не делит GDI-кэши с UI.
                string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Не найден путь приложения.");
                ProcessStartInfo start = new(executable)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true
                };
                if (string.Equals(Path.GetFileNameWithoutExtension(executable), "dotnet", StringComparison.OrdinalIgnoreCase))
                    start.ArgumentList.Add(typeof(Program).Assembly.Location);
                start.ArgumentList.Add(SceneExport.Argument(exportScreen));
                start.ArgumentList.Add(dialog.FileName);
                start.ArgumentList.Add(SceneExport.Width32K.ToString(System.Globalization.CultureInfo.InvariantCulture));
                using Process renderer = Process.Start(start) ?? throw new InvalidOperationException("Не удалось запустить экспорт.");
                Task<string> errors = renderer.StandardError.ReadToEndAsync();
                await renderer.WaitForExitAsync();
                string details = await errors;
                if (renderer.ExitCode != 0)
                    throw new InvalidOperationException(string.IsNullOrWhiteSpace(details) ? "Процесс отрисовки завершился с ошибкой." : details.Trim());
                if (!IsDisposed && !Disposing)
                    MessageBox.Show(this, $"Сохранено: 30720 × 17280 пикселей.\n{dialog.FileName}",
                        "Экспорт 32K", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error)
            {
                if (!IsDisposed && !Disposing)
                    MessageBox.Show(this, error.Message, "Не удалось сохранить 32K", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                exporting = false;
                if (!IsDisposed && !Disposing) Text = oldTitle;
            }
        }


        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel) return;
            sessionWatch.Stop();
            transitionTimer.Stop();StopStickPulse();successTimer.Stop();
            DropTransition();CancelLoginAnimation();
            loginEffects?.Dispose();loginEffects=null;
            surfaces?.Dispose(); surfaces = null;
            stickAnimation.Cancel();
        }
    }
}
