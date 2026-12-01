using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusFloorLife : MonoBehaviour
{
    sealed class Classmate { public CampusActor actor; public float dist, speed, lane, pause;public int index; }
    readonly List<Classmate> walkers=new();
    Vector2[] path;
    float[] distance;
    float length;
    public void Populate(FloorPlan plan,AcademicState state)
    {
        if(!state.Available(plan))return;
        foreach(var room in plan.rooms)
            if(room.kind=="canteen" && state.Get(room.Key)!=null)
                CampusSprites.Cook(transform,room.Local(-1.99f,.17f,-1.44f));
        if(state.timetableEnabled && plan.building==1 && plan.level==3)return;
        // Upper-year groups use the far half of the hall. Lunch traffic stays on the near half.
        // On the library floor both halls are reading rooms. Visitors use the central landing.
        if(plan.building==1 && plan.level==7)path=new[]{new Vector2(-1.6f,-.2f),new Vector2(.15f,.1f),new Vector2(1.7f,.1f)};
        else if(plan.building==1)path=new[]{new Vector2(1.9f,-.23f),new Vector2(5.5f,-.23f),new Vector2(11.5f,-.23f)};
        else path=new[]{new Vector2(-14,-.23f),new Vector2(-5,-.23f),new Vector2(4,-.23f),new Vector2(14,-.23f)};
        distance=new float[path.Length];
        for(int i=1;i<path.Length;i++)distance[i]=distance[i-1]+Vector2.Distance(path[i],path[i-1]);
        length=distance[path.Length-1];
        int total=length<5?2:plan.building==1?4:6;
        for(int i=0;i<total;i++){
            int look=8+(i+plan.level)%8;
            var v=new Classmate{dist=(i+.55f)*length*2/total,speed=.54f+(i%2)*.07f,index=i};
            v.actor=CampusSprites.Student(transform,look,Vector3.zero,1.02f);
            v.actor.Activity=i%2==0?"Группа 02 · по пути в библиотеку":"Группа 03 · между занятиями";
            walkers.Add(v);Position(v);
        }
    }
    void Position(Classmate w)
    {
        float loop=Mathf.Repeat(w.dist,2*length);
        bool forward=loop<length;float at=forward?loop:2*length-loop;
        int k=1;while(k<distance.Length-1 && at>distance[k])k++;
        Vector2 dir=(path[k]-path[k-1]).normalized;
        Vector2 pos=path[k-1]+dir*(at-distance[k-1])+new Vector2(-dir.y,dir.x)*(forward?.19f:-.15f);
        w.actor.transform.position=new Vector3(pos.x,.16f,pos.y);
        Vector3 movement=new Vector3(dir.x,0,dir.y)*(forward?1:-1);
        var cam=CampusWorld.ActiveCamera;
        float x=Vector3.Dot(cam.transform.right,movement),z=Vector3.Dot(cam.transform.forward,movement);
        int pose=Mathf.Abs(x)>Mathf.Abs(z)?(x>0?3:1):(z>0?2:0);
        w.actor.SetPose(w.pause>0?4:pose,(int)(Time.time*(w.pause>0?1.5f:7.5f)+w.index));
    }
    void Update()
    {
        if(CampusStudentCards.Opened)return;
        foreach(var w in walkers){
            if(w.pause>0)w.pause-=Time.deltaTime;
            else{
                int prev=Mathf.FloorToInt(w.dist/length);
                w.dist+=Time.deltaTime*w.speed;
                if(Mathf.FloorToInt(w.dist/length)!=prev)w.pause=1.5f+w.index*.32f;
            }
            Position(w);
        }
    }
}
