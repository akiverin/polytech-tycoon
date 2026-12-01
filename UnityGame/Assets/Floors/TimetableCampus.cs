using UnityEngine;

public sealed partial class CampusFloors
{
    CohortJourney[] teachingGroups;
    FloorPlan teachingPlan;
    readonly System.Collections.Generic.List<CampusActor> instructors=new();
    public string ScheduleCaption=>State.TimetableSummary;
    internal FloorPlan ViewedFloor=>plan;
    public bool CanPauseTimetable=>State.timetableEnabled && State.timetableStage!=1 && State.diningMask==0;
    public bool PauseTimetable()
    {
        if(!CanPauseTimetable)return false;
        State.PauseGroups();
        if(teachingGroups!=null)foreach(var cohort in teachingGroups)cohort.Dispose();
        teachingGroups=null;nextAutoLesson=0;guidedBreak=false;
        if(IsInside)Rebuild();
        return true;
    }
    internal string ManualLessonCaption=>CampusClock.CampusMinutes<State.manualStart?"Начало в "+AcademicState.SlotTime(State.manualStart):"Пара до "+AcademicState.SlotTime(State.manualEnd);
    void BeginManualLesson(RoomProgress room)
    {
        if(lesson!=null || journey==null || !journey.Settled || journey.RoomId!=room.id || !State.AcceptManualClass(room))return;
        lesson=room;nextAutoLesson=0;
        if(IsInside && journey.OnPlan(plan))CampusSound.Play("bell");
    }
    public bool EnrolSecondGroup()
    {
        if(lesson!=null || !State.StartTimetable())return false;
        if(journey!=null){journey.Dispose();journey=null;}
        nextAutoLesson=0;OpenScheduledFloor();return true;
    }
    public void OpenScheduledFloor()
    {
        Enter(1);
        chosen=null;menu=Flyout.None;
        if(State.timetableEnabled && State.timetableStage==2)FocusBreak(State.diningMask!=0);
        else FrameClassrooms();
    }
    void FrameClassrooms()=>world.Frame(new Vector3(-5.65f,.4f,-.35f),Mathf.Max(4.5f,5.25f/world.Cam.aspect),0,54);
    bool guidedBreak;
    void FocusBreak(bool food)
    {
        if(!IsTeachingFloor)return;
        var kitchen=System.Array.Find(plan.rooms,r=>r.kind=="canteen");
        var target=food && kitchen!=null?kitchen.Position:Vector3.Lerp(CampusStudios.LoungePlace(plan,0),CampusStudios.LoungePlace(plan,7),.5f);
        world.Frame(target+Vector3.up*.35f,Mathf.Max(4.25f,3.8f/world.Cam.aspect),0,51);guidedBreak=true;
    }
    bool IsTeachingFloor=>plan!=null && plan.building==1 && plan.level==3;
    CampusRoom ScheduledRoom(int group)=>System.Array.Find(teachingPlan.rooms,r=>r.Key==(State.TimetableGroupRoom(group)==1301?AcademicState.FirstRoom:AcademicState.SecondRoom));
    void ShowScheduledGroups()
    {
        if(teachingGroups==null)return;
        foreach(var cohort in teachingGroups)cohort.Show(IsTeachingFloor);
    }
    void SetUpTimetable()
    {
        if(teachingGroups!=null)return;
        PrepareFloorResources();
        teachingPlan=System.Array.Find(catalog.floors,p=>p.building==1 && p.level==3);
        if(State.TimetableClass(0)==null || State.TimetableClass(1)==null)return;
        teachingGroups=new CohortJourney[2];
        for(int i=0;i<teachingGroups.Length;i++){
            var room=ScheduledRoom(i);var profile=State.Get(room.Key);
            var cohort=new CohortJourney(world,material,teachingPlan,room,profile,State,false,false,i);
            teachingGroups[i]=cohort;
            if(State.timetableStage==0)cohort.FirstWalk(State.timetableRound==0 && i==0);
            else if(State.timetableStage==2)cohort.StartScheduledRest(true);
        }
        ShowScheduledGroups();
    }
    void TickTimetableWorld()
    {
        SetUpTimetable();
        if(teachingGroups==null)return;
        // Routes play at campus-map scale. A thirty-minute recess is just under thirteen real seconds.
        float delta=Time.deltaTime*(State.timetableStage==1?1f:2.9f);
        foreach(var cohort in teachingGroups)cohort.TickTimetable(delta);
        bool ready=teachingGroups[0].AllAtDestination && teachingGroups[1].AllAtDestination;
        switch(State.timetableStage){
            case 0:
                if(ready)State.StartScheduledClass();
                break;
            case 1:
                if(CampusClock.CampusMinutes<State.timetableStart+AcademicState.TimetableLessonMinutes)return;
                State.RingScheduledBell();
                foreach(var cohort in teachingGroups)cohort.StartScheduledRest(false);
                if(IsTeachingFloor){
                    CampusSound.Play("bell");
                    if(chosen==null && menu==Flyout.None)FocusBreak(State.diningMask!=0);
                }
                break;
            case 2:
                if(!ready || !State.AdvanceTimetable())return;
                for(int i=0;i<teachingGroups.Length;i++)teachingGroups[i].ExchangeRooms(ScheduledRoom(i),State.TimetableClass(i));
                if(IsTeachingFloor){
                    CampusSound.Play("bell");
                    if(guidedBreak && chosen==null && menu==Flyout.None)FrameClassrooms();
                }
                guidedBreak=false;break;
        }
    }

    // Group signs follow the current people across the hall, independently of the camera zoom.
    internal void DrawTimetablePins()
    {
        if(!IsTeachingFloor || teachingGroups==null || chosen!=null || menu!=Flyout.None)return;
        if(State.timetableStage==2){
            float x=Width*.5f-102,y=Height-75;
            if(Button(new Rect(x,y,86,24),"К раздаче",false,State.Get("1-3-service")!=null))FocusBreak(true);
            if(Button(new Rect(x+91,y,113,24),"В коворкинг"))FocusBreak(false);
        }
        Rect first=Rect.zero;
        for(int group=0;group<teachingGroups.Length;group++){
            if(!teachingGroups[group].MapPin(world.Cam,out var point,out string phrase))continue;
            float x=point.x/scale,y=(Screen.height-point.y)/scale;
            float width=phrase.EndsWith("Коворкинг")?133:111;
            var chip=new Rect(x-width*.5f,y-19,width,16);
            if(group==1 && first.Overlaps(chip))chip.y=first.y-18;
            if(chip.x<4 || chip.xMax>Width-4 || chip.y<63 || chip.yMax>Height-52)continue;
            if(group==0)first=chip;
            Fill(chip,group==0?CampusPalette.Mint:CampusPalette.Violet,5);
            Label(chip,phrase,10,true,true,CampusPalette.Navy);
        }
    }
}
