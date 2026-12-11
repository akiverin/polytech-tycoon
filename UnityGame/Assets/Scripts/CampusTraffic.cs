using System.Collections.Generic;
using UnityEngine;

// The two traffic lanes flank a double-track tramway. Positive z runs toward the park.
internal sealed class CampusTraffic : MonoBehaviour
{
    internal const float Slope=.16f, Crosswalk=-20f, DwellMinutes=17f;
    internal const float VehicleGround=.126f;
    // Each direction has a three-hour headway; no two lines share a stop window.
    const int ServiceCycle=180;
    const float Portal=118f, SignalCycle=32f, SignalOffset=22f;
    const float ExitAt=83f, ApproachMinutes=37f;
    const float ServiceEntry=ServiceCycle-ApproachMinutes;
    internal const float StopApproach=7.6f, StopBarOffset=2.08f;
    const float WalkGreen=12f, WalkClear=15f, RoadGreen=28f, RoadAmber=30f;
    const float TramCrossing=4.2f, RoadCrossing=4.9f, BusLength=4.15f;
    internal const float TrafficStep=.20f;
    const float Brake=3.4f, Gap=.88f;
    const int CarsPerLane=15;
    static readonly Vector3 Axis=new Vector3(Slope,0,1).normalized;
    static readonly Vector3 Right=new Vector3(Axis.z,0,-Axis.x);
    static readonly Quaternion Along=Quaternion.LookRotation(Axis);
    internal const float MotorLane=3.66f;
    static readonly float[] Lanes={MotorLane,1.15f,-MotorLane,-1.15f};
    // The first tram unloads early enough for pedestrians to reach the morning walk phase.
    static readonly int[] Arrival={482,470,554,604};
    CarAppearance[] carAppearances;
    static CampusTraffic instance;
    readonly Vehicle[] fleet=new Vehicle[4];
    readonly MotorTraffic[] motor={new MotorTraffic(),new MotorTraffic()};
    readonly Transform[] stops=new Transform[4];
    CampusStreet.Signals signals;
    AcademicState state;
    FacultyParking parking;
    int visibleRouteStage=-1, visibleStopStage=-1, trafficDay=-1;
    float trafficTime,lastTrafficMinute;

    sealed class Vehicle
    {
        public Transform hull, leftDoor, rightDoor;
    }

    sealed class StreetCar
    {
        internal Transform hull;
        internal MeshFilter silhouette,lights;
        internal float distance,previous,speed,cruise,halfLength;
        internal int faculty=-1;
        internal bool turningIn;
    }

    sealed class MotorTraffic
    {
        internal readonly List<StreetCar> active=new(CarsPerLane);
        internal readonly Stack<StreetCar> parked=new(CarsPerLane);
        internal int seed,serial,burst;
        internal float nextEntry;
    }

    readonly struct CarAppearance
    {
        internal readonly string name;
        internal readonly Mesh silhouette,lights;
        internal readonly Material lighting;

        internal CarAppearance(Transform template)
        {
            name=template.name;
            silhouette=template.GetComponent<MeshFilter>().sharedMesh;
            var glow=template.GetChild(0);
            lights=glow.GetComponent<MeshFilter>().sharedMesh;
            lighting=glow.GetComponent<MeshRenderer>().sharedMaterial;
        }
    }

    static uint Mix(int value)
    {
        uint key=unchecked((uint)value);
        key=(key^(key>>16))*0x7feb352du;
        key=(key^(key>>15))*0x846ca68bu;
        return key^(key>>16);
    }

    static float Variation(int seed)=> (Mix(seed)&1023u)/1023f;

