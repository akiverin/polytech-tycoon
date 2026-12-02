using System.Globalization;
using UnityEngine;

// The berth faces the water. Local +Z points towards the bow.
public sealed class CampusMarina : MonoBehaviour
{
    static CampusMarina instance;
    CampusFloors floors;
    CampusWorld world;
    sealed class Yacht
    {
        public Transform hull, pennant, wake;
        public CampusActor skipper, passenger;
    }
    readonly Yacht[] fleet=new Yacht[AcademicState.FleetLimit];
    readonly Transform[] extensions=new Transform[3];
    static readonly string[] HullNames={"Ласточка","Чайка","Стриж","Альбатрос"};
    static readonly string[] Stripes={"D9684A","258688","9465A5","E2A33D"};
    Transform pier;
    Material palette;
    bool opened;
    int modelTier=-1, modelCount=-1, closedFrame=-1;
    string notice="";
    internal const float TripDuration=20f;
    public static bool Opened => instance && (instance.opened || instance.closedFrame==Time.frameCount);

    static Color32 Paint(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
    public void Init(Transform exterior,CampusFloors game,CampusWorld view){
        instance=this;floors=game;world=view;palette=new Material(Resources.Load<Shader>("Shaders/CampusSurface"));
        var dock=new CampusPropMesh();
        for(int i=0;i<14;i++)dock.Box(i*.22f,.01f,0,.205f,.16f,.92f,i%3==0?"B6855C":"CAA379");
        foreach(float x in new[]{.1f,2.7f})foreach(float z in new[]{-.45f,.45f})dock.Box(x,.08f,z,.13f,.61f,.13f,"50645C");
        pier=dock.Build(exterior,"Понтон яхт-клуба",palette,new Vector3(4.8f,0,-10.75f));
        var hut=new CampusPropMesh();hut.Box(0,.65f,0,1.42f,1.3f,.93f,"287677");hut.Box(0,1.43f,0,1.7f,.17f,1.22f,"F5D7A7");
        hut.Box(0,.9f,-.475f,1.1f,.53f,.05f,"273E46");hut.Box(.06f,.64f,-.62f,1.41f,.09f,.33f,"E7BB7A");
        for(int i=0;i<7;i++)hut.Box(-.72f+i*.24f,1.31f,-.62f,.23f,.16f,.34f,i%2==0?"E8925A":"F5DEB7");
        extensions[0]=hut.Build(exterior,"Касса регаты",palette,new Vector3(4.95f,.08f,-6.95f));
        var rack=new CampusPropMesh();for(int i=0;i<5;i++){rack.Box(i*.18f,.52f,0,.05f,.85f,.06f,"C49158");rack.Box(i*.18f,.92f,0,.13f,.28f,.07f,i%2==0?"EF9C4B":"D76950");}
        rack.Box(.36f,.59f,0,1.15f,.12f,.25f,"416C68");extensions[1]=rack.Build(pier,"Стойка вёсел",palette,new Vector3(2,.16f,.2f));
        var banner=new CampusPropMesh();
        banner.Box(0,1.1f,0,.065f,2.2f,.065f,"705847");
        banner.Box(.27f,1.94f,0,.52f,.29f,.04f,"F5D79C");
        banner.Box(.22f,1.91f,-.025f,.30f,.065f,.02f,"CF6953");
        extensions[2]=banner.Build(pier,"Флаг регаты",palette,new Vector3(.3f,.14f,.38f));
        SyncFleet();
    }
    Yacht BuildYacht(int index){
        var boat=new CampusPropMesh();
        Vector3[] rim={new(-.37f,.33f,-1.23f),new(.37f,.33f,-1.23f),new(.49f,.33f,-.58f),new(.45f,.33f,.42f),new(.24f,.33f,1.0f),new(0,.33f,1.42f),new(-.24f,.33f,1.0f),new(-.45f,.33f,.42f),new(-.49f,.33f,-.58f)};
        boat.Face(Paint("E8C697"),rim);
        for(int i=0;i<rim.Length;i++){var a=rim[i];var b=rim[(i+1)%rim.Length];Vector3 A(Vector3 v,float y,float t)=>new Vector3(v.x*t,y,v.z*t);
            boat.Face(Paint(i>4?"E6DFBA":"F8F1D9"),a,b,A(b,.22f,.98f),A(a,.22f,.98f));
            boat.Face(Paint(i>4?"256668":"367F86"),A(a,.22f,.98f),A(b,.22f,.98f),A(b,-.05f,.69f),A(a,-.05f,.69f));}
        boat.Box(0,.345f,-.52f,.54f,.03f,.71f,"443F36");
        foreach(float z in new[]{-.72f,-.35f})boat.Box(0,.385f,z,.62f,.075f,.125f,"C7935C");
        boat.Box(0,1.43f,.13f,.061f,2.22f,.061f,"735D47");boat.Box(.075f,.67f,-.29f,.07f,.067f,1.18f,"9F7652");
        Vector3 top=new(0,2.43f,.13f),aft=new(.13f,.72f,-.90f),basePt=new(0,.78f,.1f);
        Vector3 q=Vector3.Lerp(top,aft,.63f),r=Vector3.Lerp(top,basePt,.63f),q2=Vector3.Lerp(top,aft,.74f),r2=Vector3.Lerp(top,basePt,.74f);
        boat.Face(Paint("FFF0CD"),top,q,r);boat.Face(Paint(Stripes[index]),q,q2,r2,r);boat.Face(Paint("F6D7A1"),q2,aft,basePt,r2);
        boat.Face(Paint("FFF5DA"),new(.01f,2.06f,.17f),new(.03f,.71f,1.21f),new(.10f,.81f,.31f));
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
        yacht.passenger=Crew(yacht.hull,(13+index)%CampusSprites.LookCount,"На прогулке с яхт-клубом",-.16f);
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
        for(int i=0;i<extensions.Length;i++)extensions[i].gameObject.SetActive(modelTier>i);
        for(int i=0;i<modelCount;i++){
            if(fleet[i]==null)fleet[i]=BuildYacht(i);
            PoseBoat(i);
        }
    }
    public void Open(){
        opened=true;notice="";
        var target=new Vector3(6.6f,.2f,-16.2f);
        float size=Mathf.Max(8f,11.4f/world.Cam.aspect);
        // Reserve the bottom of a phone screen for dispatch while keeping the route in view.
        if(world.Cam.aspect<1.1f){
            float covered=Mathf.Min(.48f,210f*CampusOptions.InterfaceScale/Screen.height);
            target-=Quaternion.Euler(38,14,0)*Vector3.up*(size*covered);
        }
        world.Frame(target,size,14,38);
        CampusSound.Play("tap");
    }
    void Close(){opened=false;closedFrame=Time.frameCount;}
    void Update(){
        if(!pier)return;
        if(opened && Input.GetKeyDown(KeyCode.Escape))Close();
        var state=floors.GameState;
        if(modelTier!=floors.YachtLevel || modelCount!=state.FleetSize)SyncFleet();
        for(int i=0;i<modelCount;i++){
            double due=state.ReturnAt(i);
            if(due>0 && (CampusClock.Raining || CampusClock.OpenSeconds>=due)){
                int payout=state.SettleYacht(i);
                notice=HullNames[i]+(payout>0?" вернулась · +"+Money(payout):" вернулась из-за дождя");
            }
            PoseBoat(i);
        }
    }
    void PoseBoat(int index){
        var yacht=fleet[index];
        double due=floors.GameState.ReturnAt(index);
        bool sailing=due>0;
        float phase=sailing?1-Mathf.Clamp01((float)(due-CampusClock.OpenSeconds)/TripDuration):0;
        float t=phase*2*Mathf.PI;
        // Concentric, non-intersecting courses. Even simultaneous departures keep their distance.
        float radiusX=9.0f-index*1.65f,radiusZ=7.25f-index*1.50f;
        float bob=Time.time+index*1.2f;
        yacht.hull.localPosition=new Vector3(6.6f-radiusX*Mathf.Sin(t),-.21f+.043f*Mathf.Sin(bob*1.72f),
            -19.35f+radiusZ*Mathf.Cos(t));
        float heading=Mathf.Atan2(-radiusX*Mathf.Cos(t),-radiusZ*Mathf.Sin(t))*Mathf.Rad2Deg;
        yacht.hull.localRotation=Quaternion.Euler(Mathf.Sin(bob*1.84f)*1.5f,heading,Mathf.Sin(bob*1.36f)*3.2f);
        yacht.pennant.localRotation=Quaternion.Euler(0,Mathf.Sin(bob*5)*13,0);
        yacht.wake.gameObject.SetActive(sailing);
        yacht.passenger.gameObject.SetActive(sailing);
        yacht.skipper.SetPose(5,(int)(bob*1.6f));yacht.passenger.SetPose(5,(int)(bob*1.55f+1));
    }
    static string Money(int cash)=>cash.ToString("N0",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    void OnGUI(){
        if(!opened || CampusOptions.Blocked)return;
        var scale=CampusOptions.InterfaceScale;float w=Screen.width/scale,h=Screen.height/scale;
        var state=floors.GameState;
        float width=Mathf.Min(382,w-16),height=modelCount==0?160:202;
        var r=new Rect(8,h-height-8,width,height);
        var m=GUI.matrix;var depth=GUI.depth;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.depth=-60;
        CampusUI.Fill(r,CampusPalette.Paper,10);GUI.BeginGroup(r);
        CampusPalette.Tile(new Rect(0,0,width,42),CampusPalette.Navy);
        CampusPalette.Icon(new Rect(12,10,22,22),CampusIcon.Sail,CampusPalette.Mint);
        CampusUI.Label(new Rect(43,3,width-94,35),"Яхт-клуб  ·  ур. "+modelTier,18,CampusUI.Cream,true);
        if(CampusUI.Button(new Rect(width-37,6,30,30),"×",CampusPalette.Teal,CampusUI.Cream,18))Close();
        int atSea=0,next=-1;
        for(int i=0;i<modelCount;i++){if(state.ReturnAt(i)>0)atSea++;else if(next<0)next=i;}
        bool unlock=floors.UniversityLevel>=AcademicState.YachtUnlockLevel;
        string status=CampusClock.Raining?"Дождь · плавание закрыто":modelCount==0?
            (unlock?"Откройте понтон и получите первую яхту":"Яхт-клуб откроется на уровне 2"):
            "В рейсе  "+atSea+" / "+modelCount+"    ·    "+Money(floors.YachtFare)+" за яхту";
        CampusUI.Label(new Rect(12,48,width-24,21),status,14,CampusPalette.Navy,true);
        string info=notice!=""?notice:modelCount==0?"Большой Садовый пруд":"Прогулка · 20 с при ×1 · +"+(6+modelTier*3)+" довольства";
        CampusUI.Label(new Rect(12,70,width-24,22),info,12,CampusPalette.Teal);
        if(modelCount>0){
            bool canGo=next>=0 && !CampusClock.Raining;
            string action=CampusClock.Raining?"Рейсы приостановлены":next<0?"Все яхты в рейсе":"В рейс · "+HullNames[next];
            if(CampusUI.Button(new Rect(9,96,width-18,34),action,canGo?CampusPalette.Teal:CampusUI.Soft,
                canGo?CampusPalette.Paper:CampusPalette.Quiet,14) && canGo && state.DispatchYacht(next)){
                notice="";CampusSound.Play("bell");
            }
        }
        int cost=floors.YachtPrice;
        bool upgrade=unlock && cost>0 && floors.Treasury>=cost && atSea==0;
        float bw=modelCount==0?width-18:(width-23)*.5f, bottom=height-62;
        string label=modelCount==0?"Открыть клуб":"Улучшить клуб";
        Ticket(new Rect(9,bottom,bw,52),cost<0?"Клуб высшей категории":label,cost,upgrade,()=>{
            if(floors.ImproveYacht()){SyncFleet();notice="";CampusSound.Play("upgrade");}
        });
        if(modelCount>0){
            int hull=state.HullPrice;
            Ticket(new Rect(14+bw,bottom,bw,52),hull<0?"Флот укомплектован":"Купить ещё яхту",hull,
                hull>0 && floors.Treasury>=hull,()=>{
                    if(state.BuyHull()){SyncFleet();notice="Новая яхта · "+HullNames[modelCount-1];CampusSound.Play("buy");}
                });
        }
        GUI.EndGroup();GUI.matrix=m;GUI.depth=depth;
    }
    static void Ticket(Rect rect,string label,int cost,bool ready,System.Action click){
        CampusPalette.Tile(rect,ready?CampusPalette.Sun:CampusUI.Soft);
        CampusUI.Label(new Rect(rect.x+3,rect.y+4,rect.width-6,20),label,12,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        CampusUI.Label(new Rect(rect.x+3,rect.y+23,rect.width-6,23),cost>0?Money(cost):"Максимум",14,CampusPalette.Navy,true,TextAnchor.MiddleCenter);
        if(GUI.Button(rect,GUIContent.none,GUIStyle.none) && ready)click();
    }
}
