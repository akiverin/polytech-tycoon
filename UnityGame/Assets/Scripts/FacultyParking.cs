using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(-45)]
internal sealed class FacultyParking : MonoBehaviour
{
    const int OriginalCount=3;
    const float FacultyArrival=525, FacultyExit=1182, WalkPace=1.48f;
    static readonly int[] FacultyIds={0,2,5,1,3,6};
    static readonly int[] Bays={0,2,4,0,1,2};
    static readonly int[] Designs={2,0,3,1,7,5};
    static readonly float[] ArrivalTimes={481,491,501,485,494,503};
    readonly Trip[] trips=new Trip[FacultyIds.Length];
    AcademicState state;
    static FacultyParking instance;
    Transform checkpoint,barrier,extraParking;
    Material vehicleInk;

    sealed class Trip
    {
        internal Transform car,lights;
        internal Vector3[] arrival,departure,walk;
        internal Vector3 bayHeading;
        internal float arrivalLength,departureLength,walkLength;
        internal float start,parked,departureTime,exitDuration;
        internal bool approaching;
        internal Vector3 near,ahead;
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
        var streetAxis=new Vector3(CampusTraffic.Slope,0,1).normalized;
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
            var exit=Lane(shared,-.92f).Reverse().ToArray();
            var arrivalTurn=CampusSite.Curve(CampusTraffic.Road(CampusSite.DriveZ-19,3.55f),
                highway-streetAxis*4.65f-CampusSite.RoadRight*1.13f,
                highway-streetAxis*.85f+CampusSite.RoadRight*.54f,approach[0]);
            var incoming=arrivalTurn.Concat(approach.Skip(1)).Concat(CampusSite.Curve(
                approach[^1],CampusSite.Point(x+side*1.04f,CampusSite.ParkingAisle+side*.88f),
                CampusSite.Point(x, z-side*1.72f),parked).Skip(1)).ToArray();
            var exitStreet=CampusSite.Curve(exit[^1],highway+streetAxis*1.32f+CampusSite.RoadRight*1.15f,
                highway+streetAxis*4.3f-CampusSite.RoadRight*1.13f, CampusTraffic.Road(CampusSite.DriveZ+30,3.55f));
            var outgoing=CampusSite.Curve(parked,CampusSite.Point(x,z-side*1.50f),exit[0])
                .Concat(exit.Skip(1)).Concat(exitStreet.Skip(1)).ToArray();
            Vector3 fromCar=CampusSite.Point(x+side*1.16f,z);
            var walk=upper?
                CampusSite.Curve(fromCar,CampusSite.Point(8.65f,16.9f),CampusSite.EntryFoot):
                new[]{fromCar}.Concat(CampusSite.Follow(CampusSite.ForecourtDrive,
                    CampusSite.Point(fromCar.x,CampusSite.ParkingAisle),CampusSite.ForecourtTurn))
                    .Concat(CampusSite.EntranceDrive.Skip(1)).ToArray();
            var car=CampusRoadVehicles.Build(Designs[i],transform,vehicleInk);
            car.name="Автомобиль · "+AcademicState.Faculty[FacultyIds[i]];
            car.localScale=Vector3.one*1.35f;
            float driveMinutes=upper?10.6f:8.0f;
            trips[i]=new Trip{car=car,lights=car.GetChild(0),arrival=incoming,departure=outgoing,walk=walk,
                start=ArrivalTimes[i],parked=ArrivalTimes[i]+driveMinutes,departureTime=1217+7.4f*i,
                exitDuration=upper?11.2f:8.4f,bayHeading=side*Vector3.forward,
                arrivalLength=CampusSite.Distance(incoming),departureLength=CampusSite.Distance(outgoing),walkLength=CampusSite.Distance(walk)};
        }
        Update();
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

    static bool MovingRoute(Trip trip,float minute,out Vector3[] route,out float distance)
    {
        if(minute>=trip.start && minute<trip.parked){
            route=trip.arrival;
            distance=Mathf.InverseLerp(trip.start,trip.parked,minute)*trip.arrivalLength;
            return true;
        }
        if(minute>=trip.departureTime && minute<trip.departureTime+trip.exitDuration){
            route=trip.departure;
            distance=(minute-trip.departureTime)/trip.exitDuration*trip.departureLength;
            return true;
        }
        route=null;
        distance=0;
        return false;
    }

