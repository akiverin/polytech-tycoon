using System.Collections.Generic;
using UnityEngine;

public sealed partial class CampusFloors
{
    readonly List<CohortJourney> teachingGroups=new();
    readonly CohortJourney.FloorTraffic hallTraffic=new();
    FloorPlan groupsFloor;
    int rosterRooms=-1;
    string groupsLunch;
    bool groupsStarted;
    public string ScheduleCaption=>State.TimetableSummary;
    internal FloorPlan ViewedFloor=>plan;
    internal string ManualLessonCaption=>CampusClock.CampusMinutes<State.manualStart?"Начало в "+AcademicState.SlotTime(State.manualStart):"Пара до "+AcademicState.SlotTime(State.manualEnd);
    void BeginManualLesson(RoomProgress room)
    {
        if(lesson!=null || journey==null || journey.RoomId!=room.id || !State.AcceptManualClass(room))return;
        lesson=room;
        if(IsInside && journey.OnPlan(plan))CampusSound.Play("bell");
    }

    void FocusBreak(bool food)
    {
        if(!IsTeachingFloor)return;
        var kitchen=System.Array.Find(plan.rooms,r=>r.kind=="canteen");
        var target=food && kitchen!=null?kitchen.Position:CampusStudios.LoungeBounds(plan,State.LoungeSeats(plan)).center;
        FrameFloorPoint(target+Vector3.up*.35f,Mathf.Max(3.5f,3.6f/world.Cam.aspect));
    }
    bool IsTeachingFloor=>plan!=null && plan.building==1 && plan.level==3;

    void ShowScheduledGroups()
    {
        foreach(var cohort in teachingGroups)cohort.Show(cohort.OnPlan(plan));
    }

    void AddTeachingGroup(FloorPlan floor,CampusRoom room)
    {
        var record=State.Get(room.Key);
        if(record?.kind!="class")return;
        if(!State.timetableEnabled && record.id==State.assigned)return;
        var current=teachingGroups.Find(cohort=>cohort.RoomId==room.Key);
        if(current!=null){current.UpdateScheduledSeats(record.Seats);return;}
        var group=new CohortJourney(world,material,floor,room,record,State,false,false,State.GroupForRoom(room.Key));
        teachingGroups.Add(group);
        if(State.GroupOffCampus(group.GroupLabelIndex))group.SetOffCampus();
        else if(State.timetableStage==2)group.StartScheduledRest(true);
        group.Show(group.OnPlan(plan));
    }

    void SetUpTimetable(bool refresh=false)
    {
        if(!refresh && groupsFloor==plan && rosterRooms==State.rooms.Count && groupsLunch==State.campusLunchRoom &&
            groupsStarted==State.timetableEnabled)return;
        PrepareFloorResources();
        groupsFloor=plan;rosterRooms=State.rooms.Count;groupsLunch=State.campusLunchRoom;
        groupsStarted=State.timetableEnabled;
        for(int i=teachingGroups.Count-1;i>=0;i--){
            var group=teachingGroups[i];
            bool sharesSolo=!groupsStarted && group.RoomId==State.assigned;
            if(!sharesSolo && (group.OnPlan(plan) || group.RoomId==groupsLunch))continue;
            group.Dispose();teachingGroups.RemoveAt(i);
        }
        // Keep only viewed floors and the active canteen animated. Academic receipts for other floors
        // are settled by AcademicState even when the map or another building is being viewed.
        if(plan!=null)
            foreach(var room in plan.rooms)
                if(room.kind=="class")AddTeachingGroup(plan,room);
        if(!IsTeachingFloor && !string.IsNullOrEmpty(groupsLunch)){
            var foodFloor=System.Array.Find(catalog.floors,p=>p.building==1 && p.level==3);
            var room=System.Array.Find(foodFloor.rooms,r=>r.Key==groupsLunch);
            if(room!=null)AddTeachingGroup(foodFloor,room);
        }
        ShowScheduledGroups();
    }

