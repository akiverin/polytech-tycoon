using UnityEngine;

// All passengers use the same two platforms, doors and crossing as the street simulation.
internal sealed class CampusCommute : MonoBehaviour
{
    const int EveningWalk=1182, MorningHandoff=525;
    const float BoardMinutes=2.05f, PlatformPace=1.35f, Stagger=.72f;
    internal static readonly Vector3 Entrance=new Vector3(-.72f,.24f,.24f);
    static readonly Vector3 Promenade=CampusTravelArt.PromenadeJoin;
    static readonly Vector3 WestGate=new Vector3(-13f,.13f,-4.7f);
    static readonly Vector3 Threshold=new Vector3(-.72f,.51f,1.93f);
    static CampusCommute instance;
    CampusWorld world;
    CampusLife crowd;
    AcademicState state;
    CampusActor[] students;
    CampusVenue?[] eveningPlans;
    bool[] eveningPlanned;
    int plannedDay;
    internal static float Minute=>(float)(CampusClock.CampusMinutes%1440);
    internal static bool StudentsOnCampus=>Minute>=MorningHandoff && Minute<EveningWalk;

    internal void Init(CampusWorld view,AcademicState game)
    {
        instance=this;world=view;state=game;crowd=GetComponent<CampusLife>();
        CampusTravelArt.BuildScooterStand(transform);
        students=new CampusActor[3*AcademicState.GroupSize];
        eveningPlans=new CampusVenue?[students.Length];
        eveningPlanned=new bool[students.Length];
        for(int i=0;i<students.Length;i++){
            students[i]=CampusSprites.Student(transform,i,Threshold,1.45f+(i%3)*.035f);
            students[i].Profile=i;
            students[i].gameObject.SetActive(false);
        }
    }

    void OnDestroy(){if(instance==this)instance=null;}

    void Update()
    {
        if(students==null)return;
        float minute=Minute;
        int tier=state.TransitToday;
        int day=CampusClock.DayIndex;
        if(plannedDay!=day){
            plannedDay=day;
            System.Array.Clear(eveningPlanned,0,eveningPlanned.Length);
            System.Array.Clear(eveningPlans,0,eveningPlans.Length);
        }
        int size=Mathf.Clamp(state.StudyGroups,1,3)*AcademicState.GroupSize;
        for(int i=0;i<students.Length;i++){
            var rider=students[i];
            bool visible=false;
            if(i<size){
                int group=i/AcademicState.GroupSize,person=i%AcademicState.GroupSize;
                float entry=AcademicState.CampusEntryMinute(tier,group,person);
                bool morning=minute<entry;
                int line=(group*2+(morning?person/4:person%2))%4;
                int sequence=morning?person%4:person/2;
                bool publicRoute=UsesRoute(tier,line,person);
                CampusRide gear=publicRoute?CampusRide.OnFoot:CampusTravelArt.RideFor(rider.Look,CampusClock.DayIndex);
                int bell=AcademicState.GroupEndMinute(group);
                float leave=bell+4.4f+person*.53f;
                if(!eveningPlanned[i] && minute>=bell){
                    eveningPlanned[i]=true;
                    if((person+group*3+day)%5==0)
                        eveningPlans[i]=EveningVenue(person,group);
                }
                var venue=eveningPlans[i];
                float departure=venue.HasValue?leave+40+person*1.72f:leave;
                if(venue.HasValue && SampleLeisure(venue.Value,person,leave,departure,out var leisure,out bool walking)){
                    rider.SetRide(CampusRide.OnFoot);
                    visible=PlaceRider(rider,leisure,LeisureCaption(venue.Value),walking);
                }else if(Sample(line,sequence,entry,publicRoute,gear,departure,out var spot,out string activity,out bool waits,out bool onboard,out bool cycling)){
                    rider.SetRide(waits || onboard || !cycling || CampusClock.Raining?CampusRide.OnFoot:gear);
                    if(!onboard)visible=PlaceRider(rider,spot,activity,!waits);
                }
                // The original save ledger assigns its first 16 flags to students and the next flags to staff.
                if(i<16)LogPassenger(i,line,sequence,entry,publicRoute,gear,minute,departure);
            }
            if(rider.gameObject.activeSelf!=visible)rider.gameObject.SetActive(visible);
        }
        foreach(var faculty in state.staff){
            if(faculty.faculty>=AcademicState.BaseFacultyCount)continue;
            int id=faculty.faculty, line=2+id%2, person=EmployeeQueue(CampusJob.Faculty,id/2);
            LogPassenger(16+id,line,person,EmployeeEntry(person),CampusTraffic.Runs(tier,line),CampusRide.OnFoot,minute);
        }
        for(int i=0;i<(state.cleaners?.Count??0);i++){
            int line=1+i%3,person=EmployeeQueue(CampusJob.Cleaner,3+i%2);
            LogPassenger(24+i,line,person,EmployeeEntry(person),CampusTraffic.Runs(tier,line),CampusRide.OnFoot,minute);
        }
    }

