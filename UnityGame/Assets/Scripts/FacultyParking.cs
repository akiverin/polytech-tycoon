using System.Linq;
using UnityEngine;

internal sealed class FacultyParking : MonoBehaviour
{
    static readonly int[] FacultyIds={0,2,5};
    static readonly int[] Bays={0,2,4};
    static readonly int[] Designs={2,0,3};
    readonly Trip[] trips=new Trip[FacultyIds.Length];
    AcademicState state;
    Transform barrier;

    sealed class Trip
    {
        internal Transform car,lights;
        internal Vector3[] arrival,departure,walk;
        internal float arrivalLength,departureLength,walkLength;
        internal float start,parked,departureTime;
    }

    internal static bool Drives(int faculty)=>System.Array.IndexOf(FacultyIds,faculty)>=0;

    static Vector3[] Rounded(params Vector3[] points)
    {
        var path=new System.Collections.Generic.List<Vector3>{points[0]};
        for(int i=1;i<points.Length-1;i++){
            var center=points[i];
            var start=Vector3.MoveTowards(center,points[i-1],1.45f);
            var end=Vector3.MoveTowards(center,points[i+1],1.45f);
            for(int j=0;j<=5;j++){
                float t=j/5f;
                path.Add(Vector3.Lerp(Vector3.Lerp(start,center,t),Vector3.Lerp(center,end,t),t));
            }
        }
        path.Add(points[points.Length-1]);return path.ToArray();
    }

    internal void Init(AcademicState game)
    {
        state=game;
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        var arm=new CampusPropMesh();
        arm.Box(0,0,-2.62f,.095f,.126f,5.25f,"ECE5CA");
        for(int i=0;i<8;i++)arm.Box(0,.003f,-.21f-i*.65f,.099f,.129f,.205f,"B84E47");
        barrier=arm.Build(transform,"Шлагбаум КПП",ink,CampusSite.Point(CampusSite.GateX,8.59f,1.02f));
        for(int i=0;i<trips.Length;i++){
            float x=CampusSite.BayX(Bays[i]);
            var parked=CampusSite.Point(x,CampusSite.ParkingZ);
            var turn=CampusTraffic.Road(CampusSite.DriveZ,4.35f);
            var incoming=Rounded(CampusTraffic.Road(-31,3.55f),CampusTraffic.Road(3.2f,3.55f),turn,
                CampusSite.Point(CampusSite.GateX,5.15f),CampusSite.Point(x-1.6f,5.12f),
                CampusSite.Point(x,3.85f),parked);
            var outgoing=Rounded(parked,CampusSite.Point(x,3.85f),CampusSite.Point(x-1.6f,6.85f),
                CampusSite.Point(CampusSite.GateX,6.85f),turn,CampusTraffic.Road(9.25f,3.55f),
                CampusTraffic.Road(51,3.55f));
            var walk=new[]{CampusSite.Point(x+1.23f,1.15f),CampusSite.Point(x+1.23f,-.95f),
                CampusSite.Point(5.2f,-.95f)}.Concat(CampusSite.Approach.Skip(1)).Concat(CampusSite.EntrySteps).ToArray();
            var car=CampusRoadVehicles.Build(Designs[i],transform,ink);
            car.name="Автомобиль · "+AcademicState.Faculty[FacultyIds[i]];
            car.localScale=Vector3.one*1.35f;
            trips[i]=new Trip{car=car,lights=car.GetChild(0),arrival=incoming,departure=outgoing,walk=walk,
                start=481+8*i,parked=491+8*i,departureTime=1199+9*i,
                arrivalLength=CampusSite.Distance(incoming),departureLength=CampusSite.Distance(outgoing),walkLength=CampusSite.Distance(walk)};
        }
        Update();
    }

    void Update()
    {
        if(state==null)return;
        float minute=CampusCommute.Minute,open=0;
        for(int i=0;i<trips.Length;i++){
            var trip=trips[i];
            bool shown=state.Teacher(FacultyIds[i])!=null && minute>=trip.start && minute<trip.departureTime+11;
            trip.car.gameObject.SetActive(shown);
            if(!shown)continue;
            var point=trip.arrival[trip.arrival.Length-1];
            var heading=Vector3.back;
            bool moving=minute<trip.parked || minute>=trip.departureTime;
            if(minute<trip.parked)
                point=CampusSite.AtDistance(trip.arrival,Mathf.InverseLerp(trip.start,trip.parked,minute)*trip.arrivalLength,out heading);
            else if(minute>=trip.departureTime){
                float distance=Mathf.InverseLerp(trip.departureTime,trip.departureTime+11,minute)*trip.departureLength;
                point=CampusSite.AtDistance(trip.departure,distance,out heading);
                if(distance<3.6f)heading=-heading;
            }
            trip.car.localPosition=point;
            trip.car.localRotation=Quaternion.LookRotation(heading,Vector3.up);
            trip.lights.gameObject.SetActive(moving);
            if(moving && point.z>3.4f && point.z<8.5f)
                open=Mathf.Max(open,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.3f,7.3f,Mathf.Abs(point.x-CampusSite.GateX))));
        }
        barrier.localRotation=Quaternion.Euler(open*87f,0,0);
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