    internal static Vector3 Road(float z,float lane,float height=.12f)
        =>new Vector3(-50+Slope*z,height,z)+Right*lane;
    static int Line(int cohort)=>((cohort%4)+4)%4;
    static int Direction(int line)=>line<2?1:-1;
    static bool IsTram(int line)=>(line&1)!=0;
    internal static bool Runs(int stage,int line)=>stage>=(IsTram(line)?3:2);
    internal static int RideStart(bool morning,int cohort)=>Arrival[Line(cohort)]+(morning?0:720);
    internal static int NextRideStart(int cohort,float ready)
    {
        int first=Arrival[Line(cohort)];
        int arrival=first+Mathf.FloorToInt((ready-first)/ServiceCycle)*ServiceCycle;
        return ready<=arrival+DwellMinutes-1.6f?arrival:arrival+ServiceCycle;
    }
    static float LocalMinute=>(float)(CampusClock.CampusMinutes%1440);
    static float Platform(int line)=>Direction(line)*(IsTram(line)?2.44f:4.98f);
    static float DoorZ(bool tram)=>tram?0:(BusLength-.23f)/12f;
    internal static float StopZ(int line)=>Crosswalk-Direction(line)*StopApproach*Axis.z;
    internal static Vector3 QueueOffset(int cohort,int person)=>-Direction(Line(cohort))*Axis*((person+1)*.52f);
    static float HoldDistance(float halfLength)=>StopBarOffset*Axis.z+.24f+halfLength;
    static Vector3 DoorPoint(int line)=>Road(StopZ(line),Lanes[line],.48f)
        +Direction(line)*(Axis*DoorZ(IsTram(line))+Right*.73f);

    internal static Vector3 InteriorPoint(bool morning,int cohort)
    {
        int line=Line(cohort);
        return DoorPoint(line)-Direction(line)*Right*.65f;
    }

    internal static Vector3 CarriedPoint(bool morning,int cohort,int seat,int pickup=-1)
    {
        int line=Line(cohort);
        Transform hull=instance?instance.fleet[line]?.hull:null;
        return hull?hull.TransformPoint(new Vector3(-.27f,.47f,(seat%4-1.5f)*.49f)):
            InteriorPoint(morning,cohort);
    }

    // Every passenger uses the same fixed doorway and platform as the articulated door model.
    internal static Vector3 StopPoint(bool morning,int cohort)
    {
        int line=Line(cohort);
        return Road(StopZ(line),Platform(line),.222f)+Axis*(Direction(line)*DoorZ(IsTram(line)));
    }
    internal static Vector3 CrossingPoint(bool morning,int cohort)=>Road(Crosswalk,Platform(Line(cohort)),.18f);
    internal static Vector3 PathPoint(float z)=>Road(z,5.48f,.18f);
    internal static Vector3 WalkPoint(bool morning,int cohort)=>CampusSite.RampEnd;
    internal static bool TryRide(bool morning,int cohort,out Vector3 door,out float openProgress,int pickup=-1)
    {
        int line=Line(cohort);
        door=DoorPoint(line);
        float age=LocalMinute-(pickup<0?RideStart(morning,cohort):pickup);
        bool dwelling=instance && Runs(instance.state?.TransitToday??0,line) && age>=0 && age<DwellMinutes;
        openProgress=dwelling?DoorOpening(age,DwellMinutes):0;
        return dwelling;
    }

    // One route crosses the whole map without time scaling artefacts. Only the two far
    // endpoints wrap, far beyond the exterior camera bounds.
    static float Approach(float a,float b,float t,bool startStopped,bool endStopped)
    {
        t=Mathf.Clamp01(t);
        if(startStopped && endStopped)return Mathf.SmoothStep(a,b,t);
        if(startStopped)t=t*t*(2-t);
        if(endStopped){float u=1-t;t=1-u*u*(2-u);}
        return Mathf.Lerp(a,b,t);
    }
    static float DoorOpening(float clock,float dwell)
        =>Mathf.Min(Mathf.Clamp01(clock/1.3f),Mathf.Clamp01((dwell-clock)/1.3f));

    static float SignalPhase(float minute)=>Mathf.Repeat(minute-SignalOffset,SignalCycle);

    // In the final three pedestrian minutes step off the crossing, but do not enter it.
    // The following two all-red road minutes allow the rear of a tram and its queue to clear.
    internal static float PedestrianRelease(float arrival,float crossingMinutes)
    {
        float phase=SignalPhase(arrival);
        if(phase<WalkGreen && phase+crossingMinutes<=WalkClear)return arrival;
        return arrival+SignalCycle-phase;
    }

