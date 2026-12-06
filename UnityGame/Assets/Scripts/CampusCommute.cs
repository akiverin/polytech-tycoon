using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// All passengers use the same two platforms, doors and crossing as the street simulation.
internal sealed class CampusCommute : MonoBehaviour
{
    const int EveningWalk=1182, MorningHandoff=525;
    const float BoardMinutes=2.05f, PlatformPace=1.35f, Stagger=.72f;
    const float CampusPace=2.8f, BriskPace=3.55f, StairPace=.82f;
    static readonly Vector3 EntryOut=Vector3.ProjectOnPlane(CampusSite.EntryFoot-CampusSite.EntryDoor,Vector3.up).normalized;

    internal static readonly Vector3 Entrance=CampusSite.EntryFoot;
    internal static readonly Vector3 Threshold=CampusSite.EntryDoor;
    static readonly CampusFootpath EntranceStairs=new CampusFootpath(
        new[]{Entrance}.Concat(CampusSite.EntrySteps).ToArray());
    internal static float StairMetres=>EntranceStairs.Length;
    internal static float StairMinutes=>TravelMinutes(StairMetres,StairPace);
    static CampusFootpath publicApproach;

    internal static Vector3 SampleStairs(float progress,float lane=0)
        =>EntranceStairs.At(EntranceStairs.Length*progress)+CampusSite.EntryAcross*lane;

    static float TravelMinutes(float metres,float pace)=>metres*CampusClock.MinutesPerSecond/pace;

    internal static bool NearEntrance(Vector3 feet)
    {
        var offset=feet-Entrance;
        return Mathf.Abs(Vector3.Dot(offset,EntryOut))<3.6f &&
            Mathf.Abs(Vector3.Dot(offset,Vector3.Cross(EntryOut,Vector3.up)))<2.1f &&
            feet.y<Threshold.y+.3f;
    }

    internal static float EntranceSpeed(Vector3 feet,float flatPace=CampusPace)
    {
        if(!NearEntrance(feet))return flatPace;
        var along=Vector3.Dot(feet-Entrance,EntryOut);
        return Mathf.SmoothStep(StairPace,flatPace,Mathf.InverseLerp(.16f,1.9f,along));
    }

    internal static bool ArrivingOutside(int profile)
    {
        if(!instance || instance.arriving==null || profile<0 || profile>=instance.arriving.Length)return false;
        int group=profile/AcademicState.GroupSize,person=profile%AcademicState.GroupSize;
        if(group>=instance.state.StudyGroups)return false;
        if(instance.plannedDay!=CampusClock.DayIndex)
            return Minute<AcademicState.CampusEntryMinute(instance.state.TransitToday,group,person);
        return instance.arriving[profile];
    }

    static readonly CampusFootpath[] leisurePaths=new CampusFootpath[5];
    static CampusCommute instance;
    CampusWorld world;
    AcademicState state;
    CampusActor[] students;
    CampusVenue?[] eveningPlans;
    bool[] eveningPlanned,arriving,morningSeen,arrived,departed;
    float[] doorDelay;
    int plannedDay;
    float firstMinute;
    readonly Dictionary<CampusActor,EmployeePass> employees=new();

    sealed class EmployeePass
    {
        internal readonly int Day=CampusClock.DayIndex;
        internal readonly float Opened=Minute;
        internal bool Seen,Arrived,Departed;
        internal float Delay;
    }

    internal static float Minute=>(float)(CampusClock.CampusMinutes%1440);
    internal static bool StudentsOnCampus=>Minute>=MorningHandoff && Minute<EveningWalk;