    internal static float HighwayVehicle(float minute,float fromZ)
    {
        float closest=float.PositiveInfinity;
        if(!instance)return closest;
        var origin=CampusTraffic.Road(0,0);
        var axis=new Vector3(CampusTraffic.Slope,0,1).normalized;
        for(int i=0;i<instance.trips.Length;i++){
            var trip=instance.trips[i];
            if(trip==null || !Drives(FacultyIds[i]) || instance.state.Teacher(FacultyIds[i])==null ||
                !MovingRoute(trip,minute,out var road,out float distance))continue;

            var point=CampusSite.AtDistance(road,distance,out _)-origin;
            float lane=Vector3.Dot(point,CampusSite.RoadRight);
            float z=Vector3.Dot(point,axis)*axis.z;
            if(Mathf.Abs(lane-CampusTraffic.MotorLane)>.99f){
                // Consider only cars already at the merge mouth when projecting a lane entry.
                if(lane>CampusTraffic.MotorLane+2.55f || Mathf.Abs(z-CampusSite.DriveZ)>8 ||
                    !MovingRoute(trip,minute+.8f,out var projectedRoad,out float projectedDistance))continue;
                point=CampusSite.AtDistance(projectedRoad,projectedDistance,out _)-origin;
                lane=Vector3.Dot(point,CampusSite.RoadRight);
                if(Mathf.Abs(lane-CampusTraffic.MotorLane)>.99f)continue;
                z=Vector3.Dot(point,axis)*axis.z;
            }
            if(z>=fromZ)closest=Mathf.Min(closest,z);
        }
        return closest;
    }

    void Update()
    {
        if(state==null)return;
        float minute=CampusCommute.Minute,open=0;
        for(int i=0;i<trips.Length;i++){
            var trip=trips[i];
            bool shown=Drives(FacultyIds[i]) && state.Teacher(FacultyIds[i])!=null &&
                minute>=trip.start && minute<trip.departureTime+trip.exitDuration;
            trip.car.gameObject.SetActive(shown);
            trip.approaching=false;
            if(!shown)continue;
            var point=trip.arrival[^1];
            var heading=trip.bayHeading;
            bool moving=MovingRoute(trip,minute,out var route,out float distance);
            var rotation=Quaternion.LookRotation(heading,Vector3.up);
            if(moving){
                point=CampusSite.AtDistance(route,distance,out heading);
                trip.near=point;
                trip.ahead=CampusSite.AtDistance(route,distance+8,out _);
                trip.approaching=true;
                heading.y=0;
                if(heading.sqrMagnitude>.00001f)
                    rotation=Quaternion.LookRotation(heading,Vector3.up);
                if(minute>=trip.departureTime){
                    var parkedRotation=Quaternion.LookRotation(trip.bayHeading,Vector3.up);
                    float turning=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.45f,4.65f,distance));
                    rotation=Quaternion.Slerp(parkedRotation,rotation,turning);
                }
                if(CampusSite.GroundDistanceSquared(point,CampusSite.Point(CampusSite.GateX,CampusSite.GateZ))<82)
                    open=Mathf.Max(open,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.85f,8.75f,Mathf.Abs(point.x-CampusSite.GateX))));
            }
            point.y=CampusSite.DriveHeight(point);
            trip.car.localPosition=point;
            trip.car.localRotation=rotation;
            trip.lights.gameObject.SetActive(moving);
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
        if(minute>=FacultyArrival && minute<FacultyExit)return false;
        var trip=trips[i];
        actor.Building=actor.Floor=0;actor.gameObject.layer=8;
        if(minute<trip.parked || minute>=trip.departureTime){
            actor.transform.position=trip.car.localPosition;
            actor.Activity=minute<FacultyArrival?"Едет в кампус на автомобиле":"Уезжает с парковки";
            return true;
        }

        bool morning=minute<FacultyArrival;
        float stairs=CampusCommute.StairMinutes;
        float walkMinutes=trip.walkLength*CampusClock.MinutesPerSecond/WalkPace;
        var stairEntry=FacultyArrival-stairs;
        var stairExit=FacultyExit+stairs;
        var walkingStart=Mathf.Max(trip.parked,stairEntry-walkMinutes);
        var walkingEnd=Mathf.Min(trip.departureTime,stairExit+walkMinutes);
        bool onStairs=morning?minute>=stairEntry:minute<=stairExit;
        float t=morning?Mathf.InverseLerp(walkingStart,stairEntry,minute):1-Mathf.InverseLerp(stairExit,walkingEnd,minute);
        Vector3 position=onStairs?
            CampusCommute.SampleStairs(morning?Mathf.InverseLerp(stairEntry,FacultyArrival,minute):1-Mathf.InverseLerp(FacultyExit,stairExit,minute)):
            CampusSite.AtDistance(trip.walk,t*trip.walkLength,out _);

        bool moving=onStairs || (morning?minute>=walkingStart:minute<walkingEnd);
        string activity=morning?"Идёт с парковки в корпус":"Идёт к своему автомобилю";
        if(onStairs)activity=morning?"Поднимается ко входу":"Спускается по ступеням";
        else if(!moving)activity=morning?"Выходит из автомобиля":"Готовится выезжать";
        visible=true;actor.transform.localScale=Vector3.one*1.54f;
        CampusCommute.Step(actor,position,activity,camera,moving);
        return true;
    }
}
