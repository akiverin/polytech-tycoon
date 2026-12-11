using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

internal enum GoalBranch { Teaching, Services, Grounds, League }

internal sealed class CampusGoal
{
    internal readonly string Id, Title, Hint, After;
    internal readonly GoalBranch Branch;
    internal readonly int Target, Reward;
    internal readonly Func<AcademicState,long> Count;

    internal CampusGoal(GoalBranch branch,string id,string title,string hint,int target,int reward,
        Func<AcademicState,long> count,string after=null)
    {
        Branch=branch;Id=id;Title=title;Hint=hint;Target=target;Reward=reward;Count=count;After=after;
    }
}

internal sealed partial class AcademicState
{
    public int claimedTasks, largestRoomOpening, largestRoomUpgrade;
    public int bestLessonAttendance, dessertsServed, bestDailyIncomeStreams;
    public List<string> redeemedGoals=new();
    static readonly string[] OldGrantOrder={"room-1301","first-bell","six-seats","food-sales","room-1302","second-group","clean-sweep","studio"};
    const GoalBranch Teaching=GoalBranch.Teaching, Services=GoalBranch.Services, Grounds=GoalBranch.Grounds, League=GoalBranch.League;

    internal static readonly CampusGoal[] Goals={
        new(Teaching,"room-1301","Первая аудитория","Откройте 1301 на третьем этаже первого корпуса.",1,40000,s=>s.Get(FirstRoom)!=null?1:0),
        new(Teaching,"first-bell","Первый звонок","Пока идёт первая пара, можно открыть санузел или улучшить 1301.",1,60000,s=>s.lessons,"room-1301"),
        new(Teaching,"six-seats","Места для группы","Увеличьте вместимость 1301 до шести мест.",6,65000,s=>s.Get(FirstRoom)?.Seats??0,"room-1301"),
        new(Teaching,"room-1302","Вторая аудитория","Откройте 1302 на третьем этаже.",1,65000,s=>s.Get(SecondRoom)!=null?1:0,"first-bell"),
        new(Teaching,"second-group","Два потока","После открытия второй аудитории преподаватель назначится автоматически. Дождитесь оплаты параллельных пар.",1,115000,s=>s.timetableLastIncome>0?1:0,"room-1302"),
        new(Teaching,"course","Курс для преподавателя","Повышайте квалификацию педагогов в ректорате.",1,65000,s=>s.staff.Exists(t=>t.grade>=1)?1:0,"first-bell"),
        new(Teaching,"classes-24","Учебный ритм","Проведите 24 пары. Два преподавателя могут работать параллельно.",24,180000,s=>s.lessons,"second-group"),
        new(Teaching,"studio","Профильная мастерская","Изучите навык «Профильные мастерские» и откройте одну из них во втором корпусе.",1,140000,s=>s.CountRooms(r=>CampusStudios.For(r.id)!=null),"second-group"),
        new(Teaching,"labs","Оснащённые аудитории","Доведите оборудование трёх комнат до уровня 2 или 3.",3,240000,s=>s.CountRooms(r=>r.kind=="class" && r.equipment>=1),"course"),
        new(Teaching,"classes-65","Университетский размах","Проведите 65 пар и выведите факультеты на устойчивую нагрузку.",65,360000,s=>s.lessons,"classes-24"),
        new(Teaching,"lecture-hall","Лекция на шестнадцать","Откройте лекторий на 16 мест или конференц-зал.",1,480000,s=>s.CountRooms(r=>r.lectureHall),"labs"),
        new(Teaching,"room-block-opening","Освоить крыло","Во втором корпусе нажмите «Рядом» и откройте две аудитории одной покупкой.",2,330000,s=>s.largestRoomOpening,"studio"),
        new(Teaching,"room-block-equipment","Согласованное обновление","В разделе «Рядом» улучшите три соседние аудитории одной покупкой.",3,270000,s=>s.largestRoomUpgrade,"room-block-opening"),
        new(Teaching,"course-panel","Школа молодых преподавателей","Повысьте квалификацию трёх преподавателей.",3,380000,s=>s.TrainedFaculty,"course"),

        new(Teaching,"full-seminar","Вся группа в сборе","Расширьте аудиторию и проведите пару хотя бы для восьми студентов.",8,105000,s=>s.bestLessonAttendance,"six-seats"),
        new(Teaching,"full-auditorium","Лекция с аншлагом","Проведите одну пару для 16 студентов в лектории. Следите за утренним транспортом.",16,310000,s=>s.bestLessonAttendance,"lecture-hall"),
        new(Teaching,"print-run","От макета до тиража","Откройте макетную 1307 и типографию 1207 во втором корпусе.",2,190000,
            s=>(s.Get(CampusStudios.ModelRoom)!=null?1:0)+(s.Get("2-2-1207")!=null?1:0),"studio"),
        new(Teaching,"film-crew","Звук, камера, мотор","Улучшите оснащение студии звука 1313 и откройте кинопавильон 1407.",2,290000,
            s=>((s.Get(CampusStudios.SoundRoom)?.equipment??0)>=1?1:0)+(s.Get("2-4-1407")!=null?1:0),"studio"),
        new(Teaching,"department-chair","Своя кафедра","Откройте восемь аудиторий и повысьте уровень любой кафедры в ректорате.",1,185000,
            s=>s.departments?.Exists(d=>d.grade>0)==true?1:0,"second-group"),

        new(Services,"food-sales","Обед на перемене","Изучите навык «Столовая», откройте кухню и продайте четыре обеда.",4,95000,s=>s.Get("1-3-service")?.served??0,"first-bell"),
        new(Services,"restroom","Забота о студентах","Откройте первый санузел на любом доступном этаже.",1,40000,s=>s.CountRooms(r=>r.kind=="wc"),"room-1301"),
        new(Services,"clean-sweep","Чистый этаж","Изучите навык «Служба уборки», наймите сотрудника и дождитесь уборки трёх предметов.",3,55000,s=>s.SweptLitter,"first-bell"),
        new(Services,"lounge","Место для передышки","Улучшите любую зону отдыха в коридоре.",1,75000,s=>s.corridors?.Exists(c=>c.tier>0)==true?1:0,"room-1301"),
        new(Services,"food-menu","Меню поинтереснее","Изучите навык «Меню столовой» и добавьте комплексный обед.",1,140000,s=>s.Get("1-3-service")?.menu??0,"food-sales"),
        new(Services,"food-30","Тридцать обедов","Продайте 30 порций. Большая перемена начинается в 13:50.",30,170000,s=>s.Get("1-3-service")?.served??0,"food-sales"),
        new(Services,"two-restrooms","Удобный кампус","Откройте два санузла на доступных этажах.",2,95000,s=>s.CountRooms(r=>r.kind=="wc"),"restroom"),
        new(Services,"crew-training","Опытная смена","Повысьте квалификацию хотя бы одного сотрудника службы уборки.",1,65000,s=>s.cleaners?.Exists(c=>c.grade>=1)==true?1:0,"clean-sweep"),
        new(Services,"study-lounge","Столы для проекта","Доведите коворкинг на любом этаже до 10 мест.",10,250000,s=>s.BestLoungeCapacity,"lounge"),
        new(Services,"two-campus-lounges","Учёба в обоих корпусах","Обновите коворкинг в каждом из двух корпусов.",2,330000,s=>s.BuildingsWithLounges,"study-lounge"),
        new(Services,"watch-team","Дежурная смена","Изучите навык «Служба охраны» и наймите двух охранников.",2,150000,s=>s.Guards,"room-1301"),
        new(Services,"safe-campus","Открытые ворота","Изучите навык «Охрана въезда» и постройте ограду в оснащении охраны.",1,920000,s=>s.HasSecurity(SecurityUpgrade.Perimeter)?1:0,"watch-team"),
        new(Services,"lunch-service","Обед без толпы","Доведите скорость раздачи до максимума в карточке столовой.",2,225000,s=>s.Get("1-3-service")?.service??0,"food-menu"),

        new(Services,"stipend-first","Первая ведомость","Выберите стипендию в «Бухгалтерии» и проведите первую реальную выплату.",1,36000,s=>s.scholarshipPaidMonths,"first-bell"),
        new(Services,"stipend-steady","Стабильная поддержка","Выплачивайте стипендии три расчётных месяца подряд.",3,92000,s=>s.scholarshipBestStreak,"stipend-first"),
        new(Services,"stipend-reach","Стипендия для потока","Включите в одну оплачиваемую ведомость не менее 24 студентов.",24,145000,s=>s.scholarshipWidestPayment,"stipend-first"),
        new(Services,"stipend-refund","Годовая сверка","Получите первое годовое возмещение подтверждённых стипендий.",1,168000,s=>s.scholarshipReimbursedYears,"stipend-steady"),

        new(Services,"coat-check","С пальто на пару","Откройте гардероб в вестибюле первого корпуса.",1,55000,s=>s.Get(CloakroomId)!=null?1:0,"room-1301"),
        new(Services,"first-aid","У врача есть смена","Изучите навык «Медпункт» и наймите фельдшера.",1,70000,s=>s.ClinicOnDuty?1:0,"room-1301"),
        new(Services,"diagnostics","Кабинет диагностики","Оснастите медпункт шкафом первой помощи и диагностической стойкой.",2,185000,s=>s.clinicEquipment,"first-aid"),
        new(Services,"dessert-counter","Сегодня с десертом","Добавьте десерт в меню. Продайте восемь таких обедов на переменах.",8,165000,s=>s.dessertsServed,"food-menu"),
        new(Services,"gatehouse","Ключи от кампуса","После постройки ограды оборудуйте пост охраны на въезде.",1,190000,
            s=>s.HasSecurity(SecurityUpgrade.Checkpoint)?1:0,"safe-campus"),

        new(Grounds,"arrive","Доброе утро, кампус","Дождитесь первых студентов у входа в университет.",1,35000,s=>s.commuteArrivals),
        new(Grounds,"return","До завтра","Понаблюдайте, как вечером студенты отправляются домой.",1,45000,s=>s.commuteDepartures),
        new(Grounds,"transport-stops","Дорога к кампусу","Изучите навык «Остановки» и откройте их в разделе «Транспорт».",1,170000,s=>s.TransitStage,"arrive"),
        new(Grounds,"transport-bus","Автобус к первой паре","После изучения навыка «Автобусы» запустите маршрут к университету.",2,440000,s=>s.TransitStage,"transport-stops"),
        new(Grounds,"transport-tram","Трамвай на набережной","Изучите навык «Трамваи» и завершите развитие сети.",3,800000,s=>s.TransitStage,"transport-bus"),
        new(Grounds,"park","Осенний маршрут","Изучите навык «Лесной парк» и откройте парк на карте.",1,95000,s=>s.parkLevel,"first-bell"),
        new(Grounds,"park-lights","Прогулка после пар","Улучшите лесной парк до второго уровня.",2,155000,s=>s.parkLevel,"park"),
        new(Grounds,"club","Поднять парус","Откройте яхт-клуб на берегу пруда.",1,95000,s=>s.yachtLevel,"first-bell"),
        new(Grounds,"voyage","Первая прогулка по пруду","Отправьте яхту в сухую погоду и дождитесь её возвращения.",1,60000,s=>s.sailingJoy>0?1:0,"club"),
        new(Grounds,"fleet","Своя флотилия","Доведите флот яхт-клуба до трёх яхт.",3,480000,s=>s.FleetSize,"voyage"),
        new(Grounds,"track","Инженерный полигон","Достигните уровня 4, обучите преподавателя и улучшите оборудование аудитории.",1,220000,s=>s.engineeringLevel,"course"),
        new(Grounds,"trials","Первый зачёт на трассе","Проведите три испытания студенческих машин на полигоне.",3,320000,s=>s.engineeringTrials,"track"),
        new(Grounds,"test-campus","Испытательный центр","Улучшите инженерный полигон до третьего уровня.",3,500000,s=>s.engineeringLevel,"trials"),
        new(Grounds,"lakeside-trail","День у пруда","Откройте яхт-клуб, рыболовный клуб и прогулочный парк.",3,300000,s=>s.ShoreProjects,"voyage"),
        new(Grounds,"court-season","Спорт на воздухе","Улучшите спортплощадку до второго уровня.",2,390000,s=>s.courtLevel,"park"),
        new(Grounds,"evening-campus","После звонка","Доведите яхт-клуб, парк и спортплощадку до второго уровня.",3,610000,s=>s.LeisureNetwork,"lakeside-trail"),

        new(Grounds,"faculty-parking","Место к первой паре","Когда сотрудникам станет тесно, расширьте парковку. Дождитесь открытия новых мест утром.",1,185000,
            s=>s.ExtraParkingToday?1:0,"transport-stops"),

        new(League,"two-receipts","Два источника дохода","За один день получите выручку из двух источников: пары, столовая, яхты или заезды.",2,85000,s=>s.bestDailyIncomeStreams,"first-bell"),
        new(League,"four-receipts","Четыре строки в кассе","За один день получите оплату пары, обеда, рейса яхты и испытания на полигоне.",4,420000,s=>s.bestDailyIncomeStreams,"two-receipts"),
        new(League,"league-top75","Серьёзный соперник","Поднимитесь до 75-го места в России.",1,85000,s=>s.LeagueBest<=75?1:0),
        new(League,"league-top50","Первая половина","Войдите в топ-50. Сравните вклад учебных мест и довольства.",1,175000,s=>s.LeagueBest<=50?1:0,"league-top75"),
        new(League,"league-top25","Национальное признание","Войдите в топ-25. Полигон и мастерские добавляют баллы за исследования.",1,350000,s=>s.LeagueBest<=25?1:0,"league-top50"),
        new(League,"league-top10","Первая десятка","Войдите в топ-10, развивая преподавание, доходы и среду кампуса.",1,560000,s=>s.LeagueBest<=10?1:0,"league-top25"),
        new(League,"league-top5","В пятёрке страны","Поднимитесь до пятого места в Лиге вузов России.",1,750000,s=>s.LeagueBest<=5 || s.OldLeagueGrantReached(5)?1:0,"league-top10"),
        new(League,"league-medal","В призёрах России","Дойдите до одного из трёх призовых мест.",1,1220000,s=>s.LeagueBest<=3 || s.OldLeagueGrantReached(3)?1:0,"league-top5")
    };
    static readonly Dictionary<string,int> GoalsById=IndexGoals();
    static readonly int[] Prerequisites=IndexPrerequisites();

