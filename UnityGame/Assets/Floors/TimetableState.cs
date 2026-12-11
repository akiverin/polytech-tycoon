using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
internal sealed class CampusLesson
{
    public string room;
    public int teacher, attendance;
}

internal sealed partial class AcademicState
{
    internal const string SecondRoom="1-3-302";
    public static readonly int[] TimetableStarts={540,640,740,870,970,1070};
    public const int TimetableLessonMinutes=90;
    internal const float DismissalWindow=12;
    internal static int GroupPeriods(int group)=>4+group%3;
    internal static int GroupEndMinute(int group)=>TimetableStarts[GroupPeriods(group)-1]+TimetableLessonMinutes;
    internal static bool GroupFinalBell(int group,int bell)=>bell%1440==GroupEndMinute(group);
    internal bool GroupOffCampus(int group)=>timetableEnabled && CampusCommute.Minute>=GroupEndMinute(group)+DismissalWindow;
    internal static bool PrimaryClassrooms(string room)=>room==FirstRoom || room==SecondRoom;
    public bool timetableEnabled,timetableEverStarted;
    public string manualRoom;
    public int manualStart,manualEnd,soloNextBell;
    public int timetableStage,timetableRound,timetableStart,timetableFirstSlot,timetableLastIncome;
    public int timetableAttendanceA,timetableAttendanceB,timetableTeacherA,timetableTeacherB;
    public int timetableLunchSeats,timetableDinersMask,legacyRestMask;
    public string campusLunchRoom;
    public List<CampusLesson> activeLessons=new();

    internal bool IsRoomTeaching(string id)=>!timetableEnabled
        ?manualRoom==id && CampusClock.CampusMinutes>=manualStart
        :timetableStage==1 && activeLessons.Exists(lesson=>lesson.room==id);

    Dictionary<string,int> groupByRoom;
    int indexedRooms=-1;
    internal int GroupForRoom(string id)
    {
        if(groupByRoom==null || indexedRooms!=rooms.Count){
            groupByRoom??=new Dictionary<string,int>(StringComparer.Ordinal);
            groupByRoom.Clear();
            foreach(var room in rooms)
                if(room.kind=="class")groupByRoom[room.id]=groupByRoom.Count;
            indexedRooms=rooms.Count;
        }
        if((timetableRound&1)!=0 && groupByRoom.ContainsKey(FirstRoom) && groupByRoom.ContainsKey(SecondRoom))
            id=id==FirstRoom?SecondRoom:id==SecondRoom?FirstRoom:id;
        return groupByRoom.TryGetValue(id,out int group)?group:groupByRoom.Count;
    }

    internal void RestoreLessonRoster()
    {
        activeLessons??=new List<CampusLesson>();
        if(!timetableEnabled)return;
        if(timetableStage==1 && activeLessons.Count==0){
            var a=TimetableClass(0);var b=TimetableClass(1);
            if(a!=null)activeLessons.Add(new CampusLesson{room=a.id,teacher=timetableTeacherA,attendance=timetableAttendanceA});
            if(b!=null)activeLessons.Add(new CampusLesson{room=b.id,teacher=timetableTeacherB,attendance=timetableAttendanceB});
        }
        if(timetableStage==2 && diningMask!=0)campusLunchRoom=TimetableClass(timetableRound&1)?.id;
    }

    internal static bool IsLunchMinute(int minute)
    {
        int local = minute % 1440;
        return local >= 830 && local < 870;
    }

    int MealChoices(int count,int start,int rotation,int bell)
    {
        var kitchen=Get("1-3-service");
        if(kitchen==null || kitchen.food<=0 || count<=0)return 0;
        bool lunch=IsLunchMinute(bell);
        // Students leave for the evening after the last pair.
        if(bell%1440>=TimetableStarts[TimetableStarts.Length-1]+TimetableLessonMinutes)return 0;
        int guests=lunch?Math.Min(count, Math.Max(2,count-1)+kitchen.menu):
            Math.Min(count,1+(kitchen.service>=1 && count>=6?1:0));
        guests=Math.Min(GroupSize,Math.Min(guests,Math.Min(kitchen.food,kitchen.DiningSeats+(lunch?2:0)+kitchen.service)));
        int mask=0;
        for(int i=0;i<guests;i++)mask |= 1<<(start+(rotation+i)%count);
        return mask;
    }
    internal int SplitFirstBreak(int count,int start)
    {
        int attendees=((1<<count)-1)<<start;
        int dining=MealChoices(count,start,lessons%GroupSize*3,manualEnd);
        legacyRestMask=attendees & ~dining;
        return dining;
    }

