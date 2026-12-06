using System.Collections.Generic;
using UnityEngine;

public sealed class CampusLife : MonoBehaviour
{
    const int StudentCount=18;
    const float WalkGap=.54f,RollingGap=.71f;
    enum Activity { Walk, JoiningPath, Bench, WaitingAtProject }
    sealed class Visitor
    {
        internal CampusActor actor;
        internal Transform shadow;
        internal CampusFootpath path;
        internal CampusVenue? venue;
        internal Vector3 position;
        internal float distance, speed, lane, lateral, pause, nextVisit, blocked;
        internal int direction,chair=-1,number,visit;
        internal Activity activity;
    }
    readonly List<Visitor> visitors=new();
    readonly List<CampusActor> clubMembers=new();
    internal void RegisterClubMember(CampusActor actor)=>clubMembers.Add(actor);

    internal bool ClubPathClear(CampusActor walker,Vector3 start,Vector3 next,bool joining)
    {
        var before=Ground(start);
        var end=Ground(next);
        return (!commute || !commute.CrowdAhead(walker,before,end,WalkGap,joining)) &&
            !CrowdAhead(before,end,WalkGap,joining,walker);
    }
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
                lane=.27f+RandomUnit()*.16f,nextVisit=10+i*2.7f,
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

    bool CanAdvance(Visitor visitor,Vector3 position,float gap,bool rolling=false)
    {
        var before=Ground(visitor.position);var next=Ground(position);
        if(commute && commute.CrowdAhead(visitor.actor,before,next,gap,false,rolling))return false;
        return !CrowdAhead(before,next,gap,false,visitor.actor,rolling);
    }

    internal bool CrowdAhead(Vector2 from,Vector2 next,float gap,bool joining,CampusActor except=null,bool rolling=false)
    {
        foreach(var member in clubMembers)
            if(member!=except && member.gameObject.activeSelf &&
                CampusPathTraffic.Blocks(Ground(member.transform.position),from,next,gap,joining,rolling))return true;
        foreach(var visitor in visitors)
            if(visitor.actor!=except && CampusPathTraffic.Blocks(Ground(visitor.position),from,next,gap,joining,rolling))return true;
        return false;
    }

