using LP_PopovD_App;

int checks = 0;
checks += BookingChecks.Run();
void Check(bool value, string message)
{
    if (!value) throw new InvalidOperationException(message);
    checks++;
}

LoginFlowState login = new();
Check(!login.TryConfirm("123"), "Нельзя подтвердить код до запроса.");
Check(AuthInputRules.Validate(false, " ", "secret", "").Field == 0, "Нужен непустой логин.");
Check(AuthInputRules.Validate(false, "Player", "\t", "").Field == 1, "Нужен непустой пароль.");
Check(AuthInputRules.Validate(false, "Игрок", "secret", "").Field == -1, "Вход не требует отдельного поля email.");
Check(AuthInputRules.Validate(true, "Player", "secret", "invalid").Field == 2, "Проверка email регистрации сохранена.");
login.RequestCode();
foreach (string code in new[] { "", " ", "\t\r\n" })
    Check(!login.TryConfirm(code) && !login.Animating, "Пустой код не запускает вход.");
Check(login.TryConfirm("любой текст ✦") && login.Animating, "Демонстрация принимает любой непустой код.");
Check(!login.TryConfirm("again"), "Повторное подтверждение заблокировано.");
login.CancelAnimation();
Check(login.CodeRequested && !login.Animating, "Отмена оставляет возможность повторить подтверждение.");
Check(login.TryConfirm("retry"), "После отмены можно повторить вход.");
login.Reset();
Check(!login.CodeRequested && !login.TryConfirm("old"), "Смена данных/экрана отменяет прежний запрос кода.");

// 08:00–21:00 — рабочий интервал ледовой арены. Каждая тренировка
// занимает 60 минут, 10 минут подготовки находятся только между слотами.
IReadOnlyList<TrainingSlot> slots = TrainingSchedule.Slots;
Check(slots.Count == 11, "Рабочий день содержит 11 полных часовых сеансов.");
Check(slots[0].Start == new TimeOnly(8, 0) &&
    slots[0].End == new TimeOnly(9, 0), "Первое занятие 08:00–09:00.");
Check(slots[^1].Start == new TimeOnly(19, 40) &&
    slots[^1].End == new TimeOnly(20, 40), "Последний час заканчивается до 21:00.");
Check(slots.All(slot => (slot.End - slot.Start).TotalMinutes == 60),
    "Каждый сеанс длится ровно 60 минут.");
for (int i = 1; i < slots.Count; i++)
    Check((slots[i].Start - slots[i - 1].End).TotalMinutes == 10,
        "Между сеансами ровно 10 минут без отдельного слота.");
Check(slots.All(slot => slot.End <= TrainingSchedule.Closing),
    "Расписание не выходит за время закрытия.");
Check(TrainingSchedule.MondayOf(new DateTime(2026, 11, 1)) ==
    new DateTime(2026, 10, 26), "Неделя начинается с понедельника.");

