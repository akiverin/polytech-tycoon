using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

internal enum GoalBranch { Teaching, Services, Grounds }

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
    public int claimedTasks;
    public List<string> redeemedGoals=new();
    static readonly string[] OldGrantOrder={"room-1301","first-bell","six-seats","food-sales","room-1302","second-group","clean-sweep","studio"};
    const GoalBranch Teaching=GoalBranch.Teaching, Services=GoalBranch.Services, Grounds=GoalBranch.Grounds;

    internal static readonly CampusGoal[] Goals={
        new(Teaching,"room-1301","Первая аудитория","Откройте 1301 на третьем этаже первого корпуса.",1,40000,s=>s.Get(FirstRoom)!=null?1:0),
        new(Teaching,"first-bell","Первый звонок","Дождитесь окончания первой пары в 1301.",1,50000,s=>s.lessons,"room-1301"),
        new(Teaching,"six-seats","Места для группы","Увеличьте вместимость 1301 до шести мест.",6,65000,s=>s.Get(FirstRoom)?.Seats??0,"room-1301"),
        new(Teaching,"room-1302","Вторая аудитория","Откройте 1302 на третьем этаже.",1,65000,s=>s.Get(SecondRoom)!=null?1:0,"first-bell"),
        new(Teaching,"second-group","Два потока","После открытия второй аудитории преподаватель назначится автоматически. Дождитесь оплаты параллельных пар.",1,115000,s=>s.timetableLastIncome>0?1:0,"room-1302"),
        new(Teaching,"course","Курс для преподавателя","Повышайте квалификацию педагогов в ректорате.",1,65000,s=>s.staff.Exists(t=>t.grade>=1)?1:0,"first-bell"),
        new(Teaching,"classes-24","Учебный ритм","Проведите 24 пары. Два преподавателя могут работать параллельно.",24,180000,s=>s.lessons,"second-group"),
        new(Teaching,"studio","Профильная мастерская","Откройте одну из мастерских второго корпуса.",1,140000,s=>s.rooms.FindAll(r=>CampusStudios.For(r.id)!=null).Count,"second-group"),
        new(Teaching,"labs","Оснащённые аудитории","Доведите оборудование трёх комнат до уровня 2 или 3.",3,240000,s=>s.CountRooms(r=>r.kind=="class" && r.equipment>=1),"course"),
        new(Teaching,"classes-65","Университетский размах","Проведите 65 пар и выведите факультеты на устойчивую нагрузку.",65,360000,s=>s.lessons,"classes-24"),

        new(Services,"food-sales","Обед на перемене","Откройте столовую и продайте четыре обеда.",4,95000,s=>s.Get("1-3-service")?.served??0,"first-bell"),
        new(Services,"restroom","Забота о студентах","Откройте первый санузел на любом доступном этаже.",1,40000,s=>s.CountRooms(r=>r.kind=="wc"),"room-1301"),
        new(Services,"clean-sweep","Чистый этаж","Наймите уборщицу в службе кампуса. Дождитесь уборки трёх предметов.",3,55000,s=>s.SweptLitter,"first-bell"),
        new(Services,"lounge","Место для передышки","Улучшите любую зону отдыха в коридоре.",1,75000,s=>s.corridors?.Exists(c=>c.tier>0)==true?1:0,"room-1301"),
        new(Services,"food-menu","Меню поинтереснее","Откройте комплексный обед в меню столовой.",1,140000,s=>s.Get("1-3-service")?.menu??0,"food-sales"),
        new(Services,"food-30","Тридцать обедов","Продайте 30 порций. Большая перемена начинается в 13:50.",30,170000,s=>s.Get("1-3-service")?.served??0,"food-sales"),
        new(Services,"two-restrooms","Удобный кампус","Откройте два санузла на доступных этажах.",2,95000,s=>s.CountRooms(r=>r.kind=="wc"),"restroom"),
        new(Services,"crew-training","Опытная смена","Повысьте квалификацию хотя бы одного сотрудника службы уборки.",1,65000,s=>s.cleaners?.Exists(c=>c.grade>=1)==true?1:0,"clean-sweep"),

        new(Grounds,"arrive","Доброе утро, кампус","Дождитесь первых студентов у входа в университет.",1,35000,s=>s.commuteArrivals),
        new(Grounds,"return","До завтра","Понаблюдайте, как вечером студенты отправляются домой.",1,45000,s=>s.commuteDepartures),
        new(Grounds,"park","Осенний маршрут","Откройте лесной парк на карте с уровня 2.",1,95000,s=>s.parkLevel,"first-bell"),
        new(Grounds,"park-lights","Прогулка после пар","Улучшите лесной парк до второго уровня.",2,155000,s=>s.parkLevel,"park"),
        new(Grounds,"club","Поднять парус","Откройте яхт-клуб на берегу пруда.",1,95000,s=>s.yachtLevel,"first-bell"),
        new(Grounds,"voyage","Первая прогулка по пруду","Отправьте яхту в сухую погоду и дождитесь её возвращения.",1,60000,s=>s.sailingJoy>0?1:0,"club"),
        new(Grounds,"fleet","Своя флотилия","Доведите флот яхт-клуба до трёх яхт.",3,480000,s=>s.FleetSize,"voyage"),
        new(Grounds,"track","Инженерный полигон","Достигните уровня 4, обучите преподавателя и улучшите оборудование аудитории.",1,220000,s=>s.engineeringLevel,"course"),
        new(Grounds,"trials","Первый зачёт на трассе","Проведите три испытания студенческих машин на полигоне.",3,320000,s=>s.engineeringTrials,"track"),
        new(Grounds,"test-campus","Испытательный центр","Улучшите инженерный полигон до третьего уровня.",3,500000,s=>s.engineeringLevel,"trials"),
        new(Grounds,"league-top5","В пятёрке Москвы","Поднимитесь на пятое место в Лиге вузов или выше.",1,300000,s=>s.LeagueBest<=5?1:0),
        new(Grounds,"league-medal","В призёрах Москвы","Войдите в тройку, развивая преподавание, сервисы и инженерные проекты.",1,680000,s=>s.LeagueBest<=3?1:0,"league-top5")
    };
    static readonly Dictionary<string,CampusGoal> GoalsById=IndexGoals();

    static Dictionary<string,CampusGoal> IndexGoals()
    {
        var index=new Dictionary<string,CampusGoal>(Goals.Length);
        foreach(var goal in Goals)index.Add(goal.Id,goal);
        return index;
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

    internal bool GoalUnlocked(CampusGoal task)=>task.After==null || GoalFulfilled(GoalsById[task.After]);
    internal static string GoalRequirement(CampusGoal task)=>task.After==null?"":GoalsById[task.After].Title;
    internal bool CanClaim(CampusGoal task)=>!GoalPaid(task.Id) && GoalFulfilled(task);

    internal bool ClaimGoal(string id)
    {
        if(!GoalsById.TryGetValue(id,out var task) || !CanClaim(task))return false;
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
    int closedFrame=-1,page;
    bool open;
    GoalBranch branch;
    GUIStyle body;
    static readonly string[] Tabs={"Учёба","Сервисы","Кампус"};
    static readonly Color32[] Accents={CampusPalette.Violet,CampusPalette.Mint,CampusPalette.Sun};
    static readonly CultureInfo Rubles=CultureInfo.GetCultureInfo("ru-RU");

    static float Width=>Mathf.Clamp(Screen.width/CampusOptions.InterfaceScale-206,99,148);
    public static bool Blocked=>instance && (instance.open || instance.closedFrame==Time.frameCount);
    static Rect TaskButton
    {
        get
        {
            float ratio=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/CampusOptions.PixelRatio/500f,.9f,1.35f);
            return new Rect(10,instance && instance.floors && instance.floors.IsInside?Mathf.Max(60,54*ratio):60,Width,25);
        }
    }

    public static bool Over(Vector2 mouse)
    {
        float s=CampusOptions.InterfaceScale;
        return TaskButton.Contains(new Vector2(mouse.x/s,(Screen.height-mouse.y)/s));
    }
    void Awake(){instance=this;floors=GetComponent<CampusFloors>();}
    void OnDestroy(){if(instance==this)instance=null;}
    void Close(){open=false;closedFrame=Time.frameCount;}
    void Update(){if(open && Input.GetKeyDown(KeyCode.Escape))Close();}

    void OnGUI()
    {
        if(!floors || CampusOptions.Blocked || CampusProjects.Blocked || CampusTransitPanel.Blocked || CampusMarina.Opened || CampusServices.Blocked || CampusStudentCards.Opened || floors.RankingVisible)return;
        var state=floors.GameState;
        int paid=0,ready=0;
        CampusGoal first=null;
        foreach(var goal in AcademicState.Goals){
            if(state.GoalPaid(goal.Id))paid++;
            else if(state.CanClaim(goal)){ready++;first??=goal;}
        }
        float s=CampusOptions.InterfaceScale,w=Screen.width/s,h=Screen.height/s;
        var previous=GUI.matrix;int depth=GUI.depth;
        GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));GUI.depth=-69;
        if(!open){
            var label=ready>0?"Задачи  ·  +"+ready:"Задачи  "+paid+"/"+AcademicState.Goals.Length;
            if(CampusUI.Button(TaskButton,label,ready>0?CampusPalette.Sun:CampusPalette.Navy,
                ready>0?CampusPalette.Navy:CampusPalette.Paper,12)){
                open=true;branch=first?.Branch??GoalBranch.Teaching;
                page=-1;
            }
        }else DrawBoard(w,h,state,paid);
        GUI.matrix=previous;GUI.depth=depth;
    }

    void DrawBoard(float w,float h,AcademicState state,int paid)
    {
        float pw=Mathf.Min(460,w-16),ph=Mathf.Min(600,h-16);
        CampusPalette.ModalBackground(w,h);
        var modal=new Rect((w-pw)*.5f,(h-ph)*.5f,pw,ph);
        CampusUI.Fill(modal,CampusPalette.Paper,10);GUI.BeginGroup(modal);
        CampusPalette.Header(pw,"Задачи ректората","Получено наград    "+paid+" / "+AcademicState.Goals.Length,
            CampusIcon.Guide,Accents[(int)branch]);
        if(CampusUI.Button(new Rect(pw-40,14,30,30),"×",CampusPalette.Teal,CampusPalette.Paper,18))Close();
        float tabWidth=(pw-24)/Tabs.Length;
        for(int i=0;i<Tabs.Length;i++){
            int pending=0;
            foreach(var goal in AcademicState.Goals)
                if((int)goal.Branch==i && state.CanClaim(goal))pending++;
            bool selected=i==(int)branch;
            if(CampusUI.Button(new Rect(12+tabWidth*i,73,tabWidth-3,32),
               Tabs[i]+(pending>0?"  +"+pending:""),selected?Accents[i]:CampusUI.Soft,CampusPalette.Navy,13)){
                branch=(GoalBranch)i;page=-1;CampusSound.Play("tap");
            }
        }

        const int rowHeight=94;
        int perPage=Math.Max(1,Mathf.FloorToInt((ph-159)/rowHeight));
        int index=0,firstReady=-1,firstUnpaid=-1;
        foreach(var goal in AcademicState.Goals){
            if(goal.Branch!=branch)continue;
            if(firstReady<0 && state.CanClaim(goal))firstReady=index;
            if(firstUnpaid<0 && !state.GoalPaid(goal.Id))firstUnpaid=index;
            index++;
        }
        int pages=Math.Max(1,(index+perPage-1)/perPage);
        if(page<0)page=Math.Max(0,firstReady>=0?firstReady:firstUnpaid)/perPage;
        page=Mathf.Clamp(page,0,pages-1);
        int start=page*perPage;
        index=0;
        foreach(var task in AcademicState.Goals){
            if(task.Branch!=branch)continue;
            if(index>=start && index<start+perPage)
                DrawGoal(new Rect(12,115+(index-start)*rowHeight,pw-24,rowHeight-5),task,state);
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

    void DrawGoal(Rect row,CampusGoal goal,AcademicState state)
    {
        bool paid=state.GoalPaid(goal.Id),unlocked=state.GoalUnlocked(goal),ready=!paid && state.CanClaim(goal);
        long amount=Math.Min(goal.Target,goal.Count(state));
        if(paid)amount=goal.Target;
        CampusUI.Fill(row,ready?CampusPalette.Navy:CampusUI.Soft,6);
        Color fg=ready?CampusPalette.Paper:CampusPalette.Navy;
        CampusUI.Label(new Rect(row.x+9,row.y+3,row.width-88,24),goal.Title,14,fg,true);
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
            if(CampusUI.Button(new Rect(row.xMax-133,row.y+56,124,27),"Взять "+payout,CampusPalette.Sun,CampusPalette.Navy,12)
                && state.ClaimGoal(goal.Id))CampusSound.Play("upgrade");
        }else CampusUI.Label(new Rect(row.xMax-133,row.y+57,124,25),paid?"Получено":payout,12,CampusPalette.Quiet,true,TextAnchor.MiddleRight);
    }
}
