using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusFloorLife : MonoBehaviour
{
    const float Ground=.17f, Lane=.32f;
    sealed class Visitor
    {
        internal CampusActor actor;
        internal CampusRoom destination, access;
        internal readonly List<Vector3> route=new(32);
        internal int next, stop, visits;
        internal float readyAt, speed;
    }

    readonly List<Visitor> walkers=new();
    readonly List<CampusRoom> destinations=new();
    FloorPlan floor;
    CampusRoom[] access;

    public void Populate(FloorPlan plan,AcademicState state)
    {
        if(!state.Available(plan))return;
        floor=plan;
        foreach(var room in plan.rooms)
            if(room.kind=="canteen" && state.Get(room.Key)!=null)
                CampusSprites.Cook(transform,room.Local(-1.99f,Ground,-1.44f));
        // Enrolled cohorts run their own timetable on active teaching floors.
        if(System.Array.Exists(plan.rooms,r=>r.kind=="class" && state.Get(r.Key)!=null))return;

        access=System.Array.FindAll(plan.rooms,r=>r.VerticalAccess);
        if(access.Length==0)return;
        foreach(var room in plan.rooms){
            if(room.kind=="class" || room.kind=="library" && state.Get(room.Key)!=null ||
               room.kind=="cloak" && state.Get(room.Key)!=null || room.kind=="clinic" && state.ClinicOnDuty)
                destinations.Add(room);
        }
        int count=Mathf.Min(destinations.Count,plan.building==1?5:7);
        for(int i=0;i<count;i++){
            var gate=access[i%access.Length];
            var actor=CampusSprites.Student(transform,8+(i+plan.level)%8,gate.Position,1.02f);
            actor.Building=plan.building;
            actor.Floor=plan.level;
            actor.gameObject.SetActive(false);
            walkers.Add(new Visitor{actor=actor,access=gate,readyAt=Time.time+i*1.7f,speed=.54f+.045f*(i%4)});
        }
    }

    // The visit ends inside the same lift or staircase. Return traffic uses the other lane.
    void AccessLeg(Visitor v,bool leaving)
    {
        var gate=v.access;
        if(gate.kind=="stairs"){
            if(leaving){
                v.route.Add(CampusStairs.Far(gate,false));
                for(int i=CampusStairs.Steps-1;i>=0;i--)v.route.Add(CampusStairs.Step(gate,false,i));
                v.route.Add(CampusStairs.Near(gate,false));
            }else{
                v.route.Add(CampusStairs.Near(gate,true));
                for(int i=0;i<CampusStairs.Steps;i++)v.route.Add(CampusStairs.Step(gate,true,i));
                v.route.Add(CampusStairs.Far(gate,true));
            }
        }else v.route.Add(gate.Local(leaving?.24f:-.24f,Ground,.31f));
    }

    void CorridorLeg(Visitor v,Vector3 door,bool stem,bool outgoing)
    {
        int start=v.route.Count;
        bool west=stem || door.x<v.access.x;
        float lane=(west?Lane:-Lane)*(outgoing?1:-1);
        float gateX=v.access.x+(v.access.kind=="stairs"?(outgoing?CampusStairs.Lane:-CampusStairs.Lane):(outgoing?.24f:-.24f));
        v.route.Add(CampusFloorMesh.CorridorAt(floor,gateX,lane));
        if(stem){
            float stemLane=outgoing?-Lane:Lane;
            v.route.Add(new Vector3(stemLane,Ground,lane));
            v.route.Add(new Vector3(stemLane,Ground,door.z));
        }else{
            if(door.x<0)v.route.Add(CampusFloorMesh.CorridorAt(floor,0,lane));
            v.route.Add(CampusFloorMesh.CorridorAt(floor,door.x,lane));
        }
        if(!outgoing)v.route.Reverse(start,v.route.Count-start);
    }

    void PlanVisit(Visitor v,int index)
    {
        int start=(index*3+v.visits+floor.level)%destinations.Count;
        for(int i=0;i<destinations.Count;i++){
            var candidate=destinations[(start+i)%destinations.Count];
            // Empty teaching floors only admit a new visitor once the previous round trip
            // through that bank is finished. Each wing uses its nearest lift.
            var gate=access[0];
            foreach(var entry in access)
                if(Mathf.Abs(candidate.x-entry.x)<Mathf.Abs(candidate.x-gate.x))gate=entry;
            bool busy=false;
            foreach(var other in walkers)if(other.destination!=null && other.access==gate){busy=true;break;}
            if(busy)continue;
            v.access=gate;
            v.destination=candidate;
            break;
        }
        if(v.destination==null)return;

        var room=v.destination;
        bool stem=CampusFloorMesh.SideDoor(room);
        int side=CampusFloorMesh.DoorSide(room);
        // Recesses keep people reading the room sign out of both walking lanes.
        var door=room.kind=="library"?room.Local(0,Ground,.45f):
            stem?room.Local(side*(room.width*.5f-.24f),Ground,0):
                 room.Local(0,Ground,side*(room.depth*.5f-.24f));
        v.route.Clear();
        AccessLeg(v,true);
        CorridorLeg(v,door,stem,true);
        v.stop=v.route.Count;
        v.route.Add(door);
        CorridorLeg(v,door,stem,false);
        AccessLeg(v,false);
        v.next=0;
        v.visits++;
        v.actor.Activity=room.kind switch{
            "library"=>"Идёт в библиотеку","clinic"=>"Идёт в медпункт","cloak"=>"Идёт в гардероб",
            _=>"Ищет аудиторию "+room.code
        };
    }

    void Update()
    {
        bool open=CampusClock.Hour>=8.55f && CampusClock.Hour<20.35f;
        float now=Time.time,delta=Mathf.Min(.12f,Time.deltaTime);
        if(delta<=0)return;
        for(int i=0;i<walkers.Count;i++){
            var v=walkers[i];
            if(now<v.readyAt)continue;
            if(!v.actor.gameObject.activeSelf){
                if(!open)continue;
                if(v.destination==null)PlanVisit(v,i);
                if(v.destination==null){v.readyAt=now+1.5f+.09f*i;continue;}
                if(!CampusPedestrians.Admit(v.actor,v.route[0],CampusPedestrians.IndoorGap))continue;
                v.actor.transform.position=v.route[0];
                v.actor.gameObject.SetActive(true);
                v.next=1;
            }
            if(v.next==v.stop+1)v.actor.Activity=v.access.kind=="stairs"?"Возвращается к лестнице":"Возвращается к лифту";
            Vector3 current=v.actor.transform.position, target=v.route[v.next];
            float step=delta*v.speed;
            var lookAhead=v.next+1<v.route.Count && v.next!=v.stop?v.route[v.next+1]:target;
            var next=CampusPedestrians.Advance(v.actor,current,target,step,CampusPedestrians.IndoorGap,lookAhead);
            v.actor.transform.position=next;
            v.actor.TravelPose(next-current,CampusWorld.ActiveCamera);
            if((next-target).sqrMagnitude>.000004f)continue;
            if(v.next==v.stop){
                v.actor.Activity=v.destination.kind switch{
                    "library"=>"Читает в библиотеке","cloak"=>"Забирает вещи в гардеробе",
                    "clinic"=>"Ждёт приёма в медпункте",_=>"Сверяет расписание у "+v.destination.code
                };
                v.actor.TravelPose(Vector3.zero,CampusWorld.ActiveCamera);
                CampusPedestrians.Stop(v.actor);
                v.readyAt=now+4+(i+v.visits)%5;
            }
            if(++v.next<v.route.Count)continue;
            v.actor.gameObject.SetActive(false);
            v.destination=null;
            v.readyAt=now+12+(v.visits*7+i*3)%23;
        }
    }
}