    static Dictionary<string,int> IndexGoals()
    {
        var index=new Dictionary<string,int>(Goals.Length);
        for(int i=0;i<Goals.Length;i++)index.Add(Goals[i].Id,i);
        return index;
    }

    static int[] IndexPrerequisites()
    {
        var order=new int[Goals.Length];
        for(int i=0;i<Goals.Length;i++){
            string prerequisite=Goals[i].After;
            order[i]=prerequisite==null?-1:GoalsById[prerequisite];
            if(order[i]>=i)throw new InvalidOperationException("Task prerequisite must come earlier in the catalog: "+Goals[i].Id);
        }
        return order;
    }

    int BestLoungeCapacity
    {
        get
        {
            int best=0;
            if(corridors!=null)
                foreach(var corridor in corridors)best=Math.Max(best,4+Math.Clamp(corridor.tier,0,3)*2);
            return best;
        }
    }

    int BuildingsWithLounges
    {
        get
        {
            bool first=false,second=false;
            if(corridors!=null)foreach(var corridor in corridors){
                if(corridor.tier<1)continue;
                first|=corridor.building==1;
                second|=corridor.building==2;
            }
            return (first?1:0)+(second?1:0);
        }
    }

    int TrainedFaculty
    {
        get
        {
            int amount=0;
            foreach(var member in staff)if(member.grade>=1)amount++;
            return amount;
        }
    }

