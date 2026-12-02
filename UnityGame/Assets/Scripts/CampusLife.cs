using System.Collections.Generic;
using UnityEngine;

public sealed class CampusLife : MonoBehaviour
{
    static readonly Vector2[] Promenade={
        V(-16.5f,2.68f),V(-15,2.7f),V(-13,4.7f),V(-8,5.25f),V(-4,5.6f),V(-.72f,5.3f),
        V(2,5.08f),V(5,4.8f),V(13,3.8f),V(20,3.7f),V(33,2.7f),V(42,1.66f)
    };
    static Vector2 V(float x,float z)=>new Vector2(x,-z);
    const int FirstArrival=510;
    const float PatioGap=.42f,RollingGap=.68f;
    enum Activity { Walk, Stand, ApproachSeat, Sit, LeaveSeat }
    sealed class Visitor {
        public CampusActor actor;
        public Transform shadow;
        public Vector2 position,resume;
        public int number,target,step,chair=-1;
        public float speed,phase,timer,lane;
        public Activity state;
        public bool student,indoors,atEntrance,leisure;
    }
    CampusFloors school;
    CampusCommute commute;
    static readonly Vector2 DoorApproach=Ground(CampusTravelArt.PromenadeJoin);
    static Vector2 TravelDoor(bool entering)=>V(-.72f+(entering?-.25f:.25f),-1.93f);
    readonly List<Visitor> visitors=new();
    readonly bool[] occupied=new bool[CampusBenches.Count];
    static Vector2 Ground(Vector3 p)=>new Vector2(p.x,p.z);
    static Vector3 Point(Vector2 p,float y)=>new Vector3(p.x,y,p.y);
    void Start()
    {
        school=FindAnyObjectByType<CampusFloors>();
        commute=GetComponent<CampusCommute>();
        var shadowShape=FootShadow();
        var shadowInk=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        shadowInk.SetInt("_Src",5);shadowInk.SetInt("_Dst",10);shadowInk.SetInt("_Write",0);shadowInk.renderQueue=2991;
        var random=new System.Random(763);
        float R()=>(float)random.NextDouble();
        int groups=school?school.GameState.StudyGroups:0;
        float minute=CampusCommute.Minute;
        for(int i=0;i<35;i++){
            bool student=i>=5;
            var path=Promenade;
            int a=random.Next(path.Length-1);
            var pos=Vector2.Lerp(path[a],path[a+1],R());
            var v=new Visitor{step=i%2==0?-1:1,speed=.79f+R()*.34f,lane=.34f+R()*.025f,
                phase=R()*13,student=student,number=i-5,leisure=i%5==0};
            float height=1.38f+R()*.23f;
            if(student){
                for(int attempt=0;attempt<24;attempt++){
                    a=random.Next(path.Length-1);
                    Vector2 forward=(path[a+1]-path[a]).normalized*v.step;
                    pos=Vector2.Lerp(path[a],path[a+1],R())+new Vector2(-forward.y,forward.x)*v.lane;
                    if(CanAdvance(v,pos,pos,true))break;
                }
            }
            v.target=v.step==1?a+1:a;
            if(i<5){
                v.state=Activity.Sit;v.chair=i;occupied[i]=true;pos=Ground(CampusBenches.Seat(i));v.step=1;
                v.target=Nearest(Promenade,pos);v.resume=Promenade[v.target];v.timer=4+i*2.7f;
            }else if(i%6==0){v.state=Activity.Stand;v.timer=1+R()*3.5f;}
            v.actor=CampusSprites.Student(transform,i%CampusSprites.LookCount,Point(pos,.11f),height);
            v.actor.IsStudent=student;
            var shadow=new GameObject("Тень");shadow.transform.SetParent(transform,false);shadow.layer=gameObject.layer;
            shadow.AddComponent<MeshFilter>().sharedMesh=shadowShape;
            shadow.AddComponent<MeshRenderer>().sharedMaterial=shadowInk;v.shadow=shadow.transform;
            v.position=pos;
            if(student && minute>=539 && Classbound(v,minute,groups)){
                v.indoors=true;
                v.position=TravelDoor(false);
                v.actor.transform.position=Point(v.position,.5f);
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
    static float Dismissal(Visitor visitor,int groups)
    {
        int group=visitor.number/AcademicState.GroupSize%Mathf.Max(1,groups);
        return AcademicState.GroupEndMinute(group)+2.4f+visitor.number%AcademicState.GroupSize*.55f;
    }

    static bool Classbound(Visitor visitor,float minute,int groups)=>
        groups>0 && minute>=FirstArrival+visitor.number*.28f && minute<Dismissal(visitor,groups);

    bool CanAdvance(Visitor visitor,Vector2 from,Vector2 next,bool placement=false,bool rolling=false)
    {
        Vector2 direction=(next-from).normalized;
        bool entrance=CampusCommute.IsEntranceApproach(next);
        float entranceGap=CampusCommute.ForecourtGap;
        if(entrance && commute && commute.CrowdAhead(visitor.actor,from,next,entranceGap,placement))return false;
        foreach(var other in visitors){
            if(other==visitor || other.indoors)continue;
            Vector2 ahead=other.position-from;
            float lateral=Mathf.Abs(ahead.x*direction.y-ahead.y*direction.x);
            float minimum=placement?RollingGap:lateral>.32f?.31f:rolling?RollingGap:PatioGap;
            if(entrance)minimum=Mathf.Max(minimum,entranceGap);
            if(CampusCommute.BlocksStep(other.position,from,next,minimum,placement))return false;
        }
        return true;
    }

    internal bool CrowdAhead(Vector2 from,Vector2 next,float gap,bool joining)
    {
        foreach(var visitor in visitors)
            if(!visitor.indoors && CampusCommute.BlocksStep(visitor.position,from,next,gap,joining))return true;
        return false;
    }

    Vector2 NextEntranceStep(Vector2 from)
    {
        const int junction=5;
        if(from.x<DoorApproach.x-.22f){
            for(int i=0;i<junction;i++){
                if(Promenade[i].x>from.x+.18f)return Promenade[i]+Vector2.up*.20f;
            }
        }else if(from.x>DoorApproach.x+.22f){
            for(int i=Promenade.Length-1;i>junction;i--){
                if(Promenade[i].x<from.x-.18f)return Promenade[i]+Vector2.down*.20f;
            }
        }
        return DoorApproach+Vector2.left*.25f;
    }

    bool VisitUniversity(Visitor visitor,float minute,float dt,Camera camera,int groups)
    {
        if(!visitor.student)return false;
        bool classbound=Classbound(visitor,minute,groups);
        if(visitor.indoors){
            // Commuting students have their own route actors. The ambient crowd
            // represents only the classmates who stay to use the outdoor campus.
            if(classbound || !visitor.leisure || minute<Dismissal(visitor,groups))return true;
            var threshold=TravelDoor(false);
            if(!CanAdvance(visitor,threshold,threshold,true))return true;
            visitor.indoors=false;visitor.atEntrance=true;
            visitor.position=threshold;
            visitor.actor.transform.position=Point(threshold,.51f);
            visitor.actor.gameObject.SetActive(true);visitor.shadow.gameObject.SetActive(true);
        }else if(!classbound && !visitor.atEntrance)return false;
        visitor.actor.SetRide(CampusRide.OnFoot);
        if(visitor.chair>=0){
            occupied[visitor.chair]=false;
            visitor.chair=-1;
            visitor.state=Activity.Walk;
        }
        var old=visitor.position;
        var junction=DoorApproach+Vector2.right*(classbound?-.25f:.25f);
        bool nearDoor=(old-junction).sqrMagnitude<.016f;
        if(classbound && nearDoor)visitor.atEntrance=true;
        var goal=classbound?(visitor.atEntrance?TravelDoor(true):NextEntranceStep(old)):junction;
        const float speed=2.45f;
        var next=Vector2.MoveTowards(old,goal,dt*speed);
        bool walking=CanAdvance(visitor,old,next);
        if(!walking)next=old;
        float stepHeight=.11f+Mathf.InverseLerp(-.41f,1.93f,next.y)*.40f;
        CampusCommute.Step(visitor.actor,Point(next,stepHeight),classbound?"Идёт на занятие":"Выходит из корпуса",camera,walking);
        visitor.position=next;
        visitor.shadow.position=Point(next,.145f);
        if((next-goal).sqrMagnitude>.0005f)return true;
        if(classbound && visitor.atEntrance){
            visitor.indoors=true;visitor.atEntrance=false;
            visitor.actor.gameObject.SetActive(false);visitor.shadow.gameObject.SetActive(false);
        }else if(!classbound){
            visitor.atEntrance=false;
            visitor.target=Mathf.Clamp(Nearest(Promenade,next)+visitor.step,0,Promenade.Length-1);
            visitor.state=Activity.Walk;
        }
        return true;
    }
    void Update()
    {
        var cam=CampusWorld.ActiveCamera;if(!cam)return;
        float dt=Mathf.Min(Time.deltaTime,.12f);
        float minute=CampusCommute.Minute;
        bool dry=!CampusClock.Raining;
        int groups=school?school.GameState.StudyGroups:0;
        foreach(var v in visitors){
            if(VisitUniversity(v,minute,dt,cam,groups))continue;
            v.actor.Activity=v.state==Activity.Sit?"Читаю на набережной":v.state==Activity.Stand?"Встречаю друзей":"Гуляю по кампусу";
            Vector2 pos=v.position;
            v.phase+=dt;int frame=(int)(v.phase*7.7f);
            if(v.state==Activity.Stand||v.state==Activity.Sit){
                v.actor.SetRide(CampusRide.OnFoot);
                bool sitting=v.state==Activity.Sit;
                v.actor.transform.position=sitting?CampusBenches.Seat(v.chair):Point(pos,.11f);
                v.position=Ground(v.actor.transform.position);v.shadow.position=Point(v.position,.145f);
                if(sitting)v.actor.SetSeated(false,(int)(v.phase*1.35f),CampusBenches.Facing(v.chair));
                else v.actor.SetPose(4,(int)(v.phase*1.75f));
                if((v.timer-=dt)<=0){v.state=sitting?Activity.LeaveSeat:Activity.Walk;if(sitting)occupied[v.chair]=false;}
                continue;
            }
            Vector2 dest;
            if(v.state==Activity.ApproachSeat)dest=Ground(CampusBenches.Seat(v.chair));
            else if(v.state==Activity.LeaveSeat)dest=v.resume;
            else{
                Vector2 previous=Promenade[Mathf.Clamp(v.target-v.step,0,Promenade.Length-1)];
                Vector2 following=Promenade[Mathf.Clamp(v.target+v.step,0,Promenade.Length-1)];
                Vector2 dir=(following-previous).normalized;
                dest=Promenade[v.target]+new Vector2(-dir.y,dir.x)*v.lane;
            }
            var direction=(dest-pos).normalized;
            CampusRide ride=v.state==Activity.Walk && dry?
                CampusTravelArt.RideFor(v.actor.Look,CampusClock.DayIndex):CampusRide.OnFoot;
            v.actor.SetRide(ride);
            v.actor.Activity=ride==CampusRide.Bicycle?"Едет на велосипеде":ride==CampusRide.Scooter?"Едет на самокате":v.actor.Activity;
            float pace=ride==CampusRide.Bicycle?1.86f:ride==CampusRide.Scooter?1.56f:1;
            var next=Vector2.MoveTowards(pos,dest,dt*v.speed*pace);
            bool rolling=ride!=CampusRide.OnFoot;
            if(!CanAdvance(v,pos,next,rolling:rolling)){
                if(!rolling)v.actor.SetPose(4,(int)(v.phase*1.75f));
                continue;
            }
            v.actor.transform.position=Point(next,.11f);
            v.position=next;v.shadow.position=Point(next,.145f);
            Vector3 motion=Point(direction,0);
            float across=Vector3.Dot(cam.transform.right,motion),up=Vector3.Dot(cam.transform.forward,motion);
            int row=Mathf.Abs(across)>Mathf.Abs(up)?(across>0?3:1):(up>0?2:0);
            v.actor.SetPose(row,frame);
            if((next-dest).sqrMagnitude>.0002f)continue;
            if(v.state==Activity.ApproachSeat){v.state=Activity.Sit;v.timer=5+Random.value*7;continue;}
            if(v.state==Activity.LeaveSeat){v.state=Activity.Walk;v.chair=-1;continue;}
            if(v.target==0||v.target==Promenade.Length-1)v.step=-v.step;
            v.target+=v.step;
            if(rolling)continue;
            for(int j=0;j<occupied.Length;j++){
                if(occupied[j]||(next-Ground(CampusBenches.Seat(j))).sqrMagnitude>4||Random.value>.35f)continue;
                occupied[j]=true;v.chair=j;v.resume=next;v.state=Activity.ApproachSeat;break;
            }
            if(v.state==Activity.Walk && Random.value<.17f){v.state=Activity.Stand;v.timer=1.2f+Random.value*3.1f;}
        }
    }
}
