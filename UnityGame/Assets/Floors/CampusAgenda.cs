using UnityEngine;

internal sealed class CampusAgenda : MonoBehaviour
{
    static CampusAgenda instance;
    CampusFloors floors;
    int closedFrame=-1;
    bool opened,tomorrow;
    Vector2 scroll;
    public static bool Blocked=>instance && (instance.opened || instance.closedFrame==Time.frameCount);
    void Awake(){instance=this;floors=GetComponent<CampusFloors>();}
    void OnDestroy(){if(instance==this)instance=null;}
    public static void Show(){if(instance){instance.opened=true;instance.scroll=Vector2.zero;instance.tomorrow=false;CampusSound.Play("tap");}}
    void Close(){opened=false;closedFrame=Time.frameCount;}
    void Update(){if(opened && Input.GetKeyDown(KeyCode.Escape))Close();}

    static int SlotOrdinal(int absolute){
        int day=absolute/1440,minute=absolute%1440;int slot=0;
        for(int i=1;i<AcademicState.TimetableStarts.Length;i++)if(minute>=AcademicState.TimetableStarts[i])slot=i;
        return day*AcademicState.TimetableStarts.Length+slot;
    }

    void OnGUI(){
        if(!opened || CampusOptions.Blocked)return;
        var state=floors.GameState;
        float scale=CampusOptions.InterfaceScale,w=Screen.width/scale,h=Screen.height/scale;
        bool enabled=state.timetableEnabled;
        float pw=Mathf.Min(440,w-16),ph=Mathf.Min(enabled?480:443,h-16);
        var m=GUI.matrix;int depth=GUI.depth;GUI.depth=-72;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        CampusPalette.ModalBackground(w,h);
        var modal=new Rect((w-pw)/2,(h-ph)/2,pw,ph);CampusUI.Fill(modal,CampusPalette.Paper,12);GUI.BeginGroup(modal);
        CampusPalette.Header(pw,"Расписание","Корпус I    /    Этаж 3    /    "+CampusClock.TimeLabel,CampusIcon.Calendar,CampusPalette.Sun);
        if(CampusUI.Button(new Rect(pw-41,14,30,30),"×",CampusUI.Green,CampusUI.Cream,19))Close();
        var view=new Rect(0,66,pw,ph-(enabled?157:120));
        const float contentHeight=317;
        float cw=view.width-(view.height<contentHeight?17:0);
        scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,cw,contentHeight),false,false);
        int day=CampusClock.DayIndex+(tomorrow?1:0),today=(day-1)*1440;
        CampusUI.Label(new Rect(14,8,cw*.50f,26),"Учебный день "+day,16,CampusPalette.Navy,true);
        if(CampusUI.Button(new Rect(cw-158,8,66,26),"Сегодня",!tomorrow?CampusPalette.Teal:CampusUI.Soft,!tomorrow?CampusPalette.Paper:CampusPalette.Navy,12))tomorrow=false;
        if(CampusUI.Button(new Rect(cw-88,8,74,26),"Завтра",tomorrow?CampusPalette.Teal:CampusUI.Soft,tomorrow?CampusPalette.Paper:CampusPalette.Navy,12))tomorrow=true;
        float split=110,cell=(cw-split-16)/2;
        CampusUI.Label(new Rect(15,38,77,21),"Звонки",12,CampusPalette.Quiet,true);
        CampusUI.Fill(new Rect(split,37,cell-4,23),CampusPalette.Mint,5);
        CampusUI.Fill(new Rect(split+cell,37,cell,23),CampusPalette.Violet,5);
        CampusUI.Label(new Rect(split,37,cell-4,23),"Группа 01",12,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        CampusUI.Label(new Rect(split+cell,37,cell,23),"Группа 02",12,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        int anchor=enabled?state.timetableStart:AcademicState.SlotForArrival((int)CampusClock.CampusMinutes+1);
        for(int i=0;i<AcademicState.TimetableStarts.Length;i++){
            int t=today+AcademicState.TimetableStarts[i],delta=SlotOrdinal(t)-SlotOrdinal(anchor);
            bool swapped=((delta+state.timetableRound)&1)!=0;
            bool beforeEnrolment=t<(state.timetableFirstSlot>0?state.timetableFirstSlot:state.timetableEverStarted?0:anchor);
            bool live=enabled && state.TimetableRunning && state.timetableStage==1 && t==state.timetableStart;
            float y=63+31*i;
            if(live){CampusUI.Fill(new Rect(10,y,cw-20,29),CampusPalette.Navy,5);CampusUI.Fill(new Rect(10,y+6,3,17),CampusPalette.Sun,1);}
            else CampusUI.Fill(new Rect(13,y+29,cw-26,1),CampusPalette.Line,0);
            Color fg=live?CampusPalette.Paper:CampusPalette.Navy;
            CampusUI.Label(new Rect(15,y,94,29),AcademicState.SlotTime(t)+"–"+AcademicState.SlotTime(t+AcademicState.TimetableLessonMinutes),12,fg,true);
            CampusUI.Label(new Rect(split,y,cell-4,29),beforeEnrolment?"—":swapped?"1302":"1301",15,fg,live,TextAnchor.MiddleCenter);
            CampusUI.Label(new Rect(split+cell,y,cell,29),beforeEnrolment?"—":swapped?"1301":"1302",15,fg,live,TextAnchor.MiddleCenter);
        }
        var why=state.TimetableRequirement;
        CampusUI.Label(new Rect(15,253,cw-29,23),enabled?state.TimetableSummary:"Пара · "+AcademicState.TimetableLessonMinutes+" игровых минут",14,CampusPalette.Teal,true);
        var first=state.Get(AcademicState.FirstRoom);
        var second=state.Get(AcademicState.SecondRoom);
        string note=why.Length>0?why:enabled && first?.instructor>=0 && second?.instructor>=0
            ?"1301 · "+AcademicState.Faculty[first.instructor]+"      1302 · "+AcademicState.Faculty[second.instructor]
            :"Ближайший звонок · "+AcademicState.SlotTime(anchor);
        CampusUI.Label(new Rect(15,279,cw-30,31),note,13,CampusPalette.Quiet);
        GUI.EndScrollView();
        if(enabled){
            bool canPause=floors.CanPauseTimetable;
            string pause=canPause?"Приостановить расписание":"Пауза доступна после пары и выдачи обедов";
            if(CampusUI.Button(new Rect(13,ph-86,pw-26,32),pause,canPause?CampusPalette.Teal:CampusUI.Soft,canPause?CampusPalette.Paper:CampusPalette.Quiet,12) && canPause)floors.PauseTimetable();
        }
        bool ready=why.Length==0;
        bool needsStaff=state.Get(AcademicState.FirstRoom)!=null && state.Get(AcademicState.SecondRoom)!=null && !ready && state.Level>=2 && (why.Contains("преподавател") || why.Contains("Назначьте"));
        string action=enabled?"Показать группы на карте":ready?state.TimetableAction:needsStaff?"Открыть кадровую службу":"Показать учебный этаж";
        if(CampusUI.Button(new Rect(13,ph-49,pw-26,37),action,CampusPalette.Navy,CampusPalette.Sun,15)){
            if(!enabled && ready && state.timetableEverStarted){if(floors.EnrolSecondGroup())Close();}
            else{Close();if(!enabled && needsStaff)floors.OpenStaff();else floors.OpenScheduledFloor();}
        }
        GUI.EndGroup();GUI.matrix=m;GUI.depth=depth;
    }
}