    internal static bool IsEntranceApproach(Vector2 point)=>point.x>-8.5f && point.x<8.5f && point.y>-7.3f && point.y<2.1f;
    static Vector2 Ground(Vector3 point)=>new(point.x,point.z);
    internal static float ForecourtGap=>CampusClock.Raining?.66f:.53f;

    internal static bool BlocksStep(Vector2 occupant,Vector2 start,Vector2 end,float gap,bool joining)
    {
        float squared=(occupant-end).sqrMagnitude;
        return squared<gap*gap && (joining || squared<(occupant-start).sqrMagnitude-.00001f);
    }

    internal bool CrowdAhead(CampusActor walker,Vector2 start,Vector2 end,float gap,bool joining)
    {
        if(students==null || !IsEntranceApproach(end))return false;
        foreach(var other in students){
            if(other==walker || !other.gameObject.activeSelf)continue;
            if(BlocksStep(Ground(other.transform.position),start,end,gap,joining))return true;
        }
        return false;
    }

    bool PlaceRider(CampusActor rider,Vector3 position,string activity,bool walking)
    {
        Vector3 current=rider.transform.position;
        Vector2 start=Ground(current);
        bool joining=!rider.gameObject.activeSelf;
        if(!joining && IsEntranceApproach(start) && IsEntranceApproach(Ground(position)))
            position=Vector3.MoveTowards(current,position,Mathf.Min(.12f,Time.deltaTime)*4.5f);
        Vector2 end=Ground(position);
        if(IsEntranceApproach(end) && (CrowdAhead(rider,start,end,ForecourtGap,joining) ||
            crowd && crowd.CrowdAhead(start,end,ForecourtGap,joining))){
            if(joining)return false;
            position=current;walking=false;
        }
        Step(rider,position,activity,world.Cam,walking);
        FitDoorway(rider,position.y);
        return true;
    }

    static bool UsesRoute(int tier,int line,int person)=>CampusTraffic.Runs(tier,line) && (tier!=2 || person<7);
    static float EmployeeEntry(int person)=>MorningHandoff-2+.25f*Mathf.Min(person,6);

    void LogPassenger(int id,int line,int sequence,float entry,bool useTransit,CampusRide gear,float minute,float leave=EveningWalk)
    {
        if(minute>=entry && minute<560)state.CreditTransit(1<<id,true);
        if(minute<leave || minute>=1318)return;
        float departure=useTransit?new WalkToStop(false,line,sequence,leave).doorTime+BoardMinutes:
            WalkLeave(sequence,leave)+WalkDuration(gear);
        if(minute>=departure)state.CreditTransit(1<<id,false);
    }

    static int EmployeeQueue(CampusJob job,int sequence)=>sequence+(job==CampusJob.Cleaner?1:3);

