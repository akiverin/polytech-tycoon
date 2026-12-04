using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusFloorLife : MonoBehaviour
{
    sealed class Classmate { public CampusActor actor; public float offset; public int index; }
    readonly List<Classmate> walkers=new();
    Vector2[] path;
    float[] distance;
    float length, travel;
    bool library,visible=true;
    CampusFloorSpace space;
    public void Populate(FloorPlan plan,AcademicState state)
    {
        space=new CampusFloorSpace(plan);
        if(!state.Available(plan))return;
        foreach(var room in plan.rooms)
            if(room.kind=="canteen" && state.Get(room.Key)!=null)
                CampusSprites.Cook(transform,space.WorldPoint(room.Local(-1.99f,.17f,-1.44f)));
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
            var v=new Classmate{offset=(i+.55f)*length/total,index=i};
            v.actor=CampusSprites.Student(transform,look,Vector3.zero,1.02f);
            v.actor.Activity=library?"Идёт по библиотеке":i%2==0?"Идёт к лифту":"Осматривает этаж";
            walkers.Add(v);Position(v);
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
    void Position(Classmate w)
    {
        float at=Mathf.Repeat(w.offset+travel,length);
        int k=1;while(k<distance.Length-1 && at>distance[k])k++;
        Vector2 dir=(path[k]-path[k-1]).normalized;
        Vector2 pos=path[k-1]+dir*(at-distance[k-1]);
        var feet=new Vector3(pos.x,.16f,pos.y);
        w.actor.transform.position=space.WorldPoint(feet);
        Vector3 movement=space.WorldPoint(feet+new Vector3(dir.x,0,dir.y))-w.actor.transform.position;
        var cam=CampusWorld.ActiveCamera;
        float x=Vector3.Dot(cam.transform.right,movement),z=Vector3.Dot(cam.transform.forward,movement);
        int pose=Mathf.Abs(x)>Mathf.Abs(z)?(x>0?3:1):(z>0?2:0);
        w.actor.SetPose(pose,(int)(Time.time*7.5f+w.index));
    }
    void Update()
    {
        if(walkers.Count==0)return;
        bool onDuty=CampusClock.Hour>=8.55f && CampusClock.Hour<20.35f;
        if(visible!=onDuty){
            visible=onDuty;
            foreach(var walker in walkers)walker.actor.gameObject.SetActive(visible);
        }
        if(!visible)return;
        travel=Mathf.Repeat(travel+Time.deltaTime*.57f,length);
        foreach(var w in walkers)Position(w);
    }
}
