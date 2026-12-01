using UnityEngine;

public sealed partial class CampusFloors
{
    CohortJourney[] teachingGroups;
    FloorPlan teachingPlan;
    readonly System.Collections.Generic.List<CampusActor> instructors=new();
    public string ScheduleCaption=>State.TimetableSummary;
    internal FloorPlan ViewedFloor=>plan;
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
        world.Frame(new Vector3(-5.65f,.4f,-.35f),Mathf.Max(4.5f,5.25f/world.Cam.aspect),0,54);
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
        foreach(var cohort in teachingGroups)cohort.TickTimetable(Time.deltaTime);
        bool ready=teachingGroups[0].AllAtDestination && teachingGroups[1].AllAtDestination;
        switch(State.timetableStage){
            case 0:
                if(ready)State.StartScheduledClass();
                break;
            case 1:
                if(CampusClock.CampusMinutes<State.timetableStart+AcademicState.TimetableLessonMinutes)return;
                State.RingScheduledBell();
                foreach(var cohort in teachingGroups)cohort.StartScheduledRest(false);
                if(IsTeachingFloor)CampusSound.Play("bell");
                break;
            case 2:
                if(!ready || !State.AdvanceTimetable())return;
                for(int i=0;i<teachingGroups.Length;i++)teachingGroups[i].ExchangeRooms(ScheduledRoom(i),State.TimetableClass(i));
                if(IsTeachingFloor)CampusSound.Play("bell");
                break;
        }
    }

    // Group signs follow the current people across the hall, independently of the camera zoom.
    internal void DrawTimetablePins()
    {
        if(!IsTeachingFloor || teachingGroups==null || chosen!=null || menu!=Flyout.None)return;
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
