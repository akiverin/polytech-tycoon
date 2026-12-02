using UnityEngine;

// The two traffic lanes flank a double-track tramway. Positive z runs toward the park.
internal sealed class CampusTraffic : MonoBehaviour
{
    internal const float Slope=.16f, Crosswalk=-1.85f, DwellMinutes=17f;
    const float Cycle=120f, Portal=118f;
    static readonly Vector3 Axis=new Vector3(Slope,0,1).normalized;
    static readonly Vector3 Right=new Vector3(Axis.z,0,-Axis.x);
    static readonly Quaternion Along=Quaternion.LookRotation(Axis);
    static readonly float[] Lanes={3.66f,1.15f,-3.66f,-1.15f};
    static readonly int[] Arrival={488,491,494,497};
    static readonly float[] CampusStops={-6.5f,-6.5f,3.8f,3.8f};
    static readonly float[] ParkStops={22.5f,22.5f,27.8f,27.8f};
    static CampusTraffic instance;
    readonly Vehicle[] fleet=new Vehicle[8];
    readonly Transform[] followingCars=new Transform[4];

    sealed class Vehicle
    {
        public Transform hull, leftDoor, rightDoor;
    }

    internal static Vector3 Road(float z,float lane,float height=.12f)
        =>new Vector3(-23+Slope*z,height,z)+Right*lane;
    static int Line(int cohort)=>((cohort%4)+4)%4;
    static int Direction(int line)=>line<2?1:-1;
    static bool IsTram(int line)=>(line&1)!=0;
    internal static int RideStart(bool morning,int cohort)=>Arrival[Line(cohort)]+(morning?0:720);
    static float LocalMinute=>(float)(CampusClock.CampusMinutes%1440);
    static float Platform(int line)=>Direction(line)*(IsTram(line)?2.44f:4.98f);
    static float DoorZ(bool tram)=>tram?0:(4.15f-.23f)/12f;
    static Vector3 DoorPoint(int line)=>Road(CampusStops[line],Lanes[line],.43f)
        +Direction(line)*(Axis*DoorZ(IsTram(line))+Right*.64f);

    // Every passenger uses the same fixed doorway and platform as the articulated door model.
    internal static Vector3 StopPoint(bool morning,int cohort)
    {
        int line=Line(cohort);
        return Road(CampusStops[line],Platform(line),.222f)+Axis*(Direction(line)*DoorZ(IsTram(line)));
    }
    internal static Vector3 CrossingPoint(bool morning,int cohort)=>Road(Crosswalk,Platform(Line(cohort)),.18f);
    internal static Vector3 PathPoint(float z)=>Road(z,5.48f,.18f);
    internal static Vector3 WalkPoint(bool morning,int cohort)=>new Vector3(-15.3f,.17f,-2.68f);
    internal static bool TryRide(bool morning,int cohort,out Vector3 door,out float openProgress)
    {
        int line=Line(cohort);
        door=DoorPoint(line);
        float age=LocalMinute-RideStart(morning,cohort);
        openProgress=age>=0 && age<DwellMinutes?DoorOpening(age,DwellMinutes):0;
        return instance && age>=0 && age<DwellMinutes;
    }

    // One route crosses the whole map without time scaling artefacts. Only the two far
    // endpoints wrap, far beyond the exterior camera bounds.
    static float Approach(float a,float b,float t,bool startStopped,bool endStopped)
    {
        t=Mathf.Clamp01(t);
        if(startStopped && endStopped)return Mathf.SmoothStep(a,b,t);
        if(startStopped)t=t*t*(2-t);
        if(endStopped){float u=1-t;t=1-u*u*(2-u);}
        return Mathf.Lerp(a,b,t);
    }
    static float DoorOpening(float clock,float dwell)
        =>Mathf.Min(Mathf.Clamp01(clock/1.3f),Mathf.Clamp01((dwell-clock)/1.3f));

