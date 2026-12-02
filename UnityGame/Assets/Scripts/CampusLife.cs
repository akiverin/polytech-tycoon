using System.Collections.Generic;
using UnityEngine;

public sealed class CampusLife : MonoBehaviour
{
    // Connected walks along the waterfront, around the workshops and into the park.
    // The college cohort belongs to the floor simulation. These pedestrians include visitors.
    readonly Vector2[][] routes={
        new[]{V(-15,2.7f),V(-13,4.7f),V(-8,5.25f),V(-4,5.6f),V(2,5.08f),V(5,4.8f),V(13,3.8f),V(20,3.7f)},
        new[]{V(-.7f,-.2f),V(-.7f,2),V(-.7f,5.2f),V(-4,5.6f),V(-8,5.3f),V(-13,4.7f),V(-15,2.7f),V(-16.5f,2.68f)},
        new[]{V(-13.8f,3.8f),V(-14,-8),V(-15,-16),V(-16,-24),V(-11,-29),V(2,-31),V(14,-30)},
        new[]{V(5,4.8f),V(12,4),V(14,-3),V(13,-11),V(13,-23),V(14,-30),V(22,-33.5f)},
        new[]{V(-14,-8.7f),V(-7,-9),V(0,-9),V(8,-10.3f),V(13,-11)},
        new[]{V(12,3.9f),V(20,3.7f),V(33,2.7f),V(42,1.66f)},
        new[]{V(3,10.5f),V(3,7.2f),V(3,5.1f),V(0,5.2f),V(-4,5.6f),V(-8,5.25f)}
    };
    static Vector2 V(float x,float z)=>new Vector2(x,-z);
    enum Activity { Walk, Stand, ApproachSeat, Sit, LeaveSeat }
    sealed class Visitor {
        public CampusActor actor; public Transform shadow; public Vector2[] route; public int target,step,chair=-1;
        public float speed,phase,timer,lane,height; public Activity state; public Vector2 resume;
        public bool student,indoors,atEntrance;
    }
    CampusFloors school;
    static readonly Vector2 Doorway=V(-.72f,-1.93f);
    static readonly Vector2 DoorApproach=V(-.72f,4.92f);
    readonly List<Visitor> visitors=new();
    readonly bool[] occupied=new bool[CampusBenches.Count];
    static Vector2 Ground(Vector3 p)=>new Vector2(p.x,p.z);
    static Vector3 Point(Vector2 p,float y)=>new Vector3(p.x,y,p.y);
    void Start()
    {
        school=FindAnyObjectByType<CampusFloors>();
        var shadowShape=FootShadow();
        var shadowInk=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        shadowInk.SetInt("_Src",5);shadowInk.SetInt("_Dst",10);shadowInk.SetInt("_Write",0);shadowInk.renderQueue=2991;
        var random=new System.Random(763);
        float R()=>(float)random.NextDouble();
        for(int i=0;i<35;i++){
            bool student=i>=5;
            int route=student?i%2:i%routes.Length;
            var path=routes[route];
            int a=random.Next(path.Length-1);
            var pos=Vector2.Lerp(path[a],path[a+1],R());
            var v=new Visitor{route=path,target=a+1,step=1,speed=.62f+R()*.48f,lane=.27f+R()*.17f,
                phase=R()*13,height=1.38f+R()*.23f,student=student};
            if(i%2==0){v.step=-1;v.target=a;}
            if(i<5){
                v.state=Activity.Sit;v.chair=i;occupied[i]=true;pos=Ground(CampusBenches.Seat(i));v.route=routes[0];v.step=1;
                v.target=Nearest(v.route,pos);v.resume=v.route[v.target];v.timer=4+i*2.7f;
            }else if(i%6==0){v.state=Activity.Stand;v.timer=1+R()*3.5f;}
            v.actor=CampusSprites.Student(transform,i%CampusSprites.LookCount,Point(pos,.11f),v.height);
            v.actor.IsStudent=student;
            var shadow=new GameObject("Тень");shadow.transform.SetParent(transform,false);shadow.layer=gameObject.layer;
            shadow.AddComponent<MeshFilter>().sharedMesh=shadowShape;
            shadow.AddComponent<MeshRenderer>().sharedMaterial=shadowInk;v.shadow=shadow.transform;
            if(student && MayBeInClass(CampusCommute.Minute) && CampusCommute.Minute>=539){
                v.indoors=true;
                v.actor.transform.position=Point(Doorway,.5f);
                v.actor.gameObject.SetActive(false);shadow.SetActive(false);
            }
            visitors.Add(v);
        }
    }
    static Mesh FootShadow(){
        const int n=12;
        var pos=new Vector3[n+1];var colors=new Color32[n+1];var idx=new int[n*3];
        colors[0]=new Color32(56,50,43,118);
        for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;
            pos[i+1]=new Vector3(.10f+Mathf.Cos(a)*.32f,0,.05f+Mathf.Sin(a)*.16f);
            colors[i+1]=new Color32(70,65,57,38);
            idx[i*3]=0;idx[i*3+1]=i+1;idx[i*3+2]=1+(i+1)%n;
        }
        var mesh=new Mesh{name="Тень студента"};mesh.vertices=pos;mesh.colors32=colors;mesh.triangles=idx;return mesh;
    }
    static int Nearest(Vector2[] path,Vector2 pos){
        int best=0;for(int i=1;i<path.Length;i++)if((path[i]-pos).sqrMagnitude<(path[best]-pos).sqrMagnitude)best=i;return best;
    }
    bool MayBeInClass(float minute)=>school && school.GameState.StudyGroups>0 && minute>=520 && minute<1182;
    bool VisitUniversity(Visitor visitor,bool classbound,float dt,Camera camera)
    {
        if(!visitor.student)return false;
        visitor.actor.SetRide(CampusRide.OnFoot);
        if(!classbound && !visitor.indoors && !visitor.atEntrance)return false;
        if(classbound && visitor.indoors)return true;
        if(visitor.chair>=0){
            occupied[visitor.chair]=false;
            visitor.chair=-1;
            visitor.state=Activity.Walk;
        }
        var old=Ground(visitor.actor.transform.position);
        if(!classbound && visitor.indoors){
            visitor.indoors=false;visitor.atEntrance=true;
            visitor.actor.gameObject.SetActive(true);visitor.shadow.gameObject.SetActive(true);
        }
        bool nearDoor=(old-DoorApproach).sqrMagnitude<.015f;
        if(classbound && nearDoor)visitor.atEntrance=true;
        var goal=classbound && visitor.atEntrance?Doorway:DoorApproach;
        float speed=2.7f+visitor.phase%2;
        var next=Vector2.MoveTowards(old,goal,dt*speed);
        float stepHeight=.11f+Mathf.InverseLerp(-.2f,Doorway.y,next.y)*.40f;
        CampusCommute.Step(visitor.actor,Point(next,stepHeight),classbound?"Спешит на занятие":"Выходит из корпуса",camera,true);
        visitor.shadow.position=Point(next,.145f);
        if((next-goal).sqrMagnitude>.0005f)return true;
        if(classbound && visitor.atEntrance){
            visitor.indoors=true;visitor.atEntrance=false;
            visitor.actor.gameObject.SetActive(false);visitor.shadow.gameObject.SetActive(false);
        }else if(!classbound){
            visitor.atEntrance=false;
            visitor.target=Nearest(visitor.route,next);
            visitor.state=Activity.Walk;
        }
        return true;
    }
    void Update()
    {
        var cam=CampusWorld.ActiveCamera;if(!cam)return;
        float dt=Mathf.Min(Time.deltaTime,.12f);
        bool classbound=MayBeInClass(CampusCommute.Minute);
        foreach(var v in visitors){
            if(VisitUniversity(v,classbound,dt,cam))continue;
            v.actor.Activity=v.state==Activity.Sit?"Читаю на набережной":v.state==Activity.Stand?"Встречаю друзей":"Гуляю по кампусу";
            Vector2 pos=Ground(v.actor.transform.position);v.shadow.position=Point(pos,.145f);
            v.phase+=dt;int frame=(int)(v.phase*7.7f);
            if(v.state==Activity.Stand||v.state==Activity.Sit){
                v.actor.SetRide(CampusRide.OnFoot);
                bool sitting=v.state==Activity.Sit;
                v.actor.transform.position=sitting?CampusBenches.Seat(v.chair):Point(pos,.11f);
                if(sitting)v.actor.SetSeated(false,(int)(v.phase*1.35f),CampusBenches.Facing(v.chair));
                else v.actor.SetPose(4,(int)(v.phase*1.75f));
                if((v.timer-=dt)<=0){v.state=sitting?Activity.LeaveSeat:Activity.Walk;if(sitting)occupied[v.chair]=false;}
                continue;
            }
            Vector2 dest;
            if(v.state==Activity.ApproachSeat)dest=Ground(CampusBenches.Seat(v.chair));
            else if(v.state==Activity.LeaveSeat)dest=v.resume;
            else{
                Vector2 dir=(v.route[v.target]-v.route[Mathf.Clamp(v.target-v.step,0,v.route.Length-1)]).normalized;
                dest=v.route[v.target]+new Vector2(-dir.y,dir.x)*v.lane;
            }
            var direction=(dest-pos).normalized;
            CampusRide ride=v.state==Activity.Walk && !CampusClock.Raining?
                CampusTravelArt.RideFor(v.actor.Look,CampusClock.DayIndex):CampusRide.OnFoot;
            v.actor.SetRide(ride);
            v.actor.Activity=ride==CampusRide.Bicycle?"Едет на велосипеде":ride==CampusRide.Scooter?"Едет на самокате":v.actor.Activity;
            float pace=ride==CampusRide.Bicycle?1.86f:ride==CampusRide.Scooter?1.56f:1;
            var next=Vector2.MoveTowards(pos,dest,dt*v.speed*pace);
            if(v.state==Activity.Walk && (dest-pos).sqrMagnitude>.8f){
                Vector2 side=new Vector2(-direction.y,direction.x);
                float shoulder=0;
                foreach(var other in visitors){
                    if(other==v || other.indoors)continue;
                    Vector2 delta=Ground(other.actor.transform.position)-pos;
                    float gap=delta.sqrMagnitude;
                    if(gap<.46f && Vector2.Dot(delta,direction)>.02f){
                        float turn=Vector2.Dot(delta,side)>0?-1:1;
                        shoulder+=turn*(1f-Mathf.Sqrt(gap)/.68f);
                    }
                }
                next+=side*Mathf.Clamp(shoulder,-1,1)*dt*.64f;
            }
            v.actor.transform.position=Point(next,.11f);
            Vector3 motion=Point(direction,0);
            float across=Vector3.Dot(cam.transform.right,motion),up=Vector3.Dot(cam.transform.forward,motion);
            int row=Mathf.Abs(across)>Mathf.Abs(up)?(across>0?3:1):(up>0?2:0);
            v.actor.SetPose(row,frame);
            if((next-dest).sqrMagnitude>.0002f)continue;
            if(v.state==Activity.ApproachSeat){v.state=Activity.Sit;v.timer=5+Random.value*7;continue;}
            if(v.state==Activity.LeaveSeat){v.state=Activity.Walk;v.chair=-1;continue;}
            if(v.target==0||v.target==v.route.Length-1)v.step=-v.step;
            v.target+=v.step;
            for(int j=0;j<occupied.Length;j++){
                if(occupied[j]||(next-Ground(CampusBenches.Seat(j))).sqrMagnitude>4||Random.value>.35f)continue;
                occupied[j]=true;v.chair=j;v.resume=next;v.state=Activity.ApproachSeat;break;
            }
            if(v.state==Activity.Walk && Random.value<.17f){v.state=Activity.Stand;v.timer=1.2f+Random.value*3.1f;}
        }
    }
}