    int ShoreProjects=>(parkLevel>0?1:0)+(fishingLevel>0?1:0)+(yachtLevel>0?1:0);
    int LeisureNetwork=>(parkLevel>1?1:0)+(courtLevel>1?1:0)+(yachtLevel>1?1:0);

    internal void RecordRoomBlock(int purchased,bool upgrading)
    {
        int count=0;
        for(int bits=purchased;bits!=0;bits&=bits-1)count++;
        if(upgrading)largestRoomUpgrade=Math.Max(largestRoomUpgrade,count);
        else largestRoomOpening=Math.Max(largestRoomOpening,count);
    }

    internal int SweptLitter
    {
        get { int total=0;if(cleaners!=null)foreach(var cleaner in cleaners)total+=cleaner.collected;return total; }
    }

    internal bool GoalPaid(string id)
    {
        int legacy=Array.IndexOf(OldGrantOrder,id);
        return (legacy>=0 && legacy<claimedTasks) || (redeemedGoals?.Contains(id)??false);
    }

    bool GoalFulfilled(CampusGoal task)
    {
        if(GoalPaid(task.Id))return true;
        return GoalUnlocked(task) && task.Count(this)>=task.Target;
    }

    bool LegacyGate(CampusGoal task)=>task.Id switch {
        "league-top5"=>OldLeagueGrantReached(5),
        "league-medal"=>OldLeagueGrantReached(3),
        _=>false
    };

