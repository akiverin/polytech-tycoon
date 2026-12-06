using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusFloorLife : MonoBehaviour
{
    sealed class Classmate { public CampusActor actor; public float progress; public int index; }
    readonly List<Classmate> walkers=new();
    Vector2[] path;
    float[] distance;
    float length;
    bool library,visible=true;
    public void Populate(FloorPlan plan,AcademicState state)
    {
        if(!state.Available(plan))return;
        foreach(var room in plan.rooms)
            if(room.kind=="canteen" && state.Get(room.Key)!=null)
                CampusSprites.Cook(transform,room.Local(-1.99f,.17f,-1.44f));
        foreach(var room in plan.rooms)
            if(room.kind=="class" && state.Get(room.Key)!=null)return;
        library=plan.building==1 && plan.level==7;
        path=Hallway(plan,state);
        distance=new float[path.Length];
        for(int i=1;i<path.Length;i++)distance[i]=distance[i-1]+Vector2.Distance(path[i],path[i-1]);
        length=distance[path.Length-1];
        int total=plan.building!=1?7:library?4:5;
        if(length<10)total=2;
        for(int i=0;i<total;i++){
            int look=8+(i+plan.level)%8;
            var v=new Classmate{progress=(i+.55f)*length/total,index=i};
            v.actor=CampusSprites.Student(transform,look,Vector3.zero,1.02f);
            v.actor.Building=plan.building;v.actor.Floor=plan.level;
            v.actor.Activity=library?"Идёт по библиотеке":i%2==0?"Идёт к лифту":"Осматривает этаж";
            walkers.Add(v);
            v.actor.transform.position=Position(v.progress,out _,out _);
            if(!CampusPedestrians.Admit(v.actor,v.actor.transform.position,CampusPedestrians.IndoorGap))v.actor.gameObject.SetActive(false);
        }
    }

    static Vector2 Ground(Vector3 point)=>new(point.x,point.z);

    static Vector2[] Hallway(FloorPlan plan,AcademicState state)
    {
        if(plan.building==2)
            return new Vector2[]{
                new(-13f,.24f),new(13f,.24f),new(13f,-.25f),new(.25f,-.25f),
                new(.25f,-16f),new(-.25f,-16f),new(-.25f,-.25f),new(-13f,-.25f),new(-13f,.24f)
            };
        Vector2[] center;
        if(plan.level==7){
            var left=System.Array.Find(plan.rooms,room=>room.id=="1-7-lib");
            var right=System.Array.Find(plan.rooms,room=>room.id=="1-7-reading");
            center=state.Get(left.Key)==null
                ? new Vector2[]{new(.63f,0),new(3.21f,0)}
                : new[]{Ground(left.Local(-4.68f,0,0)),Ground(left.Local(CampusFloorMesh.CornerX(left,1,0),0,0)),
                    new Vector2(1.13f,0),Ground(right.Local(-right.width*.5f,0,0)),Ground(right.Local(2.94f,0,0))};
        }else{
            center=new[]{Ground(CampusFloorMesh.CorridorAt(plan,plan.level==3?-8.15f:-11.3f,0)),
                new Vector2(0,0),new Vector2(11.8f,0)};
        }
        var loop=new Vector2[center.Length*2+1];
        for(int i=0;i<center.Length;i++){
            loop[i]=center[i]+Vector2.up*.24f;
            loop[loop.Length-2-i]=center[i]-Vector2.up*.25f;
        }
        loop[loop.Length-1]=loop[0];
        return loop;
    }
    Vector3 Position(float at,out Vector3 origin,out Vector3 end)
    {
        int k=1;while(k<distance.Length-1 && at>distance[k])k++;
        Vector2 dir=(path[k]-path[k-1]).normalized;
        Vector2 pos=path[k-1]+dir*(at-distance[k-1]);
        origin=new Vector3(path[k-1].x,.16f,path[k-1].y);
        end=new Vector3(path[k].x,.16f,path[k].y);
        return new Vector3(pos.x,.16f,pos.y);
    }

    void Update()
    {
        if(walkers.Count==0)return;
        bool onDuty=CampusClock.Hour>=8.55f && CampusClock.Hour<20.35f;
        if(visible && !onDuty)
            foreach(var walker in walkers)walker.actor.gameObject.SetActive(false);
        visible=onDuty;
        if(!visible)return;
        float step=Mathf.Min(.12f,Time.deltaTime)*.57f;
        foreach(var w in walkers){
            var actor=w.actor;
            var current=actor.transform.position;
            float nextProgress=Mathf.Repeat(w.progress+step,length);
            var wanted=Position(nextProgress,out var origin,out var end);
            if(!actor.gameObject.activeSelf){
                if(!CampusPedestrians.Admit(actor,current,CampusPedestrians.IndoorGap))continue;
                actor.gameObject.SetActive(true);
            }
            var next=CampusPedestrians.Advance(actor,current,wanted,step,CampusPedestrians.IndoorGap,end);
            if((next-wanted).sqrMagnitude<.000004f)w.progress=nextProgress;
            else if((next-current).sqrMagnitude<.000002f && CampusPedestrians.Sidestep(actor,current,origin,end,step,out var side))next=side;
            actor.transform.position=next;
            actor.TravelPose(next-current,CampusWorld.ActiveCamera);
        }
    }
}