    // Staff use the very same walkers that appear in the rectorate and on the teaching floors.
    internal static bool Staff(CampusActor actor,int cohort,int person,Camera cam,out bool aboard)
    {
        int sequence=EmployeeQueue(actor.Job,person);
        int tier=instance?instance.state.TransitToday:0;
        bool route=CampusTraffic.Runs(tier,cohort);
        if(!Sample(cohort,sequence,EmployeeEntry(sequence),route,CampusRide.OnFoot,EveningWalk,
                   out var spot,out string detail,out bool waiting,out aboard,out _)){
            if(Minute<EveningWalk)return false;
            aboard=true;detail="Ушёл домой";
        }
        actor.SetRide(CampusRide.OnFoot);
        actor.Building=actor.Floor=0;
        actor.gameObject.layer=8;
        if(aboard && route)spot=CampusTraffic.StopPoint(Minute<EveningWalk,cohort);
        if(actor.Job==CampusJob.Cleaner){actor.transform.position=spot;actor.Activity=detail;}
        else Step(actor,spot,detail,cam,!waiting && !aboard);
        FitDoorway(actor,spot.y);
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
        if(!walking){actor.SetPose(4,(int)(Time.time*1.65f));return;}
        float x=Vector3.Dot(camera.transform.right,movement),z=Vector3.Dot(camera.transform.forward,movement);
        actor.SetPose(Mathf.Abs(x)>Mathf.Abs(z)?x>0?3:1:z>0?2:0,(int)(Time.time*7.9f)+actor.Look);
    }

    readonly struct WalkToStop
    {
        internal readonly Vector3 curb, island, sidewalk, approach;
        internal readonly float leave, reachCrossing, enterCrossing, exitCrossing, platform, doorTime;
        internal readonly int pickup;

        internal WalkToStop(bool morning,int cohort,int person,float departure)
        {
            float shift=Mathf.Clamp(person,0,6)*Stagger;
            curb=CampusTraffic.StopPoint(morning,cohort);
            island=CampusTraffic.CrossingPoint(morning,cohort);
            sidewalk=CampusTraffic.PathPoint(CampusTraffic.Crosswalk);
            approach=CampusTraffic.WalkPoint(morning,cohort);
            float across=Vector3.Distance(island,sidewalk);
            float crossingMinutes=across/PlatformPace;
            float approachMinutes=Vector3.Distance(curb,island)/PlatformPace;
            int morningArrival=CampusTraffic.RideStart(true,cohort);
            // The after-class walk connects to the same live platform timetable as the vehicles.
            leave=morning?morningArrival+1.42f+shift:departure+shift*.70f;
            reachCrossing=morning?leave+BoardMinutes+approachMinutes:leave+16.4f;
            float mergeDelay=Mathf.Clamp(person,0,6)*.55f+(cohort%2)*.24f;
            float joinCrossing=reachCrossing+.58f;
            enterCrossing=across<1?joinCrossing+mergeDelay*.33f:
                CampusTraffic.PedestrianRelease(joinCrossing,crossingMinutes+mergeDelay+.22f)+mergeDelay;
            exitCrossing=enterCrossing+crossingMinutes;
            platform=morning?leave+BoardMinutes:exitCrossing+approachMinutes;
            float ready=platform+.32f+shift*.58f;
            pickup=morning?morningArrival:CampusTraffic.NextRideStart(cohort,ready+BoardMinutes);
            doorTime=morning?leave:Mathf.Max(pickup+1.42f+shift,ready);
        }
    }

