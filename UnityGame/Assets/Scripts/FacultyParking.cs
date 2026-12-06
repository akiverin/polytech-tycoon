using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(-45)]
internal sealed class FacultyParking : MonoBehaviour
{
    static readonly int[] FacultyIds={0,2,5};
    static readonly int[] Bays={0,2,4};
    static readonly int[] Designs={2,0,3};
    readonly Trip[] trips=new Trip[FacultyIds.Length];
    AcademicState state;
    static FacultyParking instance;
    Transform checkpoint,barrier;

    sealed class Trip
    {
        internal Transform car,lights;
        internal Vector3[] arrival,departure,walk;
        internal float arrivalLength,departureLength,walkLength;
        internal float start,parked,departureTime;
        internal bool approaching;
        internal Vector3 near,ahead;
    }

    internal static bool Drives(int faculty)=>System.Array.IndexOf(FacultyIds,faculty)>=0;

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
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        RefreshCheckpoint();
        var highway=CampusSite.StreetMouth;
        var streetAxis=new Vector3(CampusTraffic.Slope,0,1).normalized;
        var turnaround=CampusSite.Point(CampusSite.BayX(0)-.7f,CampusSite.ParkingAisle);
        var shared=CampusSite.Follow(CampusSite.WaterfrontDrive,CampusSite.RampEnd,CampusSite.DriveFork)
            .Concat(CampusSite.Follow(CampusSite.ParkingEntry,CampusSite.DriveFork,turnaround)).ToArray();
        var approach=Lane(shared,.92f);
        var exit=Lane(shared,-.92f).Reverse();
        for(int i=0;i<trips.Length;i++){
            float x=CampusSite.BayX(Bays[i]);
            var parked=CampusSite.Point(x,CampusSite.ParkingZ);
            var arrivalTurn=CampusSite.Curve(CampusTraffic.Road(CampusSite.DriveZ-19,3.55f),
                highway-streetAxis*4.65f-CampusSite.RoadRight*1.13f,
                highway-streetAxis*.85f+CampusSite.RoadRight*.54f,approach[0]);
            var incoming=arrivalTurn.Concat(approach.Skip(1)).Concat(CampusSite.Curve(
                approach[^1],CampusSite.Point(x-1.42f,CampusSite.ParkingAisle),CampusSite.Point(x,9.34f),parked).Skip(1)).ToArray();
            var exitStreet=CampusSite.Curve(shared[0]-Vector3.Cross(Vector3.up,CampusSite.RoadRight)*.92f,
                highway+streetAxis*1.32f+CampusSite.RoadRight*1.15f,highway+streetAxis*4.3f-CampusSite.RoadRight*1.13f,
                CampusTraffic.Road(CampusSite.DriveZ+30,3.55f));
            var outgoing=CampusSite.Curve(parked,CampusSite.Point(x,10.05f),CampusSite.Point(x-1.45f,CampusSite.ParkingAisle+.95f),
                CampusSite.Point(turnaround.x,CampusSite.ParkingAisle+.95f))
                .Concat(exit.Skip(1)).Concat(exitStreet.Skip(1)).ToArray();
            var walk=new[]{CampusSite.Point(x+1.23f,7.15f)}.Concat(
                CampusSite.Follow(CampusSite.ForecourtDrive,CampusSite.Point(x+1.23f,CampusSite.ParkingAisle),CampusSite.ForecourtTurn))
                .Append(CampusSite.EntryFoot).Concat(CampusSite.EntrySteps).ToArray();
            var car=CampusRoadVehicles.Build(Designs[i],transform,ink);
            car.name="Автомобиль · "+AcademicState.Faculty[FacultyIds[i]];
            car.localScale=Vector3.one*1.35f;
            trips[i]=new Trip{car=car,lights=car.GetChild(0),arrival=incoming,departure=outgoing,walk=walk,
                start=481+13*i,parked=492+13*i,departureTime=1199+13*i,
                arrivalLength=CampusSite.Distance(incoming),departureLength=CampusSite.Distance(outgoing),walkLength=CampusSite.Distance(walk)};
        }
        Update();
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

    void Update()
    {
        if(state==null)return;
        float minute=CampusCommute.Minute,open=0;
        for(int i=0;i<trips.Length;i++){
            var trip=trips[i];
            bool shown=state.Teacher(FacultyIds[i])!=null && minute>=trip.start && minute<trip.departureTime+11;
            trip.car.gameObject.SetActive(shown);
            trip.approaching=false;
            if(!shown)continue;
            var point=trip.arrival[^1];
            var heading=Vector3.back;
            bool morning=minute<trip.parked;
            bool moving=morning || minute>=trip.departureTime;
            if(moving){
                var route=morning?trip.arrival:trip.departure;
                float length=morning?trip.arrivalLength:trip.departureLength;
                float start=morning?trip.start:trip.departureTime;
                float distance=Mathf.InverseLerp(start,start+11,minute)*length;
                point=CampusSite.AtDistance(route,distance,out heading);
                trip.near=point;
                trip.ahead=CampusSite.AtDistance(route,Mathf.Min(length,distance+8),out _);
                trip.approaching=true;
                if(!morning && distance<3.6f)heading=-heading;
                if(CampusSite.GroundDistanceSquared(point,CampusSite.Point(CampusSite.GateX,CampusSite.GateZ))<82)
                    open=Mathf.Max(open,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.85f,8.75f,Mathf.Abs(point.x-CampusSite.GateX))));
            }
            point.y=CampusSite.DriveHeight(point);
            heading.y=0;
            trip.car.localPosition=point;
            if(heading.sqrMagnitude>.00001f)trip.car.localRotation=Quaternion.LookRotation(heading,Vector3.up);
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
        if(i<0)return false;
        float minute=CampusCommute.Minute;
        if(minute>=525 && minute<1182)return false;
        var trip=trips[i];
        actor.Building=actor.Floor=0;actor.gameObject.layer=8;
        if(minute<trip.parked || minute>=trip.departureTime-1){
            actor.transform.position=trip.car.localPosition;
            actor.Activity=minute<525?"Едет в кампус на автомобиле":"Уезжает с парковки";
            return true;
        }
        bool morning=minute<525;
        float t=morning?Mathf.InverseLerp(trip.parked,524.8f,minute):1-Mathf.InverseLerp(1182,trip.departureTime-1,minute);
        var step=CampusSite.AtDistance(trip.walk,t*trip.walkLength,out _);
        visible=true;actor.transform.localScale=Vector3.one*1.54f;
        CampusCommute.Step(actor,step,morning?"Идёт с парковки в корпус":"Идёт к своему автомобилю",camera,true);
        return true;
    }
}