    static float Sample(int line,float phase,out float open)
    {
        float c=CampusStops[line],p=ParkStops[line];
        open=0;
        if(phase<DwellMinutes){open=DoorOpening(phase,DwellMinutes);return c;}
        if(Direction(line)>0){
            if(phase<34)return Approach(c,p,(phase-DwellMinutes)/(34-DwellMinutes),true,true);
            if(phase<41){open=DoorOpening(phase-34,7);return p;}
            if(phase<76)return Approach(p,Portal,(phase-41)/35,true,false);
            return Approach(-Portal,c,(phase-76)/(Cycle-76),false,true);
        }
        if(phase<60)return Approach(c,-Portal,(phase-DwellMinutes)/(60-DwellMinutes),true,false);
        if(phase<96)return Approach(Portal,p,(phase-60)/36,false,true);
        if(phase<103){open=DoorOpening(phase-96,7);return p;}
        return Approach(p,c,(phase-103)/(Cycle-103),true,true);
    }

    void Awake()=>instance=this;
    void OnDestroy(){if(instance==this)instance=null;}
    void Start()
    {
        var ink=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        CampusStreet.Build(transform,ink,CampusStops,ParkStops);
        for(int i=0;i<fleet.Length;i++){
            int line=i%4;
            bool tram=IsTram(line);
            Transform hull=Carriage(tram,i).Build(transform,tram?"Трамвай":"Рейсовый автобус",ink,Vector3.zero);
            hull.localRotation=Along*Quaternion.Euler(0,Direction(line)>0?0:180,0);
            fleet[i]=new Vehicle{hull=hull,leftDoor=BuildDoor(hull,ink,tram),rightDoor=BuildDoor(hull,ink,tram)};
            CampusVehicleLights.Street(hull,tram);
            if(!tram){
                var car=StreetCar(i/2).Build(transform,"Городской автомобиль",ink,Vector3.zero);
                car.localRotation=hull.localRotation;
                followingCars[i/2]=car;CampusVehicleLights.Car(car,.37f,1.27f,.53f,4.6f);
            }
        }
        Update();
    }

    static Transform BuildDoor(Transform hull,Material ink,bool tram)
    {
        var leaf=new CampusPropMesh();
        leaf.Box(0,0,0,.065f,.91f,.288f,tram?"A65A46":"277276");
        leaf.Box(.04f,.13f,0,.022f,.43f,.237f,"303F48");
        leaf.Box(.053f,.15f,0,.011f,.34f,.188f,"78A4A5");
        leaf.Box(.062f,.23f,-.049f,.01f,.063f,.075f,"B1CDCA");
        leaf.Box(.058f,-.13f,0,.017f,.041f,.171f,"F5DB9D");
        return leaf.Build(hull,"Створка двери",ink,Vector3.zero);
    }

    static CampusPropMesh StreetCar(int index)
    {
        var mesh=new CampusPropMesh();
        string[] coats={"996148","437B83","697190","B4A88B"};
        string paint=coats[index];
        mesh.Box(0,.27f,0,1.08f,.30f,2.52f,"383C47");
        mesh.Box(0,.46f,0,1.10f,.34f,2.49f,paint);
        mesh.Box(0,.63f,.73f,1.02f,.11f,.87f,paint);
        mesh.Box(0,.76f,-.21f,.9f,.36f,1.30f,"344C57");
        mesh.Box(0,.89f,-.23f,.84f,.13f,1.14f,paint);
        mesh.Box(0,.76f,.47f,.64f,.17f,.04f,"8FA6A1");
        mesh.Box(0,.76f,-.88f,.70f,.15f,.08f,"637F88");
        foreach(float side in new[]{-1f,1f}){
            mesh.Box(side*.454f,.76f,-.06f,.018f,.22f,.31f,"789D9E");
            mesh.Box(side*.454f,.76f,-.42f,.018f,.22f,.26f,"6C8F93");
            mesh.Box(side*.535f,.66f,.43f,.13f,.073f,.11f,"364852");
            mesh.Box(side*.37f,.53f,1.258f,.18f,.10f,.024f,"E8DABB");
            mesh.Box(side*.37f,.50f,-1.258f,.16f,.093f,.024f,"B84C41");
            foreach(float z in new[]{-.77f,.76f}){
                mesh.Box(side*.51f,.22f,z,.18f,.36f,.42f,"283038");
                mesh.Box(side*.61f,.22f,z,.033f,.18f,.20f,"777E83");
            }
        }
        mesh.Box(0,.351f,-1.271f,.35f,.078f,.02f,"E1D2A9");
        return mesh;
    }