    static bool Sample(int cohort,int person,float morningEntry,bool publicRoute,CampusRide gear,float departure,
        out Vector3 sample,out string activity,out bool waiting,out bool aboard,out bool cycling)
    {
        cohort%=4;
        float now=Minute;
        bool morning=now<morningEntry;
        sample=Entrance;activity="На кампусе";waiting=false;aboard=false;cycling=false;
        if(!morning && now<departure)return false;
        if(!publicRoute)return WalkWithoutRoute(cohort,person,morningEntry,gear,now,departure,out sample,out activity,out cycling);

        var walk=new WalkToStop(morning,cohort,person,departure);
        if(!morning && now<walk.leave)return false;
        CampusTraffic.TryRide(morning,cohort,out var door,out var openness,walk.pickup);
        Vector3 inside=CampusTraffic.InteriorPoint(morning,cohort);
        Vector3 alongRoad=new Vector3(CampusTraffic.Slope,0,1).normalized;
        Vector3 lineOffset=alongRoad*(cohort%2==0?-.41f:.41f);
        Vector3 queueOffset=alongRoad*((Mathf.Clamp(person,0,6)+1)*.52f*(cohort%2==0?-1:1));
        string vehicleName=(cohort%2==0)?"автобус":"трамвай";
        if(morning){
            if(now<walk.doorTime){
                aboard=true;sample=CampusTraffic.CarriedPoint(true,cohort,person);activity="Едет в университет";
            }else if(now<walk.platform && openness>.02f){
                sample=ThroughDoor((now-walk.doorTime)/BoardMinutes,inside,door,walk.curb);
                activity="Выходит на остановке";
            }else if(now<walk.reachCrossing){
                sample=Between(now,walk.platform,walk.reachCrossing,walk.curb,walk.island+queueOffset);
                activity="Идёт к переходу";
            }else if(now<walk.enterCrossing){
                sample=CrossingQueue(now,walk.enterCrossing,walk.island,queueOffset,lineOffset);
                waiting=now<walk.enterCrossing-.55f;activity="Ждёт зелёного сигнала";
            }else if(now<walk.exitCrossing){
                sample=Between(now,walk.enterCrossing,walk.exitCrossing,walk.island+lineOffset,walk.sidewalk+lineOffset);
                activity="Переходит улицу";
            }else{
                float t=Mathf.InverseLerp(walk.exitCrossing, morningEntry,now);
                sample=Route(t,walk.sidewalk+lineOffset,walk.approach,WestGate,Promenade,Entrance,Threshold);
                sample.x+=Mathf.Sin(t*Mathf.PI)*(person%5-2)*.21f;
                activity="Идёт с остановки в университет";
            }
            return true;
        }

        if(now<walk.reachCrossing){
            float t=Mathf.InverseLerp(walk.leave,walk.reachCrossing,now);
            sample=Route(t,Threshold,Entrance,Promenade,WestGate,walk.approach,walk.sidewalk+queueOffset);
            sample.x+=Mathf.Sin(t*Mathf.PI)*(person%5-2)*.21f;
            waiting=now<walk.leave;activity="Идёт к остановке";
        }else if(now<walk.enterCrossing){
            sample=CrossingQueue(now,walk.enterCrossing,walk.sidewalk,queueOffset,lineOffset);
            waiting=now<walk.enterCrossing-.55f;activity="Ждёт зелёного сигнала";
        }else if(now<walk.exitCrossing){
            sample=Between(now,walk.enterCrossing,walk.exitCrossing,walk.sidewalk+lineOffset,walk.island+lineOffset);
            activity="Переходит улицу";
        }else if(now<walk.platform){
            sample=Between(now,walk.exitCrossing,walk.platform,walk.island+lineOffset,walk.curb+queueOffset);
            activity="Идёт на платформу";
        }else if(now<walk.doorTime){
            sample=walk.curb+queueOffset;waiting=true;activity="Ждёт на остановке";
        }else if(now<walk.doorTime+BoardMinutes){
            if(openness>.02f){
                sample=ThroughDoor((now-walk.doorTime)/BoardMinutes,walk.curb+queueOffset,door,inside);
                activity="Садится в "+vehicleName;
            }else{
                sample=walk.curb+queueOffset;waiting=true;activity="Ждёт на остановке";
            }
        }else{
            aboard=true;sample=CampusTraffic.CarriedPoint(false,cohort,person,walk.pickup);activity="Уезжает из университета";
        }
        return true;
    }

