using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusCaretakers
{
    sealed class Worker{
        public CleanerContract contract;
        public Transform figure;
        public SpriteRenderer art;
        public CampusActor actor;
        public Vector3 feet;
        public float work, transit;
        public int slot=-1;
        public CleaningZone job;
        public bool west;
    }
    readonly List<Worker> workers=new();
    readonly List<GameObject> pieces=new();
    readonly Transform scene;
    readonly Material ink,surface;
    readonly Sprite[,,] frames=new Sprite[3,2,4];
    readonly Mesh[] rubbish=new Mesh[3];
    int lastBits=-1,lastBuilding,lastFloor;
    public CampusCaretakers(Transform parent){
        scene=new GameObject("Хозяйственная служба").transform;scene.SetParent(parent,false);
        ink=new Material(Resources.Load<Shader>("Shaders/StudentPixel"));
        surface=new Material(Resources.Load<Shader>("Plans/CampusFloorInk"));
        for(int i=0;i<3;i++)rubbish[i]=LitterMesh(i);
    }

    static Mesh LitterMesh(int kind){
        var points=new List<Vector3>();var indices=new List<int>();var colors=new List<Color32>();
        void Face(Color32 c,params Vector3[] p){
            int start=points.Count;foreach(var v in p){points.Add(v);colors.Add(c);}
            for(int i=1;i<p.Length-1;i++){indices.Add(start);indices.Add(start+i);indices.Add(start+i+1);}
        }
        Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        Color32 paper=new(255,235,191,255),shadow=new(164,147,122,255),blue=new(74,128,138,255);
        if(kind==0){
            Face(paper,V(-.14f,0,-.074f),V(.09f,.018f,-.079f),V(.14f,.014f,.073f),V(-.12f,.023f,.066f));
            Face(shadow,V(-.12f,.023f,.066f),V(-.02f,.081f,.009f),V(.14f,.014f,.073f));Face(paper,V(-.02f,.081f,.009f),V(.09f,.018f,-.079f),V(.14f,.014f,.073f));
        }else if(kind==1){
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4,b=(i+1)*Mathf.PI/4;
                Vector3 P(float angle,float radius,float height)=>V(Mathf.Cos(angle)*radius,height,Mathf.Sin(angle)*radius);
                Face(i<4?paper:shadow,P(a,.045f,0),P(b,.045f,0),P(b,.064f,.14f),P(a,.064f,.14f));
                Face(blue,P(a,.049f,.035f),P(b,.049f,.035f),P(b,.059f,.089f),P(a,.059f,.089f));
                Face(new Color32(87,66,54,255),V(0,.141f,0),P(a,.065f,.141f),P(b,.065f,.141f));
            }
        }else{
            Color32 red=new(223,106,82,255);Face(red,V(-.13f,0,-.052f),V(.11f,.014f,-.063f),V(.135f,.008f,.055f),V(-.10f,.027f,.083f));
            Face(paper,V(-.07f,.022f,-.035f),V(.047f,.025f,-.045f),V(.068f,.028f,.037f),V(-.063f,.032f,.048f));
        }
        var mesh=new Mesh{name="Брошенная "+new[]{"бумага","чашка","упаковка"}[kind]};mesh.SetVertices(points);mesh.SetColors(colors);mesh.SetTriangles(indices,0);return mesh;
    }
    static Vector3 Point(int building,float x,float side){
        float z=building==1 && x<0?.411f*x:0;
        return new Vector3(x,.175f,z+side);
    }
    internal static Vector3 Trash(CleaningZone z,int slot){
        float x=z.building==1 && z.floor==7?((slot%6)-2.5f)*.49f:(slot%6-2.5f)*2.12f;
        return Point(z.building,x+(slot<6?.19f:-.19f),slot<6?.27f:-.29f);
    }
    void AddWorker(CleanerContract c,int i){
        var tex=Resources.Load<Texture2D>("CampusArt/service-worker-"+i);
        int width=tex.width/4,height=tex.height/2;
        for(int row=0;row<2;row++)for(int col=0;col<4;col++)
            frames[i,row,col]=Sprite.Create(tex,new Rect(col*width,(1-row)*height,width,height),new Vector2(.5f,0),height,0,SpriteMeshType.FullRect);
        var obj=new GameObject(AcademicState.CleanerNames[i]);obj.transform.SetParent(scene,false);
        var art=obj.AddComponent<SpriteRenderer>();art.sharedMaterial=ink;art.spriteSortPoint=SpriteSortPoint.Pivot;
        art.sprite=frames[i,0,0];
        var actor=obj.AddComponent<CampusActor>();actor.IsStudent=false;actor.Job=CampusJob.Cleaner;actor.EmployeeId=i;
        workers.Add(new Worker{contract=c,figure=obj.transform,art=art,actor=actor,feet=Point(c.building,1.3f+i*.55f,-.17f)});
    }

    public CampusActor Employee(int index)=>index>=0 && index<workers.Count?workers[index].actor:null;
    void PickJob(Worker w,AcademicState s){
        CleaningZone best=null;int bestSlot=-1;float score=-1;
        if(s.serviceZones==null)return;
        foreach(var zone in s.serviceZones){
            if(zone.debris==0 || !s.FloorOpen(zone.building,zone.floor))continue;
            for(int i=0;i<12;i++){
                if((zone.debris&(1<<i))==0)continue;
                bool taken=false;foreach(var peer in workers)if(peer!=w && peer.job==zone && peer.slot==i){taken=true;break;}
                if(taken)continue;
                bool same=w.contract.building==zone.building && w.contract.floor==zone.floor;
                float priority=zone.Count+(same?3:0)-(same?Vector3.Distance(w.feet,Trash(zone,i))*.17f:0);
                if(priority>score){score=priority;best=zone;bestSlot=i;}
            }
        }
        if(best==null)return;
        w.job=best;w.slot=bestSlot;w.work=0;
        if(w.contract.floor!=best.floor || w.contract.building!=best.building)w.transit=3.0f;
    }
    void ShowPieces(FloorPlan plan,AcademicState s){
        int building=plan?.building??0,floor=plan?.level??0;var zone=s.ZoneAt(building,floor);int bits=zone?.debris??0;
        if(lastBits==bits && lastBuilding==building && lastFloor==floor)return;
        lastBits=bits;lastBuilding=building;lastFloor=floor;
        for(int i=0;i<12;i++){
            if((bits&(1<<i))==0){if(i<pieces.Count && pieces[i])pieces[i].SetActive(false);continue;}
            while(pieces.Count<=i)pieces.Add(null);
            if(!pieces[i]){
                var obj=new GameObject("Мусор на полу");obj.transform.SetParent(scene,false);
                obj.AddComponent<MeshFilter>().sharedMesh=rubbish[i%3];obj.AddComponent<MeshRenderer>().sharedMaterial=surface;pieces[i]=obj;
            }
            var piece=pieces[i];piece.SetActive(true);piece.transform.position=Trash(zone,i);
            piece.transform.rotation=Quaternion.Euler(0,37*i,0);
        }
    }
    public void Tick(float dt,AcademicState s,FloorPlan plan,Camera cam){
        int count=s.cleaners?.Count??0;
        while(workers.Count<count)AddWorker(s.cleaners[workers.Count],workers.Count);
        for(int i=0;i<workers.Count;i++){
            var w=workers[i];var c=w.contract;bool brushing=false;
            Vector3 prior=w.figure.position;
            if(CampusCommute.Staff(w.actor,1+i%3,3+i%2,cam,out bool aboard)){
                bool visible=!aboard && cam.cullingMask==(1<<8);
                w.figure.gameObject.SetActive(visible);
                if(visible){
                    w.figure.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
                    w.figure.localScale=new Vector3(1.47f,1.47f/Mathf.Max(.53f,cam.transform.up.y),1.47f);
                    w.art.flipX=Vector3.Dot(cam.transform.right,w.figure.position-prior)<0;
                    w.art.sprite=frames[i,0,((w.figure.position-prior).sqrMagnitude>.00001f?(int)(Time.time*7):0)&3];
                }
                continue;
            }
            var before=w.feet;
            var lookAhead=before;
            bool walkingHere=w.figure.gameObject.activeSelf && w.figure.gameObject.layer==0 &&
                w.actor.Building==c.building && w.actor.Floor==c.floor;
            w.figure.gameObject.layer=0;
            if(w.job==null)PickJob(w,s);
            if(w.job!=null){
                if(w.transit>0){
                    lookAhead=Point(c.building,1.45f,-.21f);
                    w.feet=Vector3.MoveTowards(w.feet,lookAhead,dt*2.35f);
                    w.transit-=dt;
                    if(w.transit<=0){c.building=w.job.building;c.floor=w.job.floor;w.feet=Point(c.building,1.45f,0);}
                }else{
                    Vector3 dest=Trash(w.job,w.slot);dest.x-=.20f;lookAhead=dest;
                    Vector3 delta=dest-w.feet;
                    if(delta.sqrMagnitude>.018f){
                        float x=Mathf.MoveTowards(w.feet.x,dest.x,dt*(1.38f+.27f*c.grade));
                        float center=Point(c.building,x,0).z;
                        float side=Mathf.Lerp(.04f,dest.z-Point(c.building,dest.x,0).z,1-Mathf.Clamp01(Mathf.Abs(dest.x-x)));
                        w.feet=new Vector3(x,.18f,Mathf.MoveTowards(w.feet.z,center+side,dt*1.6f));
                        w.west=delta.x<0;
                    }else{
                        brushing=true;w.west=false;w.work+=dt;
                        if(w.work>=SweepSeconds(c.grade)){s.Sweep(c,w.job,w.slot);w.job=null;w.slot=-1;}
                    }
                }
            }
            bool show=plan!=null && plan.building==c.building && plan.level==c.floor && cam.cullingMask==1;
            w.actor.Building=c.building;w.actor.Floor=c.floor;
            w.actor.Activity=w.transit>0?"Переходит на другой этаж":brushing?"Убирает мусор":w.job!=null?"Идёт к мусору":"Дежурит в коридоре";
            if(show && walkingHere && (w.feet-before).sqrMagnitude>.000001f)
                w.feet=CampusPedestrians.Advance(w.actor,before,w.feet,(w.feet-before).magnitude,CampusPedestrians.IndoorGap,lookAhead);
            else if(show && walkingHere)CampusPedestrians.Stop(w.actor);
            else if(show)show=CampusPedestrians.Admit(w.actor,w.feet,CampusPedestrians.IndoorGap);
            w.figure.position=w.feet;
            w.figure.gameObject.SetActive(show);
            if(show){
                w.figure.rotation=Quaternion.Euler(0,cam.transform.eulerAngles.y,0);
                w.figure.localScale=new Vector3(1.11f,1.11f/Mathf.Max(.53f,cam.transform.up.y),1.11f);
                w.art.flipX=w.west;int frame=w.job==null?0:(int)(Time.time*(brushing?5:7))&3;
                w.art.sprite=frames[i,brushing?1:0,frame];
            }
        }
        ShowPieces(plan,s);
    }
    public static float SweepSeconds(int grade)=>grade==0?4.8f:grade==1?3.2f:1.9f;
    public void Dispose(){
        foreach(var mesh in rubbish)Object.Destroy(mesh);
        foreach(var frame in frames)if(frame)Object.Destroy(frame);
        Object.Destroy(ink);Object.Destroy(surface);
        if(scene)Object.Destroy(scene.gameObject);
    }
}
