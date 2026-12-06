using UnityEngine;

internal sealed partial class AcademicState
{
    static readonly int[] TransitPrices={350000,2400000,4800000};
    static readonly CampusSkill[] TransitSkills={CampusSkill.Transit,CampusSkill.Bus,CampusSkill.Tram};
    static readonly int[] LatePerGroup={5,3,1,0};
    internal static readonly string[] TransitMilestones={"Остановки","Автобусы","Трамваи"};
    internal static readonly string[] TransitBenefits={
        "Указатели и короткий путь от улицы к входу.",
        "Два автобусных маршрута и регулярная посадка.",
        "Два трамвайных направления дополняют автобусы."
    };
    public int transitLevel, transitScheduleDay, transitScheduleLevel;

    public bool extraParkingOwned;
    public int extraParkingOpeningDay;

    internal int ExtraParkingPrice=>CampusEconomy.Data.extraParkingPrice;
    internal bool ExtraParkingToday=>extraParkingOwned && CampusClock.DayIndex>=extraParkingOpeningDay;
    internal string ExtraParkingRequirement=>!CampusPurchasesReady?"Сначала откройте 1301":
        ActivitySkillRequirement(CampusSkill.Parking) ?? (FacultyParking.ExpansionNeeded(this)?null:"Понадобится, когда трёх мест не хватит");
    internal bool ExtraParkingEligible=>ExtraParkingRequirement==null;

    internal bool BuyExtraParking()
    {
        if(extraParkingOwned || !ExtraParkingEligible || !Spend(CashLine.Construction,ExtraParkingPrice))return false;
        extraParkingOwned=true;
        extraParkingOpeningDay=CampusClock.DayIndex+1;
        Save();
        return true;
    }

    internal int TransitStage=>Mathf.Clamp(transitLevel,0,TransitPrices.Length);
    internal int TransitPrice=>TransitStage<TransitPrices.Length?TransitPrices[TransitStage]:0;
    internal int TransitToday
    {
        get
        {
            if(transitScheduleDay!=CampusClock.DayIndex){
                transitScheduleDay=CampusClock.DayIndex;
                transitScheduleLevel=TransitStage;
            }
            return Mathf.Clamp(transitScheduleLevel,0,TransitPrices.Length);
        }
    }

    internal string TransitRequirement=>TransitStage>=TransitSkills.Length?null:
        !CampusPurchasesReady?"Сначала откройте 1301":ActivitySkillRequirement(TransitSkills[TransitStage]);

    internal bool BuyTransit()
    {
        int price=TransitPrice;
        if(price<=0 || TransitRequirement!=null || !CanAfford(price))return false;
        int schedule=TransitToday;
        if(!Spend(CashLine.Construction,price))return false;
        transitScheduleLevel=schedule;
        transitLevel=TransitStage+1;
        Save();
        return true;
    }

    internal static bool IsFirstBell(int minute)=>minute%1440==TimetableStarts[0];
    internal static int ExpectedLate(int stage)=>LatePerGroup[Mathf.Clamp(stage,0,LatePerGroup.Length-1)];

    internal static float CampusEntryMinute(int stage,int group,int person)
    {
        int onTime=GroupSize-ExpectedLate(stage);
        float offset=group%3*.38f;
        return person<onTime?525+person*9f/Mathf.Max(1,onTime-1)+offset:
            TimetableStarts[0]+3+(person-onTime)*2.65f+offset;
    }

    internal int TransitLateCount(int group,int bell)
    {
        if(!IsFirstBell(bell))return 0;
        int count=0;
        for(int person=0;person<GroupSize;person++)
            if(CampusEntryMinute(TransitToday,group,person)>bell%1440)count++;
        return count;
    }

}

internal sealed class CampusTransitPanel : MonoBehaviour
{
    static CampusTransitPanel instance;
    CampusWorld world;
    AcademicState state;
    Vector2 scrollPosition;
    bool open;
    int closed=-1;
    internal static bool Blocked=>instance && (instance.open || instance.closed==Time.frameCount);

    internal void Init(CampusWorld view,AcademicState academic)
    {
        instance=this;
        world=view;
        state=academic;
    }

    internal static void Open()
    {
        if(!instance)return;
        instance.open=true;
        instance.scrollPosition=Vector2.zero;
        var view=instance.world;
        view.Frame(new Vector3(CampusSite.ModelEast-7f,1.2f,4f),Mathf.Max(13f,24f/view.Cam.aspect),18,48);
        CampusSound.Play("tap");
    }

    void Close(){open=false;closed=Time.frameCount;}
    void OnDestroy(){if(instance==this)instance=null;}
    void Update(){if(!CampusSession.BlocksGame && open && Input.GetKeyDown(KeyCode.Escape))Close();}

