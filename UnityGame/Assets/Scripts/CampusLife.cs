using System.Collections.Generic;
using UnityEngine;

public sealed class CampusLife : MonoBehaviour
{
    const int StudentCount=18;
    const float WalkGap=.54f,RollingGap=.71f;
    enum Activity { Walk, JoiningPath, ApproachBench, Bench, WaitingAtProject }
    enum Destination { None, Project, Reading, Courtyard, Bank }
    sealed class Visitor
    {
        internal CampusActor actor;
        internal Transform shadow;
        internal CampusFootpath path;
        internal CampusVenue? venue;
        internal Vector3 position;
        internal float distance, speed, lane, lateral, pause, destinationMetres, blocked;
        internal Destination destination;
        internal int planned=-1;
        internal int direction,chair=-1,number,visit;
        internal Activity activity;
    }
    readonly List<Visitor> visitors=new();
    CampusFloors school;
    Mesh shadowShape;
    Material shadowInk;
    bool[] occupied;
    CampusFootpath shore,stroll;
    readonly float[] shoreForks=new float[5];
    float[] benchStations;
    float courtyardFork;
    float PedestrianGap=>CampusClock.Raining?.69f:WalkGap;

    void Start()
    {
        school=FindAnyObjectByType<CampusFloors>();
        gameObject.AddComponent<CampusPublicWalkers>();
        shore=CampusOutdoorRoutes.Shore;
        stroll=CampusOutdoorRoutes.Stroll;
        for(int i=0;i<shoreForks.Length;i++)
            shoreForks[i]=shore.Nearest(CampusOutdoorRoutes.To((CampusVenue)i).At(0));
        courtyardFork=shore.Nearest(stroll.At(0));
        occupied=new bool[CampusBenches.Count];
        benchStations=new float[occupied.Length];
        for(int i=0;i<benchStations.Length;i++){
            Vector3 seat=CampusBenches.Seat(i);
            float at=shore.Nearest(seat);
            benchStations[i]=CampusSite.GroundDistanceSquared(seat,shore.At(at))<4.6f*4.6f?at:-1;
        }
        shadowShape=FootShadow();
        shadowInk=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        shadowInk.SetInt("_Src",5);shadowInk.SetInt("_Dst",10);shadowInk.SetInt("_Write",0);shadowInk.renderQueue=2991;

        var random=new System.Random(763);
        float RandomUnit()=>(float)random.NextDouble();
        for(int i=0;i<StudentCount;i++){
            var visitor=new Visitor
            {
                number=i,path=shore,direction=i%2==0?1:-1,speed=.78f+RandomUnit()*.26f,
                lane=CampusPathTraffic.WalkerLane(true,i)+RandomUnit()*.06f,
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
            visitor.lateral=visitor.direction*visitor.lane;
            visitor.position=visitor.path.At(visitor.distance,visitor.lateral);
            if(i<3 && i<occupied.Length){
                visitor.path=shore;visitor.venue=null;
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
        CampusVenue.Park=>"Отдыхает в прогулочном парке",
        CampusVenue.Court=>"Ждёт начала игры на спортплощадке",
        CampusVenue.Fishing=>"Обсуждает улов с рыболовами",
        CampusVenue.Marina=>"Выбирает маршрут в яхт-клубе",
        _=>"Наблюдает за испытаниями на полигоне"
    };

    static string WalkTo(CampusVenue venue)=>venue switch{
        CampusVenue.Park=>"Идёт в парк",CampusVenue.Court=>"Идёт на спортплощадку",
        CampusVenue.Fishing=>"Идёт к рыболовному домику",CampusVenue.Marina=>"Идёт к пристани",
        _=>"Идёт на полигон"
    };

    void PlanOuting(Visitor visitor,bool returningFromCourtyard=false)
    {
        int turn=visitor.number+visitor.visit++;
        bool readingFirst=turn%3==0 || CampusClock.Raining;
        if(turn%5!=4){
            if(readingFirst && PlanReading(visitor,turn))return;
            for(int offset=0;offset<shoreForks.Length;offset++){
                int id=(turn+offset)%shoreForks.Length;
                if(!CanVisit((CampusVenue)id))continue;
                bool taken=false;
                foreach(var other in visitors)
                    if(other!=visitor && (other.venue==(CampusVenue)id ||
                        other.destination==Destination.Project && other.planned==id)){taken=true;break;}
                if(!taken){SetGoal(visitor,Destination.Project,id,shoreForks[id]);return;}
            }
            if(!readingFirst && PlanReading(visitor,turn))return;
        }
        if(returningFromCourtyard){
            float bank=visitor.number%2==0?shore.Length*.86f:shore.Length*.14f;
            SetGoal(visitor,Destination.Bank,-1,bank);
        }else SetGoal(visitor,Destination.Courtyard,-1,courtyardFork);
    }

    bool PlanReading(Visitor visitor,int turn)
    {
        for(int offset=0;offset<benchStations.Length;offset++){
            int seat=(turn+offset)%benchStations.Length;
            if(occupied[seat] || benchStations[seat]<0 || Mathf.Abs(visitor.distance-benchStations[seat])<3f)continue;
            occupied[seat]=true;
            SetGoal(visitor,Destination.Reading,seat,benchStations[seat]);
            return true;
        }
        return false;
    }

    static void SetGoal(Visitor visitor,Destination goal,int id,float station)
    {
        visitor.destination=goal;
        visitor.planned=id;
        visitor.destinationMetres=station;
        visitor.direction=station>=visitor.distance?1:-1;
    }

    void LeavePromenade(Visitor visitor)
    {
        if(visitor.destination==Destination.Reading){
            visitor.chair=visitor.planned;
            visitor.activity=Activity.ApproachBench;
        }else if(visitor.destination==Destination.Project){
            var venue=(CampusVenue)visitor.planned;
            if(CanVisit(venue)){
                visitor.venue=venue;
                visitor.path=CampusOutdoorRoutes.To(venue);
                visitor.distance=0;
                visitor.direction=1;
                visitor.activity=Activity.JoiningPath;
            }
        }else if(visitor.destination==Destination.Courtyard){
            visitor.path=stroll;
            visitor.direction=(visitor.visit+visitor.number)%2==0?1:-1;
            visitor.distance=visitor.direction>0?0:stroll.Length;
            visitor.activity=Activity.JoiningPath;
        }
        visitor.destination=Destination.None;
    }

    void Update()
    {
        var camera=CampusWorld.ActiveCamera;
        if(!camera)return;
        float dt=Mathf.Min(Time.deltaTime,.10f);
        foreach(var visitor in visitors){
            switch(visitor.activity){
                case Activity.ApproachBench:
                    ApproachBench(visitor,dt,camera);
                    break;
                case Activity.Bench:
                    CampusPedestrians.Stop(visitor.actor);
                    visitor.actor.SetRide(CampusRide.OnFoot);
                    visitor.actor.SetSeated(false,(int)(Time.time*1.35f),CampusBenches.Facing(visitor.chair));
                    visitor.actor.Activity="Читает на скамейке";
                    if((visitor.pause-=dt)<=0){
                        occupied[visitor.chair]=false;
                        visitor.chair=-1;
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
        float lane=visitor.direction*visitor.lane;
        Vector3 end=visitor.path.At(visitor.distance,lane);
        var lookAhead=visitor.path.At(visitor.distance+visitor.direction*1.28f,lane);
        Vector3 next=CampusPedestrians.Advance(visitor.actor,visitor.position,end,dt*.95f,PedestrianGap,lookAhead,eastMerge:true);
        if((next-visitor.position).sqrMagnitude>Mathf.Min(.000002f,dt*dt*.01f)){
            Move(visitor,next,"Идёт по набережной",camera,true);
            visitor.blocked=0;
        }else if((visitor.blocked+=dt)>1.1f){
            // Merge after the moving person rather than waiting at exactly the same point.
            visitor.distance=Mathf.Clamp(visitor.distance+visitor.direction*.78f,0,visitor.path.Length);
            visitor.blocked=0;
        }
        if((visitor.position-end).sqrMagnitude>.002f)return;
        visitor.lateral=lane;
        visitor.chair=-1;
        visitor.activity=Activity.Walk;
    }

    void UpdateProject(Visitor visitor,float dt,Camera camera)
    {
        CampusVenue venue=visitor.venue.Value;
        if((visitor.pause-=dt)>0 && CanVisit(venue)){
            CampusPedestrians.Stop(visitor.actor);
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
        if(onShore && (visitor.destination==Destination.None ||
            visitor.destination==Destination.Project && !CanVisit((CampusVenue)visitor.planned)))PlanOuting(visitor);
        if(visitor.venue.HasValue && visitor.direction>0 && !CanVisit(visitor.venue.Value))visitor.direction=-1;
        float limit=visitor.path.Length;
        bool verge=visitor.distance<2.2f || visitor.distance>limit-2.2f;
        CampusRide ride=onShore && !verge && !CampusClock.Raining && visitor.number%4==0?
            CampusTravelArt.RideFor(visitor.actor.Look,CampusClock.DayIndex):CampusRide.OnFoot;
        bool rolling=ride!=CampusRide.OnFoot;

        visitor.actor.SetRide(ride);
        float multiplier=ride==CampusRide.Bicycle?1.98f:ride==CampusRide.Scooter?1.72f:1;
        bool junctionZone=false;
        if(rolling)foreach(float fork in shoreForks)
            if(Mathf.Abs(visitor.distance-fork)<1.9f){junctionZone=true;break;}
        float pace=visitor.speed*multiplier*(rolling && junctionZone?.77f:1f);
        float end=onShore?visitor.destinationMetres:visitor.direction>0?limit:0;
        float distance=Mathf.MoveTowards(visitor.distance,end,dt*pace);
        float lane=visitor.direction*(rolling?1.46f:visitor.lane);
        float gap=rolling?RollingGap:PedestrianGap;
        string activity=ride==CampusRide.Bicycle?"Едет по велодорожке":ride==CampusRide.Scooter?
            "Едет на электросамокате":visitor.venue.HasValue?
            (visitor.direction>0?WalkTo(visitor.venue.Value):"Возвращается на набережную"):visitor.path==stroll?
            "Осматривает университетский двор":visitor.destination switch {
                Destination.Reading=>"Идёт к скамейке почитать",
                Destination.Project=>WalkTo((CampusVenue)visitor.planned),
                Destination.Bank=>"Гуляет вдоль пруда",
                _=>"Идёт на прогулку во двор"
            };
        if(!Advance(visitor,distance,lane,gap,pace*dt,out var target)){
            Move(visitor,visitor.position,activity,camera,false);
            return;
        }
        visitor.blocked=0;
        Move(visitor,target,activity,camera,true);
        if(Mathf.Abs(end-visitor.distance)>.04f)return;
        if(onShore){LeavePromenade(visitor);return;}
        if(visitor.path==stroll){
            visitor.path=shore;
            visitor.distance=courtyardFork;
            PlanOuting(visitor,true);
            visitor.activity=Activity.JoiningPath;
            return;
        }
        if(visitor.direction>0){
            visitor.activity=Activity.WaitingAtProject;
            visitor.pause=9+visitor.number%4*2;
            return;
        }
        visitor.distance=shoreForks[(int)visitor.venue.Value];
        visitor.direction=visitor.number%2==0?1:-1;
        visitor.path=shore;
        visitor.venue=null;
        visitor.activity=Activity.JoiningPath;
    }

    bool Advance(Visitor visitor,float distance,float lane,float gap,float step,out Vector3 target)
    {
        float nextLane=Mathf.MoveTowards(visitor.lateral,lane,step*.87f);
        var direct=visitor.path.At(distance,nextLane);
        var lookAhead=visitor.path.At(distance+visitor.direction*1.52f,nextLane);
        target=CampusPedestrians.Advance(visitor.actor,visitor.position,direct,step,gap,lookAhead,eastMerge:gap!=RollingGap);
        if((target-direct).sqrMagnitude<=Mathf.Min(.000004f,step*step*.01f)){
            visitor.distance=distance;visitor.lateral=nextLane;
            return true;
        }
        if((target-visitor.position).sqrMagnitude<=Mathf.Min(.00000016f,step*step*.01f))return false;
        TrackProgress(visitor,target,distance);
        return true;
    }

    static void TrackProgress(Visitor visitor,Vector3 target,float intended)
    {
        var path=visitor.path;
        float from=visitor.distance;
        // Measure the actual step along this lane. Measuring from the centreline at
        // a bent junction counts the lateral offset as backward motion on every frame.
        Vector3 axis=path.At(intended,visitor.lateral)-path.At(from,visitor.lateral);
        if(axis.sqrMagnitude>.00000001f)
            visitor.distance=Mathf.Lerp(from,intended,Vector3.Dot(target-visitor.position,axis)/axis.sqrMagnitude);
        Vector3 center=path.At(visitor.distance),normal=path.At(visitor.distance,1)-center;
        visitor.lateral=Vector3.Dot(target-center,normal)/Mathf.Max(.22f,normal.sqrMagnitude);
    }

    void ApproachBench(Visitor visitor,float dt,Camera camera)
    {
        var seat=CampusBenches.Seat(visitor.chair);
        visitor.actor.SetRide(CampusRide.OnFoot);
        var next=CampusPedestrians.Advance(visitor.actor,visitor.position,seat,dt*1.05f,PedestrianGap,seat,steer:false);
        if((next-visitor.position).sqrMagnitude>Mathf.Min(.000002f,dt*dt*.01f)){
            Move(visitor,next,"Подходит к скамейке",camera,true);
            visitor.blocked=0;
        }else if((visitor.blocked+=dt)>2){
            occupied[visitor.chair]=false;
            visitor.chair=-1;
            visitor.blocked=0;
            visitor.activity=Activity.JoiningPath;
            return;
        }
        if((visitor.position-seat).sqrMagnitude<.002f){
            visitor.activity=Activity.Bench;
            visitor.pause=9+visitor.number%5;
        }
    }

    static void Move(Visitor visitor,Vector3 position,string detail,Camera camera,bool walking)
    {
        visitor.position=position;
        CampusCommute.Step(visitor.actor,position,detail,camera,walking);
    }
}