    static float VehicleRelease(float arrival,float allowance)
    {
        float phase=SignalPhase(arrival);
        if(phase<WalkClear)return arrival+WalkClear-phase;
        if(phase+allowance<=RoadGreen)return arrival;
        return arrival+SignalCycle-phase+WalkClear;
    }

    static float Sample(int line,float phase,float minute,out float open)
    {
        float stop=StopZ(line),direction=Direction(line);
        open=0;
        if(phase<DwellMinutes){open=DoorOpening(phase,DwellMinutes);return stop;}
        if(phase>=ServiceEntry){
            // Brake only on the last leg into the platform. This keeps the entrance
            // to the lane clear for the following scheduled traffic.
            float arriving=(phase-ServiceEntry)/ApproachMinutes;
            const float brake=.79f;
            float entry=-direction*Portal;
            if(arriving<brake)return Approach(entry,stop,arriving,false,false);
            return Approach(Mathf.Lerp(entry,stop,brake),stop,(arriving-brake)/(1-brake),false,true);
        }
        if(phase>=ExitAt)return direction*Portal;

        float start=minute-phase;
        bool tram=IsTram(line);
        float half=(tram?2.95f:BusLength*.5f)*Axis.z;
        float hold=Crosswalk-direction*HoldDistance(half);
        float atLine=start+DwellMinutes+Mathf.Max(1.6f,Mathf.Abs(stop-hold)/4.3f);
        float crossing=tram?TramCrossing:RoadCrossing;
        float release=VehicleRelease(atLine,crossing+.55f);
        float crossed=release+crossing;
        float after=Crosswalk+direction*(tram?8.15f:12.0f);
        bool stopsAtSignal=release>atLine+.001f;
        if(minute<atLine)return Approach(stop,hold,(minute-start-DwellMinutes)/(atLine-start-DwellMinutes),true,stopsAtSignal);
        if(minute<release)return hold;
        if(minute<crossed)return Approach(hold,after,(minute-release)/crossing,stopsAtSignal,false);
        return Approach(after,direction*Portal,(minute-crossed)/(start+ExitAt-crossed),false,false);
    }

    void Awake()=>instance=this;
    void OnDestroy(){if(instance==this)instance=null;}
    void Start()
    {
        state=FindAnyObjectByType<CampusFloors>()?.GameState;
        parking=GetComponent<FacultyParking>();
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        signals=CampusStreet.Build(transform,ink,stops);
        CacheCarAppearances(ink);
        for(int i=0;i<fleet.Length;i++){
            int line=i%4;
            bool tram=IsTram(line);
            Transform hull=Carriage(tram,i).Build(transform,tram?"Трамвай":"Рейсовый автобус",ink,Vector3.zero);
            hull.localRotation=Along*Quaternion.Euler(0,Direction(line)>0?0:180,0);
            fleet[i]=new Vehicle{hull=hull,leftDoor=BuildDoor(hull,ink,tram),rightDoor=BuildDoor(hull,ink,tram)};
            CampusVehicleLights.Street(hull,tram);
            if(!tram)BuildMotorPool(motor[line/2],hull.localRotation,ink);
        }
        Update();
    }

    static Transform BuildDoor(Transform hull,Material ink,bool tram)
    {
        var leaf=new CampusPropMesh();
        leaf.Box(0,0,0,.065f,1.14f,.288f,tram?"304D62":"277276");
        leaf.Box(.04f,.13f,0,.022f,.43f,.237f,"303F48");
        leaf.Box(.053f,tram?.065f:.15f,0,.011f,tram?.68f:.34f,.188f,tram?"527988":"78A4A5");
        leaf.Box(.062f,.23f,-.049f,.01f,.063f,.075f,"B1CDCA");
        leaf.Box(.058f,-.13f,0,.017f,.041f,.171f,"F5DB9D");
        return leaf.Build(hull,"Створка двери",ink,Vector3.zero);
    }

    void CacheCarAppearances(Material ink)
    {
        carAppearances=new CarAppearance[CampusRoadVehicles.Designs.Length];
        var library=new GameObject("Варианты городских машин");
        library.transform.SetParent(transform,false);
        library.SetActive(false);
        for(int i=0;i<carAppearances.Length;i++){
            var model=CampusRoadVehicles.Build(i,library.transform,ink);
            carAppearances[i]=new CarAppearance(model);
        }
        Destroy(library);
    }

