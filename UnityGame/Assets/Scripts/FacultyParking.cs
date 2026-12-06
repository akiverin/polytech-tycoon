using System.Linq;
using UnityEngine;

internal sealed class FacultyParking : MonoBehaviour
{
    const int OriginalCount=3;
    const float FacultyArrival=525, FacultyExit=1182, WalkPace=1.48f;
    static readonly int[] FacultyIds={0,2,5,1,3,6};
    static readonly int[] Bays={0,2,4,0,1,2};
    static readonly int[] Designs={2,0,3,1,7,5};
    // Approximate times at the campus gate. Drivers start farther south in normal lane traffic.
    static readonly float[] ArrivalTimes={481,491,501,485,494,503};
    const float ApproachLead=53, CampusPace=5.8f;
    internal const float TurnIn=CampusSite.DriveZ-5.0f, JoinStreet=CampusSite.DriveZ+8.8f;
    static readonly Vector3 StreetAxis=new Vector3(CampusTraffic.Slope,0,1).normalized;
    readonly Trip[] trips=new Trip[FacultyIds.Length];
    AcademicState state;
    static FacultyParking instance;
    Transform checkpoint,barrier,extraParking;
    Material vehicleInk;
    int junctionOwner=-1;

    enum Stage { Waiting, HighwayArrival, Entering, Parked, Leaving, HighwayDeparture, Gone }

    sealed class Trip
    {
        internal Transform car,lights;
        internal Vector3[] arrival,departure,walk;
        internal Vector3 bayHeading;
        internal float arrivalLength,departureLength,walkLength,stopBeforeMerge;
        internal float start,parked,departureTime,distance;
        internal float halfLength,halfWidth;
        internal Stage stage;
        internal bool approaching,walkingIn,arrived,departed;
        internal float walkOutStart;
        internal Vector3 point,previous,heading,near,ahead;
    }

    internal static bool Drives(int faculty)
    {
        int index=System.Array.IndexOf(FacultyIds,faculty);
        return index>=0 && (index<OriginalCount || instance && instance.state.ExtraParkingToday);
    }

    internal static bool ExpansionNeeded(AcademicState game)
    {
        for(int i=0;i<OriginalCount;i++)
            if(game.Teacher(FacultyIds[i])==null)return false;
        for(int i=OriginalCount;i<FacultyIds.Length;i++)
            if(game.Teacher(FacultyIds[i])!=null)return true;
        return false;
    }

    static Vector3[] Lane(Vector3[] route,float side)
    {
        var path=new Vector3[route.Length];
        for(int i=0;i<route.Length;i++){
            Vector3 direction=route[Mathf.Min(i+1,route.Length-1)]-route[Mathf.Max(0,i-1)];
            path[i]=route[i]+Vector3.Cross(Vector3.up,direction).normalized*side;
        }
        return path;
    }