    static int CampusMinute=>(int)CampusClock.CampusMinutes;
    public int TimetableGroupRoom(int group)=>((timetableRound+group)&1)==0?1301:1302;
    public RoomProgress TimetableClass(int group)=>Get(TimetableGroupRoom(group)==1301?FirstRoom:SecondRoom);
    public string TimetableRequirement
    {
        get{
            if(!timetableEnabled && !string.IsNullOrEmpty(manualRoom))return "Дождитесь звонка в "+SlotTime(manualEnd);
            if(StudyGroups<2)return "Откройте вторую аудиторию";
            if(!timetableEnabled && (diningMask!=0 || legacyRestMask!=0))return "Дождитесь окончания перемены";
            return "";
        }
    }
    public bool TimetableRunning=>timetableEnabled && TimetableRequirement.Length==0;
    public string TimetableSummary=>!timetableEnabled?StudyGroups+" учебных групп":
        !TimetableRunning?TimetableRequirement:timetableStage==1?"Идут занятия · "+activeLessons.Count+" ауд.":
        timetableStage==2?"Перемена · обед и отдых":CampusMinute<timetableStart?"Следующая пара в "+SlotTime(timetableStart):"Группы занимают места";
    public static string SlotTime(int minutes)=>((minutes/60)%24).ToString("00")+":"+(minutes%60).ToString("00");

    internal static int SlotForArrival(int now)
    {
        int day=now/1440*1440;
        foreach(int slot in TimetableStarts)
            if(now<=day+slot)return day+slot;
        return day+1440+TimetableStarts[0];
    }
    // A throttled Web tab or a long walk can cross the bell between frames.
    // Keep an ongoing period and skip only periods which have already ended.
    static int ReachableBell(int candidate,int now)
    {
        return SlotForArrival(Math.Max(candidate,now-TimetableLessonMinutes+1));
    }

    static int SoloBell(int candidate)
    {
        return candidate%1440<GroupEndMinute(0)?candidate:
            (candidate/1440+1)*1440+TimetableStarts[0];
    }

    int NextTeachingBell(int candidate)
    {
        int day=candidate/1440;
        while(candidate/1440==day){
            foreach(var room in rooms)
                if(room.kind=="class" && Teacher(room.instructor)!=null && candidate%1440<GroupEndMinute(GroupForRoom(room.id)))
                    return candidate;
            candidate=SlotForArrival(candidate+1);
        }
        return candidate;
    }

    public bool StartTimetable()
    {
        if(timetableEnabled || TimetableRequirement.Length!=0)return false;
        timetableEnabled=timetableEverStarted=true;timetableStage=0;
        timetableStart=NextTeachingBell(soloNextBell>0?ReachableBell(soloNextBell,CampusMinute):SlotForArrival(CampusMinute));
        soloNextBell=0;attended=0;
        if(timetableFirstSlot==0)timetableFirstSlot=timetableStart;
        Save();return true;
    }

    internal void PrepareSoloBell()
    {
        if(soloNextBell!=0 || timetableEnabled || !string.IsNullOrEmpty(manualRoom) || string.IsNullOrEmpty(assigned))return;
        soloNextBell=SoloBell(SlotForArrival(CampusMinute));
        Save();
    }

    internal bool AcceptManualClass(RoomProgress room)
    {
        if(room==null || Teacher(room.instructor)==null || room.id!=assigned || timetableEnabled ||
            !string.IsNullOrEmpty(manualRoom) || diningMask!=0 || legacyRestMask!=0)return false;
        PrepareSoloBell();
        soloNextBell=SoloBell(ReachableBell(soloNextBell,CampusMinute));
        if(CampusMinute<soloNextBell)return false;
        manualRoom=room.id;manualStart=soloNextBell;manualEnd=manualStart+TimetableLessonMinutes;
        NoteFirstCampusBell(0,manualStart);
        soloNextBell=SoloBell(SlotForArrival(manualEnd));
        Save();return true;
    }