    internal bool GoalUnlocked(CampusGoal task)=>task.After==null || LegacyGate(task) || GoalFulfilled(Goals[GoalsById[task.After]]);
    internal static string GoalRequirement(CampusGoal task)=>task.After==null?"":Goals[GoalsById[task.After]].Title;
    internal bool CanClaim(CampusGoal task)=>!GoalPaid(task.Id) && GoalFulfilled(task);

    internal readonly struct GoalStatus
    {
        internal readonly bool Paid, Unlocked, Fulfilled;
        internal readonly long Amount;
        internal bool CanClaim=>Fulfilled && !Paid;
        internal GoalStatus(bool paid,bool unlocked,long amount,int target)
        {
            Paid=paid;Unlocked=unlocked;Amount=paid?target:Math.Min(target,amount);
            Fulfilled=paid || unlocked && amount>=target;
        }
    }

    // Evaluate each fact at most once per UI pass and carry prerequisites forward.
    internal void ReadGoals(GoalStatus[] results)
    {
        for(int i=0;i<Goals.Length;i++){
            var task=Goals[i];
            int requires=Prerequisites[i];
            bool paid=GoalPaid(task.Id),unlocked=requires<0 || LegacyGate(task) || results[requires].Fulfilled;
            results[i]=new GoalStatus(paid,unlocked,paid?task.Target:task.Count(this),task.Target);
        }
    }

