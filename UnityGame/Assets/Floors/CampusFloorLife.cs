using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusFloorLife : MonoBehaviour
{
    sealed class Classmate { public CampusActor actor; public float offset; public int index; }
    readonly List<Classmate> walkers=new();
    Vector2[] path;
    float[] distance;
    float length, travel;
    public void Populate(FloorPlan plan,AcademicState state)
    {
        if(!state.Available(plan))return;
        foreach(var room in plan.rooms)
            if(room.kind=="canteen" && state.Get(room.Key)!=null)
                CampusSprites.Cook(transform,room.Local(-1.99f,.17f,-1.44f));
        foreach(var room in plan.rooms)
            if(room.kind=="class" && state.Get(room.Key)!=null)return;
        // Upper-year groups use the far half of the hall. Lunch traffic stays on the near half.
        // On the library floor both halls are reading rooms. Visitors use the central landing.
        Vector2[] center;
        if(plan.building==1 && plan.level==7)center=new[]{new Vector2(-1.6f,-.2f),new Vector2(.15f,.1f),new Vector2(1.7f,.1f)};
        else if(plan.building==1)center=new[]{new Vector2(1.9f,-.23f),new Vector2(5.5f,-.23f),new Vector2(11.5f,-.23f)};
        else center=new[]{new Vector2(-14,-.23f),new Vector2(-5,-.23f),new Vector2(4,-.23f),new Vector2(14,-.23f)};
        path=new Vector2[center.Length*2+1];
        for(int i=0;i<center.Length;i++){
            path[i]=center[i]+Vector2.up*.20f;
            path[path.Length-2-i]=center[i]-Vector2.up*.25f;
        }
        path[path.Length-1]=path[0];
        distance=new float[path.Length];
        for(int i=1;i<path.Length;i++)distance[i]=distance[i-1]+Vector2.Distance(path[i],path[i-1]);
        length=distance[path.Length-1];
        int total=plan.building!=1?6:plan.level==7?2:4;
        for(int i=0;i<total;i++){
            int look=8+(i+plan.level)%8;
            var v=new Classmate{offset=(i+.55f)*length/total,index=i};
            v.actor=CampusSprites.Student(transform,look,Vector3.zero,1.02f);
            v.actor.Activity=i%2==0?"По пути в библиотеку":"Знакомится с этажом";
            walkers.Add(v);Position(v);
        }
    }
    void Position(Classmate w)
    {
        float at=Mathf.Repeat(w.offset+travel,length);
        int k=1;while(k<distance.Length-1 && at>distance[k])k++;
        Vector2 dir=(path[k]-path[k-1]).normalized;
        Vector2 pos=path[k-1]+dir*(at-distance[k-1]);
        w.actor.transform.position=new Vector3(pos.x,.16f,pos.y);
        Vector3 movement=new Vector3(dir.x,0,dir.y);
        var cam=CampusWorld.ActiveCamera;
        float x=Vector3.Dot(cam.transform.right,movement),z=Vector3.Dot(cam.transform.forward,movement);
        int pose=Mathf.Abs(x)>Mathf.Abs(z)?(x>0?3:1):(z>0?2:0);
        w.actor.SetPose(pose,(int)(Time.time*7.5f+w.index));
    }
    void Update()
    {
        if(walkers.Count==0)return;
        travel=Mathf.Repeat(travel+Time.deltaTime*.57f,length);
        foreach(var w in walkers)Position(w);
    }
}