    static CampusPropMesh Carriage(bool tram,int variant)
    {
        var car=new CampusPropMesh();
        string body=tram?((variant/2+variant/4)%2==0?"B64F41":"A35845"):((variant/2+variant/4)%2==0?"2E7D80":"4C6687");
        const string ink="283940", ivory="F1DEAB", glass="527C88";
        float length=tram?5.9f:4.15f;
        car.Box(0,.30f,0,1.14f,.34f,length-.23f,ink);
        car.Box(0,.58f,0,1.39f,.49f,length,body);
        car.Box(0,1.04f,0,1.34f,.51f,length-.06f,ivory);
        car.Box(0,1.35f,0,1.34f,.13f,length-.12f,body);
        car.Box(0,1.46f,0,1.20f,.1f,length-.26f,ivory);
        int bays=tram?9:6;
        for(int side=-1;side<=1;side+=2){
            for(int i=0;i<bays;i++){
                float pitch=(length-.23f)/bays,z=(i+.5f)*pitch-(length-.23f)/2;
                bool door=side==1 && i==bays/2;
                car.Box(side*.673f,door?.83f:1.04f,z,.034f,door?.91f:.42f,pitch-.055f,ink);
                if(door){
                    car.Box(.706f,.82f,DoorZ(tram),.035f,.92f,.62f,"2B363C");
                    car.Box(.756f,.35f,DoorZ(tram),.08f,.055f,.57f,"CCB284");
                    continue;
                }
                car.Box(side*.70f,1.08f,z,.012f,.28f,pitch-.12f,glass);
                car.Box(side*.712f,1.16f,z+.035f,.008f,.075f,pitch*.45f,"9BC0BE");

            }
            foreach(float z in new[]{length*-.31f,length*.31f}){
                car.Box(side*.627f,.21f,z,.12f,.34f,.43f,ink);
                car.Box(side*.695f,.21f,z,.026f,.16f,.20f,"979C92");
            }
            car.Box(side*.49f,.65f,length*.5f,.21f,.12f,.035f,"FFE8A2");
            car.Box(side*.49f,.65f,-length*.5f,.17f,.11f,.035f,"EB7353");
        }
        car.Box(0,1.05f,length*.5f,1.17f,.42f,.04f,ink);
        car.Box(0,1.03f,length*.5f+.026f,1.02f,.23f,.016f,glass);
        car.Box(0,1.22f,length*.5f+.024f,.50f,.08f,.021f,"E8BA65");
        car.Box(0,1.55f,-.5f,.75f,.14f,.92f,"7D8D8B");
        if(tram){
            // Hinged roof pickup and contact bar, open space inside the diamond.
            Vector3 apex=new Vector3(0,2.08f,.63f);
            foreach(float side in new[]{-.11f,.11f}){
                Vector3 p=apex+Vector3.right*side;
                foreach(float end in new[]{-.39f,.39f}){
                    Vector3 elbow=new Vector3(side,1.83f,.63f+end);
                    Vector3 bottom=new Vector3(side,1.55f,.63f);
                    var edge=new Vector3(0,.032f,0);
                    car.Face(new Color32(56,60,63,255),bottom,elbow,elbow+edge,bottom+edge);
                    car.Face(new Color32(56,60,63,255),elbow,p,p+edge,elbow+edge);
                }
            }
            car.Box(0,2.10f,.63f,.73f,.045f,.06f,ink);
        }
        return car;
    }


    void Update()
    {
        float minute=LocalMinute;
        for(int i=0;i<fleet.Length;i++){
            int line=i%4;
            var vehicle=fleet[i];
            if(vehicle==null)continue;
            float phase=Mathf.Repeat(minute-Arrival[line]+(i>=4?61f:0),Cycle);
            float z=Sample(line,phase,out float open);
            vehicle.hull.localPosition=Road(z,Lanes[line],.126f);
            if(!IsTram(line)){
                float tail=Mathf.Repeat(z-Direction(line)*(8.4f+i/2f)+Portal,2*Portal)-Portal;
                followingCars[i/2].localPosition=Road(tail,Lanes[line],.126f);
            }
            float door=DoorZ(IsTram(line)),offset=.145f+open*.31f;
            vehicle.leftDoor.localPosition=new Vector3(.758f,.82f,door-offset);
            vehicle.rightDoor.localPosition=new Vector3(.758f,.82f,door+offset);
        }
    }
}