    internal void Init(CampusWorld view,AcademicState game)
    {
        instance=this;world=view;state=game;
        CampusTravelArt.BuildScooterStand(transform);
        students=new CampusActor[3*AcademicState.GroupSize];
        eveningPlans=new CampusVenue?[students.Length];
        eveningPlanned=new bool[students.Length];
        arriving=new bool[students.Length];
        morningSeen=new bool[students.Length];
        arrived=new bool[students.Length];
        departed=new bool[students.Length];
        doorDelay=new float[students.Length];
        CampusEntranceFlow.Reset();
        for(int i=0;i<students.Length;i++){
            students[i]=CampusSprites.Student(transform,i,Threshold,1.45f+(i%3)*.035f);
            students[i].Profile=i;students[i].IsEnrolled=true;
            students[i].gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        if(instance!=this)return;
        instance=null;
        CampusEntranceFlow.Reset();
    }

    void Update()
    {
        if(students==null || !CampusSession.Running)return;
        float minute=Minute;
        int tier=state.TransitToday;
        int day=CampusClock.DayIndex;
        if(plannedDay!=day){
            plannedDay=day;firstMinute=minute;
            System.Array.Clear(eveningPlanned,0,eveningPlanned.Length);
            System.Array.Clear(arriving,0,arriving.Length);
            System.Array.Clear(morningSeen,0,morningSeen.Length);
            System.Array.Clear(arrived,0,arrived.Length);
            System.Array.Clear(departed,0,departed.Length);
            System.Array.Clear(doorDelay,0,doorDelay.Length);
            CampusEntranceFlow.Reset();
            System.Array.Clear(eveningPlans,0,eveningPlans.Length);
        }
        int size=Mathf.Clamp(state.StudyGroups,1,3)*AcademicState.GroupSize;
        for(int i=0;i<students.Length;i++){
            var rider=students[i];
            bool visible=false;
            arriving[i]=false;
            if(i<size){
                int group=i/AcademicState.GroupSize,person=i%AcademicState.GroupSize;
                float entry=AcademicState.CampusEntryMinute(tier,group,person);
                int line=group%2*2,sequence=person;
                bool publicMorning=minute<AcademicState.TimetableStarts[0] && MorningRide(tier,group,person,ref entry,out line,out sequence);
                bool morning=!arrived[i] && minute<entry;
                int bell=AcademicState.GroupEndMinute(group);
                float leave=bell+4.4f+person*.53f;
                if(!arrived[i] && (CampusEntranceFlow.Active(rider,true) || !morning && morningSeen[i])){
                    CompleteArrival(i,rider);
                    continue;
                }
                if(!morning && !arrived[i])arrived[i]=true;
                arriving[i]=morning;
                if(!morning && minute<leave){
                    if(i<16 && minute<560)state.CreditTransit(1<<i,true);
                    if(rider.gameObject.activeSelf)rider.gameObject.SetActive(false);
                    continue;
                }
                if(!eveningPlanned[i] && minute>=bell){
                    eveningPlanned[i]=true;
                    if((person+group*3+day)%5==0)
                        eveningPlans[i]=EveningVenue(person,group);
                }
                var venue=eveningPlans[i];
                bool forecourtOnly=venue.HasValue && !morning;
                float departure=venue.HasValue?leave+StairMinutes+2*VisitTravelMinutes(venue.Value)+10+(person%4)*2:leave;
                departure+=doorDelay[i];
                bool publicRoute=morning?publicMorning:
                    EveningRide(tier,group,person,departure,out line,out sequence,forecourtOnly);
                // Rain changes clothing, not the itinerary or the origin of a bicycle trip.
                CampusRide gear=publicRoute?CampusRide.OnFoot:CampusTravelArt.RideFor(rider.Look,day);
                bool alongShore=!publicRoute && (i+i/AcademicState.GroupSize+day)%4==0;
                if(!morning && !departed[i]){
                    float doorStart=venue.HasValue?leave:publicRoute?new WalkToStop(false,line,sequence,departure).leave:WalkLeave(sequence,departure);
                    if(firstMinute<=doorStart+CampusEntranceFlow.Minutes+5 && minute>=doorStart){
                        rider.SetRide(CampusRide.OnFoot);
                        visible=CampusEntranceFlow.Cross(rider,false,Time.deltaTime,world.Cam,out departed[i]);
                        if(departed[i])doorDelay[i]=Mathf.Max(0,minute-doorStart-StairMinutes);
                        if(rider.gameObject.activeSelf!=visible)rider.gameObject.SetActive(visible);
                        continue;
                    }
                    if(minute<doorStart){
                        if(rider.gameObject.activeSelf)rider.gameObject.SetActive(false);
                        continue;
                    }
                    departed[i]=true;
                }
                leave+=doorDelay[i];
                float walkHome=forecourtOnly && publicRoute?new WalkToStop(false,line,sequence,departure,true).leave:
                    WalkLeave(sequence,departure);
                if(forecourtOnly && SampleLeisure(venue.Value,person,leave+StairMinutes,walkHome,out var leisure,out bool walking)){
                    rider.SetRide(CampusRide.OnFoot);
                    visible=PlaceRider(rider,leisure,LeisureCaption(venue.Value),walking);
                }else if(Sample(line,sequence,entry,publicRoute,gear,departure,alongShore,out var spot,out string activity,out bool waits,out bool onboard,out bool cycling,forecourtOnly)){
                    CampusRide riding=waits || onboard || !cycling?CampusRide.OnFoot:gear;
                    rider.SetRide(riding);
                    if(!onboard){
                        if(morning && CampusEntranceFlow.StairTarget(spot) && morningSeen[i]){
                            CompleteArrival(i,rider);
                            continue;
                        }
                        float flatPace=morning && publicRoute?BriskPace:CampusPace;
                        visible=PlaceRider(rider,spot,activity,!waits,riding!=CampusRide.OnFoot,flatPace);
                        if(morning && visible)morningSeen[i]=true;
                    }
                }
                // The original save ledger assigns its first 16 flags to students and the next flags to staff.
                if(i<16)LogPassenger(i,line,sequence,entry,publicRoute,gear,minute,departure,alongShore,forecourtOnly);
            }
            if(rider.gameObject.activeSelf!=visible)rider.gameObject.SetActive(visible);
        }
        foreach(var faculty in state.staff){
            if(faculty.faculty>=AcademicState.BaseFacultyCount || FacultyParking.Drives(faculty.faculty))continue;
            int id=faculty.faculty, line=2+id%2, person=EmployeeQueue(CampusJob.Faculty,id/2);
            LogPassenger(16+id,line,person,EmployeeEntry(person),AvailableEveningRide(tier,line,person,EveningWalk),CampusRide.OnFoot,minute);
        }
        for(int i=0;i<(state.cleaners?.Count??0);i++){
            int line=1+i%3,person=EmployeeQueue(CampusJob.Cleaner,3+i%2);
            LogPassenger(24+i,line,person,EmployeeEntry(person),AvailableEveningRide(tier,line,person,EveningWalk),CampusRide.OnFoot,minute);
        }
    }

    internal static float ForecourtGap=>CampusClock.Raining?.66f:.53f;

    bool PlaceRider(CampusActor rider,Vector3 position,string activity,bool walking,bool rolling=false,float flatPace=CampusPace)
    {
        Vector3 current=rider.transform.position;
        bool joining=!rider.gameObject.activeSelf;
        float gap=rolling?.67f:ForecourtGap;
        if(joining){
            CampusPedestrians.Stop(rider);
            if(!CampusPedestrians.Admit(rider,position,gap))return false;
        }else{
            var goal=position;
            float pace=rolling?5.2f:Mathf.Min(EntranceSpeed(current,flatPace),EntranceSpeed(goal,flatPace));
            float step=Mathf.Min(.12f,Time.deltaTime)*pace;
            bool recover=walking && activity!="Переходит улицу" && !activity.StartsWith("Садится") && !activity.StartsWith("Выходит");
            position=CampusPedestrians.Advance(rider,current,goal,step,gap,goal,recover);
        }
        Step(rider,position,activity,world.Cam,walking);
        FitDoorway(rider,position.y);
        return true;
    }

    void CompleteArrival(int profile,CampusActor rider)
    {
        rider.SetRide(CampusRide.OnFoot);
        bool visible=CampusEntranceFlow.Cross(rider,true,Time.deltaTime,world.Cam,out bool inside);
        arrived[profile]=inside;arriving[profile]=!inside;
        if(rider.gameObject.activeSelf!=visible)rider.gameObject.SetActive(visible);
    }

    // Boarding slots are independent of group size. The rest arrive from their walking routes.
    static bool MorningRide(int tier,int group,int person,ref float entry,out int line,out int sequence)
    {
        line=group%2*2;sequence=person;
        if(person>=AcademicState.GroupSize-AcademicState.ExpectedLate(tier))return false;
        bool bus=person==2 || person==4, tram=person==5 || person==7;
        if(!bus && !tram)return false;
        int candidate=bus?0:1;
        int seat=2*group+(person==4 || person==7?1:0);
        if(!CampusTraffic.Runs(tier,candidate))return false;
        var crossing=new WalkToStop(true,candidate,seat,0);
        float reachesDoor=crossing.exitCrossing+MinimumPublicWalk;
        float lastArrival=AcademicState.TimetableStarts[0]-.15f;
        if(reachesDoor>lastArrival)return false;
        // Boarding happens on the timetable; the walk follows the actual stop and signal.
        entry=Mathf.Min(lastArrival,Mathf.Max(entry,reachesDoor+.65f));
        line=candidate;sequence=seat;
        return true;
    }

    static bool EveningRide(int tier,int group,int person,float leave,out int line,out int sequence,bool forecourtOnly)
    {
        int home=group%2*2;
        line=home;sequence=person/2;
        int preferred=home+person%2, alternate=home+1-person%2;
        if(AvailableEveningRide(tier,preferred,sequence,leave,forecourtOnly)){line=preferred;return true;}
        if(AvailableEveningRide(tier,alternate,sequence,leave,forecourtOnly)){line=alternate;return true;}
        return false;
    }

    // When the next service is too far away, use a real walking exit instead of an endless queue.
    static bool AvailableEveningRide(int tier,int line,int person,float leave,bool forecourtOnly=false)
    {
        if(!CampusTraffic.Runs(tier,line))return false;
        var walk=new WalkToStop(false,line,person,leave,forecourtOnly);
        return walk.doorTime<Mathf.Min(walk.platform+44f,1315f);
    }

    internal static bool TryLateArrival(AcademicState game,int profile,out int minutes,out Vector3 location)
    {
        location=default;minutes=0;
        int bell=AcademicState.TimetableStarts[0];
        if(game==null || profile<0 || Minute<bell)return false;
        int group=profile/AcademicState.GroupSize,person=profile%AcademicState.GroupSize;
        if(group>=game.StudyGroups)return false;
        int tier=game.TransitToday;
        minutes=Mathf.Max(0,Mathf.CeilToInt(AcademicState.CampusEntryMinute(tier,group,person)-bell));
        if(minutes==0)return false;
        location=CampusTraffic.StopPoint(true,group%2*2+(tier>=2?1:0));
        return true;
    }

    static float EmployeeEntry(int person)=>MorningHandoff-2+.25f*Mathf.Min(person,6);

    void LogPassenger(int id,int line,int sequence,float entry,bool useTransit,CampusRide gear,float minute,float leave=EveningWalk,bool alongShore=false,bool forecourtOnly=false)
    {
        if(minute>=entry && minute<560)state.CreditTransit(1<<id,true);
        if(minute<leave || minute>=1318)return;
        float departure=useTransit?new WalkToStop(false,line,sequence,leave,forecourtOnly).doorTime+BoardMinutes:
            WalkHomeEnd(WalkLeave(sequence,leave),line,gear,alongShore,forecourtOnly);
        if(minute>=departure)state.CreditTransit(1<<id,false);
    }

    static int EmployeeQueue(CampusJob job,int sequence)=>sequence+(job==CampusJob.Cleaner?1:3);

    // Staff use the very same walkers that appear in the rectorate and on the teaching floors.
    internal static bool Staff(CampusActor actor,int cohort,int person,Camera cam,out bool aboard)
    {
        aboard=false;
        if(!instance)return false;
        int sequence=EmployeeQueue(actor.Job,person);
        int tier=instance.state.TransitToday;
        float entry=EmployeeEntry(sequence), minute=Minute;
        if(!instance.employees.TryGetValue(actor,out var journey) || journey.Day!=CampusClock.DayIndex){
            journey=new EmployeePass();
            instance.employees[actor]=journey;
        }
        bool morning=!journey.Arrived && minute<entry;
        bool route=morning?StaffMorningRide(tier,actor.Job,cohort,person,entry,ref cohort,ref sequence):
            AvailableEveningRide(tier,cohort,sequence,EveningWalk);
        if(!journey.Arrived && !morning){
            if(journey.Seen || CampusEntranceFlow.Active(actor,true)){
                actor.Building=actor.Floor=0;
                actor.gameObject.layer=8;
                actor.SetRide(CampusRide.OnFoot);
                bool outdoors=CampusEntranceFlow.Cross(actor,true,Time.deltaTime,cam,out journey.Arrived);
                aboard=!outdoors;
                return !journey.Arrived;
            }
            journey.Arrived=true;
        }
        if(!morning && minute<EveningWalk)return false;

        bool walkingOutside=actor.gameObject.activeSelf && actor.gameObject.layer==8;
        actor.SetRide(CampusRide.OnFoot);
        actor.Building=actor.Floor=0;
        actor.gameObject.layer=8;
        if(!morning && !journey.Departed){
            float start=route?new WalkToStop(false,cohort,sequence,EveningWalk).leave:WalkLeave(sequence,EveningWalk);
            if(minute<start)return false;
            if(journey.Opened<=start+CampusEntranceFlow.Minutes+5){
                bool outdoors=CampusEntranceFlow.Cross(actor,false,Time.deltaTime,cam,out journey.Departed);
                if(journey.Departed)journey.Delay=Mathf.Max(0,minute-start-StairMinutes);
                aboard=!outdoors;
                return true;
            }
            journey.Departed=true;
        }
        if(!Sample(cohort,sequence,entry,route,CampusRide.OnFoot,EveningWalk+journey.Delay,false,
                   out var spot,out string detail,out bool waiting,out aboard,out _)){
            aboard=true;detail="Ушёл домой";
        }
        if(morning && !aboard && StairTargetForEmployee(actor,journey,spot)){
            bool outdoors=CampusEntranceFlow.Cross(actor,true,Time.deltaTime,cam,out journey.Arrived);
            aboard=!outdoors;
            return !journey.Arrived;
        }
        if(!aboard){
            if(walkingOutside){
                var current=actor.transform.position;
                var limit=Mathf.Min(.12f,Time.deltaTime)*EntranceSpeed(current,route?BriskPace:CampusPace);
                var desired=spot;
                bool recover=!waiting && detail!="Переходит улицу" && !detail.StartsWith("Садится") && !detail.StartsWith("Выходит");
                spot=CampusPedestrians.Advance(actor,current,desired,limit,ForecourtGap,desired,recover);
            }else if(!CampusPedestrians.Admit(actor,spot,ForecourtGap))aboard=true;
        }
        if(aboard && route)spot=CampusTraffic.StopPoint(Minute<EveningWalk,cohort);
        if(actor.Job==CampusJob.Cleaner){actor.transform.position=spot;actor.Activity=detail;}
        else Step(actor,spot,detail,cam,!waiting && !aboard);
        FitDoorway(actor,spot.y);
        if(morning && !aboard)journey.Seen=true;
        return true;
    }

    static bool StairTargetForEmployee(CampusActor actor,EmployeePass journey,Vector3 position)
        =>CampusEntranceFlow.Active(actor,true) || journey.Seen && CampusEntranceFlow.StairTarget(position);

    static bool StaffMorningRide(int tier,CampusJob job,int originalLine,int person,float entry,ref int line,ref int sequence)
    {
        bool faculty=job==CampusJob.Faculty && originalLine==2 && person==0;
        bool cleaner=job==CampusJob.Cleaner && originalLine==1 && person==3;
        if((!faculty && !cleaner) || !CampusTraffic.Runs(tier,0))return false;
        int seat=faculty?6:7;
        if(new WalkToStop(true,0,seat,0).exitCrossing+MinimumPublicWalk>entry)return false;
        line=0;sequence=seat;
        return true;
    }

    static void FitDoorway(CampusActor actor,float feet)
    {
        // A little ducking under the door frame keeps heads below the vehicle roof.
        float standing=actor.Job==CampusJob.Student?1.45f+(actor.Look%3)*.035f:1.52f;
        if(feet>.23f && (actor.Activity.StartsWith("Садится") || actor.Activity.StartsWith("Выходит")))
            standing=Mathf.Lerp(standing,.97f,Mathf.InverseLerp(.23f,.48f,feet));
        actor.transform.localScale=Vector3.one*standing;
    }

    internal static void Step(CampusActor actor,Vector3 position,string detail,Camera camera,bool walking)
    {
        Vector3 movement=position-actor.transform.position;
        actor.transform.position=position;actor.Activity=detail;
        actor.TravelPose(walking?movement:Vector3.zero,camera);
    }

    readonly struct WalkToStop
    {
        internal readonly Vector3 curb, island, sidewalk;
        internal readonly float leave, reachCrossing, enterCrossing, exitCrossing, platform, doorTime;
        internal readonly int pickup;
        internal readonly bool crossesRoad;

        internal WalkToStop(bool morning,int cohort,int person,float departure,bool forecourtOnly=false)
        {
            int rank=Mathf.Clamp(person,0,morning?7:6);
            float shift=rank*Stagger;
            curb=CampusTraffic.StopPoint(morning,cohort);
            island=CampusTraffic.CrossingPoint(morning,cohort);
            sidewalk=CampusTraffic.PathPoint(CampusTraffic.Crosswalk);
            float across=Vector3.Distance(island,sidewalk);
            crossesRoad=across>=1;
            float crossingMinutes=across/PlatformPace;
            float approachMinutes=Vector3.Distance(curb,island)/PlatformPace;
            int morningArrival=CampusTraffic.RideStart(true,cohort);
            // The after-class walk connects to the same live platform timetable as the vehicles.
            leave=morning?morningArrival+1.42f+shift:departure+shift*.70f;
            reachCrossing=morning?leave+BoardMinutes+approachMinutes:leave+PublicWalkMinutes-(forecourtOnly?StairMinutes:0);
            float mergeDelay=rank*.55f+(cohort%2)*.24f;
            float joinCrossing=reachCrossing+.58f;
            enterCrossing=!crossesRoad?joinCrossing+mergeDelay*.33f:
                CampusTraffic.PedestrianRelease(joinCrossing,crossingMinutes+mergeDelay+.22f)+mergeDelay;
            exitCrossing=enterCrossing+crossingMinutes;
            platform=morning?leave+BoardMinutes:exitCrossing+approachMinutes;
            float ready=platform+.32f+shift*.58f;
            pickup=morning?morningArrival:CampusTraffic.NextRideStart(cohort,ready+BoardMinutes);
            doorTime=morning?leave:Mathf.Max(pickup+1.42f+shift,ready);
        }
    }

    static bool Sample(int cohort,int person,float morningEntry,bool publicRoute,CampusRide gear,float departure,bool alongShore,
        out Vector3 sample,out string activity,out bool waiting,out bool aboard,out bool cycling,bool forecourtOnly=false)
    {
        cohort%=4;
        float now=Minute;
        bool morning=now<morningEntry;
        sample=Entrance;activity="На кампусе";waiting=false;aboard=false;cycling=false;
        if(!morning && now<departure)return false;
        if(!publicRoute)return WalkWithoutRoute(cohort,person,morningEntry,gear,now,departure,alongShore,forecourtOnly,out sample,out activity,out cycling);

        var walk=new WalkToStop(morning,cohort,person,departure,forecourtOnly);
        if(!morning && now<walk.leave)return false;
        CampusTraffic.TryRide(morning,cohort,out var door,out _,walk.pickup);
        Vector3 inside=CampusTraffic.InteriorPoint(morning,cohort);
        Vector3 alongRoad=new Vector3(CampusTraffic.Slope,0,1).normalized;
        Vector3 lineOffset=alongRoad*(cohort%2==0?-.41f:.41f);
        Vector3 queueOffset=CampusTraffic.QueueOffset(cohort,Mathf.Clamp(person,0,morning?7:6));
        string vehicleName=(cohort%2==0)?"автобус":"трамвай";
        if(morning){
            if(now<walk.doorTime){
                aboard=true;sample=CampusTraffic.CarriedPoint(true,cohort,person);activity="Едет в университет";
            }else if(now<walk.platform){
                sample=ThroughDoor((now-walk.doorTime)/BoardMinutes,inside,door,walk.curb);
                activity="Выходит на остановке";
            }else if(now<walk.reachCrossing){
                sample=Between(now,walk.platform,walk.reachCrossing,walk.curb,walk.island+queueOffset);
                activity="Идёт к переходу";
            }else if(now<walk.enterCrossing){
                sample=CrossingQueue(now,walk.enterCrossing,walk.island,queueOffset,lineOffset);
                waiting=now<walk.enterCrossing-.55f;activity=walk.crossesRoad?"Ждёт зелёного сигнала":"Идёт по тротуару";
            }else if(now<walk.exitCrossing){
                sample=Between(now,walk.enterCrossing,walk.exitCrossing,walk.island+lineOffset,walk.sidewalk+lineOffset);
                activity=walk.crossesRoad?"Переходит улицу":"Идёт по тротуару";
            }else{
                sample=StopToEntrance(now-walk.exitCrossing,morningEntry-walk.exitCrossing,
                    walk.sidewalk+lineOffset,CampusPathTraffic.WalkerLane(true,person),true);
                activity="Идёт с остановки в университет";
            }
            return true;
        }

        if(now<walk.reachCrossing){
            sample=StopToEntrance(walk.reachCrossing-now,walk.reachCrossing-walk.leave,
                walk.sidewalk+queueOffset,CampusPathTraffic.WalkerLane(false,person),false,forecourtOnly);
            waiting=now<walk.leave;activity="Идёт к остановке";
        }else if(now<walk.enterCrossing){
            sample=CrossingQueue(now,walk.enterCrossing,walk.sidewalk,queueOffset,lineOffset);
            waiting=now<walk.enterCrossing-.55f;activity=walk.crossesRoad?"Ждёт зелёного сигнала":"Идёт по тротуару";
        }else if(now<walk.exitCrossing){
            sample=Between(now,walk.enterCrossing,walk.exitCrossing,walk.sidewalk+lineOffset,walk.island+lineOffset);
            activity=walk.crossesRoad?"Переходит улицу":"Идёт по тротуару";
        }else if(now<walk.platform){
            sample=Between(now,walk.exitCrossing,walk.platform,walk.island+lineOffset,walk.curb+queueOffset);
            activity="Идёт на платформу";
        }else if(now<walk.doorTime){
            sample=walk.curb+queueOffset;waiting=true;activity="Ждёт на остановке";
        }else if(now<walk.doorTime+BoardMinutes){
            sample=ThroughDoor((now-walk.doorTime)/BoardMinutes,walk.curb+queueOffset,door,inside);
            activity="Садится в "+vehicleName;
        }else{
            aboard=true;sample=CampusTraffic.CarriedPoint(false,cohort,person,walk.pickup);activity="Уезжает из университета";
        }
        return true;
    }

    static float WalkLeave(int person,float departure)=>departure+Mathf.Min(person,6)*.52f;
    static float ApproachMinutes(int line,CampusRide gear)=>TravelMinutes(CampusTravelArt.ApproachMetres(line,gear),
        gear==CampusRide.Bicycle?5.15f:gear==CampusRide.Scooter?4.7f:CampusPace);
    static float DismountMinutes(CampusRide gear,bool alongShore)=>TravelMinutes(CampusTravelArt.DismountMetres(gear,alongShore),CampusPace);
    static float WalkHomeEnd(float start,int line,CampusRide gear,bool alongShore,bool forecourtOnly)
        =>Mathf.Min(start+ApproachMinutes(line,gear)+DismountMinutes(gear,alongShore)+(forecourtOnly?0:StairMinutes),1320f);
    static bool WalkWithoutRoute(int line,int person,float entry,CampusRide gear,float now,float departure,bool alongShore,
        bool forecourtOnly,
        out Vector3 spot,out string activity,out bool cycling)
    {
        bool morning=now<entry;
        float approach=ApproachMinutes(line,gear),dismount=DismountMinutes(gear,alongShore),stairs=forecourtOnly?0:StairMinutes;
        float duration=approach+dismount+stairs;
        float start=morning?entry-duration:WalkLeave(person,departure);
        float end=morning?entry:Mathf.Min(start+duration,1320f);
        if(end<=start || now<start || now>=end){
            spot=Entrance;activity="Ушёл домой";cycling=false;return false;
        }
        // A late departure only trims the off-map end of the journey, never the climb.
        float elapsed=morning?now-start:duration-(now-start);
        cycling=gear!=CampusRide.OnFoot && elapsed<approach;
        if(elapsed<approach)
            spot=CampusTravelArt.CycleCommute(Mathf.InverseLerp(0,approach,elapsed),line,gear,person,morning);
        else if(elapsed<approach+dismount || forecourtOnly)
            spot=CampusTravelArt.WalkFromParking(Mathf.InverseLerp(approach,approach+dismount,elapsed),gear,person,morning,alongShore);
        else
            spot=SampleStairs(Mathf.InverseLerp(approach+dismount,duration,elapsed),morning?-CampusEntranceFlow.Lane:CampusEntranceFlow.Lane);
        string mode=cycling?(gear==CampusRide.Bicycle?"едет на велосипеде":"едет на самокате"):"идёт пешком";
        activity=morning?(now>=AcademicState.TimetableStarts[0]?"Опаздывает · ":"К университету · ")+mode:
            "Домой · "+mode;
        return true;
    }

    CampusVenue? EveningVenue(int person,int group)
    {
        int rotate=(person+group*2+CampusClock.DayIndex)%5;
        for(int i=0;i<5;i++){
            var venue=(CampusVenue)((rotate+i)%5);
            if(state.VenueTier(venue)>0 && (!CampusClock.Raining || venue==CampusVenue.Park || venue==CampusVenue.Circuit))
                return venue;
        }
        return null;
    }

    internal static CampusFootpath LeisurePath(CampusVenue venue)
    {
        int index=(int)venue;
        return leisurePaths[index]??=new CampusFootpath(CampusLakeside.FromUniversity(venue));
    }

    static CampusFootpath PublicApproach()
    {
        if(publicApproach!=null)return publicApproach;
        var admission=CampusSite.AdmissionWalk;
        var sidewalk=new CampusFootpath(CampusLakeside.WestGate);
        var first=sidewalk.Between(CampusLakeside.WestGate[0],admission[0]);
        return publicApproach=new CampusFootpath(first.Concat(admission.Skip(1)
            .Take(admission.Length-CampusSite.EntrySteps.Length-1)).ToArray());
    }

    static float PublicWalkMinutes=>TravelMinutes(PublicApproach().Length,CampusPace)+StairMinutes;
    // Keep service eligibility realistic, while allowing a brisker walk after a long signal cycle.
    static float MinimumPublicWalk=>TravelMinutes(PublicApproach().Length,BriskPace)+StairMinutes;

    static Vector3 StopToEntrance(float elapsed,float duration,Vector3 start,float lane,bool entering,bool forecourtOnly=false)
    {
        float stairStart=Mathf.Max(.01f,duration-(forecourtOnly?0:StairMinutes));
        if(!forecourtOnly && elapsed>=stairStart)return SampleStairs(Mathf.InverseLerp(stairStart,duration,elapsed),entering?-CampusEntranceFlow.Lane:CampusEntranceFlow.Lane);
        var approach=PublicApproach();
        float t=Mathf.InverseLerp(0,stairStart,elapsed);
        var walking=approach.At(approach.Length*t,lane*approach.LaneTaper(approach.Length*t));
        return walking+(start-approach.At(0))*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(t*8)));
    }

    static float VisitTravelMinutes(CampusVenue venue)=>(LeisurePath(venue).Length-StairMetres)*CampusClock.MinutesPerSecond/1.82f;

    static bool SampleLeisure(CampusVenue venue,int person,float start,float end,out Vector3 spot,out bool moving)
    {
        float now=Minute;
        spot=Entrance;moving=false;
        if(now>=end)return false;
        var path=LeisurePath(venue);
        float trip=VisitTravelMinutes(venue);
        float distance=Mathf.Lerp(StairMetres,path.Length,Mathf.Clamp01(Mathf.Min(now-start,end-now)/trip));
        moving=distance<path.Length-.015f;
        bool outbound=now-start<=end-now;
        float forecourtTaper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(StairMetres,StairMetres+1.65f,distance));
        float lane=CampusPathTraffic.WalkerLane(outbound,person)*path.LaneTaper(distance)*forecourtTaper;
        spot=path.At(distance,lane);
        return true;
    }

    static string LeisureCaption(CampusVenue venue)=>venue switch {
        CampusVenue.Marina=>"Проводит вечер в яхт-клубе",
        CampusVenue.Fishing=>"Остался на рыбалку после пары",
        CampusVenue.Court=>"Остался поиграть после пары",
        CampusVenue.Circuit=>"Смотрит заезд после пары",
        _=>"Гуляет в парке после пары"
    };

    static Vector3 CrossingQueue(float minute,float entrance,Vector3 pavement,Vector3 rank,Vector3 crossing)
        =>pavement+Vector3.Lerp(rank,crossing,Mathf.InverseLerp(entrance-.55f,entrance,minute));

    static Vector3 Between(float now,float start,float end,Vector3 from,Vector3 to)
        =>Vector3.Lerp(from,to,Mathf.InverseLerp(start,end,now));

    static Vector3 ThroughDoor(float t,Vector3 start,Vector3 sill,Vector3 end)
    {
        const float sillAt=.57f;
        return t<sillAt?Vector3.Lerp(start,sill,t/sillAt):Vector3.Lerp(sill,end,(t-sillAt)/(1-sillAt));
    }

}