    void Update()
    {
        var camera=CampusWorld.ActiveCamera;
        if(!camera)return;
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
        float lane=visitor.direction*visitor.lane;
        Vector3 end=visitor.path.At(visitor.distance,lane);
        Vector3 next=Vector3.MoveTowards(visitor.position,end,dt*.95f);
        if(CanAdvance(visitor,next,WalkGap)){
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
        float limit=visitor.path.Length;
        bool verge=visitor.distance<2.2f || visitor.distance>limit-2.2f;
        CampusRide ride=onShore && !verge && !CampusClock.Raining && visitor.number%4==0?
            CampusTravelArt.RideFor(visitor.actor.Look,CampusClock.DayIndex):CampusRide.OnFoot;
        bool rolling=ride!=CampusRide.OnFoot;
        if(!rolling && TryBench(visitor,dt,camera))return;
        visitor.actor.SetRide(ride);
        float multiplier=ride==CampusRide.Bicycle?1.98f:ride==CampusRide.Scooter?1.72f:1;
        bool junctionZone=onShore && Mathf.Abs(visitor.distance-junction)<1.9f;
        float pace=visitor.speed*multiplier*(rolling && junctionZone?.77f:1f);
        float distance=Mathf.Clamp(visitor.distance+dt*pace*visitor.direction,0,limit);
        float lane=visitor.direction*(rolling?CampusPathTraffic.RollingLane:visitor.lane);
        float gap=rolling?RollingGap:WalkGap;
        string activity=ride==CampusRide.Bicycle?"Едет по велодорожке":ride==CampusRide.Scooter?
            "Едет на электросамокате":visitor.venue.HasValue?VisitActivity(visitor.venue.Value):
            visitor.path==stroll?"Гуляет во дворе кампуса":"Гуляет по набережной";
        if(!Advance(visitor,distance,lane,gap,pace*dt,rolling,out var target)){
            Move(visitor,visitor.position,activity,camera,false);
            if((visitor.blocked+=dt)>2.10f+visitor.number%5*.21f){
                visitor.blocked=0;
                visitor.direction=-visitor.direction;
            }
            return;
        }
        visitor.blocked=0;
        Move(visitor,target,activity,camera,true);
        if(distance>0 && distance<limit)return;
        if(Mathf.Abs(distance-visitor.distance)>.04f)return;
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

    bool Advance(Visitor visitor,float distance,float lane,float gap,float step,bool rolling,out Vector3 target)
    {
        float nextLane=Mathf.MoveTowards(visitor.lateral,lane,step*.87f);
        var direct=visitor.path.At(distance,nextLane);
        if(!rolling)direct=CampusPathTraffic.Spread(direct,visitor.actor.Profile);
        target=Vector3.MoveTowards(visitor.position,direct,step);
        if(CanAdvance(visitor,target,gap,rolling)){
            if((target-direct).sqrMagnitude<.0004f){visitor.distance=distance;visitor.lateral=nextLane;}
            else TrackProgress(visitor,target,distance);
            return true;
        }
        bool Clear(Vector3 spot)=>CanAdvance(visitor,spot,gap,rolling);
        if(CampusPathTraffic.TryPass(visitor.position,target,Ground(target)-Ground(visitor.position),rolling,visitor.actor.Profile,Clear,out target)){
            TrackProgress(visitor,target,distance);
            return true;
        }
        float outer=visitor.path==shore?.98f:.84f;
        float passing=rolling?.67f:outer;
        for(int i=0;i<2;i++){
            float offset=visitor.direction*(i==0?passing:.16f);
            var bypass=Vector3.MoveTowards(visitor.position,visitor.path.At(distance,offset),step);
            if(!CanAdvance(visitor,bypass,gap,rolling))continue;
            target=bypass;
            TrackProgress(visitor,target,distance);
            return true;
        }
        return false;
    }

    static void TrackProgress(Visitor visitor,Vector3 target,float intended)
    {
        var path=visitor.path;
        float from=visitor.distance,distance=path.Nearest(target);
        visitor.distance=Mathf.Clamp(distance,Mathf.Min(from,intended),Mathf.Max(from,intended));
        Vector3 center=path.At(visitor.distance),normal=path.At(visitor.distance,1)-center;
        visitor.lateral=Vector3.Dot(target-center,normal)/Mathf.Max(.22f,normal.sqrMagnitude);
    }

    bool TryBench(Visitor visitor,float dt,Camera camera)
    {
        if(visitor.chair<0 && Time.time>=visitor.nextVisit && (visitor.number+visitor.visit)%4==0){
            for(int i=0;i<occupied.Length;i++){
                var spot=CampusBenches.Seat(i);
                if(occupied[i] || (Ground(spot)-Ground(visitor.position)).sqrMagnitude>3.24f)continue;
                occupied[i]=true;visitor.chair=i;
                visitor.nextVisit=Time.time+26;
                break;
            }
        }
        if(visitor.chair<0)return false;
        var seat=CampusBenches.Seat(visitor.chair);
        var next=Vector3.MoveTowards(visitor.position,seat,dt*1.05f);
        if(CanAdvance(visitor,next,WalkGap)){
            Move(visitor,next,"Идёт к скамейке",camera,true);
            visitor.blocked=0;
        }else if((visitor.blocked+=dt)>1.2f){
            occupied[visitor.chair]=false;
            visitor.chair=-1;
            visitor.blocked=0;
            visitor.activity=Activity.JoiningPath;
            return true;
        }
        if((visitor.position-seat).sqrMagnitude<.002f){visitor.activity=Activity.Bench;visitor.pause=7f;}
        return true;
    }

    static void Move(Visitor visitor,Vector3 position,string detail,Camera camera,bool walking)
    {
        visitor.position=position;
        CampusCommute.Step(visitor.actor,position,detail,camera,walking);
    }
}