    static float WalkLeave(int person,float departure)=>departure+Mathf.Min(person,6)*.52f;
    static float WalkDuration(CampusRide gear)=>gear==CampusRide.Bicycle?48:gear==CampusRide.Scooter?56:76;
    static bool WalkWithoutRoute(int line,int person,float entry,CampusRide gear,float now,float departure,
        out Vector3 spot,out string activity,out bool cycling)
    {
        bool morning=now<entry;
        float start=morning?entry-WalkDuration(gear):WalkLeave(person,departure);
        float end=morning?entry:start+WalkDuration(gear);
        float progress=Mathf.InverseLerp(start,end,now);
        float pathT=morning?progress:1-progress;
        float rideEnd=1f-(gear==CampusRide.OnFoot?3f:4f)/(end-start);
        cycling=gear!=CampusRide.OnFoot && pathT<=rideEnd && !CampusClock.Raining;
        spot=pathT>rideEnd
            ?CampusTravelArt.WalkFromParking(Mathf.InverseLerp(rideEnd,1f,pathT),gear)
            :CampusTravelArt.CycleCommute(pathT/rideEnd,line,gear,person);
        string mode=cycling?(gear==CampusRide.Bicycle?"едет на велосипеде":"едет на самокате"):"идёт пешком";
        activity=morning?(now>=AcademicState.TimetableStarts[0]?"Опаздывает · ":"К университету · ")+mode:
            "Домой · "+mode;
        return now>=start && now<end;
    }

    CampusVenue? EveningVenue(int person,int group)
    {
        if(CampusClock.Raining)return state.VenueTier(CampusVenue.Park)>0?CampusVenue.Park:null;
        CampusVenue shore=(person+group)%2==0?CampusVenue.Marina:CampusVenue.Fishing;
        if(state.VenueTier(shore)>0)return shore;
        if(state.VenueTier(CampusVenue.Marina)>0)return CampusVenue.Marina;
        if(state.VenueTier(CampusVenue.Court)>0)return CampusVenue.Court;
        return state.VenueTier(CampusVenue.Park)>0?CampusVenue.Park:null;
    }

    static bool SampleLeisure(CampusVenue venue,int person,float start,float end,out Vector3 spot,out bool moving)
    {
        float now=Minute;
        spot=Entrance;moving=false;
        if(now<start || now>=end)return false;
        bool shore=venue==CampusVenue.Marina || venue==CampusVenue.Fishing;
        float side=(person%3-1)*.52f;
        Vector3 destination=venue switch {
            CampusVenue.Marina=>new Vector3(3.58f+side,.16f,-7.25f),
            CampusVenue.Fishing=>new Vector3(22.7f+side,.16f,-5.48f),
            CampusVenue.Court=>new Vector3(6.1f+side,.15f,24.36f),
            _=>new Vector3(23f+side,.15f,29.3f)
        };
        float trip=venue==CampusVenue.Marina?9f:15f;
        float amount=Mathf.Clamp01(Mathf.Min(now-start,end-now)/trip);
        moving=amount<.999f;
        if(shore){
            var mainGate=new Vector3(-.72f,.14f,-6.78f);
            var along=new Vector3(destination.x,.16f,-6.90f);
            spot=Route(amount,Threshold,Entrance,Promenade,mainGate,along,destination);
        }else{
            var sidePath=new Vector3(14.86f,.15f,-5.40f);
            if(venue==CampusVenue.Court)
                spot=Route(amount,Threshold,Entrance,sidePath,new Vector3(14.86f,.15f,22.85f),
                    new Vector3(6.1f,.15f,22.85f),destination);
            else
                spot=Route(amount,Threshold,Entrance,sidePath,new Vector3(14.86f,.15f,11.86f),
                    new Vector3(17.25f,.15f,11.86f),destination);
        }
        return true;
    }

    static string LeisureCaption(CampusVenue venue)=>venue switch {
        CampusVenue.Marina=>"Проводит вечер в яхт-клубе",
        CampusVenue.Fishing=>"Остался на рыбалку после пары",
        CampusVenue.Court=>"Остался поиграть после пары",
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

    static Vector3 Route(float progress,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 e,Vector3 f)
    {
        float ab=Vector3.Distance(a,b),bc=Vector3.Distance(b,c),cd=Vector3.Distance(c,d),de=Vector3.Distance(d,e);
        float ef=Vector3.Distance(e,f),left=progress*(ab+bc+cd+de+ef);
        if(left<=ab)return Vector3.MoveTowards(a,b,left);left-=ab;
        if(left<=bc)return Vector3.MoveTowards(b,c,left);left-=bc;
        if(left<=cd)return Vector3.MoveTowards(c,d,left);left-=cd;
        if(left<=de)return Vector3.MoveTowards(d,e,left);left-=de;
        return Vector3.MoveTowards(e,f,left);
    }
}