    internal void Init(AcademicState game)
    {
        instance=this;state=game;
        vehicleInk=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        RefreshCheckpoint();
        RefreshParking();
        var highway=CampusSite.StreetMouth;
        var streetAxis=StreetAxis;
        var fromGate=CampusSite.Follow(CampusSite.WaterfrontDrive,CampusSite.RampEnd,CampusSite.DriveFork);
        var original=fromGate.Concat(CampusSite.Follow(CampusSite.ParkingEntry,CampusSite.DriveFork,CampusSite.ForecourtDrive[0]).Skip(1)).ToArray();
        var expansion=CampusSite.Follow(CampusSite.WaterfrontDrive,CampusSite.RampEnd,CampusSite.EastJunction);
        for(int i=0;i<trips.Length;i++){
            bool upper=i>=OriginalCount;
            float x=upper?CampusSite.ExtraBayX(Bays[i]):CampusSite.BayX(Bays[i]);
            float side=upper?1:-1,z=upper?CampusSite.ExtraParkingZ:CampusSite.ParkingZ;
            var parked=CampusSite.Point(x,z);
            var baseline=upper?expansion:original;
            var turn=CampusSite.Point(x+side*2.15f,CampusSite.ParkingAisle);
            var shared=baseline.Concat(CampusSite.Follow(CampusSite.ForecourtDrive,baseline[^1],turn).Skip(1)).ToArray();
            var approach=Lane(shared,.92f);
            if(!upper){
                // The north side of the main bays must leave room behind parked cars.
                for(int point=0;point<approach.Length;point++){
                    var at=approach[point];
                    float aisle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(CampusSite.BayX(0)-7,CampusSite.BayX(0)-1,at.x));
                    at.z=Mathf.Lerp(at.z,Mathf.Max(at.z,CampusSite.ParkingAisle-.19f),aisle);
                    approach[point]=at;
                }
            }
            var exit=Lane(shared,-.92f).Reverse().ToArray();
            var arrivalTurn=CampusSite.Curve(CampusTraffic.Road(TurnIn,CampusTraffic.MotorLane,CampusTraffic.VehicleGround),
                CampusTraffic.Road(TurnIn+2.0f,CampusTraffic.MotorLane,CampusTraffic.VehicleGround),
                highway-streetAxis*.85f+CampusSite.RoadRight*.85f,approach[0]);
            var incoming=arrivalTurn.Concat(approach.Skip(1)).Concat(CampusSite.Curve(
                approach[^1],CampusSite.Point(x+side*1.04f,CampusSite.ParkingAisle+side*.88f),
                CampusSite.Point(x, z-side*1.72f),parked).Skip(1)).ToArray();
            var exitStreet=CampusSite.Curve(exit[^1],highway+streetAxis*1.32f+CampusSite.RoadRight*1.15f,
                CampusTraffic.Road(JoinStreet-3.8f,CampusTraffic.MotorLane,CampusTraffic.VehicleGround),
                CampusTraffic.Road(JoinStreet,CampusTraffic.MotorLane,CampusTraffic.VehicleGround));
            float reverseZ=CampusSite.ParkingAisle+(upper?.55f:-.30f);
            var outgoing=CampusSite.Curve(parked,CampusSite.Point(x,reverseZ),
                CampusSite.Point(x+side*1.05f,Mathf.Lerp(reverseZ,exit[0].z,.46f)),exit[0])
                .Concat(exit.Skip(1)).Concat(exitStreet.Skip(1)).ToArray();
            Vector3 fromCar=CampusSite.Point(x+side*1.16f,z);
            var walk=upper?
                CampusSite.Curve(fromCar,CampusSite.Point(CampusSite.EntryFoot.x-4.45f,16.9f),CampusSite.EntryFoot):
                new[]{fromCar}.Concat(CampusSite.Follow(CampusSite.ForecourtDrive,
                    CampusSite.Point(fromCar.x,CampusSite.ParkingAisle),CampusSite.ForecourtTurn))
                    .Concat(CampusSite.EntranceDrive.Skip(1)).ToArray();
            var car=CampusRoadVehicles.Build(Designs[i],transform,vehicleInk);
            car.name="Автомобиль · "+AcademicState.Faculty[FacultyIds[i]];
            car.localScale=Vector3.one*1.35f;
            var design=CampusRoadVehicles.Designs[Designs[i]];
            trips[i]=new Trip{car=car,lights=car.GetChild(0),arrival=incoming,departure=outgoing,walk=walk,
                start=ArrivalTimes[i]-ApproachLead,departureTime=1217+7.4f*i,bayHeading=side*Vector3.forward,
                halfLength=design.Length*.675f,halfWidth=design.Width*.675f,
                arrivalLength=CampusSite.Distance(incoming),departureLength=CampusSite.Distance(outgoing),
                walkLength=CampusSite.Distance(walk),stopBeforeMerge=DepartureStop(outgoing)};
            car.gameObject.SetActive(false);
        }
    }

    static float Lateral(Vector3 point)=>Vector3.Dot(point-CampusTraffic.Road(0,0),CampusSite.RoadRight);

    static float DepartureStop(Vector3[] route)
    {
        float metres=0;
        for(int i=1;i<route.Length;i++){
            if(Lateral(route[i])<CampusTraffic.MotorLane+2.95f)return Mathf.Max(0,metres-.35f);
            metres+=Vector3.Distance(route[i-1],route[i]);
        }
        return metres;
    }

    internal void RefreshParking()
    {
        Shader.SetGlobalFloat("_CampusExtraParking",state.extraParkingOwned?1:0);
        if(state.extraParkingOwned && !extraParking)
            extraParking=CampusSite.BuildParkingExpansion(transform,vehicleInk);
        if(extraParking)extraParking.gameObject.SetActive(state.extraParkingOwned);
    }

    internal void RefreshCheckpoint()
    {
        bool installed=state.HasSecurity(SecurityUpgrade.Perimeter) && state.HasSecurity(SecurityUpgrade.Checkpoint);
        if(installed && !checkpoint){
            checkpoint=new GameObject("КПП ограды кампуса"){layer=8}.transform;
            checkpoint.SetParent(transform,false);
            var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
            CampusSite.BuildCheckpoint(checkpoint,ink);
            var arm=new CampusPropMesh();
            arm.Box(0,0,-2.52f,.095f,.126f,5.04f,"ECE5CA");
            for(int i=0;i<8;i++)arm.Box(0,.003f,-.21f-i*.62f,.099f,.129f,.205f,"B84E47");
            barrier=arm.Build(checkpoint,"Шлагбаум КПП",ink,CampusSite.GatePivot);
        }
        if(checkpoint)checkpoint.gameObject.SetActive(installed);
    }

    void OnDestroy(){if(instance==this)instance=null;}

    bool HasDriver(int i)=>(i<OriginalCount || state.ExtraParkingToday) && state.Teacher(FacultyIds[i])!=null;
    internal float StreetHalfLength(int i)=>trips[i].halfLength*StreetAxis.z;
    internal Transform StreetHull(int i)=>trips[i].car;
    internal bool KeepsStreetCar(int i)=>HasDriver(i);

    internal void ResetTraffic()
    {
        junctionOwner=-1;
        for(int i=0;i<trips.Length;i++){
            var trip=trips[i];
            trip.departureTime=1217+7.4f*i;
            trip.walkingIn=trip.arrived=trip.departed=false;
            trip.walkOutStart=FacultyExit+CampusCommute.StairMinutes;
            trip.stage=Stage.Waiting;
            trip.parked=0;
            trip.distance=0;
            trip.approaching=false;
        }
    }

    internal void BeginTrafficStep()
    {
        for(int i=0;i<trips.Length;i++){
            var trip=trips[i];
            trip.previous=trip.point;
            if(HasDriver(i))continue;
            if(junctionOwner==i)junctionOwner=-1;
            trip.stage=Stage.Waiting;
            trip.approaching=false;
        }
    }

    internal int NextDriver(float minute)
    {
        float due=float.PositiveInfinity;
        int next=-1;
        for(int i=0;i<trips.Length;i++){
            var trip=trips[i];
            if(trip.stage!=Stage.Waiting || !HasDriver(i) || minute<trip.start || minute>=FacultyArrival)continue;
            if(trip.start>=due)continue;
            due=trip.start;
            next=i;
        }
        return next;
    }

    internal void StartOnStreet(int i,float z)
    {
        var trip=trips[i];
        trip.stage=Stage.HighwayArrival;
        StreetPosition(i,z);
        trip.previous=trip.point;
    }

    internal void StreetPosition(int i,float z)
    {
        var trip=trips[i];
        trip.point=CampusTraffic.Road(z,CampusTraffic.MotorLane,CampusTraffic.VehicleGround);
        trip.heading=StreetAxis;
    }

    internal void ExitStreet(int i)=>trips[i].stage=Stage.Gone;
    internal bool JunctionOccupied=>junctionOwner>=0;

    internal bool MergeRequested
    {
        get {
            if(JunctionOccupied)return false;
            foreach(var trip in trips)
                if(trip.stage==Stage.Leaving && trip.distance>=trip.stopBeforeMerge-.01f)return true;
            return false;
        }
    }

    internal bool TurnIntoCampus(int i)
    {
        if(JunctionOccupied)return false;
        var trip=trips[i];
        if(!Fits(i,trip.arrival,1.3f))return false;
        junctionOwner=i;
        trip.stage=Stage.Entering;
        trip.distance=0;
        return true;
    }

    internal int AdvanceCampus(float minute,bool mergeClear)
    {
        int joined=-1;
        for(int i=0;i<trips.Length;i++){
            var trip=trips[i];
            if(trip.stage==Stage.Parked && minute>=trip.departureTime){
                trip.stage=Stage.Leaving;
                trip.distance=0;
            }
            bool entering=trip.stage==Stage.Entering;
            bool leaving=trip.stage==Stage.Leaving;
            if(!entering && !leaving)continue;

            var route=entering?trip.arrival:trip.departure;
            float end=entering?trip.arrivalLength:trip.departureLength;
            if(leaving && junctionOwner!=i){
                if(trip.distance>=trip.stopBeforeMerge-.01f && !JunctionOccupied && joined<0 && mergeClear)
                    junctionOwner=i;
                if(junctionOwner!=i)end=trip.stopBeforeMerge;
            }
            float remaining=end-trip.distance;
            float cruise=entering && trip.arrivalLength-trip.distance<5.2f ? 3.6f : CampusPace;
            float step=Mathf.Min(remaining,cruise*CampusTraffic.TrafficStep);
            if(step>.001f && Fits(i,route,trip.distance+step*.5f) && Fits(i,route,trip.distance+step))
                trip.distance+=step;

            trip.point=CampusSite.AtDistance(route,trip.distance,out trip.heading);
            trip.point.y=CampusSite.DriveHeight(trip.point);
            trip.near=trip.point;
            trip.ahead=CampusSite.AtDistance(route,Mathf.Min(end,trip.distance+7),out _);
            trip.approaching=true;
            if(entering && junctionOwner==i && Lateral(trip.point)>CampusTraffic.MotorLane+3.0f)
                junctionOwner=-1;
            if(entering && trip.distance>=trip.arrivalLength-.001f){
                trip.stage=Stage.Parked;
                trip.parked=minute;
                trip.heading=trip.bayHeading;
                trip.approaching=false;
                if(junctionOwner==i)junctionOwner=-1;
            }
            if(leaving && trip.distance>=trip.departureLength-.001f){
                trip.stage=Stage.HighwayDeparture;
                trip.approaching=false;
                junctionOwner=-1;
                joined=i;
            }
        }
        return joined;
    }

    bool Fits(int index,Vector3[] route,float distance)
    {
        var trip=trips[index];
        var at=CampusSite.AtDistance(route,distance,out var heading);
        var area=new CarFootprint(at,heading,trip.halfLength,trip.halfWidth);
        for(int i=0;i<trips.Length;i++){
            if(i==index)continue;
            var other=trips[i];
            if(other.stage is not (Stage.Entering or Stage.Parked or Stage.Leaving))continue;
            if(CampusSite.GroundDistanceSquared(at,other.point)>22)continue;
            var obstacle=new CarFootprint(other.point,other.heading,other.halfLength,other.halfWidth);
            if(area.Overlaps(obstacle))return false;
        }
        return true;
    }

    readonly struct CarFootprint
    {
        readonly Vector2 center,forward,side;
        readonly float halfLength,halfWidth;

        internal CarFootprint(Vector3 point,Vector3 heading,float length,float width)
        {
            center=new Vector2(point.x,point.z);
            forward=new Vector2(heading.x,heading.z).normalized;
            side=new Vector2(forward.y,-forward.x);
            halfLength=length;
            halfWidth=width;
        }

        float Extent(Vector2 axis)=>halfLength*Mathf.Abs(Vector2.Dot(forward,axis))+
            halfWidth*Mathf.Abs(Vector2.Dot(side,axis));

        bool Separate(CarFootprint other,Vector2 axis)
            =>Mathf.Abs(Vector2.Dot(center-other.center,axis))>Extent(axis)+other.Extent(axis)+.20f;

        internal bool Overlaps(CarFootprint other)=>!Separate(other,forward) && !Separate(other,side) &&
            !Separate(other,other.forward) && !Separate(other,other.side);
    }

    internal void PaintTraffic(float blend)
    {
        float open=0;
        foreach(var trip in trips){
            bool shown=trip.stage is not (Stage.Waiting or Stage.Gone);
            if(trip.car.gameObject.activeSelf!=shown)trip.car.gameObject.SetActive(shown);
            if(!shown)continue;
            var point=Vector3.Lerp(trip.previous,trip.point,blend);
            var heading=trip.heading;
            heading.y=0;
            bool moving=trip.stage!=Stage.Parked;
            if(heading.sqrMagnitude>.00001f){
                var rotation=Quaternion.LookRotation(heading,Vector3.up);
                if(trip.stage==Stage.Leaving){
                    var parked=Quaternion.LookRotation(trip.bayHeading,Vector3.up);
                    float turning=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.45f,4.65f,trip.distance));
                    rotation=Quaternion.Slerp(parked,rotation,turning);
                }
                trip.car.localRotation=rotation;
            }
            trip.car.localPosition=point;
            trip.lights.gameObject.SetActive(moving);
            if(trip.approaching && CampusSite.GroundDistanceSquared(point,CampusSite.Point(CampusSite.GateX,CampusSite.GateZ))<82)
                open=Mathf.Max(open,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.85f,8.75f,Mathf.Abs(point.x-CampusSite.GateX))));
        }
        if(barrier)barrier.localRotation=Quaternion.Euler(open*87f,0,0);
    }

    internal static Vector3 PedestrianOffset(Vector3 feet)
    {
        if(!instance || !CampusSession.Running || feet.y<-.31f || feet.y>.24f)return Vector3.zero;
        bool traffic=false;
        foreach(var trip in instance.trips){
            if(!trip.approaching)continue;
            CampusSite.Project(feet,trip.near,trip.ahead,out var predicted);
            if(CampusSite.GroundDistanceSquared(feet,predicted)>6.35f*6.35f)continue;
            traffic=true;break;
        }
        if(!traffic)return Vector3.zero;

        float closest=2.86f*2.86f;
        Vector3 refuge=feet;
        for(int road=0;road<CampusSite.Drives.Length;road++){
            var path=CampusSite.Drives[road];
            var verge=CampusSite.Verges[road];
            for(int i=1;i<path.Length;i++){
                float t=CampusSite.Project(feet,path[i-1],path[i],out var at);
                float distance=CampusSite.GroundDistanceSquared(feet,at);
                if(distance>=closest)continue;
                closest=distance;
                refuge=Vector3.Lerp(verge[i-1],verge[i],t);
            }
        }
        refuge.y=feet.y;
        return refuge-feet;
    }

    internal bool SampleFaculty(CampusActor actor,Camera camera,out bool visible)
    {
        visible=false;
        int i=System.Array.IndexOf(FacultyIds,actor.EmployeeId);
        if(i<0 || !Drives(actor.EmployeeId))return false;
        float minute=CampusCommute.Minute;
        var trip=trips[i];
        float stairs=CampusCommute.StairMinutes;
        float walkMinutes=trip.walkLength*CampusClock.MinutesPerSecond/WalkPace;
        bool morning=minute<FacultyExit;
        if(morning && trip.arrived)return false;
        bool stillDriving=trip.stage is Stage.HighwayArrival or Stage.Entering;
        if(morning && !stillDriving && trip.stage!=Stage.Parked && minute>=FacultyArrival){
            trip.arrived=true;
            return false;
        }

        actor.Building=actor.Floor=0;actor.gameObject.layer=8;
        actor.transform.localScale=Vector3.one*1.54f;
        actor.SetRide(CampusRide.OnFoot);
        if(morning && trip.stage==Stage.Parked){
            float arrival=Mathf.Max(FacultyArrival,trip.parked+walkMinutes+stairs);
            if(minute>=arrival-stairs){
                if(!trip.walkingIn){
                    // Street traffic replays the morning on load, but these actors have already arrived.
                    trip.arrived=true;
                    return false;
                }
                visible=CampusEntranceFlow.Cross(actor,true,Time.deltaTime,camera,out trip.arrived);
                return !trip.arrived;
            }
            trip.walkingIn=true;
            float t=Mathf.InverseLerp(arrival-stairs-walkMinutes,arrival-stairs,minute);
            var position=CampusSite.AtDistance(trip.walk,t*trip.walkLength,out _);
            CampusCommute.Step(actor,position,t>0?"Идёт с парковки в корпус":"Выходит из автомобиля",camera,t>0);
            visible=true;
            return true;
        }

        if(!morning && trip.stage==Stage.Parked && minute<trip.departureTime){
            if(!trip.departed){
                visible=CampusEntranceFlow.Cross(actor,false,Time.deltaTime,camera,out trip.departed);
                if(trip.departed)trip.walkOutStart=minute;
                trip.departureTime=Mathf.Max(trip.departureTime,minute+walkMinutes+1);
                return true;
            }
            float t=Mathf.InverseLerp(trip.walkOutStart,trip.walkOutStart+walkMinutes,minute);
            var position=CampusSite.AtDistance(trip.walk,(1-t)*trip.walkLength,out _);
            // Keep the walk in the outbound lane where it joins the bottom of the steps.
            position+=CampusSite.EntryAcross*CampusEntranceFlow.Lane*(1-Mathf.SmoothStep(0,1,
                Mathf.InverseLerp(0,1.65f,t*trip.walkLength)));
            CampusCommute.Step(actor,position,t<1?"Идёт к своему автомобилю":"Готовится выезжать",camera,t<1);
            visible=true;
            return true;
        }

        actor.transform.position=trip.car.localPosition;
        actor.Activity=morning?"Едет в кампус на автомобиле":"Уезжает с парковки";
        return true;
    }
}