    void BuildMotorPool(MotorTraffic lane,Quaternion rotation,Material ink)
    {
        for(int i=0;i<CarsPerLane;i++){
            var obj=new GameObject("Машина в городском потоке"){layer=gameObject.layer};
            var hull=obj.transform;
            hull.SetParent(transform,false);
            hull.localRotation=rotation;
            var silhouette=obj.AddComponent<MeshFilter>();
            obj.AddComponent<MeshRenderer>().sharedMaterial=ink;
            var glow=new GameObject("Фары и габариты"){layer=gameObject.layer};
            glow.transform.SetParent(hull,false);
            var lights=glow.AddComponent<MeshFilter>();
            glow.AddComponent<MeshRenderer>().sharedMaterial=carAppearances[0].lighting;
            obj.SetActive(false);
            lane.parked.Push(new StreetCar{hull=hull,silhouette=silhouette,lights=lights});
        }
    }

    static int TrafficKind(int seed,float minute)
    {
        float pick=Variation(seed);
        if(pick>.97f && minute<680)return 8;
        if(pick>.85f)return minute<780?6:5;
        if(pick>.76f)return 4;
        if(pick>.67f)return 7;
        return (int)(Mix(seed+429)&3);
    }

    void EnterMotorLane(MotorTraffic lane,int direction,int seed,float minute)
    {
        var car=lane.parked.Pop();
        int kind=TrafficKind(seed,minute);
        var appearance=carAppearances[kind];
        car.hull.name=appearance.name;
        car.silhouette.sharedMesh=appearance.silhouette;
        car.lights.sharedMesh=appearance.lights;
        car.halfLength=CampusRoadVehicles.Designs[kind].Length*.5f*Axis.z;
        car.distance=car.previous=-Portal;
        car.cruise=kind==8?4.25f:Mathf.Lerp(4.85f,6.65f,Variation(seed+117));
        car.speed=car.cruise;
        car.hull.localPosition=Road(-direction*Portal,direction*MotorLane,VehicleGround);
        car.hull.gameObject.SetActive(true);
        lane.active.Add(car);
    }

    static float NextMotorGap(MotorTraffic lane,int direction,int seed,float minute)
    {
        bool peak=direction>0?minute<570 || minute>1080 && minute<1150:
            minute<518 || minute>1110 && minute<1220;
        if(lane.burst>0){
            lane.burst--;
            return Mathf.Lerp(1.35f,3.75f,Variation(seed+90));
        }
        if(Variation(seed+42)<(peak?.73f:.42f))
            lane.burst=1+(int)(Mix(seed+676)%(peak?4u:3u));
        return Mathf.Lerp(peak?5.8f:9f,peak?13.5f:22f,Variation(seed+311));
    }

    bool BusClearAtJunction(float minute,bool busRuns)
    {
        if(!busRuns)return true;
        const float window=4.5f;
        // Buses keep their published stop times. Give the junction to a bus already approaching it.
        for(float t=minute;t<=minute+window;t+=.45f){
            float bus=Sample(0,Mathf.Repeat(t-Arrival[0],ServiceCycle),t,out _);
            if(bus>FacultyParking.TurnIn-5 && bus<FacultyParking.JoinStreet+4)return false;
        }
        return true;
    }

    bool MergeGap(float minute,bool busRuns)
    {
        if(!BusClearAtJunction(minute,busRuns))return false;
        foreach(var car in motor[0].active){
            if(car.distance+car.halfLength>FacultyParking.TurnIn-3.1f &&
                car.distance-car.halfLength<FacultyParking.JoinStreet+5.25f)return false;
        }
        return true;
    }

    StreetCar FacultyCar(int index,float position,bool arrival)=>new(){
        hull=parking.StreetHull(index),faculty=index,turningIn=arrival,
        distance=position,previous=position,cruise=5.95f,speed=arrival?5.95f:4.7f,
        halfLength=parking.StreetHalfLength(index)
    };

    void JoinNorthbound(int index)
    {
        var lane=motor[0].active;
        var car=FacultyCar(index,FacultyParking.JoinStreet,false);
        int insert=0;
        while(insert<lane.Count && lane[insert].distance>car.distance)insert++;
        lane.Insert(insert,car);
        parking.StreetPosition(index,car.distance);
    }

