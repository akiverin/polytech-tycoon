using System.Collections.Generic;
using UnityEngine;

public sealed class CampusLife : MonoBehaviour
{
    const int StudentCount=18;
    const float WalkGap=.46f,RollingGap=.77f;
    enum Activity { Walk, JoiningPath, Bench, WaitingAtProject }
    sealed class Visitor
    {
        internal CampusActor actor;
        internal Transform shadow;
        internal CampusFootpath path;
        internal CampusVenue? venue;
        internal Vector3 position;
        internal float distance, speed, lane, pause, nextVisit;
        internal int direction,chair=-1,number,visit;
        internal Activity activity;
    }
    readonly List<Visitor> visitors=new();
    CampusCommute commute;
    CampusFloors school;
    Mesh shadowShape;
    Material shadowInk;
    bool[] occupied;
    CampusFootpath shore,stroll;
    float junction;

    void Start()
    {
        school=FindAnyObjectByType<CampusFloors>();
        commute=GetComponent<CampusCommute>();
        gameObject.AddComponent<CampusPublicWalkers>();
        shore=CampusOutdoorRoutes.Shore;
        stroll=CampusOutdoorRoutes.Stroll;
        junction=shore.Nearest(CampusTravelArt.PromenadeJoin);
        occupied=new bool[CampusBenches.Count];
        shadowShape=FootShadow();
        shadowInk=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        shadowInk.SetInt("_Src",5);shadowInk.SetInt("_Dst",10);shadowInk.SetInt("_Write",0);shadowInk.renderQueue=2991;

        var random=new System.Random(763);
        float RandomUnit()=>(float)random.NextDouble();
        for(int i=0;i<StudentCount;i++){
            var visitor=new Visitor
            {
                number=i,path=shore,direction=i%2==0?1:-1,speed=.78f+RandomUnit()*.26f,
                lane=.42f+RandomUnit()*.17f,nextVisit=10+i*2.7f,
                distance=shore.Length*(i+.54f)/StudentCount
            };
            if(i%2==1 && i<11){
                visitor.venue=(CampusVenue)((i/2)%5);
                var alternative=CampusOutdoorRoutes.To(visitor.venue.Value);
                if(CanVisit(visitor.venue.Value)){
                    visitor.path=alternative;
                    visitor.distance=alternative.Length*(.40f+(i%3)*.17f);
                }else visitor.venue=null;
            }
            if(i>=11 && i<16){
                visitor.path=stroll;
                visitor.distance=stroll.Length*(i-10)/6;
            }
            visitor.position=visitor.path.At(visitor.distance,visitor.direction*visitor.lane);
            if(i<3 && i<occupied.Length){
                occupied[i]=true;visitor.chair=i;visitor.position=CampusBenches.Seat(i);
                visitor.distance=shore.Nearest(visitor.position);
                visitor.activity=Activity.Bench;visitor.pause=7f+i*2.8f;
            }
            visitor.actor=CampusSprites.Student(transform,(i*7+11)%CampusSprites.LookCount,
                visitor.position,1.34f+RandomUnit()*.20f);
            visitor.actor.Profile=100+i;
            var shadow=new GameObject("Тень прохожего кампуса"){layer=gameObject.layer};
            shadow.transform.SetParent(transform,false);
            shadow.AddComponent<MeshFilter>().sharedMesh=shadowShape;
            shadow.AddComponent<MeshRenderer>().sharedMaterial=shadowInk;
            visitor.shadow=shadow.transform;
            visitor.shadow.position=Contact(visitor.position);
            visitors.Add(visitor);
        }
    }

    void OnDestroy()
    {
        if(shadowInk)Destroy(shadowInk);
        if(shadowShape)Destroy(shadowShape);
    }

    static Vector2 Ground(Vector3 p)=>new(p.x,p.z);
    static Vector3 Contact(Vector3 p)=>new(p.x,.116f,p.z);

    static Mesh FootShadow()
    {
        const int n=12;
        var points=new Vector3[n+1];var ink=new Color32[n+1];var triangles=new int[n*3];
        ink[0]=new Color32(56,50,43,118);
        for(int i=0;i<n;i++){
            float a=2*Mathf.PI*i/n;
            points[i+1]=new Vector3(.10f+Mathf.Cos(a)*.32f,0,.05f+Mathf.Sin(a)*.16f);
            ink[i+1]=new Color32(70,65,57,38);
            triangles[i*3+1]=i+1;triangles[i*3+2]=1+(i+1)%n;
        }
        var mesh=new Mesh{name="Тень студента"};
        mesh.vertices=points;mesh.colors32=ink;mesh.triangles=triangles;
        mesh.UploadMeshData(true);
        return mesh;
    }