    internal bool ClaimGoal(string id)
    {
        if(!GoalsById.TryGetValue(id,out int index))return false;
        var task=Goals[index];
        if(!CanClaim(task))return false;
        redeemedGoals??=new();
        redeemedGoals.Add(id);
        Receive(CashLine.Grant,GoalAward(task));
        Save();
        return true;
    }
}

internal sealed class CampusTasks : MonoBehaviour
{
    static CampusTasks instance;
    CampusFloors floors;
    int closedFrame=-1,page,claimedCount,readyCount;
    AcademicState lastReadState;
    int lastReadRevision, lastReadDay;
    int firstReadyGoal;
    readonly AcademicState.GoalStatus[] goalStates=new AcademicState.GoalStatus[AcademicState.Goals.Length];
    bool open;
    GoalBranch branch;
    GUIStyle body;
    static readonly string[] Tabs={"Учёба","Сервисы","Кампус","Лига"};
    static readonly Color32[] Accents={CampusPalette.Violet,CampusPalette.Mint,CampusPalette.Sun,CampusPalette.Peach};
    readonly int[] awaiting=new int[Tabs.Length];
    static readonly CultureInfo Rubles=CultureInfo.GetCultureInfo("ru-RU");

    static float Width=>Mathf.Clamp(Screen.width/CampusOptions.InterfaceScale-231,88,142);
    public static bool Blocked=>instance && (instance.open || instance.closedFrame==Time.frameCount);
    static Rect TaskButton
    {
        get
        {
            float ratio=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/CampusOptions.PixelRatio/500f,.9f,1.35f);
            return new Rect(10,instance && instance.floors && instance.floors.IsInside?Mathf.Max(54,54*ratio):54,Width,33);
        }
    }

    public static bool Over(Vector2 mouse)
    {
        float s=CampusOptions.InterfaceScale;
        return TaskButton.Contains(new Vector2(mouse.x/s,(Screen.height-mouse.y)/s));
    }
    void Awake(){instance=this;floors=GetComponent<CampusFloors>();}
    void OnDestroy(){if(instance==this)instance=null;}
    internal bool Showing => open;
    internal void Close(){open=false;closedFrame=Time.frameCount;}
    internal void ShowTeachingGoals(){open=true;branch=GoalBranch.Teaching;page=0;}
    void Update(){if(!CampusSession.BlocksGame && open && Input.GetKeyDown(KeyCode.Escape))Close();}

    void OnGUI()
    {
        if(!floors || CampusOptions.Blocked || (CampusProjects.Blocked && !CampusProjects.ShowHud) || CampusTransitPanel.Blocked || CampusServices.Blocked || CampusStudentCards.Opened || floors.RankingVisible)return;
        var state=floors.GameState;
        RefreshGoals(state);
        float s=CampusOptions.InterfaceScale,w=Screen.width/s,h=Screen.height/s;
        var previous=GUI.matrix;int depth=GUI.depth;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));GUI.depth=-69;
        if(!open){
            var label=readyCount>0?"Задачи  ·  +"+readyCount:"Задачи  "+claimedCount+"/"+AcademicState.Goals.Length;
            Rect task=TaskButton;
            CampusPalette.Tile(task,readyCount>0?CampusPalette.Sun:CampusPalette.Navy);
            CampusPalette.Icon(new Rect(task.x+3,task.y+3,24,24),CampusIcon.Tasks);
            CampusUI.Label(new Rect(task.x+29,task.y,task.width-31,task.height-3),label,task.width<112?10:12,
                readyCount>0?CampusPalette.Navy:CampusPalette.Paper,true);
            if(GUI.Button(task,GUIContent.none,GUIStyle.none)){
                CampusProjects.LeaveForTasks();
                open=true;branch=firstReadyGoal>=0?AcademicState.Goals[firstReadyGoal].Branch:GoalBranch.Teaching;
                page=-1;
            }
        }else DrawBoard(w,h,state,claimedCount);
        GUI.matrix=previous;GUI.depth=depth;
    }

    void RefreshGoals(AcademicState state)
    {
        int day=CampusClock.DayIndex;
        if(lastReadState==state && lastReadRevision==state.ProgressRevision && lastReadDay==day)return;
        lastReadState=state;
        lastReadRevision=state.ProgressRevision;
        lastReadDay=day;
        Array.Clear(awaiting,0,awaiting.Length);
        state.ReadGoals(goalStates);
        firstReadyGoal=-1;claimedCount=readyCount=0;
        for(int i=0;i<goalStates.Length;i++){
            if(goalStates[i].Paid){claimedCount++;continue;}
            if(!goalStates[i].CanClaim)continue;
            if(firstReadyGoal<0)firstReadyGoal=i;
            readyCount++;
            awaiting[(int)AcademicState.Goals[i].Branch]++;
        }
    }

    void DrawBoard(float w,float h,AcademicState state,int paid)
    {
        float pw=Mathf.Min(460,w-16),ph=Mathf.Min(600,h-16);
        CampusPalette.ModalBackground(w,h);
        var modal=new Rect((w-pw)*.5f,(h-ph)*.5f,pw,ph);
        CampusUI.Fill(modal,CampusPalette.Paper,10);GUI.BeginGroup(modal);
        CampusPalette.Header(pw,"Задачи ректората","Получено наград    "+paid+" / "+AcademicState.Goals.Length,
            CampusIcon.Tasks,Accents[(int)branch]);
        if(CampusUI.Button(new Rect(pw-40,14,30,30),"×",CampusPalette.Teal,CampusPalette.Paper,18))Close();
        float tabWidth=(pw-24)/Tabs.Length;
        for(int i=0;i<Tabs.Length;i++){
            int pending=awaiting[i];
            bool selected=i==(int)branch;
            if(CampusUI.Button(new Rect(12+tabWidth*i,73,tabWidth-3,32),
               Tabs[i]+(pending>0?"  +"+pending:""),selected?Accents[i]:CampusUI.Soft,CampusPalette.Navy,tabWidth<70?11:13)){
                branch=(GoalBranch)i;page=-1;CampusSound.Play("tap");
            }
        }

        const int rowHeight=94;
        int perPage=Math.Max(1,Mathf.FloorToInt((ph-159)/rowHeight));
        int index=0,firstReady=-1,firstUnpaid=-1;
        for(int i=0;i<goalStates.Length;i++){
            if(AcademicState.Goals[i].Branch!=branch)continue;
            if(firstReady<0 && goalStates[i].CanClaim)firstReady=index;
            if(firstUnpaid<0 && !goalStates[i].Paid)firstUnpaid=index;
            index++;
        }
        int pages=Math.Max(1,(index+perPage-1)/perPage);
        if(page<0)page=Math.Max(0,firstReady>=0?firstReady:firstUnpaid)/perPage;
        page=Mathf.Clamp(page,0,pages-1);
        int start=page*perPage;
        index=0;
        for(int i=0;i<goalStates.Length;i++){
            var task=AcademicState.Goals[i];
            if(task.Branch!=branch)continue;
            if(index>=start && index<start+perPage)
                DrawGoal(new Rect(12,115+(index-start)*rowHeight,pw-24,rowHeight-5),task,goalStates[i],state);
            index++;
        }
        float footer=ph-40;
        if(CampusUI.Button(new Rect(12,footer,47,30),"‹",page>0?CampusPalette.Teal:CampusUI.Soft,
            page>0?CampusPalette.Paper:CampusPalette.Quiet,19) && page>0)page--;
        CampusUI.Label(new Rect(65,footer,pw-130,29),(page+1)+" / "+pages,13,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        if(CampusUI.Button(new Rect(pw-59,footer,47,30),"›",page+1<pages?CampusPalette.Teal:CampusUI.Soft,
            page+1<pages?CampusPalette.Paper:CampusPalette.Quiet,19) && page+1<pages)page++;
        GUI.EndGroup();
    }

    void DrawGoal(Rect row,CampusGoal goal,AcademicState.GoalStatus status,AcademicState state)
    {
        bool paid=status.Paid,unlocked=status.Unlocked,ready=status.CanClaim;
        long amount=status.Amount;
        CampusUI.Fill(row,ready?CampusPalette.Navy:CampusUI.Soft,6);
        Color fg=ready?CampusPalette.Paper:CampusPalette.Navy;
        var icon=goal.Branch switch {GoalBranch.Teaching=>CampusIcon.Graduate,GoalBranch.Services=>CampusIcon.Broom,
            GoalBranch.League=>CampusIcon.Trophy,_=>CampusIcon.Projects};
        CampusPalette.Icon(new Rect(row.x+5,row.y+2,23,23),icon);
        CampusUI.Label(new Rect(row.x+32,row.y+3,row.width-111,24),goal.Title,14,fg,true);
        CampusUI.Label(new Rect(row.xMax-77,row.y+4,68,22),amount+"/"+goal.Target,12,fg,true,TextAnchor.MiddleRight);
        body??=new GUIStyle(GUI.skin.label){font=CampusWorld.Typeface,fontSize=12,wordWrap=true,padding=new RectOffset(0,0,0,0)};
        body.normal.textColor=fg;
        var explanation=unlocked || paid?goal.Hint:"После задачи «"+AcademicState.GoalRequirement(goal)+"»";
        GUI.Label(new Rect(row.x+9,row.y+27,row.width-18,29),explanation,body);
        var bar=new Rect(row.x+9,row.y+72,row.width-150,5);
        CampusUI.Fill(bar,ready?CampusPalette.Quiet:CampusPalette.Line,2);
        if(amount>0)CampusUI.Fill(new Rect(bar.x,bar.y,bar.width*amount/goal.Target,bar.height),
            ready?CampusPalette.Sun:CampusPalette.Teal,2);
        string payout=state.GoalAward(goal).ToString("N0",Rubles)+" ₽";
        if(ready){
            var claim=new Rect(row.xMax-133,row.y+56,124,27);
            if(goal.Id=="room-1301")CampusSession.MarkOrientationButton(claim,OrientationStep.Grant);
            if(CampusUI.Button(claim,"Взять "+payout,CampusPalette.Sun,CampusPalette.Navy,12)
                && state.ClaimGoal(goal.Id)){
                lastReadState=null;
                CampusSound.Play("upgrade");
            }
        }else{
            if(!paid)CampusPalette.Icon(new Rect(row.xMax-119,row.y+62,18,18),CampusIcon.Coin);
            CampusUI.Label(new Rect(row.xMax-103,row.y+57,94,25),paid?"Получено":payout,12,CampusPalette.Quiet,true,TextAnchor.MiddleRight);
        }
    }
}