    void AdvanceMotorLane(int line,float at,bool busRuns)
    {
        var lane=motor[line/2];
        int direction=Direction(line);
        bool north=direction>0;
        float signal=SignalPhase(at);
        float phase=Mathf.Repeat(at-Arrival[line],ServiceCycle);
        float busProgress=busRuns?direction*Sample(line,phase,at,out _):Portal;
        float zebra=direction*Crosswalk;
        float leadPosition=Portal+20;
        float leadHalf=0;

        for(int i=0;i<lane.active.Count;i++){
            var car=lane.active[i];
            if(car.faculty>=0 && !parking.KeepsStreetCar(car.faculty)){
                lane.active.RemoveAt(i--);
                continue;
            }
            car.previous=car.distance;
            float limit=leadPosition-leadHalf-car.halfLength-Gap;
            if(busRuns && busProgress>car.distance && busProgress<Portal)
                limit=Mathf.Min(limit,busProgress-BusLength*.5f*Axis.z-car.halfLength-Gap);
            if(north && parking && parking.JunctionOccupied && car.distance<=FacultyParking.TurnIn)
                limit=Mathf.Min(limit,FacultyParking.TurnIn-car.halfLength-1.6f);
            if(car.turningIn)limit=Mathf.Min(limit,FacultyParking.TurnIn);

            float limitBeforeZebra=zebra-HoldDistance(car.halfLength);
            bool clearExit=limit>=zebra+2.42f+car.halfLength;
            bool canEnter=signal>=WalkClear && signal+3.4f<=RoadGreen && clearExit;
            if(car.distance<=limitBeforeZebra+.001f && !canEnter)limit=Mathf.Min(limit,limitBeforeZebra);

            float room=Mathf.Max(0,limit-car.distance);
            float target=Mathf.Min(car.cruise,Mathf.Sqrt(2*Brake*room));
            car.speed=Mathf.MoveTowards(car.speed,target,(target<car.speed?Brake:2.2f)*TrafficStep);
            car.distance+=Mathf.Min(room,car.speed*TrafficStep);
            if(car.faculty>=0){
                parking.StreetPosition(car.faculty,car.distance);
                if(car.turningIn && car.distance>=FacultyParking.TurnIn-.001f &&
                    BusClearAtJunction(at,busRuns) && parking.TurnIntoCampus(car.faculty)){
                    lane.active.RemoveAt(i--);
                    continue;
                }
            }
            leadPosition=car.distance;
            leadHalf=car.halfLength;
        }

        if(lane.active.Count>0 && lane.active[0].previous>=Portal){
            var cleared=lane.active[0];
            lane.active.RemoveAt(0);
            if(cleared.faculty>=0)parking.ExitStreet(cleared.faculty);
            else{
                cleared.hull.gameObject.SetActive(false);
                lane.parked.Push(cleared);
            }
        }

        if(lane.active.Count>0 && lane.active[^1].distance<-Portal+7)return;
        // Reserve the portal for the scheduled bus, then settle into the queue behind it.
        float toBus=Mathf.Repeat(ServiceEntry-phase,ServiceCycle);
        if(busRuns && (busProgress<-Portal+10 || toBus<121 || lane.active.Count>=6))return;
        if(north && parking){
            int faculty=parking.NextDriver(at);
            if(faculty>=0){
                parking.StartOnStreet(faculty,-Portal);
                lane.active.Add(FacultyCar(faculty,-Portal,true));
                return;
            }
            if(busRuns && parking.NextDriver(at+13)>=0)return;
        }
        if(at<lane.nextEntry || lane.parked.Count==0)return;
        int seed=lane.seed+lane.serial++*2411;
        lane.nextEntry=at+NextMotorGap(lane,direction,seed,at);
        EnterMotorLane(lane,direction,seed,at);
    }