    void OnGUI()
    {
        if(!open || CampusOptions.Blocked)return;
        float scale=CampusOptions.InterfaceScale,w=Screen.width/scale,h=Screen.height/scale;
        const float contentHeight=326;
        float width=Mathf.Min(414,w-14),height=Mathf.Min(contentHeight,h-12);
        var panel=new Rect((w-width)*.5f,h-height-8,width,height);
        var before=GUI.matrix;int depth=GUI.depth;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-60;
        CampusPalette.Tile(panel,CampusPalette.Paper);GUI.BeginGroup(panel);
        CampusPalette.Tile(new Rect(0,0,width,42),CampusPalette.Navy);
        CampusPalette.Icon(new Rect(5,5,30,30),CampusIcon.Transit);
        CampusUI.Label(new Rect(38,3,width-78,34),"Транспорт кампуса",18,CampusPalette.Paper,true);
        if(CampusUI.Button(new Rect(width-37,6,30,30),"×",CampusPalette.Teal,CampusPalette.Paper,18))Close();
        bool scroll=height<contentHeight;
        if(scroll){
            var view=new Rect(0,42,width,height-42);
            width-=16;
            scrollPosition=GUI.BeginScrollView(view,scrollPosition,new Rect(0,42,width,contentHeight-42));
        }
        int stage=state.TransitStage;
        int today=AcademicState.ExpectedLate(state.TransitToday);
        string delay=today==0?"Все успевают к 09:00":$"К 09:00 опаздывают {today} из {AcademicState.GroupSize}";
        CampusUI.Label(new Rect(12,46,width-24,20),delay,14,CampusPalette.Teal,true);
        for(int i=0;i<AcademicState.TransitMilestones.Length;i++){
            float y=73+i*25;
            CampusUI.Fill(new Rect(9,y,width-18,22),i<stage?CampusPalette.Mint:CampusUI.Soft,4);
            CampusPalette.Icon(new Rect(13,y,21,21),i==0?CampusIcon.BusStop:i==1?CampusIcon.Bus:CampusIcon.Transit);
            CampusUI.Label(new Rect(41,y,width-164,22),AcademicState.TransitMilestones[i],13,CampusPalette.Navy,true);
            string step=i<stage?"Готово":i==stage?"Следующий этап":"Закрыто";
            CampusUI.Label(new Rect(width-122,y,105,22),step,11,CampusPalette.Quiet,false,TextAnchor.MiddleRight);
        }
        int price=state.TransitPrice;
        int future=AcademicState.ExpectedLate(price>0?stage+1:stage);
        string details=state.TransitToday<stage?"Новый маршрут заработает утром":
            price>0?future==0?"После открытия все успеют к первой паре":$"Со следующего дня опаздывают {future} из {AcademicState.GroupSize}":
            "Автобусы и трамваи ходят в обе стороны";
        CampusUI.Label(new Rect(12,148,width-24,18),details,width<320?11:12,CampusPalette.Quiet);
        string requirement=state.TransitRequirement;
        string benefit=requirement ?? (price>0?AcademicState.TransitBenefits[stage]:"Без утренних опозданий из-за дороги.");
        CampusUI.Label(new Rect(12,169,width-24,18),benefit,width<320?10:12,CampusPalette.Quiet);
        bool canBuy=price>0 && requirement==null && state.CanAfford(price);
        string action=price==0?"Транспортная сеть открыта":"Открыть · "+CampusProjects.Cash(price);
        if(CampusUI.Button(new Rect(9,196,width-18,37),action,canBuy?CampusPalette.Sun:CampusUI.Soft,CampusPalette.Navy,14) &&
            canBuy && state.BuyTransit())CampusSound.Play("upgrade");
        DrawParking(width);
        if(scroll)GUI.EndScrollView();
        GUI.EndGroup();GUI.matrix=before;GUI.depth=depth;
    }

    void DrawParking(float width)
    {
        CampusUI.Fill(new Rect(9,241,width-18,76),CampusUI.Soft,5);
        CampusPalette.Icon(new Rect(14,249,28,28),CampusIcon.RaceCar);
        CampusUI.Label(new Rect(46,247,width-61,20),"Парковка у корпуса I",14,CampusPalette.Navy,true);
        string info=state.extraParkingOwned?
            (state.ExtraParkingToday?"Три дополнительных места":"Машины начнут приезжать утром"):
            state.ExtraParkingRequirement ?? "Три места для сотрудников";
        CampusUI.Label(new Rect(46,270,width-58,16),info,width<330?10:12,CampusPalette.Quiet);
        bool canBuy=!state.extraParkingOwned && state.ExtraParkingEligible && state.CanAfford(state.ExtraParkingPrice);
        if(!state.extraParkingOwned &&
            CampusUI.Button(new Rect(47,289,width-61,24),"Купить · "+CampusProjects.Cash(state.ExtraParkingPrice),
                canBuy?CampusPalette.Sun:CampusPalette.Line,CampusPalette.Navy,12) &&
            canBuy && state.BuyExtraParking()){
            world.FacultyParking.RefreshParking();
            CampusSound.Play("upgrade");
        }
    }
}
