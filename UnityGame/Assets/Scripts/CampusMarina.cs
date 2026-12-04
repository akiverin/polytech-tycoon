using System.Globalization;
using UnityEngine;

// The berth faces the water. Local +Z points towards the bow.
public sealed class CampusMarina : MonoBehaviour
{
    CampusFloors floors;
    sealed class Yacht
    {
        public Transform hull, pennant, wake;
        public CampusActor skipper;
        public CampusProjectVisit passenger;
        public float progress;
        public bool returningInRain;
    }
    readonly Yacht[] fleet=new Yacht[AcademicState.FleetLimit];
    readonly Transform[] extensions=new Transform[4];
    static readonly string[] HullNames={"Ласточка","Чайка","Стриж","Альбатрос"};
    static readonly string[] Stripes={"D9684A","258688","9465A5","E2A33D"};
    Transform pier,boardingPier;
    Material palette;
    int modelTier=-1, modelCount=-1;
    string notice="";
    internal const float TripDuration=20f;
    public static bool Opened=>CampusProjects.MarinaVisible;

    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    public void Init(Transform exterior,CampusFloors game,CampusWorld view){
        floors=game;palette=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        pier=CampusMarinaModels.Build(exterior,palette,extensions);
        boardingPier=CampusMarinaModels.Berths(pier,palette);
        SyncFleet();
    }
    Yacht BuildYacht(int index){
        var boat=new CampusPropMesh();
        Vector3[] rim={new(-.37f,.33f,-1.23f),new(.37f,.33f,-1.23f),new(.49f,.33f,-.58f),new(.45f,.33f,.42f),new(.24f,.33f,1.0f),new(0,.33f,1.42f),new(-.24f,.33f,1.0f),new(-.45f,.33f,.42f),new(-.49f,.33f,-.58f)};
        boat.Face(Paint("E8C697"),rim);
        for(int i=0;i<rim.Length;i++){var a=rim[i];var b=rim[(i+1)%rim.Length];Vector3 A(Vector3 v,float y,float t)=>new Vector3(v.x*t,y,v.z*t);
            boat.Face(Paint(i>4?"E6DFBA":"F8F1D9"),a,b,A(b,.22f,.98f),A(a,.22f,.98f));
            boat.Face(Paint(Stripes[index]),A(a,.255f,1.002f),A(b,.255f,1.002f),A(b,.217f,.983f),A(a,.217f,.983f));
            boat.Face(Paint(i>4?"256668":"367F86"),A(a,.22f,.98f),A(b,.22f,.98f),A(b,-.05f,.69f),A(a,-.05f,.69f));}
        for(int i=0;i<13;i++){
            float z=-1.14f+i*.172f;
            float span=Mathf.Lerp(.70f,.12f,Mathf.InverseLerp(.46f,1.22f,z));
            boat.Box(0,.336f,z,span,.012f,.026f,i%3==0?"AE8A61":"D3B184");
        }
        boat.Box(0,.345f,-.52f,.54f,.03f,.71f,"443F36");
        foreach(float z in new[]{-.72f,-.35f})boat.Box(0,.385f,z,.62f,.075f,.125f,"C7935C");
        boat.Box(0,1.43f,.13f,.061f,2.22f,.061f,"735D47");boat.Box(.075f,.67f,-.29f,.07f,.067f,1.18f,"9F7652");
        Vector3 top=new(0,2.43f,.13f),aft=new(.13f,.72f,-.90f),basePt=new(0,.78f,.1f);
        Vector3 q=Vector3.Lerp(top,aft,.63f),r=Vector3.Lerp(top,basePt,.63f),q2=Vector3.Lerp(top,aft,.74f),r2=Vector3.Lerp(top,basePt,.74f);
        boat.Face(Paint("FFF0CD"),top,q,r);boat.Face(Paint(Stripes[index]),q,q2,r2,r);boat.Face(Paint("F6D7A1"),q2,aft,basePt,r2);
        boat.Face(Paint("FFF5DA"),new(.01f,2.06f,.17f),new(.03f,.71f,1.21f),new(.10f,.81f,.31f));
        boat.Face(Paint("BC9B71"),new(.01f,2.431f,.129f),new(.023f,2.421f,.104f),new(.117f,.735f,-.895f),new(.105f,.720f,-.886f));
        // Fenders and coiled lines give each boat the equipment visible at the berth.
        for(int i=0;i<4;i++){
            float z=-1.05f+i*.29f;
            boat.Box(index%2==0?-.36f:.37f,.397f,z,.078f,.055f,.102f,i%2==0?"E7E1CA":Stripes[index]);
        }
        boat.Box(0,.35f,1.078f,.33f,.027f,.152f,"B6906A");
        boat.Box(-.072f,.376f,.986f,.126f,.031f,.113f,"D3BC8A");
        boat.Box(.076f,.376f,.986f,.126f,.031f,.113f,"D3BC8A");
        boat.Box(0,.403f,-1.17f,.223f,.066f,.047f,"584B42");
        for(int side=-1;side<=1;side+=2){
            boat.Box(side*.29f,.442f,-1.1f,.036f,.152f,.052f,"A8B1A2");
            boat.Box(side*.37f,.433f,.6f,.027f,.128f,.045f,"A8B1A2");
        }
        boat.Box(0,.372f,1.085f,.097f,.067f,.124f,"798D85");
        boat.Box(.026f,.383f,1.085f,.068f,.061f,.150f,"A2ADA0");
        foreach(float side in new[]{-1f,1f}){
            boat.Box(side*.432f,.348f,.44f,.055f,.066f,.137f,"ACB2A0");
            boat.Box(side*.408f,.303f,-.84f,.063f,.15f,.16f,"A7A595");
            boat.Box(side*.398f,.359f,-.86f,.043f,.08f,.05f,Stripes[index]);
        }
        var yacht=new Yacht();
        yacht.hull=boat.Build(pier.parent,HullNames[index],palette,Vector3.zero);
        CampusVehicleLights.Boat(yacht.hull);
        var flag=new CampusPropMesh();
        flag.Face(Paint(Stripes[index]),Vector3.zero,new Vector3(.02f,-.12f,0),new Vector3(.04f,-.064f,-.36f));
        yacht.pennant=flag.Build(yacht.hull,"Вымпел",palette,new Vector3(0,2.54f,.13f));
        var foam=new CampusPropMesh();
        foreach(float sign in new[]{-1f,1f})for(int i=0;i<4;i++)
            foam.Box(sign*(.26f+i*.12f),-.085f,-1.28f-i*.26f,.13f,.014f,.19f,"B9D7CC");
        yacht.wake=foam.Build(yacht.hull,"Кильватер",palette,Vector3.zero);
        yacht.skipper=Crew(yacht.hull,10+index,"Шкипер · "+HullNames[index],-.65f);
        float mooringZ=-12.10f-index*1.50f;
        Vector3 quay=index==0?new Vector3(6.76f,.14f,-11.57f):new Vector3(8.15f,.14f,mooringZ);
        yacht.passenger=new CampusProjectVisit(pier.parent,CampusVenue.Marina,index,13+index,new CampusFootpath(
            CampusLakeside.ToMarina[^1],new Vector3(6.65f,.15f,-7.85f),
            new Vector3(6.65f,.15f,-11.23f),new Vector3(quay.x,.15f,-11.23f),quay));
        return yacht;
    }
    CampusActor Crew(Transform hull,int look,string activity,float z){
        var actor=CampusSprites.Student(hull,look,hull.position,.72f);
        actor.transform.localPosition=new Vector3(-.04f,.36f,z);actor.Activity=activity;actor.SetPose(5,0);
        return actor;
    }
    void SyncFleet(){
        modelTier=floors.YachtLevel;modelCount=floors.GameState.FleetSize;
        pier.gameObject.SetActive(modelTier>0);
        boardingPier.gameObject.SetActive(modelCount>1 || modelTier>=4);
        for(int i=0;i<extensions.Length;i++)extensions[i].gameObject.SetActive(modelTier>i);
        for(int i=0;i<modelCount;i++){
            if(fleet[i]==null)fleet[i]=BuildYacht(i);
            PoseBoat(i);
        }
    }
    public void Open()=>CampusProjects.OpenMarina();
    void Update(){
        if(!pier || !CampusSession.Running)return;
        var state=floors.GameState;
        if(modelTier!=floors.YachtLevel || modelCount!=state.FleetSize)SyncFleet();
        for(int i=0;i<modelCount;i++){
            double due=state.ReturnAt(i);
            if(due>0 && (CampusClock.Raining || CampusClock.OpenSeconds>=due)){
                if(CampusClock.Raining && fleet[i].progress>.001f)fleet[i].returningInRain=true;
                int payout=state.SettleYacht(i);
                notice=HullNames[i]+(payout>0?" вернулась · +"+Money(payout):" вернулась из-за дождя");
            }
            if(state.DispatchYachtAutomatically(i))notice="Автоматический рейс · "+HullNames[i];
            PoseBoat(i);
            var yacht=fleet[i];
            bool moored=state.ReturnAt(i)<=0 && !yacht.returningInRain;
            yacht.passenger.VisitYacht(!CampusClock.Raining,CampusWorld.ActiveCamera,yacht.hull,moored,Time.deltaTime);
        }
    }
    void PoseBoat(int index){
        var yacht=fleet[index];
        double due=floors.GameState.ReturnAt(index);
        if(yacht.returningInRain){
            yacht.progress=Mathf.MoveTowards(yacht.progress,yacht.progress<.5f?0:1,Time.deltaTime*.11f);
            if(yacht.progress<=0 || yacht.progress>=1)yacht.returningInRain=false;
        }else yacht.progress=due>0?1-Mathf.Clamp01((float)(due-CampusClock.OpenSeconds)/TripDuration):0;
        bool sailing=due>0 || yacht.returningInRain;
        float t=yacht.progress*2*Mathf.PI;
        // Concentric, non-intersecting courses. Even simultaneous departures keep their distance.
        float radiusX=9.0f-index*1.65f,radiusZ=7.25f-index*1.50f;
        float bob=Time.time+index*1.2f;
        yacht.hull.localPosition=new Vector3(6.6f-radiusX*Mathf.Sin(t),-.21f+.043f*Mathf.Sin(bob*1.72f),
            -19.35f+radiusZ*Mathf.Cos(t));
        float heading=Mathf.Atan2(-radiusX*Mathf.Cos(t),-radiusZ*Mathf.Sin(t))*Mathf.Rad2Deg;
        yacht.hull.localRotation=Quaternion.Euler(Mathf.Sin(bob*1.84f)*1.5f,heading,Mathf.Sin(bob*1.36f)*3.2f);
        yacht.pennant.localRotation=Quaternion.Euler(0,Mathf.Sin(bob*5)*13,0);
        yacht.wake.gameObject.SetActive(sailing);
        yacht.skipper.SetPose(5,(int)(bob*1.6f));
    }
    static string Money(int cash)=>cash.ToString("N0",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    internal void DrawProject(float width,float height,string upgradeHint)
    {
        if(floors==null)return;
        var state=floors.GameState;
        int tier=state.yachtLevel,count=state.FleetSize;
        int outAtSea=0,next=-1;
        double wait=double.PositiveInfinity;
        for(int i=0;i<count;i++){
            if(state.ReturnAt(i)>0){outAtSea++;continue;}
            double turnaround=state.YachtWait(i);
            wait=System.Math.Min(wait,turnaround);
            if(next<0 && turnaround<=0)next=i;
        }
        bool unlock=state.PurchaseLevel(AcademicState.YachtUnlockLevel);
        string status=CampusClock.Raining?"Дождь · плавание закрыто":count==0?
            (unlock?"Большой Садовый пруд":"Доступно с уровня 2"):
            "В рейсе  "+outAtSea+" / "+count+"    ·    "+Money(floors.YachtFare)+" за яхту";
        CampusUI.Label(new Rect(13,117,width-26,18),status,13,CampusPalette.Navy,true);
        string info=state.YachtAutomated?"Авто: бесплатно, 08:30–20:45, в сухую погоду":
            tier==3?"Следующий уровень запускает яхты автоматически":upgradeHint;
        CampusUI.Label(new Rect(13,135,width-26,17),info,width<330?11:12,CampusPalette.Teal);
        if(count>0){
            Rect route=new Rect(9,height-69,width-18,26);
            bool canGo=next>=0 && !CampusClock.Raining && !state.YachtAutomated;
            string action=CampusClock.Raining?"Рейсы приостановлены":state.YachtAutomated?
                (notice==""?"Автоматические рейсы активны":notice):
                next>=0?"В рейс · "+HullNames[next]:
                outAtSea==count?"Все яхты в рейсе":"Подготовка рейса · "+System.Math.Ceiling(wait)+" с";
            if(CampusUI.Button(route,action,canGo?CampusPalette.Teal:CampusUI.Soft,
                canGo?CampusPalette.Paper:CampusPalette.Navy,12) && canGo && state.DispatchYacht(next)){
                notice="";CampusSound.Play("bell");
            }
        }
        int cost=floors.YachtPrice;
        bool upgrade=unlock && cost>0 && state.CanAfford(cost) && outAtSea==0;
        float bw=count==0?width-18:(width-23)*.5f,y=height-42;
        string label=tier==0?"Открыть клуб":tier==3?"Автоматизация":"Улучшить клуб";
        Ticket(new Rect(9,y,bw,36),CampusIcon.Dock,cost<0?"Максимальный уровень":label,cost,upgrade,()=>{
            if(floors.ImproveYacht()){SyncFleet();notice="";CampusSound.Play("upgrade");}
        });
        if(count>0){
            int hull=state.HullPrice;
            Ticket(new Rect(14+bw,y,bw,36),CampusIcon.Sail,hull<0?"Флот укомплектован":"Купить ещё яхту",hull,
                hull>0 && state.CanAfford(hull),()=>{
                    if(state.BuyHull()){SyncFleet();notice="Новая яхта · "+HullNames[modelCount-1];CampusSound.Play("buy");}
                });
        }
    }

    static void Ticket(Rect rect,CampusIcon icon,string label,int cost,bool ready,System.Action click){
        CampusPalette.Tile(rect,ready?CampusPalette.Sun:CampusUI.Soft);
        CampusPalette.Icon(new Rect(rect.x+4,rect.y+4,27,27),icon);
        float offset=cost<0?4:0;
        CampusUI.Label(new Rect(rect.x+33,rect.y+offset,rect.width-36,cost<0?27:16),label,12,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        if(cost>0)CampusUI.Label(new Rect(rect.x+33,rect.y+15,rect.width-36,20),Money(cost),14,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        if(GUI.Button(rect,GUIContent.none,GUIStyle.none) && ready)click();
    }
}