    void RefreshMotorTraffic(float minute,int routeStage)
    {
        int day=CampusClock.DayIndex;
        if(day!=trafficDay || minute<lastTrafficMinute-.1f){
            trafficDay=day;
            trafficTime=390;
            if(parking)parking.ResetTraffic();
            for(int i=0;i<motor.Length;i++){
                var lane=motor[i];
                foreach(var car in lane.active){
                    if(car.faculty<0){
                        car.hull.gameObject.SetActive(false);
                        lane.parked.Push(car);
                    }
                }
                lane.active.Clear();
                lane.seed=1913+day*7147+i*1319;
                lane.serial=lane.burst=0;
                lane.nextEntry=trafficTime+7*Variation(lane.seed);
            }
        }

        lastTrafficMinute=minute;
        while(trafficTime<minute){
            trafficTime+=TrafficStep;
            if(parking){
                parking.BeginTrafficStep();
                bool merge=parking.MergeRequested && MergeGap(trafficTime,Runs(routeStage,0));
                int joined=parking.AdvanceCampus(trafficTime,merge);
                if(joined>=0)JoinNorthbound(joined);
            }
            for(int i=0;i<motor.Length;i++)AdvanceMotorLane(i*2,trafficTime,Runs(routeStage,i*2));
        }
        float blend=1-Mathf.Clamp01((trafficTime-minute)/TrafficStep);
        if(parking)parking.PaintTraffic(blend);
        for(int i=0;i<motor.Length;i++){
            int direction=Direction(i*2);
            foreach(var car in motor[i].active){
                if(car.faculty>=0)continue;
                float z=direction*Mathf.Lerp(car.previous,car.distance,blend);
                car.hull.localPosition=Road(z,direction*MotorLane,VehicleGround);
            }
        }
    }

    internal static Vector3 CabSign(bool tram)
    {
        float y=tram?1.353f:1.276f,end=(tram?5.9f:BusLength)*.5f;
        return new Vector3(0,y,end-.22f*Mathf.InverseLerp(.825f,1.48f,y)+.022f);
    }

    static void CabFront(CampusPropMesh car,float end,string paint,bool tram)
    {
        float belt=.825f;
        Vector3 Corner(float side,float y){
            float rake=Mathf.InverseLerp(belt,1.48f,y);
            return new Vector3(side*Mathf.Lerp(.695f,.63f,rake),y,end-.30f);
        }
        Vector3 Nose(float side,float y){
            float rake=Mathf.InverseLerp(belt,1.48f,y);
            return new Vector3(side*Mathf.Lerp(.52f,.49f,rake),y,end-.22f*rake);
        }
        void Wrap(float low,float high,string center,string flank)
        {
            car.Face(CampusPropMesh.Ink(center),Nose(-1,low),Nose(1,low),Nose(1,high),Nose(-1,high));
            for(int side=-1;side<=1;side+=2)
                car.Face(CampusPropMesh.Ink(flank),Corner(side,low),Nose(side,low),Nose(side,high),Corner(side,high));
        }
        Wrap(.333f,belt,paint,paint);
        Wrap(belt,1.40f,"476B7B","344B57");
        Wrap(1.40f,1.48f,tram?"738A99":paint,tram?"8599A1":paint);
        car.Face(CampusPropMesh.Ink("AAB3A4"),Corner(-1,1.48f),Corner(1,1.48f),Nose(1,1.48f),Nose(-1,1.48f));
        Vector3 Screen(float x,float y)=>Nose(x,y)+Vector3.forward*.006f;
        car.Face(CampusPropMesh.Ink("83ACB1"),Screen(-.93f,1.19f),Screen(.90f,1.19f),Screen(.84f,1.10f),Screen(-.70f,1.10f));
        for(int side=-1;side<=1;side+=2){
            float x=side*.46f;
            car.Face(CampusPropMesh.Ink("2F4854"),Screen(x,.86f),Screen(x+.04f,.86f),
                Screen(x-.30f,.98f),Screen(x-.34f,.98f));
        }
        var sign=CabSign(tram);
        float signY=sign.y,z=sign.z;
        car.Box(0,signY,z,.62f,.126f,.064f,"293F48");
        string[] digits=tram?new[]{"111001111100111","111001010010010"}:new[]{"111100111001111","111101101101111"};
        const float dot=.018f;
        for(int i=0;i<digits.Length;i++)
            for(int pixel=0;pixel<15;pixel++)
                if(digits[i][pixel]=='1')
                    car.Box((4*i+pixel%3-3)*dot,signY+(2-pixel/3)*dot,z+.034f,dot,.016f,.007f,"EAD39D");
    }