    bool CanVisit(CampusVenue venue)
        =>school && school.GameState.VenueTier(venue)>0 &&
            (!CampusClock.Raining || venue==CampusVenue.Park || venue==CampusVenue.Circuit);

    static string VisitActivity(CampusVenue venue)=>venue switch{
        CampusVenue.Park=>"Гуляет в прогулочном парке",
        CampusVenue.Court=>"Ждёт начала игры на спортплощадке",
        CampusVenue.Fishing=>"Обсуждает улов с рыболовами",
        CampusVenue.Marina=>"Выбирает маршрут в яхт-клубе",
        _=>"Наблюдает за испытаниями на полигоне"
    };

    bool TryProject(Visitor visitor)
    {
        if(Time.time<visitor.nextVisit || Mathf.Abs(visitor.distance-junction)>.70f)return false;
        int choice=(visitor.number+visitor.visit++)%5;
        visitor.nextVisit=Time.time+34+visitor.number%5*5;
        for(int offset=0;offset<5;offset++){
            var destination=(CampusVenue)((choice+offset)%5);
            if(!CanVisit(destination))continue;
            bool reserved=false;
            foreach(var other in visitors)
                if(other!=visitor && other.venue==destination){reserved=true;break;}
            if(reserved)continue;
            visitor.venue=destination;
            visitor.path=CampusOutdoorRoutes.To(destination);
            visitor.distance=0;
            visitor.direction=1;
            visitor.activity=Activity.JoiningPath;
            return true;
        }
        return false;
    }

    bool CanAdvance(Visitor visitor,Vector3 position,float gap)
    {
        var before=Ground(visitor.position);var next=Ground(position);
        if(commute && commute.CrowdAhead(visitor.actor,before,next,gap,false))return false;
        return !CrowdAhead(before,next,gap,false,visitor);
    }

    internal bool CrowdAhead(Vector2 from,Vector2 next,float gap,bool joining,CampusActor except=null)
        =>CrowdAhead(from,next,gap,joining,except,null);

    bool CrowdAhead(Vector2 from,Vector2 next,float gap,bool joining,Visitor except)
        =>CrowdAhead(from,next,gap,joining,null,except);

    bool CrowdAhead(Vector2 from,Vector2 next,float gap,bool joining,CampusActor except,Visitor ignore)
    {
        foreach(var visitor in visitors)
            if(visitor!=ignore && visitor.actor!=except && CampusCommute.BlocksStep(Ground(visitor.position),from,next,gap,joining))return true;
        return false;
    }

    void Update()
    {
        var camera=CampusWorld.ActiveCamera;
        if(!camera || (camera.cullingMask & (1<<8))==0)return;
        float dt=Mathf.Min(Time.deltaTime,.10f);
        foreach(var visitor in visitors){
            switch(visitor.activity){
                case Activity.Bench:
                    visitor.actor.SetRide(CampusRide.OnFoot);
                    visitor.actor.SetSeated(false,(int)(Time.time*1.35f),CampusBenches.Facing(visitor.chair));
                    visitor.actor.Activity="Читает на скамейке";
                    if((visitor.pause-=dt)<=0){
                        occupied[visitor.chair]=false;
                        visitor.activity=Activity.JoiningPath;
                    }
                    break;
                case Activity.JoiningPath:
                    JoinPath(visitor,dt,camera);
                    break;
                case Activity.WaitingAtProject:
                    UpdateProject(visitor,dt,camera);
                    break;
                default:
                    Roam(visitor,dt,camera);
                    break;
            }
            visitor.shadow.position=Contact(visitor.position);
        }
    }

    void JoinPath(Visitor visitor,float dt,Camera camera)
    {
        var end=visitor.path.At(visitor.distance,visitor.direction*visitor.lane*(visitor.path==shore?1:.72f));
        Vector3 next=Vector3.MoveTowards(visitor.position,end,dt*.85f);
        if(CanAdvance(visitor,next,WalkGap))Move(visitor,next,"Идёт по набережной",camera,true);
        if((visitor.position-end).sqrMagnitude<.002f){
            visitor.chair=-1;
            visitor.activity=Activity.Walk;
        }
    }