    internal void PauseGroups()
    {
        if(timetableStage==2)timetableRound++;
        timetableEnabled=false;timetableEverStarted=true;timetableStage=0;
        activeLessons.Clear();campusLunchRoom=null;
        timetableLunchSeats=timetableDinersMask=0;attended=0;
        if(Get(FirstRoom)?.instructor>=0)assigned=FirstRoom;
        Save();
    }
    internal void StartScheduledClass()
    {
        if(timetableStage!=0 || !TimetableRunning || CampusMinute<timetableStart)return;
        int reachable=NextTeachingBell(ReachableBell(timetableStart,CampusMinute));
        if(CampusMinute<reachable){
            if(timetableStart!=reachable){timetableStart=reachable;Save();}
            return;
        }
        timetableStart=reachable;
        activeLessons.Clear();
        foreach(var classroom in rooms){
            if(classroom.kind!="class" || Teacher(classroom.instructor)==null)continue;
            int group=GroupForRoom(classroom.id);
            if(timetableStart%1440>=GroupEndMinute(group))continue;
            int present=classroom.Enrolment-TransitLateCount(group,timetableStart)*(classroom.lectureHall?2:1);
            NoteFirstCampusBell(group,timetableStart);
            activeLessons.Add(new CampusLesson{room=classroom.id,teacher=classroom.instructor,attendance=Math.Min(present,classroom.Seats)});
        }
        timetableStage=1;Save();
    }
    (int revenue,int teachingCost) PriceScheduledClass(CampusLesson lesson)
    {
        var room=Get(lesson.room);
        if(room==null || room.instructor!=lesson.teacher || Teacher(lesson.teacher)==null)return (0,0);
        // Defer wear until the whole parallel bell has been priced.
        int count=Math.Clamp(lesson.attendance,0,room.Seats);
        int revenue=count*Tuition(room);
        return (revenue,Math.Min(revenue,LessonOperatingCost(count,room.equipment)));
    }
    internal void RingScheduledBell()
    {
        if(timetableStage!=1 || CampusMinute<timetableStart+TimetableLessonMinutes)return;
        int revenue=0,teachingCost=0;
        foreach(var lesson in activeLessons){
            var price=PriceScheduledClass(lesson);
            revenue+=price.revenue;teachingCost+=price.teachingCost;
        }
        timetableLastIncome=Math.Max(0,revenue-teachingCost);
        ReceiveTuition(revenue,teachingCost);
        foreach(var lesson in activeLessons){
            var room=Get(lesson.room);
            if(room?.instructor==lesson.teacher)RecordTeaching(room,Math.Clamp(lesson.attendance,0,room.Seats));
        }
        int bell=timetableStart+TimetableLessonMinutes;
        var nearCanteen=activeLessons.FindAll(lesson=>lesson.room.StartsWith("1-3-",StringComparison.Ordinal)
            && !GroupFinalBell(GroupForRoom(lesson.room),bell));
        var lunch=nearCanteen.Count==0?null:nearCanteen[timetableRound%nearCanteen.Count];
        timetableDinersMask=MealChoices(lunch?.attendance??0,0,timetableRound%GroupSize*3,bell);
        campusLunchRoom=timetableDinersMask==0?null:lunch.room;
        timetableLunchSeats=0;
        for(int mask=timetableDinersMask;mask!=0;mask&=mask-1)timetableLunchSeats++;
        if(timetableDinersMask!=0){
            diningSession=lessons;diningRoom="1-3-service";
            diningMask=timetableDinersMask;pendingMeals=diningMask;diningServed=0;diningRevenue=0;
        }
        timetableStage=2;
        Save();
    }
    internal bool AdvanceTimetable(bool rested)
    {
        if(timetableStage!=2)return false;
        int bell=timetableStart+TimetableLessonMinutes;
        int next=NextTeachingBell(SlotForArrival(bell));
        if(next/1440!=timetableStart/1440){
            if(!rested && CampusMinute<bell+6)return false;
        }else if(CampusMinute<next && (!rested || diningMask!=0 || CampusMinute<next-4)){
            // Leave the lounge before the next class without making every group wait for the canteen.
            return false;
        }
        ClearDining();
        activeLessons.Clear();campusLunchRoom=null;
        timetableRound++;timetableStart=NextTeachingBell(ReachableBell(next,CampusMinute));
        timetableStage=0;timetableLunchSeats=0;timetableDinersMask=0;Save();return true;
    }
}