    static CampusPropMesh Carriage(bool tram,int variant)
    {
        var car=new CampusPropMesh();
        string body=tram?"2864A1":((variant/2+variant/4)%2==0?"2E7D80":"4C6687");
        string ivory=tram?"BAC6CD":"F1DEAB";
        const string ink="283940", glass="527C88";
        float length=tram?5.9f:BusLength;
        float doorway=DoorZ(tram),halfLength=length*.5f,opening=.37f;
        void Skin(float from,float to,float x,float width){
            float centre=(from+to)*.5f;
            car.Box(x,.58f,centre,width,.49f,to-from,body);
            car.Box(x,1.13f,centre,width-.038f,.62f,to-from-.045f,tram?"354D5B":ivory);
        }
        car.Box(0,.228f,0,1.14f,.24f,length-.23f,ink);
        Skin(-halfLength,doorway-opening,0,1.39f);
        Skin(doorway+opening,halfLength-.30f,0,1.39f);
        // The entire doorway is cut from the body. The sill and lit cabin behind it
        // hide feet gradually while the rider steps from pavement to the aisle.
        Skin(doorway-opening-.015f,doorway+opening+.015f,-.425f,.54f);
        car.Box(.28f,.285f,doorway,.91f,.086f,.76f,"343C43");
        car.Box(.32f,.326f,doorway,.79f,.031f,.67f,"A8875F");
        car.Box(.728f,.297f,doorway,.12f,.064f,.64f,"807565");
        car.Box(.748f,.245f,doorway,.171f,.048f,.60f,"DAC08F");
        car.Box(-.13f,.61f,doorway,.28f,.14f,.57f,tram?"4A6474":"4A777C");
        car.Box(-.13f,.84f,doorway-.24f,.28f,.46f,.09f,tram?"465C68":"406065");
        car.Box(.588f,.89f,doorway+opening,.095f,1.11f,.058f,"A8865B");
        car.Box(.588f,.89f,doorway-opening,.095f,1.11f,.058f,"A8865B");
        car.Box(.08f,1.452f,doorway,1.16f,.064f,.74f,"E9C188");
        // The clipped roof ends leave room for the raked driver's cab.
        car.Box(0,1.51f,-.09f,1.34f,.13f,length-.32f,tram?"8196A3":body);
        car.Box(0,1.61f,-.12f,1.20f,.10f,length-.50f,ivory);
        CabFront(car,halfLength,body,tram);
        int bays=tram?9:6;
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<bays;i++){
                float pitch=(length-.23f)/bays,z=(i+.5f)*pitch-(length-.23f)/2;
                bool door=side==1 && i==bays/2;
                if(door)continue;
                car.Box(side*.673f,1.10f,z,.034f,.50f,pitch-.055f,ink);
                car.Box(side*.70f,tram?1.057f:1.08f,z,.012f,tram?.40f:.28f,pitch-.12f,glass);
                car.Box(side*.712f,1.16f,z+.035f,.008f,.075f,pitch*.45f,"9BC0BE");

            }
            foreach(float z in new[]{length*-.31f,length*.31f}){
                CampusRoadVehicles.Wheel(car,side,.622f,.208f,z,.208f,.15f,false);
            }
            car.Box(side*.49f,.65f,length*.5f,.21f,.12f,.035f,"FFE8A2");
            car.Box(side*.49f,.65f,-length*.5f,.17f,.11f,.035f,"EB7353");
        }
        // A vented rooftop unit feeds the passenger saloon. Nearby escape hatches have raised rims.
        car.Box(0,1.688f,-.55f,.81f,.14f,.95f,"667975");
        for(int fin=0;fin<7;fin++)
            car.Box(0,1.78f,-.91f+fin*.112f,.70f,.061f,.063f,fin%2==0?"B5BB9F":"91A69B");
        car.Box(0,1.678f,-halfLength+.48f,.64f,.041f,.48f,"5A716F");
        car.Box(0,1.706f,-halfLength+.48f,.54f,.021f,.39f,"ADBAAA");
        if(!tram){
            car.Box(0,1.681f,.68f,.61f,.041f,.49f,"617976");
            car.Box(0,1.710f,.68f,.51f,.025f,.39f,"B1C6AF");
            for(int side=-1;side<=1;side+=2)
                for(int sign=-1;sign<=1;sign+=2){
                    float a=sign<0?-halfLength+.22f:doorway+opening+.07f;
                    float b=sign<0?doorway-opening-.07f:halfLength-.32f;
                    car.Box(side*.702f,.619f,(a+b)*.5f,.014f,.073f,b-a,"E8C484");
                }
        }
        if(tram){
            // Blue lower skirt, narrow white wave and recessed flexible joints.
            foreach(int side in new[]{-1,1}){
                foreach(float end in new[]{-1f,1f}){
                    float z=end*halfLength*.54f;
                    car.Box(side*.703f,.764f,z,.032f,.104f,halfLength*.83f,"C8D0CE");
                    car.Box(side*.703f,.395f,z,.032f,.035f,halfLength*.81f,"CFAD62");
                    for(int i=0;i<24;i++){
                        float line=end*(.46f+.093f*i);
                        float y=1.37f+Mathf.Sin((i%8)*Mathf.PI/4)*.034f;
                        car.Box(side*.699f,y,line,.022f,.023f,.103f,"B8C6C8");
                    }
                    for(int rib=-2;rib<=2;rib++)
                        car.Box(side*.720f,.961f,end*1.08f+rib*.046f,.042f,1.19f,.032f,rib%2==0?"34454F":"607079");
                }
                car.Box(side*.526f,.88f,halfLength+.023f,.075f,.29f,.026f,"D5E7E5");
            }
            car.Box(0,.52f,halfLength+.03f,1.12f,.135f,.04f,"3872AE");
            // Hinged roof pickup and contact bar, open space inside the diamond.
            Vector3 apex=new Vector3(0,2.08f,.63f);
            foreach(float side in new[]{-.11f,.11f}){
                Vector3 p=apex+Vector3.right*side;
                foreach(float end in new[]{-.39f,.39f}){
                    Vector3 elbow=new Vector3(side,1.83f,.63f+end);
                    Vector3 bottom=new Vector3(side,1.63f,.63f);
                    var edge=new Vector3(0,.032f,0);
                    car.Face(new Color32(169,79,63,255),bottom,elbow,elbow+edge,bottom+edge);
                    car.Face(new Color32(169,79,63,255),elbow,p,p+edge,elbow+edge);
                }
            }
            car.Box(0,2.10f,.63f,.73f,.045f,.06f,ink);
        }
        return car;
    }


    void Update()
    {
        float minute=LocalMinute,signal=SignalPhase(minute);
        signals?.Update(signal<WalkGreen,signal>=WalkClear && signal<RoadGreen,signal>=RoadGreen && signal<RoadAmber);
        int routeStage=state?.TransitToday??0, stopStage=state?.TransitStage??0;
        if(visibleStopStage!=stopStage){
            visibleStopStage=stopStage;
            foreach(var stop in stops)if(stop)stop.gameObject.SetActive(stopStage>=1);
        }
        bool switchRoutes=routeStage!=visibleRouteStage;visibleRouteStage=routeStage;
        RefreshMotorTraffic(minute,routeStage);
        for(int i=0;i<fleet.Length;i++){
            int line=i%4;
            var vehicle=fleet[i];
            if(vehicle==null)continue;
            bool inService=Runs(routeStage,line);
            if(switchRoutes)vehicle.hull.gameObject.SetActive(inService);
            if(!inService)continue;
            float phase=Mathf.Repeat(minute-Arrival[line],ServiceCycle);
            float z=Sample(line,phase,minute,out float open);
            vehicle.hull.localPosition=Road(z,Lanes[line],VehicleGround);
            float door=DoorZ(IsTram(line)),slide=.145f+open*.38f;
            vehicle.leftDoor.localPosition=new Vector3(.758f,.91f,door-slide);
            vehicle.rightDoor.localPosition=new Vector3(.758f,.91f,door+slide);
        }
    }

}