    void UpdateProject(Visitor visitor,float dt,Camera camera)
    {
        CampusVenue venue=visitor.venue.Value;
        if((visitor.pause-=dt)>0 && CanVisit(venue)){
            visitor.actor.SetRide(CampusRide.OnFoot);
            Move(visitor,visitor.position,VisitActivity(venue),camera,false);
            return;
        }
        visitor.direction=-1;
        visitor.activity=Activity.Walk;
    }

    void Roam(Visitor visitor,float dt,Camera camera)
    {
        bool onShore=visitor.path==shore;
        if(onShore && TryProject(visitor))return;
        bool atJunction=onShore && Mathf.Abs(visitor.distance-junction)<3;
        CampusRide ride=onShore && !atJunction && !CampusClock.Raining?
            CampusTravelArt.RideFor(visitor.actor.Look,CampusClock.DayIndex):CampusRide.OnFoot;
        if(onShore && ride==CampusRide.OnFoot && TryBench(visitor,dt,camera))return;
        visitor.actor.SetRide(ride);
        float multiplier=ride==CampusRide.Bicycle?1.86f:ride==CampusRide.Scooter?1.56f:1;
        float limit=visitor.path.Length;
        float distance=Mathf.Clamp(visitor.distance+dt*visitor.speed*multiplier*visitor.direction,0,limit);
        float lane=visitor.direction*visitor.lane*(onShore?1:.72f);
        Vector3 target=visitor.path.At(distance,lane);
        float gap=ride==CampusRide.OnFoot?WalkGap:RollingGap;
        string activity=ride==CampusRide.Bicycle?"Едет по велодорожке":ride==CampusRide.Scooter?
            "Едет на электросамокате":visitor.venue.HasValue?VisitActivity(visitor.venue.Value):
            visitor.path==stroll?"Гуляет во дворе кампуса":"Гуляет по набережной";
        if(!Advance(visitor,ref target,distance,lane,gap)){
            Move(visitor,visitor.position,activity,camera,false);
            return;
        }
        Move(visitor,target,activity,camera,true);
        visitor.distance=distance;
        if(distance>0 && distance<limit)return;
        if(onShore){visitor.direction=-visitor.direction;return;}
        if(visitor.path==stroll){visitor.distance=visitor.direction>0?0:limit;return;}
        if(visitor.direction>0){
            visitor.activity=Activity.WaitingAtProject;
            visitor.pause=9+visitor.number%4*2;
            return;
        }
        visitor.distance=junction;
        visitor.direction=visitor.number%2==0?1:-1;
        visitor.path=shore;
        visitor.venue=null;
        visitor.activity=Activity.JoiningPath;
    }

    bool Advance(Visitor visitor,ref Vector3 target,float distance,float lane,float gap)
    {
        if(CanAdvance(visitor,target,gap))return true;
        // The extra paving width lets people pass a stationary walker at an intersection.
        float outer=Mathf.Sign(lane)*Mathf.Min(.94f,Mathf.Abs(lane)+.33f);
        Vector3 bypass=Vector3.MoveTowards(visitor.position,visitor.path.At(distance,outer),
            Vector3.Distance(visitor.position,target));
        if(!CanAdvance(visitor,bypass,gap))return false;
        target=bypass;
        return true;
    }

    bool TryBench(Visitor visitor,float dt,Camera camera)
    {
        if(visitor.chair<0 && Time.time>=visitor.nextVisit && (visitor.number+visitor.visit)%4==0){
            for(int i=0;i<occupied.Length;i++){
                var spot=CampusBenches.Seat(i);
                if(occupied[i] || (Ground(spot)-Ground(visitor.position)).sqrMagnitude>1.45f)continue;
                occupied[i]=true;visitor.chair=i;
                visitor.nextVisit=Time.time+26;
                break;
            }
        }
        if(visitor.chair<0)return false;
        var seat=CampusBenches.Seat(visitor.chair);
        var next=Vector3.MoveTowards(visitor.position,seat,dt*1.05f);
        if(CanAdvance(visitor,next,WalkGap))Move(visitor,next,"Идёт к скамейке",camera,true);
        if((visitor.position-seat).sqrMagnitude<.002f){visitor.activity=Activity.Bench;visitor.pause=7f;}
        return true;
    }

    static void Move(Visitor visitor,Vector3 position,string detail,Camera camera,bool walking)
    {
        visitor.position=position;
        CampusCommute.Step(visitor.actor,position,detail,camera,walking);
    }
}