    void PrepareHallTraffic()
    {
        hallTraffic.Begin();
        foreach(var group in teachingGroups)
            group.RegisterTraffic(group.OnPlan(plan)?hallTraffic:null);
    }

    void ShowWaitingGroups()
    {
        SetUpTimetable();
        PrepareHallTraffic();
        foreach(var group in teachingGroups)group.TickTimetable(Time.deltaTime);
    }

    void TickTimetableWorld()
    {
        SetUpTimetable();
        PrepareHallTraffic();
        float pace=State.timetableStage==1?1f:State.timetableStage==2 &&
            !AcademicState.IsLunchMinute(State.timetableStart+AcademicState.TimetableLessonMinutes)?4.2f:2.9f;
        bool ready=true;
        foreach(var cohort in teachingGroups){
            cohort.TickTimetable(Time.deltaTime*pace);
            ready&=cohort.AllAtDestination;
        }
        switch(State.timetableStage){
            case 0:
                State.StartScheduledClass();
                break;
            case 1:
                if(CampusClock.CampusMinutes<State.timetableStart+AcademicState.TimetableLessonMinutes){
                    foreach(var cohort in teachingGroups)cohort.TryRestroomVisit();
                    return;
                }
                State.RingScheduledBell();
                foreach(var cohort in teachingGroups)cohort.StartScheduledRest(false);
                // Sales are still animated if the player is using a menu or inspecting another floor.
                SetUpTimetable();
                if(IsInside)CampusSound.Play("bell");
                break;
            case 2:
                if(!State.AdvanceTimetable(ready))return;
                foreach(var group in teachingGroups){
                    var roomId=group.RoomId;
                    var record=State.Get(roomId);
                    if(IsTeachingFloor && State.Get(AcademicState.FirstRoom)!=null && State.Get(AcademicState.SecondRoom)!=null){
                        if(roomId==AcademicState.FirstRoom)record=State.Get(AcademicState.SecondRoom);
                        else if(roomId==AcademicState.SecondRoom)record=State.Get(AcademicState.FirstRoom);
                    }
                    var room=group.OnPlan(plan)?System.Array.Find(plan.rooms,r=>r.Key==record.id):null;
                    if(room!=null)group.ExchangeRooms(room,record);
                }
                SetUpTimetable();
                if(IsInside)CampusSound.Play("bell");
                break;
        }
    }

    bool DrawGroupLabels=>State.TimetableRunning && CampusCommute.StudentsOnCampus && world.Cam.orthographicSize<=16f;

    internal void DrawTimetablePins()
    {
        if(!DrawGroupLabels || chosen!=null || menu!=Flyout.None)return;
        if(IsTeachingFloor && State.timetableStage==2){
            float x=Width*.5f-102,y=Height-75;
            if(Button(new Rect(x,y,86,24),"К раздаче",false,State.Get("1-3-service")!=null))FocusBreak(true);
            if(Button(new Rect(x+91,y,113,24),"В коворкинг"))FocusBreak(false);
        }
        foreach(var cohort in teachingGroups){
            if(!cohort.OnPlan(plan) || !cohort.MapPin(world.Cam,out var point,out string phrase))continue;
            float x=point.x/scale,y=(Screen.height-point.y)/scale;
            float width=phrase.EndsWith("Коворкинг")?133:111;
            var chip=new Rect(x-width*.5f,y-19,width,16);
            if(occupied.Exists(other=>other.Overlaps(chip)))chip.y-=18;
            if(chip.x<4 || chip.xMax>Width-4 || chip.y<63 || chip.yMax>Height-52 || FloorRailRect().Overlaps(chip) ||
                occupied.Exists(other=>other.Overlaps(chip)))continue;
            occupied.Add(chip);
            Fill(chip,cohort.GroupLabelIndex%2==0?CampusPalette.Mint:CampusPalette.Violet,5);
            Label(chip,phrase,10,true,true,CampusPalette.Navy);
        }
    }
}
