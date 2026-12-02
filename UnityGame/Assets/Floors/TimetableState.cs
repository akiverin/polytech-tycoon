using System;
using UnityEngine;

internal sealed partial class AcademicState
{
    internal const string SecondRoom="1-3-302";
    public static readonly int[] TimetableStarts={540,640,740,870,970,1070};
    public const int TimetableLessonMinutes=90;
    public bool timetableEnabled,timetableEverStarted;
    public string manualRoom;
    public int manualStart,manualEnd,soloNextBell;
    public int timetableStage,timetableRound,timetableStart,timetableFirstSlot,timetableLastIncome;
    public int timetableAttendanceA,timetableAttendanceB,timetableTeacherA,timetableTeacherB;
    public int timetableLunchSeats,timetableDinersMask,legacyRestMask;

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
        guests=Math.Min(guests,Math.Min(kitchen.food,kitchen.DiningSeats+(lunch?2:0)+kitchen.service));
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
            if(!timetableEnabled && !timetableEverStarted && Level<2)return "Достигните уровня университета 2";
            var a=Get(FirstRoom);var b=Get(SecondRoom);
            if(a==null || b==null)return "Откройте аудитории 1301 и 1302";
            if(staff.Count<2)return "Наймите второго преподавателя";
            if(Teacher(a.instructor)==null || Teacher(b.instructor)==null || a.instructor==b.instructor)
                return "Назначьте разных преподавателей в 1301 и 1302";
            if(!timetableEnabled && (diningMask!=0 || legacyRestMask!=0))return "Дождитесь окончания перемены";
            return "";
        }
    }
    public bool TimetableRunning=>timetableEnabled && TimetableRequirement.Length==0;
    public string TimetableSummary=>!timetableEnabled?"Две группы · 1301 и 1302":
        !TimetableRunning?TimetableRequirement:timetableStage==1?"Идут две пары":
        timetableStage==2?"Перемена · обед и отдых":CampusMinute<timetableStart?"Следующая пара в "+SlotTime(timetableStart):"Группы занимают места";
    public string TimetableAction=>timetableEnabled?"Показать группы":timetableEverStarted?"Возобновить расписание":"Показать учебный этаж";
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

    public bool StartTimetable()
    {
        if(timetableEnabled || TimetableRequirement.Length!=0)return false;
        timetableEnabled=timetableEverStarted=true;timetableStage=0;
        timetableStart=soloNextBell>0?ReachableBell(soloNextBell,CampusMinute):SlotForArrival(CampusMinute);
        soloNextBell=0;attended=0;
        if(timetableFirstSlot==0)timetableFirstSlot=timetableStart;
        Save();return true;
    }

    internal void PrepareSoloBell()
    {
        if(soloNextBell!=0 || timetableEnabled || !string.IsNullOrEmpty(manualRoom) || string.IsNullOrEmpty(assigned))return;
        soloNextBell=SlotForArrival(CampusMinute);
        Save();
    }

    internal bool AcceptManualClass(RoomProgress room)
    {
        if(room==null || Teacher(room.instructor)==null || room.id!=assigned || timetableEnabled ||
            !string.IsNullOrEmpty(manualRoom) || diningMask!=0 || legacyRestMask!=0)return false;
        PrepareSoloBell();
        soloNextBell=ReachableBell(soloNextBell,CampusMinute);
        if(CampusMinute<soloNextBell)return false;
        manualRoom=room.id;manualStart=soloNextBell;manualEnd=manualStart+TimetableLessonMinutes;
        soloNextBell=SlotForArrival(manualEnd);
        Save();return true;
    }

    internal void PauseGroups()
    {
        if(timetableStage==2)timetableRound++;
        timetableEnabled=false;timetableEverStarted=true;timetableStage=0;
        timetableLunchSeats=timetableDinersMask=0;attended=0;
        if(Get(FirstRoom)?.instructor>=0)assigned=FirstRoom;
        Save();
    }
    internal void StartScheduledClass()
    {
        if(timetableStage!=0 || !TimetableRunning || CampusMinute<timetableStart)return;
        timetableStart=ReachableBell(timetableStart,CampusMinute);
        if(CampusMinute<timetableStart)return;
        var a=TimetableClass(0);var b=TimetableClass(1);
        timetableTeacherA=a.instructor;timetableTeacherB=b.instructor;
        timetableAttendanceA=Math.Min(GroupSize,a.Seats);timetableAttendanceB=Math.Min(GroupSize,b.Seats);
        timetableStage=1;Save();
    }
    int PayScheduledClass(int group,int teacher,int attendance)
    {
        var room=TimetableClass(group);
        if(room==null || room.instructor!=teacher || Teacher(teacher)==null)return 0;
        int income=Math.Min(room.Seats,attendance)*Tuition(room);
        Receive(CashLine.Tuition,income);RecordTeaching(room);return income;
    }
    internal void RingScheduledBell()
    {
        if(timetableStage!=1 || CampusMinute<timetableStart+TimetableLessonMinutes)return;
        timetableLastIncome=PayScheduledClass(0,timetableTeacherA,timetableAttendanceA)
                          +PayScheduledClass(1,timetableTeacherB,timetableAttendanceB);
        int lunchGroup=timetableRound&1;
        int attendance=lunchGroup==0?timetableAttendanceA:timetableAttendanceB;
        timetableDinersMask=MealChoices(attendance,0,timetableRound%GroupSize*3,timetableStart+TimetableLessonMinutes);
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
        int next=SlotForArrival(timetableStart+TimetableLessonMinutes);
        // Leave the lounge a few minutes before the next class. An unfinished
        // trip to the canteen cannot postpone every other student's lesson.
        if(CampusMinute<next && (!rested || diningMask!=0 || CampusMinute<next-4))return false;
        ClearDining();
        timetableRound++;timetableStart=ReachableBell(next,CampusMinute);
        timetableStage=0;timetableLunchSeats=0;timetableDinersMask=0;Save();return true;
    }
}