// Wednesday remains visible in full; only previous calendar days disappear.
DateTime wednesday=new(2026,12,2,12,48,0);
DateTime week=TrainingSchedule.MondayOf(wednesday);
Check(TrainingSchedule.VisibleDays(week,wednesday,false).SequenceEqual(new[]{2,3,4,5,6}),"Клиент видит только дни с будущими сеансами.");
Check(!TrainingSchedule.IsFuture(wednesday,0,wednesday)&&TrainingSchedule.IsFuture(wednesday,5,wednesday),"Прошлые и будущие сеансы различаются по началу.");
Check(TrainingSchedule.Status(wednesday,0,wednesday,true)=="ПРОШЛО","Завершённая бронь не обозначается как занято.");
Check(TrainingSchedule.Status(wednesday,5,wednesday,true)=="БРОНЬ","Будущая бронь.");
Check(TrainingSchedule.Status(wednesday,5,wednesday,false)=="СВОБОДНО","Будущий свободный сеанс.");
Check(TrainingSchedule.VisibleDays(week,wednesday,true).Length==7,"История сотрудников сохраняется.");
DateTime sunday=new(2026,12,6,20,45,0);
Check(TrainingSchedule.FirstFutureWeek(sunday)==week,"Воскресенье остаётся до конца календарного дня.");
Check(TrainingSchedule.VisibleDays(week,sunday,false).SequenceEqual(new[]{6}),"Воскресенье отображается даже после последнего сеанса.");
Check(TrainingSchedule.VisibleDays(week,sunday.AddDays(1),false).Length==0,"Прошедшая неделя скрыта после полуночи.");
DateTime sundayMorning=new(2026,12,6,9,10,0);
Check(TrainingSchedule.VisibleSlots(week,sundayMorning,false).SequenceEqual(Enumerable.Range(0,11)),"Сегодня отображаются все 11 сеансов.");
Check(TrainingSchedule.IsVisible(wednesday,wednesday,false)&&!TrainingSchedule.IsVisible(wednesday.AddDays(-1),wednesday,false),"Текущий день виден, вчерашний скрыт.");
Check(TrainingSchedule.Status(wednesday,0,new DateTime(2026,12,2,8,30,0),true)=="ИДЁТ","Текущий сеанс отличается от завершённого.");
StickAnimationState sticks = new();
int actions = 0;
Check(sticks.TryBegin(() => actions++), "Клюшки запускаются.");
Check(!sticks.TryBegin(() => actions += 100), "Двойной клик не подменяет действие.");
Check(!sticks.TryFinish(5000, out _), "Действие ждёт первого нарисованного кадра.");
Check(sticks.Progress(5000) == 0, "Долгая подготовка не съедает начало анимации.");
Check(!sticks.TryFinish(5000 + StickAnimationState.DurationMilliseconds - 1, out _), "Раннего перехода нет.");
Check(sticks.TryFinish(5000 + StickAnimationState.DurationMilliseconds, out Action? action), "Полный оборот завершён.");
action?.Invoke();
Check(actions == 1 && !sticks.Active && !sticks.TryFinish(9999, out _), "Действие выполняется ровно один раз.");
sticks.TryBegin(() => actions++);
sticks.Progress(10000);
sticks.Cancel();
Check(!sticks.TryFinish(20000, out _) && actions == 1, "Esc отменяет ожидающий переход.");

string folder = Path.Combine(Path.GetTempPath(), "hockey-state-checks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(folder);
try
{
    string path = Path.Combine(folder, "login.json");
    RememberedLoginStore store = new(path);
    Check(store.Load() == "", "Отсутствующие настройки допустимы.");
    Check(await store.SaveAsync("Игрок_42", true), "Логин сохраняется.");
    Check(new RememberedLoginStore(path).Load() == "Игрок_42", "Логин восстанавливается после нового запуска.");
    using (var data = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path)))
    {
        Check(data.RootElement.EnumerateObject().Count() == 2, "В настройках только Login и Remember.");
        Check(data.RootElement.GetProperty("Remember").GetBoolean(), "Флажок сохранён.");
    }
    Check(await store.SaveAsync("ignored", false) && !File.Exists(path), "Снятый флажок удаляет сохранённый логин.");
    Task<bool> remember = store.SaveAsync("Player", true);
    Task<bool> forget = store.SaveAsync("", false);
    await Task.WhenAll(remember, forget);
    Check(!File.Exists(path), "Быстрое снятие флажка побеждает незавершённую запись.");
    File.WriteAllText(path, "broken json");
    Check(store.Load() == "", "Повреждённый файл не мешает запуску.");
    File.WriteAllText(path, new string('x', 4097));
    Check(store.Load() == "", "Слишком большой файл настроек отклоняется.");
    Directory.CreateDirectory(Path.Combine(folder, "blocked"));
    Check(!await new RememberedLoginStore(Path.Combine(folder, "blocked")).SaveAsync("Player", true),
        "Ошибка записи не прерывает вход.");
}
finally { Directory.Delete(folder, recursive: true); }

Console.WriteLine($"Passed: {checks} behavior checks.");
