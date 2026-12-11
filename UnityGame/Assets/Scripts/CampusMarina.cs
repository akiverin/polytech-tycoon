using System.Globalization;
using UnityEngine;

// The berth faces the water. Local +Z points towards the bow.
public sealed class CampusMarina : MonoBehaviour
{
    CampusFloors floors;
    sealed class Yacht
    {
        public Transform hull, wake;
        public CampusActor skipper;
        public CampusProjectVisit passenger;
        public float progress;
        public bool returningInRain;
    }
    readonly Yacht[] fleet=new Yacht[AcademicState.FleetLimit];
    readonly Transform[] extensions=new Transform[4];
    static readonly string[] HullNames={"Ласточка","Чайка","Стриж","Альбатрос"};
    Transform pier,boardingPier;
    Material palette;
    int modelTier=-1, modelCount=-1;
    string notice="";
    internal const float TripDuration=20f;
    public static bool Opened=>CampusProjects.MarinaVisible;

    public void Init(Transform exterior,CampusFloors game,CampusWorld view){
        floors=game;palette=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        pier=CampusMarinaModels.Build(exterior,palette,extensions);
        boardingPier=CampusMarinaModels.Berths(pier,palette);
        SyncFleet();
    }
    Yacht BuildYacht(int index){
        var yacht=new Yacht();
        yacht.hull=new GameObject(HullNames[index]){layer=8}.transform;
        yacht.hull.SetParent(pier.parent,false);
        CampusSelectedModels.Place(yacht.hull,"marina-sailboat","Прогулочная яхта",
            new Vector3(0,-.17f,0),0,new Vector3(.92f,.96f,.87f));
        CampusVehicleLights.Boat(yacht.hull);
        var foam=new CampusPropMesh();
        // The hull displaces a narrow crest which fans out and breaks into flecks aft.
        for(int side=-1;side<=1;side+=2){
            Vector3 Crest(float t,float spread)=>new(side*(.21f+t*(.52f+.18f*t)+spread),
                -.085f,-1.07f-t*1.52f);
            for(int i=0;i<5;i++){
                float start=i*.2f, end=start+.20f-.013f*i;
                float width=.062f*(1-start)+.012f;
                foam.Face(CampusPropMesh.Ink(i<2?"CADDD0":"9DBEB7"),
                    Crest(start,0),Crest(end,0),Crest(end,width*.50f),Crest(start,width));
            }
        }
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
        actor.OnFooting=false;
        actor.transform.localPosition=new Vector3(-.13f,.365f,z);actor.Activity=activity;actor.SetPose(5,0);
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
    public void Open()=>CampusProjects.OpenVenue(CampusVenue.Marina);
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
        string requirement=state.VenueRequirement(CampusVenue.Marina);
        bool unlock=requirement==null;
        string status=count==0?(requirement ?? "Большой Садовый пруд"):CampusClock.Raining?"Дождь · плавание закрыто":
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
